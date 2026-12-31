using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// No plaintext fallback for reads. Only the one-way migration imports old files.
static class Vault {
 const string Header="FixLAN-DPAPI-1:";
 const string GuidPart=@"[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}";
 static readonly Regex Known=new(
  @"\A(?:profile|history|(?:dns|tune|comparison)-(?:\{"+GuidPart+@"\}|"+GuidPart+@"))\.json(?:\.(?:archived|cancelled|\d{1,20}|[a-f0-9]{32}\.tmp|tmp))?(?:\.sealed)?\z",
  RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 static void CheckPath(string file){
  for(var d=Directory.GetParent(file);d!=null;d=d.Parent)
   if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("FixLAN: linked folder");
  if(File.Exists(file)&&(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException("FixLAN: linked file");
 }
 static string[] Files(string dir){
  CheckPath(Path.Combine(dir,"profile.json"));
  if(!Directory.Exists(dir))return [];
  var files=Directory.GetFiles(dir).Where(x=>Known.IsMatch(Path.GetFileName(x))).ToArray();
  foreach(var file in files)CheckPath(file);
  return files;
 }
 static string Decode(string text){
  if(!text.StartsWith(Header,StringComparison.Ordinal))throw new InvalidDataException("Invalid FixLAN data");
  try{
   var data=Convert.FromBase64String(text[Header.Length..]);
   return Encoding.UTF8.GetString(ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser));
  }catch(Exception e)when(e is CryptographicException or FormatException){
   throw new IOException("FixLAN: DPAPI",e);
  }
 }
 public static string Read(string file){
  CheckPath(file);
  return Decode(File.ReadAllText(file));
 }
 public static void Write(string file,string value){
  CheckPath(file);
  var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser);
  var tmp=file+".sealed";
  CheckPath(tmp);
  if(File.Exists(tmp))File.Delete(tmp);
  using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   stream.Write(Encoding.ASCII.GetBytes(Header+Convert.ToBase64String(data)));
   stream.Flush(true);
  }
  try{
   if(Read(tmp)!=value)throw new IOException("FixLAN: DPAPI verification");
   File.Move(tmp,file,true);
  }finally{File.Delete(tmp);}
 }
 public static void Migrate(string dir){
  var files=Files(dir);
  foreach(var file in files.Where(x=>x.EndsWith(".sealed",StringComparison.OrdinalIgnoreCase))){
   // An interrupted write never replaces an existing primary file.
   var dest=file[..^7];
   if(File.Exists(dest))File.Delete(file);
   else{
    try{Read(file);File.Move(file,dest);}
    catch(IOException){/* A partial encrypted temp file is not a usable backup. */}
   }
  }
  foreach(var file in Files(dir)){
   if(file.EndsWith(".sealed",StringComparison.OrdinalIgnoreCase))continue;
   var text=File.ReadAllText(file);
   if(text.StartsWith(Header,StringComparison.Ordinal))continue;
   var time=File.GetLastWriteTimeUtc(file);
   Write(file,text);
   File.SetLastWriteTimeUtc(file,time);
  }
 }
 public static void Clear(string dir){
  foreach(var file in Files(dir).OrderBy(f=>Path.GetFileName(f).StartsWith("tune-")||Path.GetFileName(f).StartsWith("dns-")))File.Delete(file);
  if(Files(dir).Length!=0)throw new IOException("FixLAN: files remain");
 }
 public static bool Tests(){
  var dir=Directory.CreateTempSubdirectory("FixLAN-check-").FullName;
  var key=Guid.NewGuid();
  var other=Path.Combine(dir,"other.json");
  var sample=JsonSerializer.Serialize(new{LocalOnly=false,Provider="privacy-test-1234"});
  string[] names=["profile.json","history.json.tmp","history.json","dns-{"+key+"}.json","comparison-"+key+".json.cancelled","comparison-"+key+".json.archived","tune-"+key+".json.638123456789012345","tune-"+key+".json."+Guid.NewGuid().ToString("N")+".tmp"];
  try{
   foreach(var name in names)File.WriteAllText(Path.Combine(dir,name),sample);
   File.WriteAllText(other,sample);
   Migrate(dir);Migrate(dir);
   if(Files(dir).Length!=names.Length||Files(dir).Any(f=>Read(f)!=sample||File.ReadAllText(f).Contains("privacy-test")))return false;
   var profile=Path.Combine(dir,names[0]);
   if(JsonSerializer.Deserialize<Pref>(Read(profile))?.LocalOnly!=true)return false;
   File.WriteAllText(profile+".sealed","interrupted");
   Migrate(dir);if(Read(profile)!=sample)return false;
   Write(profile,"àβ✓");if(Read(profile)!="àβ✓")return false;
   File.WriteAllText(profile,Header+"invalid");
   try{Read(profile);return false;}catch(IOException){}
   Clear(dir);return Directory.GetFiles(dir).SequenceEqual([other])&&File.ReadAllText(other)==sample;
  }finally{foreach(var f in Directory.GetFiles(dir))File.Delete(f);Directory.Delete(dir);}
 }
}

static class Online {
 static volatile bool enabled;
 public static void Allow(bool consent)=>enabled=consent;
 public static void Require(){if(!enabled)throw new InvalidOperationException("FixLAN · Offline");}
 public static bool Tests(){
  try{Require();return false;}catch(InvalidOperationException){}
  Allow(true);try{Require();}finally{Allow(false);}
  try{Require();return false;}catch(InvalidOperationException){return true;}
 }
}
