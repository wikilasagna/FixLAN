using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Diagnostics;
using System.Security.Cryptography;

namespace FixLinux;

public record Link(string Name, IPAddress Address, long Speed, int Mtu, string Type, long Rx, long Tx)
{
    public static List<Link> All()
    {
        var links = new List<Link>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            try
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var props = nic.GetIPProperties();
                var addr = props.UnicastAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork);
                if (addr == null) continue;
                var stats = nic.GetIPStatistics();
                long speed = 0;
                try { speed = nic.Speed; } catch (Exception e) when (e is NetworkInformationException or NotSupportedException or IOException) {}
                links.Add(new(nic.Name, addr.Address, speed, props.GetIPv4Properties()?.Mtu ?? 0,
                    nic.NetworkInterfaceType.ToString(), stats.BytesReceived, stats.BytesSent));
            }
            catch (Exception e) when (e is NetworkInformationException or NotSupportedException or IOException or SocketException) {}
        }
        // Prefer the lowest metric default route. Never probe external hosts for discovery.
        string? primary = null;
        if (OperatingSystem.IsLinux())
        {
            try { primary = Route(File.ReadLines("/proc/net/route")); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) {}
        }
        return links.OrderByDescending(x=>x.Name==primary).ThenBy(x=>x.Name).ToList();
    }

    public static string? Route(IEnumerable<string> lines) => lines.Select(x=>x.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries))
        .Where(x=>x.Length>=8 && x[1]=="00000000" && x[7]=="00000000" && int.TryParse(x[6],out _)
            && int.TryParse(x[3],System.Globalization.NumberStyles.HexNumber,null,out var f) && (f&1)!=0)
        .OrderBy(x=>int.Parse(x[6])).FirstOrDefault()?[0];

    public static double Rate(long now,long last,double seconds) =>
        seconds>0 && now>=last && last>=0 ? (now-last)*8d/seconds/1e6 : 0;
}

public record Sample(double Down, double Up, double Delay);
public static class Probe
{
    static readonly string[] Hosts = ["https://st-be-rm2.infra.garr.it/", "https://fra.speedtest.clouvider.net/backend/"];
    static async Task<Socket> Connect(Link link,string host,int port,CancellationToken ct)
    {
        var socket = new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp);
        try
        {
            socket.Bind(new IPEndPoint(link.Address,0));
            await socket.ConnectAsync(host,port,ct);
            return socket;
        }
        catch { socket.Dispose(); throw; }
    }

    public static async Task<double[]> Latency(Link link,CancellationToken ct)
    {
        var times = new double[5];
        for(int i=0;i<times.Length;i++)
        {
            var clock=Stopwatch.StartNew();
            using var socket=await Connect(link,"1.1.1.1",443,ct);
            times[i]=clock.Elapsed.TotalMilliseconds;
            await Task.Delay(180,ct);
        }
        return times;
    }

    public static async Task<Sample> Test(Link link,int server,CancellationToken ct)
    {
        using var http=new HttpClient(new SocketsHttpHandler {
            AllowAutoRedirect=false, UseCookies=false, UseProxy=false,
            ConnectCallback=async (ctx,token)=>new NetworkStream(await Connect(link,ctx.DnsEndPoint.Host,ctx.DnsEndPoint.Port,token),true)
        }) {BaseAddress=new Uri(Hosts[server]),MaxResponseContentBufferSize=65536};
        return await Measure(http,ct);
    }

    internal static async Task<Sample> Measure(HttpClient http,CancellationToken ct)
    {
        using var warm=await http.GetAsync("empty.php",ct);
        warm.EnsureSuccessStatusCode();
        var clock=Stopwatch.StartNew();
        using var ping=await http.GetAsync("empty.php",ct);
        ping.EnsureSuccessStatusCode();
        var delay=clock.Elapsed.TotalMilliseconds;
        const int mb=1024*1024;
        var buffer=new byte[65536];
        clock.Restart();
        using var response=await http.GetAsync("garbage.php?ckSize=16",HttpCompletionOption.ResponseHeadersRead,ct);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentType?.MediaType?.StartsWith("text/",StringComparison.OrdinalIgnoreCase)==true
           || response.Content.Headers.ContentLength is > 16*mb) throw new InvalidDataException();
        using var stream=await response.Content.ReadAsStreamAsync(ct);
        int total=0;
        while(total<16*mb)
        {
            int read=await stream.ReadAsync(buffer.AsMemory(0,Math.Min(buffer.Length,16*mb-total)),ct);
            if(read==0) break;
            total+=read;
        }
        if(total!=16*mb) throw new InvalidDataException();
        double down=Link.Rate(total,0,clock.Elapsed.TotalSeconds);
        ct.ThrowIfCancellationRequested();
        using var bytes=new ByteArrayContent(RandomNumberGenerator.GetBytes(4*mb));
        clock.Restart();
        using var upload=await http.PostAsync("empty.php",bytes,ct);
        upload.EnsureSuccessStatusCode();
        return new(down,Link.Rate(4*mb,0,clock.Elapsed.TotalSeconds),delay);
    }
}
