using System;
using System.IO;
namespace Keybench {
 public static class Preview {
    static Snapshot Fixture(bool current){
        var s=new Snapshot{Device="NVIDIA GeForce RTX · Demo",Demo=true,Memory=16384,SM=current?36:34,Cores=current?4608:4352,
          Power=current?170:160,Temp=43,Watts=18.2,Tensor="boot",Time="12:00:00",HasReference=true,Optimized=current,Default8=110.0};
        s.Stock=new double?[]{42,43,84,21,11};
        s.Lower=new double?[]{63,67,112,32,11.5};
        s.Higher=new double?[]{66,65.5,125,35,12};
        s.Current=current?s.Higher:s.Lower;
        return s;
    }
    [STAThread] public static int Main(string[] args){
        string dir=args[0];Directory.CreateDirectory(dir);
#if CLASSIC
        var r=Engine.Query(false);var past=Engine.History();
        foreach(bool en in new[]{false,true}){
            var d=new Dashboard(en,true);
            d.Render(r,past,false,Path.Combine(dir,en?"local-en.png":"local-zh.png"));
            d.Render(r,past,true,Path.Combine(dir,en?"past-en.png":"past-zh.png"));
        }
#else
        var layout=new Dashboard(true,true);
        var a=Fixture(true);
        a.Demo=false;a.Device="NVIDIA GPU · Example";a.SM=48;a.Cores=6144;a.Tensor="faster";
        a.Time="DEMO";a.Default8=110;a.Device="NVIDIA GeForce RTX · DEMO";
        layout.Render(a,null,false,Path.Combine(dir,"compare-en.png"));
        var b=Fixture(false);b.Demo=false;b.SM=48;b.Cores=6144;b.Device=a.Device;b.Time="DEMO";b.Tensor="unknown";b.HasReference=false;
        b.Stock=new double?[5];b.Default8=112;
        new Dashboard(false,true).Render(b,null,false,Path.Combine(dir,"baseline-zh.png"));
        b.Time=null;b.Current=new double?[5];b.Default8=null;
        layout.Render(b,null,false,Path.Combine(dir,"idle-en.png"));
#endif
        return 0;
    }
 }
}
