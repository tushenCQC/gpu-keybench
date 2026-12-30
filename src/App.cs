using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Windows.Interop;
using Path=System.IO.Path;

namespace Keybench {
 sealed class Dashboard {
    const int W=1032,H=694;
    const string Ink="#EAF1FA", Muted="#9CAEC5",Soft="#BED0E3",Teal="#52E6C3",Blue="#9AC1FF",Line="#283B51",Base="#0D1624";
    readonly Window win;
    readonly Canvas cv=new Canvas{Width=W,Height=H,SnapsToDevicePixels=true,UseLayoutRounding=true};
    readonly BitmapImage key;
    bool en,busy,archive;
    string error;
    Snapshot now,history;
    string L(string zh,string english){return en?english:zh;}
    static Brush B(string s){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(s);b.Freeze();return b;}
    static void Tag(FrameworkElement c,string id){if(!String.IsNullOrEmpty(id))AutomationProperties.SetAutomationId(c,id);}
    void Put(FrameworkElement e,double x,double y,double w,double h){e.Width=w;e.Height=h;Canvas.SetLeft(e,x);Canvas.SetTop(e,y);cv.Children.Add(e);}
    Border Box(double x,double y,double w,double h,string color,int r=0,string stroke=null){
        var b=new Border{CornerRadius=new CornerRadius(r),Background=B(color)};
        if(stroke!=null){b.BorderThickness=new Thickness(1);b.BorderBrush=B(stroke);}
        Put(b,x,y,w,h);return b;
    }
    TextBlock Text(string value,int x,int y,int w,int size=14,string color=Ink,bool bold=false,string align="left",string id="",string tip=null){
        var t=new TextBlock{Text=value,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
          FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),TextTrimming=TextTrimming.CharacterEllipsis,
          TextAlignment=align=="right"?TextAlignment.Right:align=="center"?TextAlignment.Center:TextAlignment.Left};
        if(tip!=null)t.ToolTip=tip;
        Tag(t,id); Put(t,x,y,w,size*1.65+1); return t;
    }
    Button Btn(string label,string id,int x,int y,int w,int h,Action click,bool primary=false,bool enabled=true){
        var b=new Button{Content=label,FontSize=14,Background=B(primary?Teal:"#21334A"),Foreground=B(primary?"#09272B":Ink),
           FontWeight=FontWeights.SemiBold,FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),Cursor=Cursors.Hand,
           IsEnabled=enabled,Opacity=enabled?1:0.48};
        b.Template=(ControlTemplate)XamlReader.Parse(
          "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>"+
          "<Border Name='face' Background='{TemplateBinding Background}' CornerRadius='7'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>"+
          "<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' TargetName='face' Value='0.82'/></Trigger>"+
          "<Trigger Property='IsPressed' Value='True'><Setter Property='Opacity' TargetName='face' Value='0.65'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        b.Click+=delegate{click();}; Tag(b,id);Put(b,x,y,w,h);return b;
    }
    string F(double? d){return d.HasValue?d.Value.ToString("0.00",Engine.Inv):"—";}
    string P(double? d){return d.HasValue?d.Value.ToString("+0.00;-0.00;0.00",Engine.Inv)+"%":"—";}
    string Color(double? d){return d<0?"#FF997F":d>0?Teal:Muted;}
    string Stamp(Snapshot s){
        if(s==null||String.IsNullOrEmpty(s.Time))return L("等待短测","No run yet");
        return s.Time.Length>=19?s.Time.Substring(11,8):s.Time;
    }
    void Icon(string type,int x,int y,string color){
        var path=new System.Windows.Shapes.Path{Stroke=B(color),StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        string s=type=="chip"?"M5,5H19V19H5Z M9,9H15V15H9Z M8,2V5 M12,2V5 M16,2V5 M8,19V22 M12,19V22 M16,19V22 M2,8H5 M2,12H5 M2,16H5 M19,8H22 M19,12H22 M19,16H22":
                 type=="bolt"?"M14,2L4,14H11L10,22L20,10H13Z":"M12,2L21,7V17L12,22L3,17V7Z M3,7L12,12L21,7 M12,12V22 M8,4L17,9";
        path.Data=Geometry.Parse(s);Put(path,x,y,25,25);
    }
    void Metric(int index,string label,string value,string foot,string icon,string color,string id){
        int x=26+331*index;
        Box(x,123,318,117,"#162539",12,Line);
        Box(x+17,139,34,34,index==1?"#263D5E":"#173C40",8);
        Icon(icon,x+22,144,color);
        Text(label,x+64,145,237,15,Soft,true);
        Text(value,x+18,174,288,23,color,true,"left",id);
        Text(foot,x+18,209,288,13,Muted,false,"left",id+"Hint");
    }
    string Err(){
        switch(error){
            case "busy":return L("显卡忙或温度过高，请稍后再测。","GPU is busy or warm. Try again when idle.");
            case "python":return L("请先选择装有 CUDA 版 PyTorch 的 Python。","Select Python with a CUDA-enabled PyTorch build.");
            case "driver":return L("未读到 NVIDIA 驱动。","NVIDIA driver unavailable.");
            case "multiple":return L("当前版本仅支持单张 NVIDIA 显卡。","This version supports one NVIDIA GPU.");
            case "drift":return L("环境或检测组件已改变，请重新核对。","Hardware or benchmark components have changed.");
            case "accuracy":return L("精度校验失败，未保存此次结果。","Accuracy check failed. Run discarded.");
            case "timeout":return L("测试超时，请确认显卡空闲后再试。","Timed out. Check GPU activity before retrying.");
            case "reference":return L("未找到匹配的对照记录。","No compatible reference found.");
            default:return L("检测失败，请检查驱动及 Python 环境。","Check the NVIDIA driver and Python environment.");
        }
    }
    public Dashboard(bool english,bool offline){
        en=english;
        key=new BitmapImage();
        using(var io=Assembly.GetExecutingAssembly().GetManifestResourceStream("key.png")){
            key.BeginInit();key.CacheOption=BitmapCacheOption.OnLoad;key.StreamSource=io;key.EndInit();key.Freeze();
        }
        TextOptions.SetTextFormattingMode(cv,TextFormattingMode.Display);
        if(offline)return;
        var area=SystemParameters.WorkArea;
        double f=Math.Min(1,Math.Min((area.Width-40)/(W+16.0),(area.Height-42)/(H+40.0)));
        win=new Window{Icon=key,WindowStartupLocation=WindowStartupLocation.CenterScreen,Width=W*f+16,Height=H*f+40,
             Background=B(Base),MinWidth=Math.Min(760,W*f),MinHeight=Math.Min(520,H*f),
             Content=new Viewbox{Stretch=Stretch.Uniform,Child=cv}};
        win.KeyDown+=delegate(object o,KeyEventArgs e){
            if(e.IsRepeat||Keyboard.Modifiers!=ModifierKeys.None)return;
            if(e.Key==Key.F5)Refresh(false);
            if(e.Key==Key.T)Refresh(true);
            if(e.Key==Key.Escape)win.Close();
        };
        win.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){if(busy)e.Cancel=true;};
        win.Loaded+=delegate{Refresh(false);};
        Paint();
    }
    void Language(){
        en=!en;
        try{Engine.Save("language.txt",en?"en":"zh");}catch{}
        Paint();
    }
    void Reference(){
        if(Engine.IsClassic){archive=!archive;Paint();return;}
        if(now==null||!now.Current[0].HasValue)return;
        if(MessageBox.Show(win,L("将本次结果设为本机对照？这会替换已保存的对照值。","Use this result as your reference? This replaces the previous reference."),
            "GPU Keybench",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){
            try{Engine.SetReference(now);Refresh(false);}catch{error="reference";Paint();}
        }
    }
    void SelectPython(){
        var d=new Microsoft.Win32.OpenFileDialog{Title=L("选择 PyTorch 环境中的 python.exe","Select python.exe from a PyTorch environment"),Filter="Python|python.exe"};
        if(d.ShowDialog(win)==true && Path.GetFileName(d.FileName).Equals("python.exe",StringComparison.OrdinalIgnoreCase)){
            try{Engine.Save("python.txt",d.FileName);error=null;}catch{error="python";}Paint();
        }
    }
    async void Refresh(bool test){
        if(busy)return;
        archive=false;error=null;busy=true;Paint();
        try{
            var data=await Task.Run(()=>Engine.Query(test));
            now=data;
            if(Engine.IsClassic && history==null){
                try{history=await Task.Run(()=>Engine.History());}catch{}
            }
        }catch(Exception e){error=Engine.Reason(e);if(!test)now=null;}
        finally{busy=false;Paint();}
    }
    void Paint(){
        if(win!=null)win.Title=L("显卡解锁检查  ·  GPU Keybench","GPU Keybench  ·  GPU performance");
        cv.Children.Clear();cv.Background=B(Base);
        Box(0,0,W,78,"#111F32");Box(0,77,W,1,Line);
        Put(new Image{Source=key},25,14,49,49);
        Text("GPU Keybench",87,19,210,23,Ink,true);
        Text(L("显卡解锁检查","GPU PERFORMANCE"),88,49,223,11,Muted,true);
        Btn(en?"中文":"English","Language",636,19,91,39,Language);
        Btn(L("刷新   F5","Refresh   F5"),"Refresh",738,19,111,39,()=>Refresh(false),false,!busy);
        Btn(busy?L("检测中…","Checking…"):L("运行短测   T","Run test   T"),"Test",860,19,146,39,()=>Refresh(true),true,!busy);
        if(busy)Put(new ProgressBar{IsIndeterminate=true,Foreground=B(Teal),BorderThickness=new Thickness(0)},0,76,W,2);
        var gpu=now??new Snapshot();
        var r=archive && history!=null?history:gpu;
        bool staged=Engine.IsClassic||r.Demo||r.Historical;
        string card=gpu.Device??L("正在获取 GPU 信息","Reading GPU information");
        if(error!=null&&gpu.Device==null)card=L("未连接显卡","GPU unavailable");
        Text(card,29,88,492,17,Ink,true,"left","Device");
        string mem=gpu.Memory>0?(Math.Round(gpu.Memory/1024.0)+" GB   ·   "):"";
        Text(gpu.Demo?L("示例数据    /    DEMO","DEMO DATA    /    SIMULATED"):mem+L("驱动 ","Driver ")+(gpu.Driver??"—"),538,90,464,14,gpu.Demo?"#F2CA75":Muted,false,"right","Environment");
        bool confirmed=gpu.Tensor=="boot";
        string state=confirmed?L("启动验证通过","Boot verified"):gpu.Tensor=="faster"?L("检测到加速","Uplift observed"):
            gpu.HasReference?L("有对照记录","Reference set"):L("待验证","Unverified");
        Metric(0,L("Tensor 加速","Tensor acceleration"),state,
              confirmed?L("来自本次 U 盘启动记录","From the current USB boot log"):
              gpu.Tensor=="faster"?L("相对手动基准的性能变化","Relative to your saved reference"):
              L("未确认本次启动状态","Boot state not confirmed"),"cube",confirmed||gpu.Tensor=="faster"?Teal:Soft,"Tensor");
        bool isTi=card.Contains("4060 Ti");
        string cores=gpu.Cores>0?gpu.Cores.ToString("N0",Engine.Inv)+L(" 核"," cores"):"—";
        string extra=isTi&&gpu.SM==36&&gpu.Cores==4608?L("已开核   +256 核  (+5.88%)","Expanded   +256 cores  (+5.88%)"):
              isTi&&gpu.SM==34&&gpu.Cores==4352?L("原厂核心数量","Stock core count"):L("驱动实时读数","Reported by the driver");
        Metric(1,L("CUDA 核心","CUDA cores"),cores+"   /   "+(gpu.SM>0?gpu.SM+" SM":"—"),extra,"chip",Blue,"Cores");
        Metric(2,L("功耗上限","Power limit"),gpu.Power.HasValue?gpu.Power.Value.ToString("0.#",Engine.Inv)+" W":"—",
             L("当前 ","Now ")+(gpu.Watts.HasValue?gpu.Watts.Value.ToString("0.0",Engine.Inv)+" W":"—")+"     ·     "+(gpu.Temp.HasValue?gpu.Temp.Value.ToString("0",Engine.Inv)+" °C":"—"),"bolt",Teal,"Power");
        Box(26,257,980,366,"#142235",12,Line);
        Text(archive?L("历史对照","Previous results"):L("算力对比","Throughput"),46,273,186,19,Ink,true);
        Text((archive?"165 W":Stamp(r))+"     /     TFLOPS",232,278,326,14,Muted,false,"left","Time");
        if(staged){
            Btn(archive?L("返回本次实测","Back to latest"):L("165 W 历史","165 W history"),"History",826,270,162,34,Reference,false,!busy&&history!=null);
        }else{
            Btn(L("选择 Python","Select Python"),"Python",666,270,145,34,SelectPython,false,!busy);
            Btn(L("设为基准","Set reference"),"Reference",823,270,165,34,Reference,false,!busy&&gpu.Current[0].HasValue);
        }
        Table(r,staged);
        string foot=error!=null?Err():busy?L("正在检测，请稍候…","Checking GPU. Please wait…"):
            archive?L("165 W 历史记录，默认算法。","Historical 165 W results with default algorithms."):
            r.Optimized?L("FP8 增幅包含 cuBLASLt 算法优化。","FP8 gains include cuBLASLt algorithm selection."):
            L("FP8 采用默认算法，缺失的成绩以横线表示。","Default FP8 where available. A dash indicates missing data.");
        Text(foot,46,585,890,14,error!=null?"#FFAF8A":r.Optimized?Teal:Muted,false,"left","Note");
        Text(staged?L("各阶段对比前一列，总提升与原厂对比，包含功耗和频率差异。","Each stage vs the previous one. Total vs stock includes power and clock changes."):
            L("总提升与保存的基准对比。按 T 运行短测。","Total gain compares against your saved reference. Press T to benchmark."),30,642,790,13,Muted);
        Text("v"+Engine.Version+"     /     MCP",822,642,177,13,Muted,true,"right");
    }

    void Table(Snapshot r,bool staged){
        int sy=316;
        Box(43,sy,946,41,"#1D3047",6);
        int[] x=staged?new[]{43,146,280,511,741}:new[]{43,172,351,549,741};
        string[] titles=staged?
            new[]{L("运算","Mode"),L("原厂 · 165 W","Stock · 165 W"),r.SM==34?L("本次 · 34 SM","34 SM · Current"):L("解锁 · 34 SM","34 SM · Tensor"),
             !archive&&r.SM==36?L("本次开核 · 36 SM","36 SM · Current"):L("开核 · 36 SM","36 SM · Expanded"),L("总提升","Total gain")}:
            new[]{L("运算","Mode"),L("基准","Reference"),L("本次默认","Default"),L("最终成绩","Final"),L("总提升","Total gain")};
        int live=staged&&r.SM==34?2:3;
        Box(x[live],sy,x[live+1]-x[live],259,"#1A3350",6);
        Box(x[4],sy,989-x[4],259,"#12383C",6);
        for(int j=0;j<5;j++)Text(titles[j],x[j]+2,sy+10,(j==4?989:x[j+1])-x[j]-4,14,j==4?Teal:j==live?Blue:Soft,true,"center","Head"+j);
        for(int i=0;i<5;i++){
            int y=sy+40+44*i;
            Box(43,y,946,1,Line);
            string id=r.Names[i];
            string tooltip=i==2&&r.Optimized?
               L("FP8 默认值 ","FP8 default ")+F(r.Default8)+L("，算法增幅 "," / algorithm gain ")+P(Snapshot.Gain(r.Current[i],r.Default8))+" · E4M3 / FP32":null;
            Text(id,x[0],y+10,x[1]-x[0],16,Ink,true,"center","Mode"+i,tooltip);
            Text(F(r.Stock[i]),x[1],y+9,x[2]-x[1],17,Soft,false,"center",id+"Stock");
            if(staged){
                for(int j=2;j<=3;j++){
                    var v=j==2?r.Lower[i]:r.Higher[i];
                    var gain=Snapshot.Gain(v,j==2?r.Stock[i]:r.Lower[i]);
                    Text(F(v),x[j]+6,y+9,100,18,j==live?Ink:Soft,j==live,"right",id+(j==2?"Low":"High"),tooltip);
                    Text(P(gain),x[j]+110,y+11,109,15,Color(gain),true,"center",id+(j==2?"UnlockGain":"StageGain"),tooltip);
                }
            }else{
                Text(F(i==2?r.Default8:r.Current[i]),x[2],y+9,x[3]-x[2],17,Soft,false,"center",id+"Default");
                Text(F(r.Current[i]),x[3],y+9,x[4]-x[3],18,Ink,true,"center",id+"High",tooltip);
            }
            var change=Snapshot.Gain(r.Current[i],r.Stock[i]);
            var desc=change.HasValue?F(r.Current[i])+" / "+F(r.Stock[i])+" − 1":null;
            Box(762,y+20,93,6,"#275055",3);
            if(change.HasValue)Box(762,y+20,93*Math.Min(1,Math.Abs(change.Value)/100),6,Color(change),3);
            Text(P(change),857,y+8,122,18,Color(change),true,"center",id+"Total",desc);
        }
        Box(43,575,946,1,Line);
    }
    public void Render(Snapshot initial,Snapshot prior,bool showPrior,string file){
        now=initial;history=prior;archive=showPrior;Paint();
        cv.Measure(new Size(W,H));cv.Arrange(new Rect(0,0,W,H));cv.UpdateLayout();
        foreach(var t in cv.Children.OfType<TextBlock>()){
            var probe=new TextBlock{Text=t.Text,FontFamily=t.FontFamily,FontSize=t.FontSize,FontWeight=t.FontWeight};
            TextOptions.SetTextFormattingMode(probe,TextFormattingMode.Display);
            probe.Measure(new Size(3000,400));
            if(probe.DesiredSize.Width>t.Width+1 || probe.DesiredSize.Height>t.Height+1)
               throw new Exception("Label clipped: "+t.Text);
        }
        var bmp=new RenderTargetBitmap(W*2,H*2,192,192,PixelFormats.Pbgra32);bmp.Render(cv);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(file))enc.Save(f);
    }
    void Show(EventWaitHandle again){
        var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        t.Tick+=delegate{
            if(again.WaitOne(0)){
                if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
                win.Activate();Refresh(false);
            }
        };
        t.Start();win.ShowDialog();t.Stop();
    }
    [STAThread] static int Main(){
        bool first;
        using(var again=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\GPUKeybench_v1",out first)){
            if(!first){again.Set();return 0;}
            try{
                string lang=Engine.Load("language.txt");
                bool english=lang!=null?lang.Trim()=="en":(!Engine.IsClassic&&CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh");
                var ui=new Dashboard(english,false);ui.Show(again);return 0;
            }catch(Exception e){MessageBox.Show("GPU Keybench · "+Engine.Reason(e),"GPU Keybench");return 1;}
        }
    }
 }
}
