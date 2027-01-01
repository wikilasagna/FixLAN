using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace FixLinux;

public static partial class Probe
{
    sealed class Upload(Action<bool,double>? progress):HttpContent
    {
        readonly byte[] data=RandomNumberGenerator.GetBytes(4<<20);
        protected override bool TryComputeLength(out long length){length=data.Length;return true;}
        protected override Task SerializeToStreamAsync(Stream stream,TransportContext? context)
            =>SerializeToStreamAsync(stream,context,CancellationToken.None);
        protected override async Task SerializeToStreamAsync(Stream stream,TransportContext? context,CancellationToken ct)
        {
            var sw=Stopwatch.StartNew();
            long last=0;
            for(int i=0;i<data.Length;i+=65536){
                await stream.WriteAsync(data.AsMemory(i,65536),ct);
                if(sw.ElapsedMilliseconds-last>=45){
                    last=sw.ElapsedMilliseconds;
                    progress?.Invoke(true,Link.Rate(i+65536,0,sw.Elapsed.TotalSeconds));
                }
            }
        }
    }

    public static async Task<int> Fastest(Link link,CancellationToken ct)
    {
        async Task<double> Time(int i){
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(5000);
            using var http=Client(link,i);
            try{
                double[] samples=new double[3];
                for(int j=0;j<4;j++){
                    var sw=Stopwatch.StartNew();
                    using var res=await http.GetAsync("empty.php",timeout.Token);
                    res.EnsureSuccessStatusCode();
                    if(j>0)samples[j-1]=sw.Elapsed.TotalMilliseconds;
                }
                return samples.Order().ElementAt(1);
            }catch(Exception) when(!ct.IsCancellationRequested){return double.PositiveInfinity;}
        }
        var times=await Task.WhenAll(Time(0),Time(1));
        ct.ThrowIfCancellationRequested();
        if(double.IsInfinity(times.Min()))throw new HttpRequestException();
        return Array.IndexOf(times,times.Min());
    }

    public static async Task<double> Resolve(CancellationToken ct){
        var watch=Stopwatch.StartNew();
        var result=await Dns.GetHostAddressesAsync(new Uri(Hosts[0]).Host,AddressFamily.InterNetwork,ct);
        if(result.Length==0)throw new SocketException((int)SocketError.HostNotFound);
        return watch.Elapsed.TotalMilliseconds;
    }

    public static async Task<double[]> Series(Link link,int count,Action<double>? plot,CancellationToken ct)
    {
        List<double> samples=[];
        for(int i=0;i<count;i++){
            using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(1500);
            var sw=Stopwatch.StartNew();
            try{
                using var socket=await Connect(link,"1.1.1.1",443,limit.Token);
                double value=sw.Elapsed.TotalMilliseconds;
                samples.Add(value);
                plot?.Invoke(value);
            }catch(Exception e) when(!ct.IsCancellationRequested && e is SocketException or OperationCanceledException){}
            if(i+1<count)await Task.Delay(250,ct);
        }
        return samples.ToArray();
    }

    public static async Task<double?> Queue(Link link,int server,CancellationToken ct,Action<double>? plot=null)
    {
        var idle=await Series(link,5,null,ct);
        if(idle.Length<3)return null;
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);
        List<double> values=[];
        bool started=false;
        var loaded=Series(link,50,v=>{if(started){values.Add(v);plot?.Invoke(v);}},limit.Token);
        try{await Test(link,server,ct,(_,_)=>started=true);}
        finally{
            limit.Cancel();
            try{await loaded;}catch(OperationCanceledException){}
        }
        ct.ThrowIfCancellationRequested();
        return values.Count>=3?values.Average()-idle.Average():null;
    }
}

internal static class LinuxTools
{
    internal static bool Valid(string name)=>Regex.IsMatch(name,@"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,14}\z");
    internal static bool Physical(Link l)=>OperatingSystem.IsLinux() && Valid(l.Name) &&
        Directory.Exists("/sys/class/net/"+l.Name+"/device");
    internal static string Signal(Link? l){
        if(l==null || !OperatingSystem.IsLinux())return "—";
        try{
            foreach(var line in File.ReadLines("/proc/net/wireless")){
                var fields=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
                if(fields.Length>3 && fields[0]==l.Name+":" && int.TryParse(fields[3].TrimEnd('.'),out var db) && db<0)
                    return db+" dBm";
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return "—";
    }

    static async Task<int> Execute(string path,string[] args,CancellationToken ct){
        ct.ThrowIfCancellationRequested();
        var info=new ProcessStartInfo(path){UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        using var p=Process.Start(info)??throw new IOException();
        var stdout=p.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
        var stderr=p.StandardError.BaseStream.CopyToAsync(Stream.Null);
        try{await p.WaitForExitAsync(ct);}
        catch(OperationCanceledException){try{p.Kill();}catch{}throw;}
        await Task.WhenAll(stdout,stderr);
        return p.ExitCode;
    }

    internal static async Task<int?> Echo(Link l,int size,int attempts,CancellationToken ct){
        if(!OperatingSystem.IsLinux()||!File.Exists("/usr/bin/ping")||size<28||size>9000)return null;
        int lost=0;
        for(int i=0;i<attempts;i++){
            var code=await Execute("/usr/bin/ping",["-4","-n","-I",l.Address.ToString(),"-M","do","-c","1","-W","1","-s",(size-28).ToString(),"1.1.1.1"],ct);
            if(code>1)return null;
            lost+=code;
            if(i+1<attempts)await Task.Delay(130,ct);
        }
        return lost;
    }
    internal static async Task<int?> Suggest(Link l,CancellationToken ct){
        if(l.Mtu is <1280 or >9000 || await Echo(l,84,2,ct)!=0)return null;
        var current=await Echo(l,l.Mtu,2,ct);
        if(current==0)return l.Mtu;
        if(current!=2)return null;
        foreach(var size in new[]{1500,1492,1472,1450,1400,1280})
            if(size<l.Mtu && await Echo(l,size,3,ct)==0 && await Echo(l,l.Mtu,2,ct)==2)return size;
        return null;
    }
    internal static string[] Arguments(string name,int size){
        if(!Valid(name)||size is <1280 or >9000)throw new ArgumentException();
        return ["/usr/sbin/ip","link","set","dev",name,"mtu",size.ToString(System.Globalization.CultureInfo.InvariantCulture)];
    }
    internal static async Task Set(Link expected,int size){
        if(!Physical(expected)||!File.Exists("/usr/sbin/ip")||!File.Exists("/usr/bin/pkexec")||
           !Link.All().Any(x=>Same(x,expected)&&x.Mtu==expected.Mtu))throw new IOException();
        if(await Execute("/usr/bin/pkexec",Arguments(expected.Name,size),CancellationToken.None)!=0)throw new IOException();
    }
    internal static bool Same(Link? x,Link y)=>x!=null&&x.Name==y.Name&&x.Address.Equals(y.Address)&&x.Type==y.Type;
}
