partial class MainWindow{
 static bool Worse(Reading a,Reading b){
  static bool Valid(Reading r)=>r.Down>0&&r.Up>0&&r.Ms>0&&double.IsFinite(r.Down+r.Up+r.Ms);
  return Valid(a)&&Valid(b)&&(b.Down<a.Down*.85||b.Up<a.Up*.85||b.Ms>a.Ms*1.3+10);
 }
 async Task<string> RevertBatch(Trial t){
  var id=Guid.Parse(t.Id);
  try{
   if(t.Guarded is not {Length:>0} edits||!Guard.Valid(new(id,edits)))return T("restorefail");
   var saved=JsonSerializer.Deserialize<Plan>(Vault.Read(Backup(id)));
   if(saved?.Adapter!=id||!saved.Apply.SequenceEqual(edits))return T("restorefail");
   var now=await Tuner.Inspect(new(id,[]),CancellationToken.None);
   var rollback=Tuner.Reverse(now,edits);
   if(rollback.Length!=edits.Length||!await Tuner.Send(new(id,rollback)))return T("restorefail");
   var check=await Tuner.Inspect(new(id,[]),CancellationToken.None);
   if(!rollback.All(change=>check.Any(x=>x.Key==change.Key&&x.Current==change.Value)))return T("restorefail");
   settings=null;verified=false;report=[];
   return T("reverted")+(t.Reboot?" · "+T("restart"):"");
  }catch{return T("restorefail");}
 }
 static bool RegressionTests(){
  var r=new Reading(100,50,20);
  return Worse(r,r with{Down=81})&&Worse(r,r with{Up=36})&&Worse(r,r with{Ms=43})
   &&!Worse(r,r with{Ms=25})&&!Worse(r,r with{Down=0})&&!Worse(r,r with{Up=double.NaN})
   &&!Worse(r,Mid([r,r,r with{Down=2}]));
 }
 bool PrivateTests(){
  var id=Guid.NewGuid().ToString();
  var server=new Server("Demo","https://example.invalid/","a","b","c");
  var test=new Trial(id,server,new Reading(100,20,30),DateTimeOffset.UtcNow,false,BootTime);
  p.NoHistory=true;StoreTrial(test);
  bool ok=LoadTrial(id)==test&&!File.Exists(TrialFile(id))&&VisibleText("192.0.2.18")!="192.0.2.18";
  temporaryTrials.Clear();p.NoHistory=false;
  try{using var c=Updates.Client();return false;}catch(InvalidOperationException){}
  return ok;
 }
}
