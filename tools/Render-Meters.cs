using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace DiskPulse {
 // Synthetic high-DPI marketing artwork, using the actual widget renderer.
 internal static class PreviewRender {
  [STAThread] public static int Main(string[] args) {
   if(args.Length!=1||!Directory.Exists(args[0]))return 2;
   Application.EnableVisualStyles();
   for(int n=1;n<=4;n++){
    var size=Chip.Desired(n,2,96);
    var data=Enumerable.Range(0,n).Select(i=>new DriveCell{
      Root=((char)('C'+i)).ToString()+":\\",
      Value=new Sample{Free=(long)(12.4+34.2*i)*Core.GiB,Total=512*Core.GiB}
    }).ToList();
    using(var image=new Bitmap(size.Width,size.Height))
    using(var g=Graphics.FromImage(image)){
      g.Clear(Style.Panel);
      Chip.DrawMeter(g,size,2,data,10);
      image.Save(Path.Combine(args[0],"meter-"+n+".png"),System.Drawing.Imaging.ImageFormat.Png);
    }
   }
   return 0;
  }
 }
}