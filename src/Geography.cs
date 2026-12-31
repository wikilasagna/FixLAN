using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
record Place(string Country,double Lat,double Lon){
 public double Km(Place b){
  double r=Math.PI/180;
  double h=Math.Pow(Math.Sin((Lat-b.Lat)*r/2),2)+Math.Cos(Lat*r)*Math.Cos(b.Lat*r)*Math.Pow(Math.Sin((Lon-b.Lon)*r/2),2);
  return 12742*Math.Asin(Math.Sqrt(Math.Clamp(h,0,1)));
 }
 public Point Plot()=>new((180+Lon)*2,(90-Lat)*2);
}
partial class MainWindow{
 static readonly Dictionary<string,Place> cities=new(StringComparer.OrdinalIgnoreCase){
 ["Roma"]=new("IT",41.9,12.5),["Rome"]=new("IT",41.9,12.5),["Milan"]=new("IT",45.46,9.19),["Milano"]=new("IT",45.46,9.19),
 ["Amsterdam"]=new("NL",52.37,4.90),["Argalasti"]=new("GR",39.23,23.22),["Atlanta"]=new("US",33.75,-84.39),
 ["Belgrade"]=new("RS",44.81,20.46),["Chicago"]=new("US",41.88,-87.63),["Denver"]=new("US",39.74,-104.99),
 ["Detroit"]=new("US",42.33,-83.05),["Frankfurt"]=new("DE",50.11,8.68),["Grand Rapids"]=new("US",42.96,-85.67),
 ["Helsinki"]=new("FI",60.17,24.94),["Las Vegas"]=new("US",36.17,-115.14),["London"]=new("GB",51.51,-.13),
 ["Los Angeles"]=new("US",34.05,-118.24),["New York"]=new("US",40.71,-74.00),["Novi Sad"]=new("RS",45.27,19.83),
 ["Poznan"]=new("PL",52.41,16.93),["Prague"]=new("CZ",50.08,14.44),["Tokyo"]=new("JP",35.68,139.69)};
 static Place? Where(Server s)=>cities.GetValueOrDefault(s.name.Split(',')[0].Trim());
 Place? origin;
 string geoId="";
 Dictionary<Server,double> rtts=new();
 List<Server> eligible=[];
 string routeId="";
 void EnsureOnline(){if(p.LocalOnly)throw new InvalidOperationException(T("offline"));}
 async Task Locate(Link n,CancellationToken ct){
  Need(Service.Location);using var c=n.Client(Service.Location);
  using var doc=JsonDocument.Parse(await c.GetStringAsync("https://ipinfo.io/json",ct));
  var coord=doc.RootElement.GetProperty("loc").GetString()!.Split(',');
  var pt=new Place(doc.RootElement.GetProperty("country").GetString()!,double.Parse(coord[0],CultureInfo.InvariantCulture),double.Parse(coord[1],CultureInfo.InvariantCulture));
  if(!(Math.Abs(pt.Lat)<=90&&Math.Abs(pt.Lon)<=180))throw new InvalidDataException();
  origin=pt;geoId=n.Id;target=null;
 }
 static double Weight(Server srv,Place? from,string country,double ms){
  var to=Where(srv);var d=from!=null&&to!=null?from.Km(to):0;
  return (to?.Country==country?0:10000)+(from!=null&&to==null?5000:0)+d/50+ms;
 }
 static bool Accept(Server x)=>x!=null&&Guard.Endpoint(x.server)&&!string.IsNullOrWhiteSpace(x.name)&&!string.IsNullOrWhiteSpace(x.dlURL)&&!string.IsNullOrWhiteSpace(x.ulURL)&&!string.IsNullOrWhiteSpace(x.pingURL)&&Uri.TryCreate(x.server,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.UserInfo==""&&!u.IsLoopback;
 async Task<List<Server>> Rank(Link n,CancellationToken ct){
  Need(Service.Speed);
  using var c=n.Client();
  var data=await c.GetStringAsync("https://librespeed.org/backend-servers/servers.php",ct);
  var from=geoId==n.Id?origin:null;string country=from?.Country??p.Country;
  var all=(JsonSerializer.Deserialize<List<Server>>(data)??[]).Where(Accept).Distinct().OrderBy(x=>Weight(x,from,country,0)).Take(80).ToList();
  var candidates=from!=null?all.Take(8):all.Take(32);
  using var gate=new SemaphoreSlim(6);
  var scores=await Task.WhenAll(candidates.Select(async s=>{
   await gate.WaitAsync(ct);
   try{
    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(3700);
    var sw=Stopwatch.StartNew();
    for(int i=0;i<2;i++){
     sw.Restart();using var res=await c.GetAsync(s.Url(s.pingURL),deadline.Token);
     if(!res.IsSuccessStatusCode||res.Content.Headers.ContentType?.MediaType=="text/html")return(s,double.PositiveInfinity);
    }
    return(s,sw.Elapsed.TotalMilliseconds);
   }catch(Exception e)when(e is OperationCanceledException or HttpRequestException or UriFormatException or InvalidDataException){return(s,double.PositiveInfinity);}
   finally{gate.Release();}
  }));
  ct.ThrowIfCancellationRequested();
  rtts=scores.Where(x=>double.IsFinite(x.Item2)).ToDictionary(x=>x.s,x=>x.Item2);
  eligible=rtts.Keys.OrderBy(x=>Weight(x,from,country,rtts[x])).ToList();
  servers=eligible.Concat(all.Except(eligible)).ToList();routeId=n.Id;
  return eligible;
 }
 async Task<(Server server,Reading value)> StartTest(Link n,CancellationToken ct){
  Need(string.IsNullOrWhiteSpace(p.Custom)?Service.Speed:Service.Custom);var first=await Pick(n,ct);
  var queue=target==null&&string.IsNullOrWhiteSpace(p.Custom)?eligible.Take(2).ToList():[first];
  foreach(var host in queue){
   try{return(host,await Recorded(n,host,ct));}
   catch(Exception ex)when(!ct.IsCancellationRequested&&host!=queue.Last()&&ex is HttpRequestException or IOException or TaskCanceledException){Info(T("retry")+" · "+queue.Last().name);}
  }
  throw new InvalidOperationException(T("choose"));
 }
 static readonly Lazy<StreamGeometry> Land=new(()=>{
  using var file=typeof(MainWindow).Assembly.GetManifestResourceStream("land")!;
  using var map=JsonDocument.Parse(file);var shape=new StreamGeometry();
  using(var pen=shape.Open()){
   foreach(var f in map.RootElement.GetProperty("features").EnumerateArray()){
    var g=f.GetProperty("geometry");if(g.GetProperty("type").GetString()!="Polygon")continue;
    foreach(var ring in g.GetProperty("coordinates").EnumerateArray()){
     var pts=ring.EnumerateArray().Select(v=>new Point((v[0].GetDouble()+180)*2,(90-v[1].GetDouble())*2)).ToList();
     if(pts.Count>2){pen.BeginFigure(pts[0],true,true);pen.PolyLineTo(pts,false,false);}
    }
   }
  }shape.Freeze();return shape;
 });
 void Atlas(StackPanel parent,Link n){
  if(routeId!=n.Id||servers.Count==0)return;
  var canvas=new Canvas{Width=720,Height=335,Background=B(p.Light?"F4F4FF":"141931"),ClipToBounds=true};
  var map=new Viewbox{Height=218,Stretch=Stretch.Uniform,Child=canvas};parent.Children.Add(map);
  canvas.Children.Add(new System.Windows.Shapes.Path{Data=Land.Value,Fill=B(p.Light?"CDCEF5":"444981")});
  var chosen=target??eligible.FirstOrDefault();
  void Pin(Point pt,Brush color,int size,string hint,Server? server){
   var pin=new System.Windows.Shapes.Ellipse{Width=size,Height=size,Fill=color,Stroke=Brushes.White,StrokeThickness=1.5,ToolTip=hint};
   Canvas.SetLeft(pin,pt.X-size*.5);Canvas.SetTop(pin,pt.Y-size*.5);canvas.Children.Add(pin);
   if(server!=null){pin.Cursor=System.Windows.Input.Cursors.Hand;pin.MouseLeftButtonUp+=(_,_)=>{target=server;p.Custom="";Save();Render();};}
  }
  if(origin!=null&&geoId==n.Id){
   var a=origin.Plot();
   if(chosen!=null&&Where(chosen) is Place dest){
    var b=dest.Plot();var ln=new System.Windows.Shapes.Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=accent,StrokeThickness=2,StrokeDashArray=new DoubleCollection{4,3}};
    if(motion)ln.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty,new DoubleAnimation(7,0,TimeSpan.FromSeconds(1.2)){RepeatBehavior=RepeatBehavior.Forever});
    canvas.Children.Add(ln);
   }
   Pin(a,B("F25480"),15,"IP · "+origin.Country,null);
  }
  foreach(var srv in servers.OrderBy(x=>x==chosen))if(Where(srv) is Place pos)Pin(pos.Plot(),srv==chosen?B("FF8138"):accent,srv==chosen?17:11,srv.name,srv);
  Txt(parent,"Natural Earth   ·   "+T("estimate"),11,muted);
 }
 string ServerText(Server s){
  string km=origin!=null&&link?.Id==geoId&&Where(s) is Place city?$"  ·  ~{origin.Km(city):N0} km":"";
  return VisibleText(s.name)+km+(rtts.TryGetValue(s,out var t)?$"  ·  {t:N0} ms":"");
 }
 void ServerPanel(StackPanel s,Link n){
  if(routeId!=n.Id){servers=[];eligible=[];target=null;rtts.Clear();}
  var choices=new[]{T("auto")+"   ·   "+(eligible.Count>0?ServerText(eligible[0]):geoId==n.Id?origin?.Country:p.Country)}.Concat(servers.Select(ServerText)).ToList();
  var list=Combo(s,choices,servers.IndexOf(target!)+1);
  list.SelectionChanged+=(_,_)=>{if(list.SelectedIndex<0)return;target=list.SelectedIndex==0?null:servers[list.SelectedIndex-1];p.Custom="";Save();Render();};
  var row=new WrapPanel();s.Children.Add(row);
  Btn(row,T("load"),()=>Run(async ct=>{target=null;await Rank(n,ct);Render();return eligible.Count+" / "+servers.Count+"   ·   HTTPS";}));
  Btn(row,T("near"),()=>{
   Need(Service.Speed);Need(Service.Location);if(MessageBox.Show(T("privacy"),"FixLAN",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   Run(async ct=>{await Locate(n,ct);await Rank(n,ct);Render();return eligible.FirstOrDefault() is Server best?ServerText(best):T("choose");});
  });
  // The map follows the live chart on the speed page.
 }
}


