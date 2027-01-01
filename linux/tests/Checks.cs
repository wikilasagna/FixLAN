using FixLinux;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;

static class Checks
{
    static void Require(bool result)
    {
        if(!result)throw new Exception("Unexpected probe result");
    }

    sealed class Backend(string mode) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
        {
            Calls++;
            Require(req.RequestUri!.Scheme=="https" && req.RequestUri.Host=="example.invalid");
            if(mode=="stall")return Wait(ct);
            if(Calls==3)
            {
                Require(req.RequestUri.PathAndQuery=="/garbage.php?ckSize=16");
                if(mode=="limited")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
                if(mode=="redirect")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Redirect));
                HttpContent data=mode=="html"?new StringContent("error"):
                    new ByteArrayContent(new byte[mode=="short"?1024:mode=="large"?17<<20:16<<20]);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=data});
            }
            Require(req.RequestUri.AbsolutePath=="/empty.php");
            if(Calls==4)Require(req.Method==HttpMethod.Post && req.Content!.Headers.ContentLength==4*1024*1024);
            if(Calls==4)return Copy(req.Content!,ct);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
        static async Task<HttpResponseMessage> Copy(HttpContent data,CancellationToken ct){
            using var buffer=new MemoryStream();
            await data.CopyToAsync(buffer,ct);
            Require(buffer.Length==4<<20);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
        static async Task<HttpResponseMessage> Wait(CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite,ct);
            throw new Exception();
        }
    }

    public static async Task Run()
    {
        foreach(var name in new[]{"","-a","../eth0","a b","wlan0\n","enp0;id","1234567890123456"})
            Require(!LinuxTools.Valid(name));
        Require(LinuxTools.Arguments("enp6s0",1492).SequenceEqual(new[]{"/usr/sbin/ip","link","set","dev","enp6s0","mtu","1492"}));
        foreach(int mtu in new[]{-1,1279,9001}){
            try{LinuxTools.Arguments("enp6s0",mtu);throw new Exception();}catch(ArgumentException){}
        }
        Require(Dashboard.Change(100,120).StartsWith("+20")&&Dashboard.Change(100,90,true).StartsWith("+10")&&Dashboard.Change(0,20)=="—");
        using var r=new StreamReader(typeof(Link).Assembly.GetManifestResourceStream("labels")!);
        var labels=r.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(l=>l.Trim().Split('|')).ToArray();
        Require(labels.All(l=>l.Length==10 && !l.Any(string.IsNullOrWhiteSpace)));
        (Exception e,string key)[] cases=[
            (new SocketException((int)SocketError.NetworkUnreachable),"noRoute"),
            (new SocketException((int)SocketError.HostNotFound),"dnsError"),
            (new SocketException((int)SocketError.TimedOut),"timedOut"),
            (new AuthenticationException(),"tlsError"),(new OperationCanceledException(),"timedOut"),
            (new Exception("PRIVATE_HOST"),"testFailed")];
        foreach(var c in cases){
            Require(Failure.Key(c.e,false)==c.key && labels.Any(l=>l[0]==c.key));
            Require(Failure.Key(c.e,true)=="cancelled");
        }
        Require(Failure.Key(new HttpRequestException("private",cases[0].e),false)=="noRoute");
        foreach(var mode in new[]{"ok","short","large","html","redirect","limited","stall"}){
            using var backend=new Backend(mode);
            using var http=new HttpClient(backend){BaseAddress=new Uri("https://example.invalid/")};
            using var cancel=new CancellationTokenSource(mode=="stall"?40:5000);
            Sample? result=null;
            string outcome="ok";
            bool down=false,up=false;
            try {result=await Probe.Measure(http,cancel.Token,(tx,value)=>{Require(value>0);if(tx)up=true;else down=true;});}
            catch(Exception e){outcome=Failure.Key(e,mode=="stall");}
            Require(outcome==(mode switch {"stall"=>"cancelled","ok"=>"ok","limited"=>"limited","redirect"=>"serverError",_=>"badData"}));
            Require(backend.Calls==(mode=="ok"?4:mode=="stall"?1:3));
            if(mode=="ok")Require(down&&up&&result is {Down:>0,Up:>0});
        }
        Console.WriteLine("PASS 9 locales, failure mapping, synthetic transfer, bounds, rejection, cancellation");
    }
}
