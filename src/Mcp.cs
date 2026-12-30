using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading;
namespace Keybench {
 internal static class Mcp {
    static StreamWriter output;
    static bool benchmark;
    static object Tool(string name,string description,bool read){
        return new {name=name,description=description,inputSchema=new {type="object",properties=new {},additionalProperties=false},
          annotations=new {readOnlyHint=read,destructiveHint=false,idempotentHint=read,openWorldHint=false}};
    }
    static void Send(object value){output.WriteLine(Engine.Json().Serialize(value));}
    static void Error(object id,int code,string msg){Send(new {jsonrpc="2.0",id=id,error=new {code=code,message=msg}});}
    static void Ok(object id,object data){Send(new {jsonrpc="2.0",id=id,result=data});}
    static object Get(Dictionary<string,object> d,string k){object x;return d!=null&&d.TryGetValue(k,out x)?x:null;}
    static void Call(object id,Dictionary<string,object> args){
        string name=Get(args,"name") as string;
        var input=Get(args,"arguments") as Dictionary<string,object>;
        if(args==null || (args.ContainsKey("arguments") && (input==null||input.Count>0))){Error(id,-32602,"Expected empty arguments");return;}
        if(name!="gpu_status"&&name!="latest_results"&&!(benchmark&&name=="run_benchmark")){Error(id,-32602,"Unknown or disabled tool");return;}
        try{
            Snapshot snap=Engine.Query(name=="run_benchmark");
            object data;
            if(name=="gpu_status")data=new {device=snap.Device,driver=snap.Driver,sm=snap.SM,cores=snap.Cores,temperature_c=snap.Temp,power_w=snap.Watts,
                 power_limit_w=snap.Power,tensor_evidence=snap.Tensor,has_result=snap.Current[0].HasValue};
            else data=snap.Result();
            Ok(id,new {content=new[]{new {type="text",text=Engine.Json().Serialize(data)}},structuredContent=data,isError=false});
        }catch(Exception e){
            Ok(id,new{content=new[]{new{type="text",text="GPU Keybench: "+Engine.Reason(e)}},isError=true});
        }
    }
    static void Dispatch(string line){
        object id=null;
        try{
            if(line.Length>65536||line.Contains("\"__type\"")){Error(null,-32600,"Invalid request");return;}
            var d=Engine.Json().DeserializeObject(line) as Dictionary<string,object>;
            id=Get(d,"id");var method=Get(d,"method") as string;
            if(d==null||Get(d,"jsonrpc") as string!="2.0"||string.IsNullOrEmpty(method)||!(id==null||id is string||id is int||id is long)){Error(null,-32600,"Invalid request");return;}
            if(id==null)return;
            var p=Get(d,"params") as Dictionary<string,object>;
            switch(method){
             case "initialize":
              string v=Get(p,"protocolVersion") as string;
              if(!new[]{"2024-11-05","2025-03-26","2025-06-18","2025-11-25"}.Contains(v))v="2025-11-25";
              Ok(id,new {protocolVersion=v,capabilities=new {tools=new {listChanged=false}},serverInfo=new {name="gpu-keybench",version=Engine.Version}});break;
             case "ping":Ok(id,new {});break;
             case "tools/list":
                var tools=new List<object>{Tool("gpu_status","Read NVIDIA GPU status and evidence. No benchmark.",true),
                    Tool("latest_results","Get the most recent compatible results. Null fields indicate missing evidence.",true)};
                if(benchmark)tools.Add(Tool("run_benchmark","Run one local CUDA test only at the user's request. Loads GPU for about 15 seconds and saves local results.",false));
                Ok(id,new {tools=tools});break;
             case "tools/call":Call(id,p);break;
             default:Error(id,-32601,"Method not found");break;
            }
        }catch{Error(id,-32700,"Could not parse request");}
    }
    static int Main(string[] args){
        if(args.Length>1||args.Length==1&&args[0]!="--allow-benchmark")return 2;
        benchmark=args.Length==1;
        Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        using(var reader=new StreamReader(Console.OpenStandardInput(),new UTF8Encoding(false)))
        using(output=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true,NewLine="\n"}){
            string line;while((line=reader.ReadLine())!=null)if(line.Length!=0)Dispatch(line);
        }
        return 0;
    }
 }
}
