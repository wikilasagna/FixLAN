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
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
        static async Task<HttpResponseMessage> Wait(CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite,ct);
            throw new Exception();
        }
    }

    public static async Task Run()
    {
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
            try {result=await Probe.Measure(http,cancel.Token);}
            catch(Exception e){outcome=Failure.Key(e,mode=="stall");}
            Require(outcome==(mode switch {"stall"=>"cancelled","ok"=>"ok","limited"=>"limited","redirect"=>"serverError",_=>"badData"}));
            Require(backend.Calls==(mode=="ok"?4:mode=="stall"?1:3));
            if(mode=="ok")Require(result is {Down:>0,Up:>0});
        }
        Console.WriteLine("PASS 9 locales, failure mapping, synthetic transfer, bounds, rejection, cancellation");
    }
}
