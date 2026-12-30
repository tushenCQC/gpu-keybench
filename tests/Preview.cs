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
    static void RepeatSizes(Dashboard d,Snapshot r,Snapshot prior,string dir,string prefix){
        int[][] sizes={new[]{744,968},new[]{1754,1072},new[]{704,534},new[]{1480,560},new[]{800,590},new[]{980,600},new[]{1918,1001},new[]{1032,694}};
        foreach(var size in sizes){
            string file=dir!=null && (size[0]==744||size[0]==1754)?Path.Combine(dir,prefix+"-"+size[0]+".png"):null;
            d.Render(r,prior,false,file,size[0],size[1]);
        }
    }
    [STAThread] public static int Main(string[] args){
        string dir=args[0];Directory.CreateDirectory(dir);
#if CLASSIC
        var r=Engine.Query(false);var past=Engine.History();r.Time="—";
        foreach(bool en in new[]{false,true}){
            var d=new Dashboard(en,true);
            d.Render(r,past,false,Path.Combine(dir,en?"local-en.png":"local-zh.png"));
            d.Render(r,past,true,Path.Combine(dir,en?"past-en.png":"past-zh.png"));
            RepeatSizes(d,r,past,dir,en?"local-en":"local-zh");
        }
#else
        var layout=new Dashboard(true,true);
        var a=Fixture(true);
        a.Demo=false;a.Device="NVIDIA GPU · Example";a.SM=48;a.Cores=6144;a.Tensor="faster";
        a.Time="DEMO";a.Default8=110;a.Device="NVIDIA GeForce RTX · DEMO";
        layout.Render(a,null,false,Path.Combine(dir,"compare-en.png"));
        RepeatSizes(layout,a,null,null,"demo-en");
        RepeatSizes(new Dashboard(false,true),a,null,null,"demo-zh");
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
