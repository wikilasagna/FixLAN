global using System.IO;
global using System.Net;
global using System.Net.Http;
global using System.Net.NetworkInformation;
global using System.Net.Sockets;
global using System.Text.Json;
global using System.Diagnostics;
global using System.Globalization;
global using System.Runtime.InteropServices;
using Microsoft.Win32;

record Server(string name,string server,string dlURL,string ulURL,string pingURL){
 public override string ToString()=>name;
 public Uri Url(string part){
    if(!Guard.Endpoint(server))throw new InvalidDataException("HTTPS");var root=new Uri(server.TrimEnd('/')+"/");
    var u=new Uri(root,part);
    if(u.Scheme!="https" || u.Authority!=root.Authority || u.UserInfo!="")throw new InvalidDataException("HTTPS");
    return u;
 }
}
record Link(string Id,int Index,string Name,string Type,IPAddress IP,string Gateway,string Dns,long Speed,int Mtu){
 public override string ToString()=>Name+"   ·   "+IP;
 [DllImport("iphlpapi.dll")] static extern int GetBestInterface(uint addr,out int index);
 public static List<Link> Read(){
   var list=new List<Link>();
   foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
    if(n.OperationalStatus!=OperationalStatus.Up || n.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
    try{
     var p=n.GetIPProperties();var v=p.GetIPv4Properties();
     var ip=p.UnicastAddresses.FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork)?.Address;
     if(ip==null||v==null)continue;
     var gw=p.GatewayAddresses.FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork)?.Address.ToString()??"—";
     list.Add(new(n.Id,v.Index,n.Name,n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211?"Wi-Fi":n.NetworkInterfaceType.ToString(),ip,gw,string.Join(", ",p.DnsAddresses.Where(x=>x.AddressFamily==AddressFamily.InterNetwork)),n.Speed,v.Mtu));
    }catch(Exception ex) when(ex is NetworkInformationException or NotSupportedException or InvalidOperationException){}
   }
   GetBestInterface(0x01010101,out int best);
   return list.OrderByDescending(x=>x.Index==best).ThenByDescending(x=>x.Gateway!="—").ToList();
 }
 public Socket Open(Service service=Service.Tcp){
   Online.Require(service);
   var s=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp);
   try{s.SetSocketOption(SocketOptionLevel.IP,(SocketOptionName)31,IPAddress.HostToNetworkOrder(Index));
   s.Bind(new IPEndPoint(IP,0));return s;}catch{s.Dispose();throw;}
 }
 public HttpClient Client(Service service=Service.Speed){
   Online.Require(service);
   var handler=new SocketsHttpHandler{UseProxy=false,AllowAutoRedirect=false,ConnectCallback=async(ctx,ct)=>{
     var s=Open(service);try{await s.ConnectAsync(ctx.DnsEndPoint.Host,ctx.DnsEndPoint.Port,ct);return new NetworkStream(s,true);}catch{s.Dispose();throw;}
   }};
   return new HttpClient(handler){Timeout=TimeSpan.FromSeconds(25),MaxResponseContentBufferSize=1024*1024};
 }
 public async Task<string> Probe(CancellationToken ct){
   var times=new List<double>();
   for(int i=0;i<5;i++){
    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(2000);
    using var s=Open();var sw=Stopwatch.StartNew();
    try{await s.ConnectAsync(IPAddress.Parse("1.1.1.1"),443,deadline.Token);times.Add(sw.Elapsed.TotalMilliseconds);}
    catch(SocketException){}catch(OperationCanceledException) when(!ct.IsCancellationRequested){}
    await Task.Delay(130,ct);
   }
   var jitter=times.Zip(times.Skip(1),(a,b)=>Math.Abs(a-b)).DefaultIfEmpty().Average();
   return times.Count==0?"TCP  1.1.1.1:443    0/5":$"TCP   {times.Average():F1} ms     ·     Δ {(times.Count>1?jitter.ToString("F1"):"—")} ms     ·     {times.Count}/5";
 }
 public async Task<(double down,double up,double ms)> Measure(Server server,CancellationToken ct,IProgress<(double down,double up)>? progress=null){
   using var c=Client(Online.TestHost(server));
   var clock=Stopwatch.StartNew();
   using(var ping=await c.GetAsync(server.Url(server.pingURL),ct))ping.EnsureSuccessStatusCode();
   var latency=clock.Elapsed.TotalMilliseconds;
   var dest=new UriBuilder(server.Url(server.dlURL)){Query="ckSize=16&r="+Guid.NewGuid().ToString("N")};
   clock.Restart();
   using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(45000);
   using var res=await c.GetAsync(dest.Uri,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
   res.EnsureSuccessStatusCode();
   if(res.Content.Headers.ContentType?.MediaType=="text/html")throw new InvalidDataException("HTML");
   using var stream=await res.Content.ReadAsStreamAsync(timeout.Token);
   var block=new byte[65536];int bytes=0;
   double then=0;int lastBytes=0;
   void SampleRate(int total,bool upload){
    double now=clock.Elapsed.TotalSeconds;
    if(now-then<.1)return;
    double rate=(total-lastBytes)*8e-6/(now-then);
    lastBytes=total;then=now;
    progress?.Report(upload?(0,rate):(rate,0));
   }
   while(bytes<16777216){int n=await stream.ReadAsync(block,timeout.Token);if(n==0)break;bytes+=n;SampleRate(bytes,false);}
   if(bytes<524288)throw new InvalidDataException("< 512 KiB");
   double down=bytes*8/clock.Elapsed.TotalSeconds/1e6;
   res.Dispose();
   var data=new byte[4194304]; Random.Shared.NextBytes(data);
   progress?.Report((down,0));then=0;lastBytes=0;
   using var body=new UploadBody(data,n=>SampleRate(n,true));
   clock.Restart();
   using var result=await c.PostAsync(server.Url(server.ulURL),body,ct);result.EnsureSuccessStatusCode();
   double up=data.Length*8/clock.Elapsed.TotalSeconds/1e6;progress?.Report((0,up));return(down,up,latency);
 }
 public string StaticDns(){
   var guid=Guid.Parse(Id);
   using var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\"+guid.ToString("B"))??throw new InvalidOperationException("IPv4");
   return string.Join(",",(key.GetValue("NameServer") as string??"").Split([',',' ',';'],StringSplitOptions.RemoveEmptyEntries));
 }
}
static class SettingsApi{
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Config{
  public uint Version;public ulong Flags;
  public string? Domain,NameServer,SearchList;
  public uint Register,Adapter,LLMNR,Query;
  public string? Profile;
 }
 [DllImport("iphlpapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern uint SetInterfaceDnsSettings(Guid id,ref Config config);
 public static bool Valid(string input)=>input=="auto"||input.Split(',').Length<=8 && input.Split(',').All(x=>IPAddress.TryParse(x,out var ip)&&ip.AddressFamily==AddressFamily.InterNetwork&&ip.ToString()==x);
 public static int Change(string[] args){
  if(args.Length!=3||args[0]!="--dns"||!Guid.TryParse(args[1],out var id)||!Valid(args[2]))return 87;
  if(!Guard.Confirm(id,"DNS IPv4 → "+args[2]))return 1223; var config=new Config{Version=1,Flags=2,NameServer=args[2]=="auto"?"":args[2]};
  return (int)SetInterfaceDnsSettings(id,ref config);
 }
}



