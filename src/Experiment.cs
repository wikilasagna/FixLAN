using System.Windows;
using System.Windows.Controls;
record Experiment(Edit Change,Reading[] Start,int Profile);
partial class MainWindow{
 bool experimental;
 static Edit[] Recommend(Setting[] all,int profile){
  var edits=Tuner.Auto(all).ToList();
  if(profile==1)edits.RemoveAll(x=>x.Key is "*ReceiveBuffers" or "*TransmitBuffers" or "*RscIPv4");
  if(profile==3)edits.RemoveAll(x=>x.Key is "*ReceiveBuffers" or "*TransmitBuffers");
  foreach(var x in all){
   string? v=(profile,x.Key) switch{
    (1,"*EEE" or "EnableGreenEthernet" or "*InterruptModeration")=>"0",
    (5,"*EEE" or "EnableGreenEthernet")=>"1",
    (2,"*RSS" or "*RscIPv4" or "*InterruptModeration")=>"1",
    (3,"*RSS" or "*LsoV2IPv4")=>"1",
    (3,"*EEE" or "EnableGreenEthernet")=>"0",
    (4,"*RSS" or "*LsoV2IPv4")=>"1",
    (4,"*ReceiveBuffers" or "*TransmitBuffers")=>x.Values.Where(z=>int.TryParse(z,out var number)&&number>0).OrderByDescending(z=>int.Parse(z)).FirstOrDefault(),
    _=>null};
   if(v==null||!x.Values.Contains(v))continue;
   edits.RemoveAll(y=>y.Key==x.Key);
   if(x.Current!=v)edits.Add(new(x.Key,x.Current,v));
  }
  return edits.ToArray();
 }
 static Reading Mid(Reading[] a)=>new(Median(a.Select(x=>x.Down)),Median(a.Select(x=>x.Up)),Median(a.Select(x=>x.Ms)));
 static bool Keep(Experiment e,Reading[] after){
  if(e.Start.Length!=3||after.Length!=3)return false;
  double Value(Reading r)=>e.Profile switch{1=>1000/Math.Max(1,r.Ms),3=>r.Up,2 or 4=>r.Down,_=>Math.Sqrt(r.Down*r.Up)};
  var first=Mid(e.Start);var last=Mid(after);
  double reference=Median(e.Start.Select(Value));
  return reference>0&&after.Count(x=>Value(x)>reference*1.05)>=2&&last.Down>=first.Down*.9&&last.Up>=first.Up*.9&&last.Ms<=first.Ms*1.2+5;
 }
 async Task<Reading[]> Series(Link n,Server host,Reading first,CancellationToken ct){
  var values=new List<Reading>{first};
  for(int j=2;j<=3;j++){Info("A/B    ·    "+j+"/3    ·    "+host.name);await Task.Delay(750,ct);values.Add(await Recorded(n,host,ct));}
  return values.ToArray();
 }
 async Task<string> UndoTrial(Trial t){
  if(t.Exp==null)return "";
  var id=Guid.Parse(t.Id);
  try{
   var now=await Tuner.Inspect(new(id,[]),CancellationToken.None);
   var rollback=Tuner.Reverse(now,[t.Exp.Change]);
   if(rollback.Length==0)return T("restorefail");
   if(!await Tuner.Send(new(id,rollback)))return T("restorefail");
   var check=await Tuner.Inspect(new(id,[]),CancellationToken.None);
   if(!check.Any(x=>x.Key==rollback[0].Key&&x.Current==rollback[0].Value))return T("restorefail");
   settings=null;return T("reverted")+(t.Reboot?" · "+T("restart"):"");
  }catch{return T("restorefail");}
 }
 static bool SelfTest(){
   Setting[] choices=[new("*InterruptModeration","test","1","1",["0","1"],[],false),new("*EEE","test","1","1",["0","1"],[],false)];
   if(Recommend(choices,1).Length!=2||Recommend(choices,2).Length!=0||Recommend(choices,3).Single().Key!="*EEE")return false;
   var rome=new Server("Roma, Italy","https://example.invalid","download","upload","ping");
   var ams=rome with{name="Amsterdam, Netherlands"};
   var milan=new Place("IT",45.46,9.19);
   if(Weight(rome,milan,"IT",55)>=Weight(ams,milan,"IT",10)||Where(rome)!.Km(milan) is <450 or >520)return false;
   if(!Accept(rome)||Accept(rome with{server="http://example.org"}))return false;
   if(Land.Value.Bounds.Width<600||Metrics([],null).Length!=0||Score([100,100,100,-1],0)!=100)return false;
   var r=new Reading(100,50,12);var x=new Experiment(new("TCP","Restricted","Normal"),[r,r,r],4);
   var better=r with{Down=110};
   if(!Keep(x,[better,r,better])||Keep(x,[r,r,better])||Keep(x,[better with{Up=10},better with{Up=10},better]))return false;
   var mock=new Setting("*EEE","EEE","0","0",["0","1"],["off","on"],false);
   return Recommend([mock],5).Length==1&&Recommend([mock],1).Length==0&&Median([3,5,4])==4;
 }
}
