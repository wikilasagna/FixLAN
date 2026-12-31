using System.Windows;
using System.Security.Principal;
static class Guard{
 static readonly HashSet<string> Keys=["TCP","MTU","*SpeedDuplex","*EEE","*RSS","*ReceiveBuffers","*TransmitBuffers","*RscIPv4","*LsoV2IPv4","*InterruptModeration","EnableGreenEthernet"];
 static bool Allowed(string key,string? value){
  if(string.IsNullOrEmpty(value)||value.Length>20)return false;
  if(key=="TCP")return value is "Disabled" or "HighlyRestricted" or "Restricted" or "Normal" or "Experimental";
  return int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out int i)&&i>=0&&i.ToString(CultureInfo.InvariantCulture)==value&&(key!="MTU"||i is >=1280 and <=9000);
 }
 public static bool Valid(Plan? p)=>p!=null&&p.Adapter!=Guid.Empty&&p.Apply is {Length:>0 and <=12}&&
  p.Apply.All(x=>x!=null&&Keys.Contains(x.Key)&&Allowed(x.Key,x.Was)&&Allowed(x.Key,x.Value)&&x.Value!=x.Was)&&
  p.Apply.Select(x=>x.Key).Distinct().Count()==p.Apply.Length;
 public static bool Confirm(Guid id,string details){
  if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,19041))return false;
  using var identity=WindowsIdentity.GetCurrent();
  if(!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))return false;
  var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>Guid.TryParse(n.Id,out var g)&&g==id);
  if(nic==null)return false;
  int i=Array.IndexOf(Strings.Codes,CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
  return MessageBox.Show(nic.Name+"\n"+id+"\n\n"+details+"\n\n"+Strings.Table["warn"][i<0?1:i],"FixLAN · Administrator",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 public static bool Endpoint(string? input)=>input is {Length:>0 and <=512}&&Uri.TryCreate(input,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.UserInfo==""&&u.Query==""&&u.Fragment==""&&!u.IsLoopback;
 public static Pref Clean(Pref p){
  if(p.Lang<0||p.Lang>=Strings.Codes.Length)p.Lang=1;
  if(p.MotionMode is <0 or >2)p.MotionMode=1;
  if(p.Use is <0 or >6)p.Use=0;
  p.Custom=Endpoint(p.Custom)?p.Custom:"";
  p.Country=p.Country is {Length:2}?p.Country:RegionInfo.CurrentRegion.TwoLetterISORegionName;
  p.Provider??="";p.Tech??="—";p.Adapter??="";
  p.Up=Math.Max(p.Up,0);p.Down=Math.Max(p.Down,0);return p;
 }
 public static bool Tests(){
  var id=Guid.NewGuid();var e=new Edit("MTU","1500","1492");
  var p=Clean(new Pref{Use=80,Lang=-2,Custom="http://localhost",MotionMode=5});
  return p.Use==0&&p.Lang==1&&p.Custom==""&&p.MotionMode==1&&Valid(new(id,[e]))&&
   !Valid(new(id,[e,e]))&&!Valid(new(id,[e with{Key="Other"}]))&&!Valid(new(id,[e with{Value="98765"}]))&&
   !Valid(new(Guid.Empty,[e]))&&!Endpoint("https://a:b@example.org/")&&!Endpoint("https://example.org/?key=x")&&Endpoint("https://example.org/backend/");
 }
}

