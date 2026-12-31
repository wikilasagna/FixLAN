using System.Windows;
using System.Windows.Controls;
record Reading(double Down,double Up,double Ms);
record Trial(string Id,Server Host,Reading First,DateTimeOffset Start,bool Reboot,DateTimeOffset Boot,Reading? Last=null,DateTimeOffset? End=null,Experiment? Exp=null,string? Verdict=null,Edit[]? Guarded=null);
partial class MainWindow{
 static DateTimeOffset BootTime=>DateTimeOffset.UtcNow-TimeSpan.FromMilliseconds(Environment.TickCount64);
 static string TrialFile(string id)=>Path.Combine(Folder,"comparison-"+Guid.Parse(id)+".json");
 readonly Dictionary<string,Trial> temporaryTrials=new();
 Trial? LoadTrial(string id){
  if(temporaryTrials.TryGetValue(id,out var pending))return pending;
  if(p.NoHistory)return null;
  return DiskTrial(id);
 }
 static Trial? DiskTrial(string id){
  try{var t=JsonSerializer.Deserialize<Trial>(Vault.Read(TrialFile(id)));return t?.Id==id&&t.Host!=null&&Guard.Endpoint(t.Host.server)&&t.First!=null&&(t.Guarded==null||Guard.Valid(new Plan(Guid.Parse(id),t.Guarded)))&&(t.Exp==null||(t.Exp.Start is {Length:3}&&t.Exp.Start.All(x=>x!=null)&&Guard.Valid(new Plan(Guid.Parse(id),[t.Exp.Change]))))?t:null;}catch{return null;}
 }
 void StoreTrial(Trial t){
  if(p.NoHistory||temporaryTrials.TryGetValue(t.Id,out var prior)&&prior.Start==t.Start){
   temporaryTrials[t.Id]=t;return;
  }
  temporaryTrials.Remove(t.Id);
  Directory.CreateDirectory(Folder);var f=TrialFile(t.Id);
  Vault.Write(f,JsonSerializer.Serialize(t));
 }
 Trial? demoTrial;
 static bool Waiting(Trial t)=>t.Reboot&&BootTime<t.Start;
 static bool CheckTrial(){
  var srv=new Server("Demo","https://example.invalid/","a","b","c");
  var t=new Trial(Guid.Empty.ToString(),srv,new(100,50,12),DateTimeOffset.UtcNow,true,BootTime);
  var read=JsonSerializer.Deserialize<Trial>(JsonSerializer.Serialize(t))!;
  if(read!=t||!Waiting(read)||Waiting(read with{Start=BootTime.AddDays(-1)}))return false;
  var done=read with{Last=new Reading(125,40,9),End=DateTimeOffset.UtcNow};
  return done.Host==t.Host&&done.Id==t.Id&&Delta(done.First.Down,done.Last.Down)==25&&Delta(done.First.Up,done.Last.Up)==-20;
 }
 static double? Delta(double a,double b)=>a>0&&double.IsFinite(a)&&double.IsFinite(b)?100*(b-a)/a:null;
 static bool CheckDelta()=>Delta(80,100)==25&&Delta(100,75)==-25&&Delta(0,8)==null&&Delta(3,3)==0;
 string Consent(Link n,bool restore){
   if(restore)return "";
   string host=p.Custom!=""?p.Custom:target?.name??"LibreSpeed · "+T("auto");
   return "\n\n"+T("pair")+"\n"+VisibleText(host);
 }
 async Task<Server> Pick(Link n,CancellationToken ct){
   if(!string.IsNullOrWhiteSpace(p.Custom))return new("Custom",p.Custom,"garbage.php","empty.php","empty.php");
   if(target!=null)return target;
   return (await Rank(n,ct)).FirstOrDefault()??throw new InvalidOperationException(T("choose"));
 }
 async Task<Trial> Baseline(Link n,bool reboot,CancellationToken ct,Edit? single=null,Edit[]? guarded=null){
   if(p.NoHistory&&(reboot||DiskTrial(n.Id) is {Last:null}))throw new InvalidOperationException(T("resumeHistory"));
   if(LoadTrial(n.Id) is {Last:null})throw new InvalidOperationException(T("finish"));
   Info(T("test")+"   1/2   ·   "+T("before")+" …");
   cancel.Visibility=Visibility.Visible;
   var (server,a)=await StartTest(n,ct);ct.ThrowIfCancellationRequested();
   Experiment? exp=single==null?null:new Experiment(single,await Series(n,server,a,ct),ActualMode());
   cancel.Visibility=Visibility.Collapsed;
   Info(T("apply")+" …");
   return new(n.Id,server,exp==null?a:Mid(exp.Start),DateTimeOffset.UtcNow,reboot,BootTime,Exp:exp,Guarded:guarded);
 }
 async Task<string> Finish(Trial t,CancellationToken ct){
   EnsureOnline();if(Waiting(t))return T("reboot");
   Info(T("after")+"   ·   "+t.Host.name+"   ·   2/2");
   cancel.Visibility=Visibility.Visible;
   try{
    await Task.Delay(1700,ct);
    var n=Link.Read().FirstOrDefault(x=>x.Id==t.Id)??throw new InvalidOperationException(T("none"));
    if(t.Exp!=null){
      var state=await Tuner.Inspect(new(Guid.Parse(n.Id),[]),ct);
      if(!state.Any(y=>y.Key==t.Exp.Change.Key&&y.Current==t.Exp.Change.Value))throw new InvalidOperationException(T("pending"));
    }
    var b=await Recorded(n,t.Host,ct);string? verdict=null;
    if(t.Exp!=null){
     var after=await Series(n,t.Host,b,ct);b=Mid(after);
     cancel.Visibility=Visibility.Collapsed;
     verdict=Keep(t.Exp,after)?T("kept"):await UndoTrial(t);
    }
    if(t.Exp==null&&t.Guarded is {Length:>0}&&Worse(t.First,b)){
     var repeat=Mid(await Series(n,t.Host,b,ct));b=repeat;
     if(Worse(t.First,b)){cancel.Visibility=Visibility.Collapsed;verdict=await RevertBatch(t);}
    }
    var completed=t with{Last=b,End=DateTimeOffset.UtcNow,Verdict=verdict};
    StoreTrial(completed);
    link=n;page=1;Render();return T("report")+"   ·   "+t.Host.name;
   }catch{Render();throw;}
 }
 void Retire(Link n){
   temporaryTrials.Remove(n.Id);
   var file=TrialFile(n.Id);if(File.Exists(file))File.Move(file,file+".archived",true);
 }
 void Resume(){
   if(link==null||p.LocalOnly)return;
   var t=LoadTrial(link.Id);
   if(t is not {Last:null}||Waiting(t)||op!=null||!Online.Has(Online.TestHost(t.Host)))return;
   page=1;Render();if(MessageBox.Show(VisibleText(t.Host.server)+"\n"+T("pair"),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)Run(ct=>Finish(t,ct));
 }
 void TrialPanel(Link n){
   var t=demo?demoTrial:LoadTrial(n.Id);
   if(t==null)return;
   var s=Card(body);
   Txt(s,T("report")+"   ·   "+t.Host.name+"   ·   "+t.Start.LocalDateTime.ToString("g"),15,ink,true);
   if(t.Exp!=null)Txt(s,t.Exp.Change.Key+"  ·  A/B  ·  "+(t.Verdict??T("finish")),14,accent,true);
   if(t.Exp==null&&t.Verdict!=null)Txt(s,t.Verdict,15,accent,true);
   if(t.Last is Reading b){
    DisplayPair(s,(t.First.Down,t.First.Up),(b.Down,b.Up));
    Txt(s,$"HTTPS   {t.First.Ms:F0} → {b.Ms:F0} ms     ·     {t.End?.LocalDateTime:g}",13,muted);return;
   }
   Txt(s,$"{T("before")}   ↓ {t.First.Down:F1}   ↑ {t.First.Up:F1} Mbps",16,accent,true);
   Txt(s,Waiting(t)?T("reboot"):T("finish"),14,muted);
   var row=Row(s);
   if(!Waiting(t))Btn(row,T("after")+"   →",()=>Run(ct=>Finish(t,ct)),true);
   Btn(row,T("stop"),()=>{
    if(MessageBox.Show(T("stop")+" · "+T("test")+" 2/2 ?","FixLAN",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
     if(!temporaryTrials.Remove(n.Id))File.Move(TrialFile(n.Id),TrialFile(n.Id)+".cancelled",true);Render();
    }
   });
 }
}




