using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
partial class MainWindow{
 int mode;
 Guid scanned;
 Setting[]? settings;
 Edit[] report=[];
 bool demo,verified;
 static string Backup(Guid id)=>Path.Combine(Folder,"tune-"+id+".json");
 static async Task<bool> WithBackup(string file,Plan plan,Func<Plan,Task<bool>> send){
  string? old=File.Exists(file)?Vault.Read(file):null;
  if(old!=null)File.Copy(file,file+"."+DateTime.UtcNow.Ticks);
  Vault.Write(file,JsonSerializer.Serialize(plan));
  try{return await send(plan);}
  catch(System.ComponentModel.Win32Exception){
   if(old==null)File.Delete(file);
   else{Vault.Write(file,old);}
   throw;
  }
 }
 static bool CheckBackup(){
  var path=Path.Combine(Path.GetTempPath(),"FixLAN-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(path);
  try{
   var file=Path.Combine(path,"test.json");
   Vault.Write(file,"original");
   try{WithBackup(file,new Plan(Guid.Empty,[]),_=>throw new System.ComponentModel.Win32Exception(1223)).GetAwaiter().GetResult();}
   catch(System.ComponentModel.Win32Exception){return Vault.Read(file)=="original";}
   return false;
  }finally{foreach(var f in Directory.GetFiles(path,"test.json*"))File.Delete(f);Directory.Delete(path);}
 }
 void Recovery(){
  if(!Directory.Exists(Folder)||demo)return;
  foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
   if(!Guid.TryParse(nic.Id,out var id)||links.Any(x=>Guid.Parse(x.Id)==id)||!File.Exists(Backup(id)))continue;
   var box=Card(body);Txt(box,nic.Name+"    ·    "+T("none"),14,ink,true);
   Btn(box,T("undo"),()=>Run(async ct=>{
    var saved=JsonSerializer.Deserialize<Plan>(Vault.Read(Backup(id)))!;
    if(saved.Adapter!=id)return T("restorefail");
    var undo=Tuner.Reverse(await Tuner.Inspect(new(id,[]),ct),saved.Apply);
    if(undo.Length==0)return T("restorefail");
    string desc=string.Join("\n",undo.Select(x=>x.Key+"    "+x.Was+" → "+x.Value));
    if(MessageBox.Show(nic.Name+"\n"+desc+"\n"+T("warn"),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return "—";
    bool ok=await Tuner.Send(new(id,undo));
    var after=await Tuner.Inspect(new(id,[]),ct);
    if(!ok||!saved.Apply.All(x=>after.Any(a=>a.Key==x.Key&&a.Current==x.Was)))return T("pending");
    File.Delete(Backup(id));Scan();Render();return T("restart");
   },false));
  }
 }
 void Params(Link n){
  var id=Guid.Parse(n.Id);
  if(id!=scanned){settings=null;scanned=id;report=[];}
  var tabs=Row(body);tabs.Margin=new Thickness(0,0,0,10);
  string[] names=[T("auto"),T("manualmode"),"DNS IPv4"];
  for(int j=0;j<3;j++){int k=j;Btn(tabs,names[j],()=>{mode=k;note="";Render();},j==mode);}
  if(mode==2){Dns(n);return;}
  var box=Card(body);Txt(box,T("scope"),14,muted);
  var controls=new WrapPanel();box.Children.Add(controls);
  Btn(controls,settings==null?T("scan"):T("refresh"),()=>Run(async ct=>{
   settings=await Tuner.Inspect(new(id,[]),ct);report=[];Render();return n.Name+"   ·   "+settings.Length;
  }),settings==null);
  if(settings==null){
   if(!demo&&!Environment.GetCommandLineArgs().Contains("--check")){
    var oldPage=body;
    Dispatcher.InvokeAsync(()=>{if(oldPage==body && op==null)Run(async ct=>{
     settings=await Tuner.Inspect(new(id,[]),ct);Render();return n.Name+"   ·   "+settings.Length;
    });});
   }
   return;
  }
  var all=settings;
  var usage=Combo(box,Modes,p.Use);
  usage.SelectionChanged+=(_,_)=>{if(usage.SelectedIndex>=0){p.Use=usage.SelectedIndex;Save();Render();}};
  var auto=Recommend(all,ActualMode());
  var sample=Latest(n);
  var issue=Constraint(sample,n.Speed,p.Down,Metrics(diagnosed==n.Id?timings:[],sample));
  Txt(box,T(issue),14,accent);
  if(mode==0&&issue=="bottle")auto=[];
  Btn(box,T("stability"),()=>Run(async ct=>{await Stability(n,ct);Render();return T("heuristic");}));
  Txt(box,T("usage")+"  ·  "+Modes[ActualMode()],13,accent,true);
  var experiment=new CheckBox{Content=T("ab"),IsChecked=experimental,Foreground=ink,Margin=new Thickness(0,5,0,6)};
  box.Children.Add(experiment);experiment.Click+=(_,_)=>experimental=experiment.IsChecked==true;
  var selected=new Dictionary<string,Func<string>>();
  Edit[] Manual()=>all.Where(x=>selected.TryGetValue(x.Key,out var get)&&x.Current!=get()).Select(x=>new Edit(x.Key,x.Current,selected[x.Key]())).ToArray();
  void Execute(Edit[] changes,bool restore){
   if(changes.Length==0){Info(restore?T("restorefail"):T("okplan"));return;}
   if(!restore)EnsureOnline();
   bool testing=!restore&&experimental;
   if(testing&&changes.Length!=1){Info(T("one"));return;}
   int profileAtStart=ActualMode();
   var plan=new Plan(id,changes);
   var desc=string.Join("\n",changes.Select(x=>{
     var f=all.Single(y=>y.Key==x.Key);return f.Label+"     "+f.Show(x.Was)+"  →  "+f.Show(x.Value);
   }));
   if(MessageBox.Show(n.Name+"\n\n"+desc+"\n\n"+T("warn")+(testing?"\n"+T("one"):Consent(n,restore)+(!restore&&p.Rollback?"\n"+T("rollback"):"")),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   Run(async ct=>{
    Directory.CreateDirectory(Folder);
    var file=Backup(id);
    if(!restore&&mode==0){
     await Stability(n,ct);
     if(timings.Any(x=>x<=0))return T("lost");
     if(p.Use==6&&ActualMode()!=profileAtStart){Render();return T("usage");}
    }
    var trial=restore?null:await Baseline(n,changes.Any(x=>x.Key!="MTU"&&x.Key!="TCP"),ct,testing?changes[0]:null,!testing&&p.Rollback?changes:null);
    if(!restore&&mode==0){
     var reason=Constraint(Latest(n),n.Speed,p.Down,Metrics(timings,Latest(n)));
     if(timings.Any(x=>x<=0))return T("lost");
     if(reason is "bottle" or "lost" or "queue")return T(reason);
    }
    bool ok=restore?await Tuner.Send(plan):await WithBackup(file,plan,Tuner.Send);
    settings=null;verified=false;report=changes;
    try{
     var now=await Tuner.Inspect(new(id,[]),ct);
     settings=now;
     verified=ok&&changes.All(x=>now.Any(y=>y.Key==x.Key&&y.Current==x.Value));
     if(restore&&verified){
      var old=JsonSerializer.Deserialize<Plan>(Vault.Read(file))!;
      if(old.Apply.All(x=>now.Any(y=>y.Key==x.Key&&y.Current==x.Was)))File.Delete(file);
     }
     if(verified&&trial!=null)StoreTrial(trial);
     if(restore&&verified)Retire(n);
     Scan();
    }finally{Render();}
    if(verified&&trial!=null){
      if(Waiting(trial))return T("reboot");
      return await Finish(trial,ct);
    }
    return verified?T("restart"):T("pending");
   },false);
  }
  var apply=Btn(controls,mode==0?T("runauto"):T("apply"),()=>Execute(mode==0?auto:Manual(),false),true);
  apply.IsEnabled=mode==0&&auto.Length>0;
  Btn(controls,T("undo"),()=>{
    var old=JsonSerializer.Deserialize<Plan>(Vault.Read(Backup(id)))!;
    if(old.Adapter!=id)throw new InvalidDataException();
    Execute(Tuner.Reverse(all,old.Apply),true);
  }).IsEnabled=File.Exists(Backup(id));
  Txt(box,T("safety"),13,muted);
  if(report.Length>0){
    var r=Card(body);Txt(r,T("report")+"    ·    "+(verified?"✓":T("pending")),16,accent,true);
    foreach(var x in report){
     var v=all.FirstOrDefault(y=>y.Key==x.Key);
     if(v!=null)Txt(r,(v.Current==x.Value?"✓   ":"!   ")+v.Label+"     "+v.Show(x.Was)+"   →   "+v.Show(v.Current));
    }
  }
  var table=Card(body);
  Txt(table,mode==0&&auto.Length==0?T("okplan"):(mode==0?T("change"):T("parameter"))+"   ·   "+(mode==0?auto.Length:all.Length),17,accent,true);
  foreach(var x in all){
   var line=new Grid{Margin=new Thickness(0,4,0,4)};table.Children.Add(line);
   foreach(var f in new[]{1.3,1,1.2})line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(f,GridUnitType.Star)});
   void Cell(string t,int col,Brush color){var txt=Txt(line,t,14,color,col==0);txt.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(txt,col);}
   Cell(x.Label,0,ink);Cell(x.Show(x.Current),1,muted);
   if(mode==0){var edit=auto.FirstOrDefault(e=>e.Key==x.Key);Cell(edit!=null?"→   "+x.Show(edit.Value):x.Auto?"✓":T("manualmode"),2,x.Auto||edit!=null?accent:muted);continue;}
   var c=Combo(line,x.Labels,Array.IndexOf(x.Values,x.Current));Grid.SetColumn(c,2);
   selected[x.Key]=()=>c.SelectedIndex<0?x.Current:x.Values[c.SelectedIndex];
   c.SelectionChanged+=(_,_)=>{apply.IsEnabled=Manual().Length>0;};
  }
 }
}




