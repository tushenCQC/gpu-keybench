using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Reflection;

[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyProduct("GPU Keybench")]
[assembly:AssemblyCompany("GPU Keybench contributors")]

[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace Keybench {
 public class Snapshot {
    public string Device,Driver,Tensor="unknown",Time,Error,Runtime;
    public int SM,Cores,Memory;
    public double? Power,Watts,Temp,Default8;
    public bool Optimized,Demo,Historical,HasReference;
    public double?[] Stock=new double?[5], Lower=new double?[5], Higher=new double?[5], Current=new double?[5];
    public string[] Names=new[]{"FP16","BF16","FP8","TF32","FP32"};
    public static double? Gain(double? value,double? basis){
        if(!value.HasValue || !basis.HasValue || basis.Value<=0 || value.Value<=0)return null;
        return (value.Value/basis.Value-1)*100;
    }
    public object Result(){
        var values=new List<object>();
        for(int i=0;i<5;i++) values.Add(new {precision=Names[i], baseline=Stock[i],sm34=Lower[i],sm36=Higher[i],current=Current[i],
            total_percent=Gain(Current[i],Stock[i]),stage_percent=Gain(Higher[i],Lower[i]),uses_cublaslt_selection=i==2 && Optimized});
        return new {device=Device,driver=Driver,sm=SM,cores=Cores,power_limit_w=Power,tensor_evidence=Tensor,
          sample_time=Time,unit="TFLOPS",fp8_default=Default8,rows=values,error=Error};
    }
 }
 public static partial class Engine {
    public const string Version="1.0.0";
    public static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    public static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
    public static readonly string Store=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GPUKeybench");
    public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=262144,RecursionLimit=24};}
    public static string Run(string exe,string args,int timeout){
        var cfg=new ProcessStartInfo(exe,args){WorkingDirectory=Home,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
        cfg.EnvironmentVariables.Remove("PSModulePath");
        using(var p=Process.Start(cfg)){
            var std=p.StandardOutput.ReadToEndAsync();
            var err=p.StandardError.ReadToEndAsync();
            if(!p.WaitForExit(timeout)) {try{p.Kill();}catch{} throw new InvalidOperationException("timeout");}
            if(!std.Wait(5000) || !err.Wait(5000))throw new InvalidOperationException("timeout");
            if(p.ExitCode!=0)throw new InvalidOperationException(p.ExitCode==21?"busy":p.ExitCode==22?"python":p.ExitCode==23?"accuracy":"runtime");
            return std.Result.Trim();
        }
    }
    public static void Save(string filename,string text){
        Directory.CreateDirectory(Store);
        string path=Path.Combine(Store,filename), tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(tmp,text,new UTF8Encoding(false));
        if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
    }
    public static string Load(string filename){
        var file=new FileInfo(Path.Combine(Store,filename));
        if(!file.Exists||file.Length>131072)return null;
        return File.ReadAllText(file.FullName,Encoding.UTF8);
    }
    static string Smi(string args){
        string exe=Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
        if(!File.Exists(exe))throw new InvalidOperationException("driver");
        return Run(exe,args+" --format=csv,noheader,nounits",8000);
    }
    static double? Value(string text){
        double x;
        return double.TryParse(text,NumberStyles.Float,Inv,out x) && !double.IsNaN(x) && !double.IsInfinity(x) ? (double?)x : null;
    }
    [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlInit_v2();
    [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlShutdown();
    [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetHandleByPciBusId_v2(string bus,out IntPtr h);
    [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetNumGpuCores(IntPtr h,out uint cores);
    [DllImport("nvcuda.dll",CallingConvention=CallingConvention.Cdecl)] static extern int cuInit(uint flags);
    [DllImport("nvcuda.dll",CallingConvention=CallingConvention.Cdecl)] static extern int cuDeviceGetByPCIBusId(out int device,string bus);
    [DllImport("nvcuda.dll",CallingConvention=CallingConvention.Cdecl)] static extern int cuDeviceGetAttribute(out int value,int attr,int device);
    public static Snapshot Status(){
        string text=Smi("--query-gpu=name,driver_version,pci.bus_id,power.limit,enforced.power.limit,power.draw,temperature.gpu,memory.total");
        if(text.Contains("\n"))throw new InvalidOperationException("multiple");
        var v=text.Split(',').Select(x=>x.Trim()).ToArray();
        if(v.Length!=8)throw new InvalidOperationException("driver");
        var s=new Snapshot{Device=v[0],Driver=v[1],Power=Value(v[4])??Value(v[3]),Watts=Value(v[5]),Temp=Value(v[6]),Memory=(int)(Value(v[7])??0)};
        try{
            if(nvmlInit_v2()==0){
                try{IntPtr h;uint n;
                    if(nvmlDeviceGetHandleByPciBusId_v2(v[2],out h)==0 && nvmlDeviceGetNumGpuCores(h,out n)==0)s.Cores=(int)n;
                }finally{nvmlShutdown();}
            }
            int dev,sm;
            if(cuInit(0)==0 && cuDeviceGetByPCIBusId(out dev,v[2].Substring(v[2].Length-12))==0 &&
                cuDeviceGetAttribute(out sm,16,dev)==0)s.SM=sm;
        }catch{}
        if(BootEvidence(v[2]))s.Tensor="boot";
        return s;
    }

    // Inspect a matching, bounded boot record as text only. It cannot select files or commands.
    // A successful handoff is not a claim about the current instruction throughput.
    static bool BootEvidence(string pci){
        try{
            if(string.IsNullOrEmpty(pci)||pci.Length<12)return false;
            string address=pci.Substring(pci.Length-12).ToLowerInvariant();
            DateTime current=Boot().ToUniversalTime(),prior=DateTime.MinValue;
            var q=new System.Diagnostics.Eventing.Reader.EventLogQuery("System",
                System.Diagnostics.Eventing.Reader.PathType.LogName,
                "*[System[Provider[@Name='Microsoft-Windows-Kernel-General'] and EventID=12]]");
            q.ReverseDirection=true;
            using(var el=new System.Diagnostics.Eventing.Reader.EventLogReader(q)){
                for(int i=0;i<5;i++)using(var evt=el.ReadEvent()){
                    if(evt==null)break;
                    if(evt.TimeCreated.HasValue && evt.TimeCreated.Value.ToUniversalTime()<current.AddSeconds(-2)){
                        prior=evt.TimeCreated.Value.ToUniversalTime();break;
                    }
                }
            }
            if(prior==DateTime.MinValue)return false;
            foreach(var disk in DriveInfo.GetDrives()){
                if(disk.DriveType!=DriveType.Removable && disk.DriveType!=DriveType.Fixed)continue;
                if(!disk.IsReady||disk.DriveFormat!="FAT32"||disk.VolumeLabel!="NVUNLOCK")continue;
                var f=new FileInfo(Path.Combine(disk.RootDirectory.FullName,"loader.log"));
                if(!f.Exists || (f.Attributes&FileAttributes.ReparsePoint)!=0 || f.Length>524288 ||
                   f.LastWriteTimeUtc<current.AddMinutes(-5) || f.LastWriteTimeUtc>current.AddSeconds(2) ||
                   f.LastWriteTimeUtc<=prior.AddSeconds(2))continue;
                string data;
                using(var file=f.Open(FileMode.Open,FileAccess.Read,FileShare.Read)){
                    if(file.Length>524288)continue;
                    using(var reader=new StreamReader(file,Encoding.UTF8))data=reader.ReadToEnd();
                }
                return ValidBootLog(data,address);
            }
        }catch{}
        return false;
    }
    internal static bool ValidBootLog(string data,string address){
        if(String.IsNullOrWhiteSpace(data) || data.Length>524288 || String.IsNullOrWhiteSpace(address))return false;
        var lines=data.TrimEnd().Replace("\r\n","\n").Split('\n').Select(s=>
            System.Text.RegularExpressions.Regex.Replace(s,@"^\[ *\d+ms\] INFO : ","")).ToArray();
        if(lines.Length<13 || lines.Any(s=>s.Contains("] ERROR ")||s.Contains("] FATAL ")))return false;
        string[] keys={"loader::logging: log file ","loader: TX: ===== target ","loader::tx: TX: execution ",
            "loader::tx: POST-FLR: ","loader::tx_booter: POST-GOP: unlock ","loader::tx: FINAL: ",
            "loader: SELECTOR RESULT:","loader::tx: HANDOFF-OUT:","loader: TX: multi-GPU pass ",
            "loader::chainload: CHAIN: LoadImage","loader::chainload: CHAIN-BOUNDARY: LoadImage ",
            "loader::chainload: CHAIN-BOUNDARY: StartImage "};
        int[] hits=keys.Select(k=>Array.FindIndex(lines,s=>s.StartsWith(k,StringComparison.Ordinal))).ToArray();
        for(int n=0;n<keys.Length;n++){
            if(hits[n]<0 || (n>0 && hits[n]<=hits[n-1]) ||
               Array.FindLastIndex(lines,s=>s.StartsWith(keys[n],StringComparison.Ordinal))!=hits[n])return false;
        }
        int last=lines.Length-1;
        return lines[hits[0]].EndsWith(" opened on boot volume",StringComparison.Ordinal)
            && System.Text.RegularExpressions.Regex.IsMatch(lines[hits[1]],@"^loader: TX: ===== target 1/1: 10de:[0-9a-fA-F]{4} @ "+
                System.Text.RegularExpressions.Regex.Escape(address)+" =====$")
            && lines[hits[2]]=="loader::tx: TX: execution verified"
            && lines[hits[3]].StartsWith("loader::tx: POST-FLR: verified ",StringComparison.Ordinal)
            && lines[hits[4]].StartsWith("loader::tx_booter: POST-GOP: unlock intact ",StringComparison.Ordinal)
            && lines[hits[5]].StartsWith("loader::tx: FINAL: transaction complete, all DMA released",StringComparison.Ordinal)
            && lines[hits[6]]=="loader: SELECTOR RESULT: transaction complete"
            && lines[hits[7]].EndsWith(" ga/ada:ss0_unlock=true ss1_unlock=true plm_open=true",StringComparison.Ordinal)
            && lines[hits[8]].StartsWith("loader: TX: multi-GPU pass complete (1 target(s): 1 attempted, 0 skipped",StringComparison.Ordinal)
            && lines[last-3].StartsWith("loader::chainload: CHAIN-BOOT: firmware resolve: ",StringComparison.Ordinal)
            && lines[last-3].Contains(@" -> '\EFI\Microsoft\Boot\bootmgfw.efi' ")
            && lines[last-2]=="loader::chainload: CHAIN: LoadImage (FromDevicePath)"
            && lines[last-1]=="loader::chainload: CHAIN-BOUNDARY: LoadImage ok - OS loader image resident"
            && lines[last].StartsWith("loader::chainload: CHAIN-BOUNDARY: StartImage enter - control passes to the OS loader",StringComparison.Ordinal);
    }
    internal static bool Idle(Snapshot s){
        return s.SM>0 && s.Power.HasValue && s.Power>0 && s.Power<3000 && s.Watts.HasValue && s.Watts>=0 &&
            s.Watts<=0.55*s.Power && s.Temp.HasValue && s.Temp>0 && s.Temp<70;
    }
    static void Guard(Snapshot s){
        if(!Idle(s))throw new InvalidOperationException("busy");
        string apps=Smi("--query-compute-apps=process_name").ToLowerInvariant();
        if(new[]{"python","comfy","ffmpeg","blender","ollama","llama","cuda","tela.exe"}.Any(apps.Contains))throw new InvalidOperationException("busy");
    }
    public static string Reason(Exception e){
        return new[]{"driver","multiple","busy","runtime","drift","python","accuracy","timeout","reference"}.Contains(e.Message)?e.Message:"unavailable";
    }
    public static Snapshot Query(bool test){
        using(var gate=new Mutex(false,@"Local\GPUKeybench_Benchmark_v1")){
            bool locked=false;
            try{
                if(test){
                    try{locked=gate.WaitOne(0);}catch(AbandonedMutexException){locked=true;}
                    if(!locked)throw new InvalidOperationException("busy");
                    Guard(Status());
                }
#if CLASSIC
                return Classic.Read(test);
#else
                return Portable(test);
#endif
            }finally{if(locked)gate.ReleaseMutex();}
        }
    }
    public static bool IsClassic{
        get{
#if CLASSIC
            return true;
#else
            return false;
#endif
        }
    }
    public static Snapshot History(){
#if CLASSIC
        return Classic.History();
#else
        return null;
#endif
    }
    static bool Match(Snapshot a,Snapshot b){
        return a!=null && b!=null && a.Device==b.Device && a.Driver==b.Driver && a.Memory==b.Memory;
    }
    static Snapshot FromDisk(string file){
        try{var x=Load(file);if(x!=null)return Json().Deserialize<Snapshot>(x);}catch{}
        return null;
    }
    static DateTime Boot(){
        using(var q=new System.Management.ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem"))
        using(var items=q.Get()){
            foreach(System.Management.ManagementObject row in items)
                using(row)return System.Management.ManagementDateTimeConverter.ToDateTime((string)row["LastBootUpTime"]);
        }
        return DateTime.Now;
    }
    public static void SetReference(Snapshot s){
        if(s==null || !s.Current[0].HasValue || s.Demo || s.Historical || IsClassic)throw new InvalidOperationException("reference");
        Save("reference.json",Json().Serialize(s));
    }
    static Snapshot Portable(bool test){
        Snapshot s=Status();
        if(test){
            string py=Environment.GetEnvironmentVariable("GPU_KEYBENCH_PYTHON");
            if(string.IsNullOrWhiteSpace(py))py=Load("python.txt");
            if(string.IsNullOrWhiteSpace(py))throw new InvalidOperationException("python");
            if(!Path.IsPathRooted(py)||!File.Exists(py)||!Path.GetFileName(py).Equals("python.exe",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("python");
            string data;
            try{data=Run(py,"-X utf8 -I -B \""+Path.Combine(Home,"worker.py")+"\"",70000);}
            catch(System.ComponentModel.Win32Exception){throw new InvalidOperationException("python");}
            var measured=Json().Deserialize<Snapshot>(data);
            var after=Status();
            if(measured.SM!=s.SM || measured.Device!=s.Device || !Match(s,after) || after.SM!=s.SM || after.Power!=s.Power ||
                measured.Current.Length!=5 || !measured.Current.Any(x=>x.HasValue) ||
                measured.Current.Any(x=>x.HasValue && (!(x.Value>0)||double.IsInfinity(x.Value))))throw new InvalidOperationException("drift");
            s.Current=measured.Current;s.Default8=measured.Default8;s.Optimized=measured.Optimized;s.Runtime=measured.Runtime;
            s.Time=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",Inv);
            s.Temp=after.Temp;s.Watts=after.Watts;
            Save("last.json",Json().Serialize(s));
        }else{
            Snapshot prev=FromDisk("last.json");
            DateTime ts;
            if(Match(prev,s) && prev.SM==s.SM && prev.Power==s.Power && prev.Current!=null && prev.Current.Length==5 &&
                 DateTime.TryParseExact(prev.Time,"yyyy-MM-dd HH:mm:ss",Inv,DateTimeStyles.None,out ts) && ts>=Boot() && ts<=DateTime.Now){
                s.Current=prev.Current;s.Default8=prev.Default8;s.Optimized=prev.Optimized;s.Time=prev.Time;s.Runtime=prev.Runtime;
            }
        }
        var reference=FromDisk("reference.json");
        if(Match(reference,s) && reference.Current!=null && reference.Current.Length==5 && (s.Runtime==null || reference.Runtime==s.Runtime)){
            s.Stock=reference.Current;s.HasReference=true;
            if(s.Current[0].HasValue && s.Stock[0].HasValue && s.Current[1].HasValue && s.Stock[1].HasValue && s.Current[4].HasValue && s.Stock[4].HasValue &&
               s.Power==reference.Power && s.SM==reference.SM){
                var control=s.Current[4]/s.Stock[4];
                if(s.Tensor!="boot" && control>0.8 && control<1.2 && s.Current[0]/s.Stock[0]>=1.25 && s.Current[1]/s.Stock[1]>=1.25)s.Tensor="faster";
            }
        }
        return s;
    }
 }
}
