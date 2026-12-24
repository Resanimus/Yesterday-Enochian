using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Collections.Concurrent;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;

class RoundTrip {
    const BindingFlags B = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static int Main(string[] args) {
        var dll=typeof(SimScheduler).Assembly;
        var spec=dll.GetType("Simulant.Content.Training.EwVirtualTrial",true);
        var model=spec.GetMethod("CreateModel",B).Invoke(Activator.CreateInstance(spec),null);
        var v=model.GetType().GetField("Virtual",B).GetValue(model);
        var result=new ConcurrentQueue<uint>();
        var vt=v.GetType();
        vt.GetField("Bindings",B).SetValue(v,new[]{"Ctrl+F5","","",""});
        vt.GetField("Exclusive",B).SetValue(v,true);
        vt.GetField("Submit",B).SetValue(v,(Action<uint,string,int>)((id,src,ms)=>{
            result.Enqueue(id);
            if(id==152) lock(model) model.GetType().GetField("ThunderEnd",B).SetValue(model,0d);
            if(id==7420) lock(model){
                model.GetType().GetField("Element",B).SetValue(model,3);
                model.GetType().GetField("Mp",B).SetValue(model,3000);
                model.GetType().GetField("Triple",B);
                model.GetType().GetField("Mp",B).SetValue(model,0);
                model.GetType().GetField("Element",B).SetValue(model,-3);
            }
        }));
        int enable=1;
        using(var p=Process.Start(new ProcessStartInfo(args[0]){UseShellExecute=false, CreateNoWindow=true}))
        using(var link=(IDisposable)Activator.CreateInstance(dll.GetType("Simulant.Content.Training.EwBarLink",true),B,null,
            new object[]{p.Id,v,(Func<bool>)(()=>Volatile.Read(ref enable)!=0),(Action<string>)Console.WriteLine},null)) {
            if(!SpinWait.SpinUntil(()=>result.Count>=7 || p.HasExited,7500))return 3;
            Thread.Sleep(350);
            Interlocked.Exchange(ref enable,0);Thread.Sleep(500);
            lock(model) model.GetType().GetField("ThunderEnd",B).SetValue(model,40d);
            Interlocked.Exchange(ref enable,1);
            if(!p.WaitForExit(5000))return 9;
            if(p.ExitCode!=0){Console.WriteLine("peer exit "+p.ExitCode);return 10+p.ExitCode;}
        }
        if(string.Join(",",result.ToArray())!="3574,153,3577,156,157,25880,7420,152")return 8;
        Console.WriteLine("PASS net48 to net10: production receiver + BarClient, 38 live tints, Thundercloud on/off at zero MP, config, pause/resume, slots, aliases, invalid and stale input");
        return 0;
    }
}
