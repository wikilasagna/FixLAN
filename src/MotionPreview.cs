using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
partial class MainWindow{
 int Preview(Application app){
  p.Light=true;
  var gif=new GifBitmapEncoder();
  var hashes=new HashSet<string>();
  for(int i=0;i<90;i++){
    var pane=new Border{Child=Router(1-Math.Abs(1-i/45d)),Width=320,Height=210,Background=wash,ClipToBounds=true};
    pane.Measure(new Size(320,210));pane.Arrange(new Rect(0,0,320,210));pane.UpdateLayout();
    var bmp=new RenderTargetBitmap(320,210,96,96,PixelFormats.Pbgra32);
    bmp.Render(pane);
    var bytes=new byte[320*210*4];bmp.CopyPixels(bytes,320*4,0);
    hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
    var md=new BitmapMetadata("gif");md.SetQuery("/grctlext/Delay",(ushort)4);
    gif.Frames.Add(BitmapFrame.Create(bmp,null,md,null));
  }
    using var memory=new MemoryStream();gif.Save(memory);
    var raw=memory.ToArray();int offset=13+((raw[10]&128)==0?0:3*(2<<(raw[10]&7)));
    using(var file=File.Create("Router.gif")){
     file.Write(raw,0,offset);
     file.Write(new byte[]{33,255,11});file.Write("NETSCAPE2.0"u8);file.Write(new byte[]{3,1,0,0,0});
     file.Write(raw,offset,raw.Length-offset);
    }
    File.WriteAllText("frames.txt",$"{hashes.Count} / {gif.Frames.Count}");
    return hashes.Count>35?0:7;
 }
}
