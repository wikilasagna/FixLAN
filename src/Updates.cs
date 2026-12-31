using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

static class Updates {
 public const string PublicKey="MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE6CJFFB0Nk/9ItKMFFeKMGSDehddNUSzV5swQZFOosgxM7TaLx2WE1VcrElBHSc0gIu7d5jb8V9rUenQosTxl1w==";
 const string Project="wikilasagna/FixLAN";
 internal const string Current="v2.0.0-beta.7";
 static readonly Regex Tag=new(@"^v(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})(?:-beta\.([1-9][0-9]{0,4}))?\z",RegexOptions.CultureInvariant);
 static Version? Parse(string tag){
  var m=Tag.Match(tag);
  if(!m.Success)return null;
  int Number(int i)=>int.Parse(m.Groups[i].Value,CultureInfo.InvariantCulture);
  return new(Number(1),Number(2),Number(3),m.Groups[4].Success?Number(4):int.MaxValue);
 }
 public static string FileName(string tag)=>"FixLAN-"+tag[1..]+"-win-"+RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()+".zip";
 static bool Trusted(Uri u)=>u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo==""&&u.Host is "github.com" or "api.github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com";
 static async Task<HttpResponseMessage> Fetch(HttpClient c,string url,int limit,CancellationToken ct){
  var uri=new Uri(url);
  for(int i=0;i<4;i++){
   Online.Require(Service.GitHub);
   if(!Trusted(uri))throw new InvalidDataException("GitHub URL");
   var r=await c.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct);
   if(r.StatusCode==HttpStatusCode.OK&&r.Content.Headers.ContentLength is long length&&length>limit){r.Dispose();throw new InvalidDataException("Size");}
   if(r.StatusCode==HttpStatusCode.OK)return r;
   using(r){
    if((int)r.StatusCode is >=300 and <400&&r.Headers.Location is Uri next)uri=new Uri(uri,next);
    else throw new HttpRequestException("GitHub HTTP "+(int)r.StatusCode);
   }
  }
  throw new InvalidDataException("Redirect");
 }
 static async Task<byte[]> Small(HttpClient c,string url,int max,CancellationToken ct){
  using var r=await Fetch(c,url,max,ct);
  await r.Content.LoadIntoBufferAsync(max,ct);
  return await r.Content.ReadAsByteArrayAsync(ct);
 }
 static string Digest(byte[] manifest,byte[] signature,string name,string key){
  using var verifier=ECDsa.Create();
  verifier.ImportSubjectPublicKeyInfo(Convert.FromBase64String(key),out _);
  if(!verifier.VerifyData(manifest,signature,HashAlgorithmName.SHA256))throw new InvalidDataException("Signature");
  string line=Encoding.ASCII.GetString(manifest).Split('\n').Select(x=>x.TrimEnd('\r')).Single(x=>x.EndsWith("  "+name,StringComparison.Ordinal));
  if(line.Length!=66+name.Length||!Regex.IsMatch(line[..64],"^[0-9a-f]{64}$"))throw new InvalidDataException("SHA256");
  return line[..64];
 }
 public static HttpClient Client(){
  Online.Require(Service.GitHub);
  var c=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false}){Timeout=TimeSpan.FromSeconds(30)};
  c.DefaultRequestHeaders.UserAgent.ParseAdd("FixLAN/2.0");return c;
 }
 public static async Task<(string tag,string digest)?> Find(HttpClient c,CancellationToken ct){
  using var releases=JsonDocument.Parse(await Small(c,"https://api.github.com/repos/"+Project+"/releases?per_page=10",1048576,ct));
  string? tag=releases.RootElement.EnumerateArray().Where(x=>!x.GetProperty("draft").GetBoolean())
   .Select(x=>x.GetProperty("tag_name").GetString()??"").Where(x=>Parse(x)>Parse(Current)).OrderByDescending(Parse).FirstOrDefault();
  if(releases.RootElement.GetArrayLength()==0)throw new InvalidDataException("GitHub · 0 releases");
  if(tag==null)return null;
  var url=Prefix(tag)+"SHA256SUMS.txt";
  return(tag,Digest(await Small(c,url,8192,ct),await Small(c,url+".sig",128,ct),FileName(tag),PublicKey));
 }
 static string Prefix(string tag)=>"https://github.com/"+Project+"/releases/download/"+tag+"/";
 public static async Task Download(HttpClient c,string tag,string digest,string file,CancellationToken ct){
  const int limit=180*1024*1024;
  using var r=await Fetch(c,Prefix(tag)+FileName(tag),limit,ct);
  await using var input=await r.Content.ReadAsStreamAsync(ct);
  var temp=file+"."+Guid.NewGuid().ToString("N")+".part";
  try{
   await using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,true)){
    byte[] buf=new byte[65536];int count;
    while((count=await input.ReadAsync(buf,ct))>0){
     if(output.Length+count>limit)throw new InvalidDataException("Size");
     await output.WriteAsync(buf.AsMemory(0,count),ct);
    }
    output.Position=0;
    if(Convert.ToHexStringLower(await SHA256.HashDataAsync(output,ct))!=digest)throw new InvalidDataException("SHA256");
   }
   if(OperatingSystem.IsWindows())File.WriteAllText(temp+":Zone.Identifier","[ZoneTransfer]\r\nZoneId=3\r\n");
   ct.ThrowIfCancellationRequested();File.Move(temp,file,false);
  }finally{File.Delete(temp);}
 }
 sealed class Fixture(byte[] payload,bool redirect):HttpMessageHandler {
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){
   var r=new HttpResponseMessage(redirect?HttpStatusCode.Redirect:HttpStatusCode.OK){Content=new ByteArrayContent(payload)};
   if(redirect)r.Headers.Location=new Uri("https://example.invalid/");
   return Task.FromResult(r);
  }
 }
 static async Task<bool> TransferTests(){
  var path=Directory.CreateTempSubdirectory("FixLAN-verify-").FullName;
  var file=Path.Combine(path,"test.zip");
  try{
   var data=Encoding.UTF8.GetBytes("Test package");
   var hash=Convert.ToHexStringLower(SHA256.HashData(data));
   using var c=new HttpClient(new Fixture(data,false));
   using var redirected=new HttpClient(new Fixture(data,true));
   Online.Set(Service.GitHub);
   try{await Download(redirected,Current,hash,file,CancellationToken.None);return false;}catch(InvalidDataException){}
   try{await Download(c,Current,new string('0',64),file,CancellationToken.None);return false;}catch(InvalidDataException){}
   if(Directory.GetFiles(path).Length!=0)return false;
   await Download(c,Current,hash,file,CancellationToken.None);
   try{await Download(c,Current,hash,file,CancellationToken.None);return false;}catch(IOException){}
   return File.ReadAllBytes(file).SequenceEqual(data)&&Directory.GetFiles(path).Length==1;
  }finally{Online.Set(Service.None);foreach(var f in Directory.GetFiles(path))File.Delete(f);Directory.Delete(path);}
 }
 public static bool Tests(){
  if(!Task.Run(TransferTests).GetAwaiter().GetResult())return false;
  if(Parse(Current)==null||Parse("v2.0.0")<=Parse(Current)||Parse("v2.0.0-beta.10")<=Parse(Current)||Parse("v2.0.0-beta.4")>=Parse(Current)||Parse(Current+"/x")!=null||Trusted(new("https://github.com.example.org/")))return false;
  using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
  var pub=Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
  var hash=new string('a',64);
  var bytes=Encoding.ASCII.GetBytes(hash+"  test.zip\r\n");
  var sig=key.SignData(bytes,HashAlgorithmName.SHA256);
  if(Digest(bytes,sig,"test.zip",pub)!=hash)return false;
  try{Digest(bytes,sig,"test.zip",PublicKey);return false;}catch(InvalidDataException){}
  bytes[0]=(byte)'b';
  try{Digest(bytes,sig,"test.zip",pub);return false;}catch(InvalidDataException){return true;}
 }
}

partial class MainWindow{
 void CheckUpdates(){
  Need(Service.GitHub);
  Run(async ct=>{
   using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
   deadline.CancelAfter(TimeSpan.FromMinutes(4));
   using var c=Updates.Client();
   var update=await Updates.Find(c,deadline.Token);
   if(update==null)return T("noUpdate");
   var (tag,digest)=update.Value;
   var dialog=new Microsoft.Win32.SaveFileDialog{Title=T("update")+" · "+tag,Filter="ZIP|*.zip",FileName=Updates.FileName(tag),OverwritePrompt=true,AddExtension=true};
   if(dialog.ShowDialog(this)!=true)return tag;
   if(File.Exists(dialog.FileName))return T("newPath");
   await Updates.Download(c,tag,digest,dialog.FileName,deadline.Token);
   return tag+" · "+T("verifiedZip");
  });
 }
}
