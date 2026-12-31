using System.Windows;
using System.Windows.Controls;

[Flags]
enum Service { None=0, Speed=1, Custom=2, Tcp=4, Location=8, Cloudflare=16, Google=32, Quad9=64, GitHub=128 }

static class Online {
 static volatile Service allowed;
 public static Service Current=>allowed;
 public static bool Has(Service service)=>service!=Service.None&&(allowed&service)==service;
 public static void Set(Service services)=>allowed=services;
 public static void Require(Service service){
  if(!Has(service))throw new InvalidOperationException("FixLAN · "+service+" · Profile / Privacy");
 }
 public static Service Dns(string ip)=>ip switch{
  "1.1.1.1"=>Service.Cloudflare,"8.8.8.8"=>Service.Google,"9.9.9.9"=>Service.Quad9,_=>Service.None
 };
 public static Service TestHost(Server s)=>s.name=="Custom"?Service.Custom:Service.Speed;
 public static bool Tests(){
  if(Current!=Service.None)return false;
  try{
   foreach(var permit in Enum.GetValues<Service>()){
    Set(permit);
    foreach(var test in Enum.GetValues<Service>()){
     bool expected=permit==test&&test!=Service.None;
     try{Require(test);if(!expected)return false;}
     catch(InvalidOperationException){if(expected)return false;}
    }
   }
   Set(Service.Speed|Service.Tcp);
   return Has(Service.Speed|Service.Tcp)&&!Has(Service.GitHub)&&!Has(Service.Custom)
     &&Dns("192.0.2.1")==Service.None&&Dns("8.8.8.8")==Service.Google;
  }finally{Set(Service.None);}
 }
}

partial class MainWindow{
 const int NoticeRevision=6;
 string ServiceName(Service service)=>service switch{
  Service.Speed=>"LibreSpeed · "+T("test"),
  Service.Custom=>"HTTPS · "+T("customEndpoint"),
  Service.Tcp=>"Cloudflare · TCP 1.1.1.1",
  Service.Location=>"IPinfo · "+T("country")+" / ISP",
  Service.GitHub=>"GitHub · "+T("update"),
  _=>"DNS Race · "+service
 };
 void Need(Service service){
  EnsureOnline();
  if(!Online.Has(service))throw new InvalidOperationException(T("profile")+" → "+T("services")+" → "+ServiceName(service));
 }
 static string Notice(bool italian){
  using var reader=new StreamReader(typeof(MainWindow).Assembly.GetManifestResourceStream(italian?"notice.it":"notice.en")!);
  return reader.ReadToEnd();
 }
 static bool NoticeTests()=>new Pref().NoticeVersion==0&&new Pref().LocalOnly&&
  new[]{Notice(true),Notice(false)}.All(t=>new[]{"LibreSpeed","Cloudflare","Google","Quad9","IPinfo","GitHub","DPAPI"}.All(k=>t.Contains(k,StringComparison.OrdinalIgnoreCase)));
 void ShowNotice(bool first,bool preview=false){
  var dialog=new Window{Title="FixLAN · "+T("dataPrivacy"),Width=Math.Min(700,SystemParameters.WorkArea.Width-18),
   Height=Math.Min(655,SystemParameters.WorkArea.Height-22),Background=Background,FontFamily=FontFamily,FontSize=14,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  var layout=new DockPanel{Margin=new Thickness(24)};
  dialog.Content=layout;
  var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);layout.Children.Add(top);
  Txt(top,"FixLAN  ·  "+T("dataPrivacy"),21,ink,true);
  Txt(top,T("noticeSummary"),14,muted);
  var bottom=new WrapPanel{Margin=new Thickness(0,12,0,0)};DockPanel.SetDock(bottom,Dock.Bottom);layout.Children.Add(bottom);
  Btn(bottom,first?T("stayLocal"):T("closeNotice"),()=>dialog.DialogResult=true,true);
  bool configure=false;
  if(first)Btn(bottom,T("services"),()=>{configure=true;dialog.DialogResult=true;});
  var text=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Text=Notice(p.Lang==0),Foreground=ink,Background=card,
   VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(14),BorderThickness=new Thickness(0)};
  layout.Children.Add(text);
  if(preview){
   layout.Measure(new Size(650,560));layout.Arrange(new Rect(0,0,650,560));layout.UpdateLayout();
   dialog.Close();return;
  }
  dialog.Owner=this;
  if(dialog.ShowDialog()!=true||!first)return;
  p.NoticeVersion=NoticeRevision;
  if(!File.Exists(Profile)||profileReadable)Save();
  if(configure){page=3;Render();}
 }
 bool AccessTests(Link n){
  try{
   foreach(var permit in Enum.GetValues<Service>()){
    Online.Set(permit);
    foreach(var service in new[]{Service.Speed,Service.Location,Service.Custom}){
     try{using var client=n.Client(service);if(service!=permit)return false;}
     catch(InvalidOperationException){if(service==permit)return false;}
    }
    try{using var client=Updates.Client();if(permit!=Service.GitHub)return false;}
    catch(InvalidOperationException){if(permit==Service.GitHub)return false;}
    if(permit!=Service.Tcp){
     try{using var socket=n.Open();return false;}catch(InvalidOperationException){}
    }
   }
   return true;
  }finally{Online.Set(Service.None);}
 }
 bool profileReadable;
}
