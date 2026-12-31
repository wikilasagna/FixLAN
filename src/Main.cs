using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using static Strings;
record Pref {
 public int Use{get;set;}
 public int NoticeVersion{get;set;}
 public bool Mask{get;set;}=true;
 public bool NoHistory{get;set;}
 public bool Rollback{get;set;}
 public bool UpdateChecks{get;set;}
 [System.Text.Json.Serialization.JsonIgnore] public bool LocalOnly{get;set;}=true;
 public int Lang{get;set;}=LanguageIndex(CultureInfo.CurrentUICulture);
 public string Country{get;set;}=RegionInfo.CurrentRegion.TwoLetterISORegionName;
 public string Provider{get;set;}="";
 public string Tech{get;set;}="—";
 public int Down{get;set;}
 public int Up{get;set;}
 public int MotionMode{get;set;}=0; public bool Light{get;set;}=true;
 public string Adapter{get;set;}="";
 public string Custom{get;set;}="";
}
partial class MainWindow:Window{
 static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FixLAN","2.0-beta");
 static string Profile=>Path.Combine(Folder,"profile.json");
 bool resumed;
 Pref p=new();
 string T(string k)=>Table[k][p.Lang];
 static Brush B(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
 Brush ink=>B(p.Light?"101435":"F1F6FF");
 Brush muted=>B(p.Light?"626881":"ABC1D6");
 Brush card=>B(p.Light?"FFFFFF":"202441");
 Brush accent=>B(p.Light?"5444EA":"BFB5FF");
 int page,priorPage;
 List<Link> links=[];
 List<Server> servers=[];
 Server? target;
 Link? link;
 StackPanel body=new(),sidebar=new();
 TextBlock status=new();
 Button cancel=new();
 CancellationTokenSource? op;
 string note="";
 string last="",previous="",testId="";
 static readonly string[] pages=["home","test","edit","profile","lab"];
 [STAThread] public static int Main(string[] args){
  try{
   if(args.Length==2&&args[0]=="--tune")return Tuner.Worker(args);
   if(args.Length>0&&args[0]=="--dns")return SettingsApi.Change(args);
   using var instance=new Mutex(false,@"Local\FixLAN.Beta.Gui",out var first); bool test=args.Contains("--check")||args.Contains("--preview-motion")||args.Contains("--animation-test");
   if(!first&&!test)return 2;
   if(test)Folder=Path.Combine(Path.GetTempPath(),"FixLAN-"+Guid.NewGuid().ToString("N"));
   else Vault.Migrate(Folder); var app=new Application();
   app.DispatcherUnhandledException+=(_,eventArgs)=>{MessageBox.Show(eventArgs.Exception.Message,"FixLAN");eventArgs.Handled=true;app.Shutdown(1);};
   var w=new MainWindow();
   if(args.Contains("--preview-motion"))return w.Preview(app); if(args.Contains("--animation-test")){
     w.demo=true;w.page=0;w.Render();
     var panel=(FrameworkElement)w.Content;
     panel.Measure(new Size(1080,860));panel.Arrange(new Rect(0,0,1080,860));panel.UpdateLayout();
     var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
     timer.Tick+=(_,_)=>{timer.Stop();app.Shutdown(0);};timer.Start();return app.Run();
   }
   if(args.Contains("--check")){
    if(!Guard.Tests()||!SelfTest()||!CheckTrial()||!CheckDelta()||!Tuner.Tests()||!CheckBackup()||!InsightsTests()||!Updates.Tests()||!RegressionTests()||!Vault.Tests()||!Online.Tests()||!NoticeTests())return 5;
    if(args.Contains("--inspect")&&w.link!=null){
      var list=Tuner.Inspect(new(Guid.Parse(w.link.Id),[]),CancellationToken.None).GetAwaiter().GetResult();
      File.WriteAllText("inspection.txt",list.Length+" / "+Tuner.Auto(list).Length);
      w.settings=list;w.scanned=Guid.Parse(w.link.Id);w.mode=1;
    }
    if(args.Contains("--demo")){w.log.Clear();w.target=null;
     w.demo=true;
     var demoLang=Array.IndexOf(Codes,args.FirstOrDefault(x=>x.StartsWith("--demo-lang="))?.Substring(12));w.p=new Pref{Lang=demoLang<0?0:demoLang,Light=!args.Contains("--dark"),Provider="Demo",Tech="FTTH",Down=1000,Up=300};
     CultureInfo.CurrentCulture=CultureInfo.CreateSpecificCulture(Codes[w.p.Lang]);
     w.link=new Link(Guid.Empty.ToString("B"),1,"Ethernet","Ethernet",IPAddress.Parse("192.0.2.18"),"192.0.2.1","1.1.1.1, 1.0.0.1",1000000000,1500);
     if(!w.p.LocalOnly)return 9;
     try{using var client=w.link.Client();return 10;}catch(InvalidOperationException){}
     try{using var sock=w.link.Open();return 11;}catch(InvalidOperationException){}
     try{w.DnsTime(w.link,"192.0.2.1",CancellationToken.None).GetAwaiter().GetResult();return 12;}catch(InvalidOperationException){}
     if(!w.AccessTests(w.link)||!w.PrivateTests())return 13;
     w.links=[w.link];w.SetDemo(w.link);w.page=args.Contains("--lab")?4:args.Contains("--atlas")?1:args.Contains("--tuning")?2:args.Contains("--compare")?1:args.Contains("--profile")?3:0;
     if(w.page==2){
      w.mode=1;w.scanned=Guid.Empty;
      w.settings=[new("TCP","TCP Auto-Tuning","Restricted","Normal",["Restricted","Normal"],["Restricted","Normal"],true),new("*SpeedDuplex","Speed & duplex","0","0",["0","1"],["Auto","10 Mbps"],true),new("*ReceiveBuffers","Buffer RX","512","1024",["512","1024"],["512","1024"],true),new("MTU","MTU IPv4","1500","1500",["1492","1500"],["1492","1500"],false)];
     }
     if(w.page==1&&!args.Contains("--atlas")){w.demoTrial=new Trial(w.link.Id,new Server("LibreSpeed • Demo","https://example.invalid/","download","upload","ping"),new Reading(320,101,58),DateTimeOffset.Now.AddMinutes(-3),false,BootTime,new Reading(412,156,42),DateTimeOffset.Now);}
     if(args.Contains("--history"))w.labTab=2;
     w.Render();
     var panel=(FrameworkElement)w.Content;
     panel.Measure(new Size(1030,965));panel.Arrange(new Rect(0,0,1030,965));panel.UpdateLayout();
     var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(1030,965,96,96,PixelFormats.Pbgra32);
     bmp.Render(panel);
     var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
     using var file=File.Create(w.labTab==2?"history.png":w.page==4?"lab.png":args.Contains("--atlas")?"atlas.png":w.page==2?"tuning.png":w.page==1?"compare.png":args.Contains("--dark")?"dark.png":args.Contains("--profile")?"profile.png":"demo.png");png.Save(file);
    }
    for(int l=0;l<Codes.Length;l++){
      w.p.Lang=l;w.p.Light=l%2==0;
      if(w.demo)w.ShowNotice(true,true);
      for(int i=0;i<pages.Length;i++){w.page=i;w.Render();w.Measure(new Size(1080,820));w.Arrange(new Rect(0,0,1080,820));}
    }
    if(w.demo){
     w.page=4;
     for(int l=0;l<Codes.Length;l++)for(int j=0;j<7;j++){
      w.labTab=j;w.p.Lang=l;w.Render();
      var panel=(FrameworkElement)w.Content;panel.Measure(new Size(930,780));panel.Arrange(new Rect(0,0,930,780));panel.UpdateLayout();
     }
     w.p.LocalOnly=true;try{w.EnsureOnline();return 8;}catch(InvalidOperationException){}
    }
    return Codes.Length==Names.Length&&Codes.Distinct().Count()==Codes.Length&&Codes.Select((c,i)=>LanguageIndex(CultureInfo.GetCultureInfo(c))==i).All(x=>x)&&Table.Values.All(x=>x.Length==Codes.Length&&!x.Any(string.IsNullOrWhiteSpace))&&SettingsApi.Valid("1.1.1.1,1.0.0.1")&&!SettingsApi.Valid("wrong")?0:3;
   }
   w.ContentRendered+=(_,_)=>{if(!w.resumed){w.resumed=true;if(w.p.NoticeVersion!=NoticeRevision)w.ShowNotice(true);w.Resume();}};
   return w.Launch(app);
  }catch(Exception e){if(!args.Any())MessageBox.Show(e.Message,"FixLAN");else if(args[0]=="--check"){try{File.WriteAllText("check.log",e.GetType().Name+" "+e.Message);}catch{}}return 1;}
 }
 MainWindow(){
  Title="FixLAN  2.0 Beta 7";Width=1060;Height=830;MinWidth=930;MinHeight=590;
  MaxHeight=SystemParameters.WorkArea.Height;WindowStartupLocation=WindowStartupLocation.CenterScreen;FontFamily=new FontFamily("Segoe UI");FontSize=14;
  try{p=JsonSerializer.Deserialize<Pref>(Vault.Read(Profile))??new();p=Guard.Clean(p);profileReadable=true;}catch{p=new Pref{LocalOnly=true};}
  Closing+=(_,e)=>{if(op!=null){e.Cancel=true;op.Cancel();}};
  LoadLog();watch.Tick+=(_,_)=>Track();Closed+=(_,_)=>Halt();Scan();Render();
 }
 void Scan(){links=Link.Read();link=links.Find(x=>x.Id==p.Adapter)??links.FirstOrDefault();if(link?.Id!=p.Adapter)p.Adapter="";}
 void Save(){
   Directory.CreateDirectory(Folder);Vault.Write(Profile,JsonSerializer.Serialize(p));
 }
 TextBlock Txt(Panel a,string s,double size=14,Brush? color=null,bool bold=false){
  var t=new TextBlock{Text=VisibleText(s),FontSize=size,Foreground=color??ink,TextWrapping=TextWrapping.Wrap,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,3,0,6)};
  a.Children.Add(t);return t;
 }
 StackPanel Card(Panel a){
  var s=new StackPanel();a.Children.Add(new Border{Background=card,Effect=Shadow(),CornerRadius=new CornerRadius(17),Padding=new Thickness(22,16,22,18),Margin=new Thickness(0,0,0,14),Child=s});return s;
 }
 StackPanel Row(Panel a){
  var s=new StackPanel{Orientation=Orientation.Horizontal};a.Children.Add(s);return s;
 }
 Button Btn(Panel a,string text,Action action,bool primary=false,bool nav=false){
  var b=new Button{Content=text,Padding=new Thickness(15,10,15,10),Background=primary?Fade("7164FF","5237E5"):nav?Brushes.Transparent:B(p.Light?"EEEBFF":"36395E"),Foreground=primary?Brushes.White:nav?ink:accent,
  HorizontalAlignment=nav?HorizontalAlignment.Stretch:HorizontalAlignment.Left,Cursor=System.Windows.Input.Cursors.Hand,Margin=new Thickness(0,5,8,4),FontWeight=FontWeights.SemiBold};
  b.Template=(ControlTemplate)XamlReader.Parse("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Border Name="Surface" Background="{TemplateBinding Background}" CornerRadius="22" Padding="{TemplateBinding Padding}"><ContentPresenter VerticalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Surface" Property="Opacity" Value="0.78"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter TargetName="Surface" Property="Opacity" Value="0.48"/></Trigger></ControlTemplate.Triggers></ControlTemplate>
""");
  Hover(b);b.Click+=(_,_)=>{try{action();}catch(Exception e){Info(T("error")+" · "+e.Message);}};a.Children.Add(b);return b;
 }
 ComboBox Combo(Panel a,System.Collections.IEnumerable data,int selected=0,bool edit=false){
  var b=new ComboBox{FontFamily=FontFamily,FontSize=14,FontWeight=FontWeights.SemiBold,ItemsSource=data,IsEditable=edit,Padding=new Thickness(10,8,8,8),MinHeight=36,MaxDropDownHeight=330,Margin=new Thickness(0,1,0,9),SelectedIndex=selected};
  b.Background=B(p.Light?"F7F7FF":"303450");b.Foreground=ink;b.BorderBrush=B(p.Light?"E3E1FC":"4F5482");
  b.Template=(ControlTemplate)XamlReader.Parse("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ComboBox">
<Grid>
 <ToggleButton Focusable="False" ClickMode="Press" IsChecked="{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" Foreground="{TemplateBinding Foreground}">
 <ToggleButton.Template><ControlTemplate TargetType="ToggleButton"><Border CornerRadius="12" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1"><Path HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,15,0" Data="M0,0 L5,5 L10,0" Stroke="{TemplateBinding Foreground}" StrokeThickness="1.6"/></Border></ControlTemplate></ToggleButton.Template></ToggleButton>
 <ContentPresenter Name="Display" IsHitTestVisible="False" Margin="14,0,38,0" VerticalAlignment="Center" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
 <TextBox Name="PART_EditableTextBox" FontFamily="{TemplateBinding FontFamily}" FontWeight="{TemplateBinding FontWeight}" FontSize="{TemplateBinding FontSize}" Visibility="Hidden" Background="Transparent" Foreground="{TemplateBinding Foreground}" BorderThickness="0" Margin="10,0,35,0" VerticalContentAlignment="Center"/>
 <Popup Name="PART_Popup" Placement="Bottom" AllowsTransparency="True" IsOpen="{TemplateBinding IsDropDownOpen}" PopupAnimation="Fade">
 <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="10" Padding="6" MinWidth="{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}" MaxHeight="{TemplateBinding MaxDropDownHeight}">
 <ScrollViewer VerticalScrollBarVisibility="Auto" CanContentScroll="True"><ItemsPresenter/></ScrollViewer></Border>
 </Popup>
</Grid>
<ControlTemplate.Triggers><Trigger Property="IsEditable" Value="True"><Setter TargetName="Display" Property="Visibility" Value="Hidden"/><Setter TargetName="PART_EditableTextBox" Property="Visibility" Value="Visible"/></Trigger><Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter Property="BorderBrush" Value="#7766FE"/></Trigger></ControlTemplate.Triggers>
</ControlTemplate>
""");
  var style=new Style(typeof(ComboBoxItem));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,6,10,6)));style.Setters.Add(new Setter(Control.ForegroundProperty,ink));
  style.Setters.Add(new Setter(Control.FontFamilyProperty,FontFamily));style.Setters.Add(new Setter(Control.FontSizeProperty,14d));style.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));
  var hi=new Trigger{Property=ComboBoxItem.IsHighlightedProperty,Value=true};hi.Setters.Add(new Setter(Control.ForegroundProperty,B("151639")));style.Triggers.Add(hi);b.ItemContainerStyle=style;
  a.Children.Add(b);return b;
 }
 TextBox Box(Panel a,string s,int width=0){
  var b=new TextBox{FontWeight=FontWeights.SemiBold,FontFamily=FontFamily,Text=s,Padding=new Thickness(9,7,9,7),Margin=new Thickness(0,1,8,8),MaxLength=280};
  b.Background=B(p.Light?"F7F7FF":"303450");b.Foreground=ink;b.BorderBrush=B(p.Light?"E3E1FC":"4F5482");
  b.Template=(ControlTemplate)XamlReader.Parse("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="TextBox"><Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="10"><ScrollViewer Name="PART_ContentHost"/></Border><ControlTemplate.Triggers><Trigger Property="IsKeyboardFocused" Value="True"><Setter Property="BorderBrush" Value="#7766FE"/></Trigger></ControlTemplate.Triggers></ControlTemplate>
""");
  if(width>0)b.Width=width;a.Children.Add(b);return b;
 }
 void Info(string s){note=VisibleText(s);status.Text=note;}
 void Render(){
  live=null;meter?.Stop();meter=null;liveText=null;pulse=null;
  Background=B(p.Light?"F8F8FD":"10132C");
  var grid=new DockPanel{Background=Background};Content=grid;
  var header=new DockPanel{Margin=new Thickness(34,16,30,14)};
  DockPanel.SetDock(header,Dock.Top);grid.Children.Add(header);
  header.Children.Add(Logo());Txt(header,"FixLAN",25,ink,true).VerticalAlignment=VerticalAlignment.Center;
  var version=Txt(header,"  β7",13,accent,true);version.VerticalAlignment=VerticalAlignment.Center;
  sidebar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};header.Children.Add(sidebar);
  for(int i=0;i<pages.Length;i++){int j=i;Btn(sidebar,T(pages[i]),()=>{page=j;note="";Render();},page==i,true);}
  var footer=new DockPanel{Margin=new Thickness(32,0,32,14)};DockPanel.SetDock(footer,Dock.Bottom);grid.Children.Add(footer);
  cancel=Btn(footer,T("stop"),()=>op?.Cancel());cancel.Visibility=Visibility.Collapsed;
  status=Txt(footer,note,14,accent,true);
  body=new StackPanel{Margin=new Thickness(32,6,32,12)};
  grid.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=body});
  Banner();Rise(body);if(op!=null){body.IsEnabled=false;sidebar.IsEnabled=false;}
  var top=Card(body);
  var line=new DockPanel();top.Children.Add(line);Txt(line,T("link")+"     ",14,ink,true).VerticalAlignment=VerticalAlignment.Center;
  var refBtn=Btn(line,T("refresh"),()=>{Scan();note="";Render();});DockPanel.SetDock(refBtn,Dock.Right);refBtn.Margin=new Thickness(12,0,0,6);
  var choose=Combo(line,new[]{T("auto")+"    ·    "+(links.FirstOrDefault()?.Name??"—")}.Concat(links.Select(x=>VisibleText(x.ToString()))).ToArray(),p.Adapter==""?0:links.FindIndex(x=>x.Id==p.Adapter)+1);
  choose.SelectionChanged+=(_,_)=>{if(choose.SelectedIndex<0)return;link=links.ElementAtOrDefault(Math.Max(0,choose.SelectedIndex-1));target=null;routeId="";geoId="";origin=null;p.Adapter=choose.SelectedIndex==0?"":link!.Id;Save();note="";Render();};
  if(link==null)Txt(top,T("none"),14,muted);
  if(link!=null&&(page==1||page==2))TrialPanel(link);
  if(page==2)Recovery();
  if(p.LocalOnly)Txt(body,T("offline"),14,accent,true);
  if(watched!=null&&page!=4)Btn(body,T("monitor")+" · "+watched.Name+"    ×    "+T("stop"),()=>{Halt();Render();});
  if(page==3)Preferences();else if(link!=null){if(page==4)Lab(link);if(page==0)Overview(link);if(page==1)Speed(link);if(page==2)Params(link);}
 }
 async void Run(Func<CancellationToken,Task<string>> work,bool allowCancel=true){
  if(op!=null)return;
  op=new();body.IsEnabled=sidebar.IsEnabled=false;cancel.Visibility=allowCancel?Visibility.Visible:Visibility.Collapsed;Info(T("wait"));
  try{Info(await work(op.Token));}
  catch(OperationCanceledException){Info(op.IsCancellationRequested?"—":T("error")+" · Timeout");}
  catch(Exception e){Info(T("error")+" · "+e.Message);}
  finally{op.Dispose();op=null;body.IsEnabled=sidebar.IsEnabled=true;cancel.Visibility=Visibility.Collapsed;}
 }
 void Speed(Link n){
  var s=Card(body);Txt(s,"LibreSpeed",19,ink,true);Txt(s,T("quota"),14,muted);
  ServerPanel(s,n);
  Txt(s,T("custom"),13,muted);var url=Box(s,VisibleText(p.Custom));url.IsReadOnly=p.Mask&&url.Text!=p.Custom;url.LostFocus+=(_,_)=>{if(url.IsReadOnly)return;var address=url.Text.Trim();if(address!=""&&!Guard.Endpoint(address)){Info(T("invalid"));return;}p.Custom=address;Save();};
  var bars=new StackPanel();
  var insight=Txt(s,"",14,accent,true);
  var output=Txt(s,testId.StartsWith(n.Id+"|")?previous+"\n"+last:"",16,accent,true);
  Btn(s,T("go"),()=>Run(async ct=>{
    var u=url.IsReadOnly?p.Custom:url.Text.Trim();
    if(u!=""&&!Guard.Endpoint(u))return T("invalid");p.Custom=u;Save();insight.Text="";var (srv,v1)=await StartTest(n,ct);var(d,v,ms)=v1;
    string id=n.Id+"|"+srv.server;
    prior=testId==id?recent:null;recent=(d,v);previous=testId==id?last:"";testId=id;
    last=$"{DateTime.Now:HH:mm}    ↓ {d:F1}   ↑ {v:F1} Mbps   ·   HTTPS {ms:F0} ms";
    bars.Children.Clear();Comparison(bars,n);output.Text=(previous==""?"":previous+"\n")+last;
    var sample=Latest(n);
    insight.Text=T(Constraint(sample,n.Speed,p.Down,Metrics(timings,sample)))+"   ·   "+T("loadDelta")+" "+(sample?.Load is double extra?extra.ToString("+0.0;-0.0;0.0")+" ms":"—");
    return ServerText(srv);
  }),true);
  TracePanel(s);s.Children.Add(bars);Comparison(bars,n);Atlas(s,n);
 }
 static string[] Providers(string country)=>(country switch{
 "IT"=>"TIM|Vodafone|Fastweb|WINDTRE|Iliad|Sky Wifi|EOLO|Tiscali|PosteMobile|Aruba",
 "FR"=>"Orange|Free|SFR|Bouygues Telecom","DE"=>"Telekom|Vodafone|O2|1&1",
 "ES"=>"Movistar|Orange|Vodafone|Digi|MásMóvil","PT"=>"MEO|NOS|Vodafone|Digi",
 "GB"=>"BT|Virgin Media|Sky|EE|Vodafone","US"=>"Xfinity|AT&T|Verizon|Spectrum|T-Mobile",
 "CA"=>"Bell|Rogers|Telus","BR"=>"Claro|Vivo|TIM|Oi","AU"=>"Telstra|Optus|TPG",
 "CH"=>"Swisscom|Sunrise|Salt","AT"=>"A1|Drei|Magenta","NL"=>"KPN|Ziggo|Odido",
 "IN"=>"Jio|Airtel|BSNL","MX"=>"Telmex|izzi|Totalplay","AR"=>"Personal|Movistar|Claro",
 _=>""}).Split('|',StringSplitOptions.RemoveEmptyEntries);
 void Preferences(){
  var s=Card(body);
  CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo(Codes[p.Lang]);
  var countries=CultureInfo.GetCultures(CultureTypes.SpecificCultures).Select(x=>new RegionInfo(x.Name))
   .Where(x=>x.TwoLetterISORegionName.Length==2).DistinctBy(x=>x.TwoLetterISORegionName).OrderBy(x=>x.DisplayName).ToList();
  var columns=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};s.Children.Add(columns);
  var left=new StackPanel{Margin=new Thickness(0,0,14,0)};var right=new StackPanel{Margin=new Thickness(14,0,0,0)};columns.Children.Add(left);columns.Children.Add(right);
  Txt(left,T("lang"));var lang=Combo(left,Names,p.Lang);
  Txt(left,T("theme"));var theme=Combo(left,new[]{T("dark"),T("light")},p.Light?1:0);
  Txt(left,T("motion"));var movement=Combo(left,new[]{T("enabled"),"Windows",T("disabled")},p.MotionMode); Txt(left,T("country"));var country=Combo(left,countries.Select(x=>x.DisplayName+"   ·   "+x.TwoLetterISORegionName).ToList(),countries.FindIndex(x=>x.TwoLetterISORegionName==p.Country));
  CheckBox Option(Panel panel,string key,bool value){
    var option=new CheckBox{Content=new TextBlock{Text=T(key),TextWrapping=TextWrapping.Wrap},IsChecked=value,Foreground=ink,Margin=new Thickness(0,7,0,5)};
    panel.Children.Add(option);return option;
  }
  var privacy=new CheckBox{Content=T("offline"),Foreground=ink,IsChecked=p.LocalOnly,Margin=new Thickness(0,8,0,6)};left.Children.Add(privacy);
  privacy.Checked+=(_,_)=>{
    p.LocalOnly=true;Online.Set(Service.None);Halt();
    servers.Clear();origin=null;geoId="";routeId="";target=null;
    Info(T("offline"));
  };
  Txt(right,T("isp"));var isp=Combo(right,Providers(p.Country),-1,true);isp.Text=p.Provider;
  country.SelectionChanged+=(_,_)=>{if(country.SelectedIndex>=0){isp.ItemsSource=Providers(countries[country.SelectedIndex].TwoLetterISORegionName);isp.Text="";}};
  if(link is Link n)Btn(right,T("detect"),()=>{
    Need(Service.Location);if(MessageBox.Show(T("privacy"),"FixLAN",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    Run(async ct=>{using var client=n.Client(Service.Location);var org=(await client.GetStringAsync("https://ipinfo.io/org",ct)).Trim();
     if(!org.StartsWith("AS")||org.Length>180)return T("error");isp.Text=org;return org;});
  });
  Txt(right,T("kind"));string[] options=["—","FTTH","FTTC","FTTB","ADSL","VDSL","DOCSIS","FWA","4G","5G","Satellite","Ethernet"];
  var tech=Combo(right,options,Array.IndexOf(options,p.Tech));
  Txt(right,T("contract"));var row=Row(right);Txt(row,"↓   ");var down=Box(row,p.Down==0?"":p.Down.ToString(),120);Txt(row," ↑   ");var up=Box(row,p.Up==0?"":p.Up.ToString(),120);
  var mask=Option(left,"mask",p.Mask);
  var privateMode=Option(left,"privateSession",p.NoHistory);
  var updates=Option(right,"updates",p.UpdateChecks);
  Txt(s,T("services"),17,ink,true);
  Txt(s,T("sessionHelp"),13,muted);
  var choices=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  s.Children.Add(choices);
  var optionsByService=new Dictionary<Service,CheckBox>();
  foreach(var service in Enum.GetValues<Service>().Where(x=>x!=Service.None)){
   var cb=new CheckBox{Content=new TextBlock{Text=ServiceName(service),TextWrapping=TextWrapping.Wrap},IsChecked=Online.Has(service),Foreground=ink,Margin=new Thickness(0,5,12,5)};
   choices.Children.Add(cb);optionsByService[service]=cb;
   cb.Checked+=(_,_)=>privacy.IsChecked=false;
   cb.Unchecked+=(_,_)=>{
    Online.Set(Online.Current&~service);
    if(service==Service.Tcp)Halt();
    if(service==Service.Location){origin=null;geoId="";routeId="";target=null;}
    if(Online.Current==Service.None){p.LocalOnly=true;if(optionsByService.Values.All(x=>x.IsChecked!=true))privacy.IsChecked=true;}
   };
  }
  privacy.Checked+=(_,_)=>{foreach(var cb in optionsByService.Values)cb.IsChecked=false;};
  var rollback=Option(right,"rollback",p.Rollback);
  Btn(s,T("save"),()=>{
    if(!int.TryParse("0"+down.Text.Trim(),out int d)||!int.TryParse("0"+up.Text.Trim(),out int u)||country.SelectedIndex<0){Info(T("invalid"));return;}
    var local=privacy.IsChecked!=false;
    var requested=local?Service.None:optionsByService.Where(x=>x.Value.IsChecked==true).Aggregate(Service.None,(a,b)=>a|b.Key);
    if(!local&&requested==Service.None){Info(T("sessionHelp"));return;}
    var newly=requested&~Online.Current;
    if(newly!=Service.None&&MessageBox.Show(this,T("consent")+"\n\n"+string.Join("\n",optionsByService.Keys.Where(x=>newly.HasFlag(x)).Select(ServiceName)),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes){privacy.IsChecked=true;return;}
    bool starting=p.LocalOnly&&!local;
    var check=updates.IsChecked==true&&requested.HasFlag(Service.GitHub)&&(newly.HasFlag(Service.GitHub)||!p.UpdateChecks);
    p.UpdateChecks=updates.IsChecked==true;p.Mask=mask.IsChecked==true;p.Rollback=rollback.IsChecked==true;
    p.NoHistory=privateMode.IsChecked==true;
    log.Clear();LoadLog();
    p.LocalOnly=local;Online.Set(requested);
    if(p.LocalOnly){Halt();servers.Clear();origin=null;geoId="";routeId="";target=null;}if(p.Country!=countries[country.SelectedIndex].TwoLetterISORegionName){target=null;routeId="";}p.Country=countries[country.SelectedIndex].TwoLetterISORegionName;p.Provider=isp.Text.Trim();p.Tech=tech.Text;p.Down=d;p.Up=u;
    p.MotionMode=movement.SelectedIndex;p.Light=theme.SelectedIndex==1;p.Lang=lang.SelectedIndex;Save();note=T("saved");Render();if(starting||newly!=Service.None)Resume();if(check&&op==null)CheckUpdates();
  },true);
  var data=Card(body);
  Txt(data,T("dataPrivacy"),17,ink,true);
  Txt(data,T("protectedData"),14,muted);
  Txt(data,T("privateNote"),13,muted);
  Txt(data,T("updateNote"),13,muted);
  Btn(data,T("dataPrivacy"),()=>ShowNotice(false));
  Btn(data,T("update"),CheckUpdates).IsEnabled=Online.Has(Service.GitHub);
  Btn(data,T("erase"),()=>{
    if(op!=null||demo)return;
    if(MessageBox.Show(this,T("eraseWarning"),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    Online.Set(Service.None);p.LocalOnly=true;Halt();
    try{Vault.Clear(Folder);}
    catch(Exception){MessageBox.Show(this,T("eraseFailed"),"FixLAN");}
    Application.Current.Shutdown();
  });
 }
 void Dns(Link n){
  var s=Card(body);Txt(s,T("parameter"));var param=Combo(s,new[]{"DNS IPv4","MTU",T("local")});
  var area=new StackPanel();s.Children.Add(area);
  void Change(){
   area.Children.Clear();
   if(param.SelectedIndex!=0){Txt(area,T("read")+"   ·   "+(param.SelectedIndex==1?n.Mtu+" B":n.Speed/1000000+" Mbps"),18,accent);return;}
   Txt(area,"DNS IPv4    "+n.Dns,16,accent,true);
   var presets=new[]{T("auto"),"Cloudflare   ·   1.1.1.1, 1.0.0.1","Google   ·   8.8.8.8, 8.8.4.4","Quad9   ·   9.9.9.9, 149.112.112.112",T("manual")};
   var values=new[]{"auto","1.1.1.1,1.0.0.1","8.8.8.8,8.8.4.4","9.9.9.9,149.112.112.112"};
   var choice=Combo(area,presets,1);var custom=Box(area,"");custom.Visibility=Visibility.Collapsed;
   choice.SelectionChanged+=(_,_)=>custom.Visibility=choice.SelectedIndex==4?Visibility.Visible:Visibility.Collapsed;
   Txt(area,T("backup"),14,muted);
   string backup=Path.Combine(Folder,"dns-"+n.Id+".json");
   void Apply(bool restore){
    var current=n.StaticDns();if(current=="")current="auto";
    var desired=restore?JsonSerializer.Deserialize<string>(Vault.Read(backup))??"":choice.SelectedIndex==4?custom.Text.Replace(" ",""):values[choice.SelectedIndex];
    if(!restore)EnsureOnline();if(!SettingsApi.Valid(desired)||!SettingsApi.Valid(current)){Info(T("invalid"));return;}
    if(current==desired){Info(T("okplan"));return;}
    if(MessageBox.Show(n.Name+"\n"+VisibleText(current)+" → "+desired+"\n\n"+T("confirm")+Consent(n,restore),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    Run(async ct=>{
     Directory.CreateDirectory(Folder);
     var trial=restore?null:await Baseline(n,false,ct);
     if(!restore){if(!File.Exists(backup))Vault.Write(backup,JsonSerializer.Serialize(current));else if(!SettingsApi.Valid(JsonSerializer.Deserialize<string>(Vault.Read(backup))??""))throw new InvalidDataException(T("restorefail"));}
     var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true,Verb="runas"};
     foreach(var v in new[]{"--dns",n.Id,desired})start.ArgumentList.Add(v);
     using var process=Process.Start(start)!;await process.WaitForExitAsync();
     if(process.ExitCode!=0)throw new System.ComponentModel.Win32Exception(process.ExitCode);
     await Task.Delay(750);
     string actual=n.StaticDns();if(actual=="")actual="auto";
     if(actual!=desired)throw new InvalidOperationException(actual+" ≠ "+desired);
     if(restore)File.Delete(backup);
     if(trial!=null)StoreTrial(trial);else Retire(n);
     Scan();Render();if(trial!=null)return await Finish(trial,ct);return T("before")+"   "+current+"    →    "+T("after")+"   "+actual;
    },false);
   }
   var row=Row(area);Btn(row,T("apply"),()=>Apply(false),true);Btn(row,T("undo"),()=>Apply(true)).IsEnabled=File.Exists(backup);
  }
  param.SelectionChanged+=(_,_)=>Change();Change();
 }
}
