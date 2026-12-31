using System.Text;
using System.Reflection;
record Setting(string Key,string Label,string Current,string Goal,string[] Values,string[] Labels,bool Auto){
 public string Show(string value)=>Array.IndexOf(Values,value) is int i && i>=0&&i<Labels.Length?Labels[i]:value;
}
record Edit(string Key,string Was,string Value);
record Plan(Guid Adapter,Edit[] Apply);
static class Tuner{
 public static Edit[] Auto(IEnumerable<Setting> all)=>all.Where(x=>x.Auto&&x.Current!=x.Goal&&x.Values.Contains(x.Goal)).Select(x=>new Edit(x.Key,x.Current,x.Goal)).ToArray();
 public static Edit[] Reverse(IEnumerable<Setting> all,Edit[] changes)=>changes.Reverse().Select(x=>(x,s:all.FirstOrDefault(y=>y.Key==x.Key))).Where(t=>t.s!=null&&t.s.Current==t.x.Value&&(t.s.Values.Contains(t.x.Was)||t.x.Key is "MTU" or "*ReceiveBuffers" or "*TransmitBuffers")).Select(t=>new Edit(t.x.Key,t.x.Value,t.x.Was)).ToArray();
 public static bool Tests(){
   Setting[] mock=[new("TCP","TCP","Disabled","Normal",["Disabled","Normal"],[],true),new("MTU","MTU","1492","1500",["1492","1500"],[],false)];
   var plan=Auto(mock);
   if(plan.Length!=1||plan[0].Key!="TCP"||Reverse(mock,plan).Length!=0)return false;
   mock[0]=mock[0] with{Current="Normal"};
   return Auto(mock).Length==0&&Reverse(mock,plan).Single().Value=="Disabled";
 }
 public static async Task<Setting[]> Inspect(Plan plan,CancellationToken ct){
   var system=Environment.Is64BitOperatingSystem&&!Environment.Is64BitProcess?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Sysnative"):Environment.SystemDirectory;
   var start=new ProcessStartInfo(Path.Combine(system,@"WindowsPowerShell\v1.0\powershell.exe")){
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8,WorkingDirectory=system};
   start.Environment["PSModulePath"]=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"System32\WindowsPowerShell\v1.0\Modules");
   using var input=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Adapter.ps1")!);
   foreach(string arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-Command",input.ReadToEnd()})start.ArgumentList.Add(arg);
   using var ps=Process.Start(start)!;
   var output=ps.StandardOutput.ReadToEndAsync();var errors=ps.StandardError.ReadToEndAsync();
   await ps.StandardInput.WriteLineAsync(JsonSerializer.Serialize(plan));ps.StandardInput.Close();
   using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(60000);
   try{await ps.WaitForExitAsync(limit.Token);}catch{if(!ps.HasExited)ps.Kill();throw;}
   if(ps.ExitCode!=0)throw new InvalidOperationException((await errors).Split('\n')[0]);
   return JsonSerializer.Deserialize<Setting[]>(await output)??[];
 }
 public static int Worker(string[] args){
  try{
   var plan=JsonSerializer.Deserialize<Plan>(Convert.FromBase64String(args[1]))!;
   if(!Guard.Valid(plan))return 87; if(!Guard.Confirm(plan.Adapter,string.Join("\n",plan.Apply.Select(x=>x.Key+"    "+x.Was+" → "+x.Value))))return 1223;
   Inspect(plan,CancellationToken.None).GetAwaiter().GetResult();return 0;
  }catch{return 1;}
 }
 public static async Task<bool> Send(Plan plan){
  var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true,Verb="runas"};
  start.ArgumentList.Add("--tune");start.ArgumentList.Add(Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(plan)));
  using var worker=Process.Start(start)!;await worker.WaitForExitAsync();if(worker.ExitCode==1223)throw new System.ComponentModel.Win32Exception(1223);return worker.ExitCode==0;
 }
}

