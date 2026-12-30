// Optional adapter for a pre-existing private installation. The public build never executes local scripts.
#if CLASSIC
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Keybench {
 static class Classic {
    static string Ps { get {return Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");} }
    static string PathTo(string leaf){return Path.Combine(Engine.Home,leaf);}
    static void Verify(){
        foreach(var pair in ClassicHashes.Pins){
            using(var sha=SHA256.Create()){
                var actual=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(PathTo(pair.Key)))).Replace("-","");
                if(actual!=pair.Value)throw new InvalidOperationException("drift");
            }
        }
    }
    static object Get(object obj,string key){var a=obj as Dictionary<string,object>;return a!=null&&a.ContainsKey(key)?a[key]:null;}
    static string S(object obj,string name){return Convert.ToString(Get(obj,name),Engine.Inv);}
    static double? D(object obj,string name){var v=Get(obj,name);return v==null?(double?)null:Convert.ToDouble(v,Engine.Inv);}
    static object Row(object obj,int i,string name){
        var rows=Get(obj,"Rows") as object[];
        if(rows==null||rows.Length!=5||S(rows[i],"Name")!=name)return null;
        return rows[i];
    }
    public static Snapshot Read(bool test){
        Verify();
        var raw=Engine.Run(Ps,"-NoProfile -NonInteractive -File \""+PathTo("PanelData.ps1")+"\""+(test?" -RunTest":""),90000);
        object state=Engine.Json().DeserializeObject(raw);
        object g=Get(state,"GPU"),latest=Get(state,"Latest"),pair=Get(state,"ShortPair"),total=Get(state,"Totals");
        if(test && (!true.Equals(Get(state,"Benchmark")) || latest==null))throw new InvalidOperationException(S(state,"Notice").Contains("空闲")?"busy":"runtime");
        if(g==null)throw new InvalidOperationException("driver");
        var r=new Snapshot{Device=S(g,"device"),SM=(int)(D(g,"sm")??0),Cores=(int)(D(g,"cores")??0),
          Driver=S(g,"driver"),Power=D(g,"enforced"),Watts=D(g,"draw"),Temp=D(g,"temp"),Memory=16384,
          Tensor=S(state,"EFI")=="Verified"?"boot":"unknown",Time=S(latest,"Time"),Optimized=true.Equals(Get(latest,"Optimized"))};
        if(latest!=null && r.SM==D(latest,"SM") && r.Power==D(latest,"Power")){
            r.Default8=D(Get(latest,"Fp8"),"Default");
            for(int i=0;i<5;i++){
                var name=r.Names[i];
                r.Current[i]=D(Row(latest,i,name),"Value");
                r.Stock[i]=D(Row(total,i,name),"Stock");
                r.Lower[i]=D(Row(pair,i,name),"Score34");
                r.Higher[i]=D(Row(pair,i,name),"Score36");
                if(r.SM==36)r.Higher[i]=r.Current[i];else if(r.SM==34)r.Lower[i]=r.Current[i];
            }
            r.HasReference=r.Stock[0].HasValue;
        }
        return r;
    }
    public static Snapshot History(){
        Verify();
        var code=". '.\\Check-Unlock.ps1';[Console]::Write(((Get-DisplayHistory).Rows|ConvertTo-Json -Depth 4 -Compress))";
        var rows=Engine.Json().DeserializeObject(Engine.Run(Ps,"-NoProfile -NonInteractive -Command \""+code+"\"",15000)) as object[];
        if(rows==null||rows.Length!=5)throw new InvalidOperationException("reference");
        var r=new Snapshot{HasReference=true,Historical=true,SM=36,Power=165};
        for(int i=0;i<5;i++){
            if(S(rows[i],"Name")!=r.Names[i])throw new InvalidOperationException("reference");
            r.Stock[i]=D(rows[i],"Stock");r.Lower[i]=D(rows[i],"Tensor");r.Higher[i]=r.Current[i]=D(rows[i],"Full");
        }
        return r;
    }
 }
}
#endif
