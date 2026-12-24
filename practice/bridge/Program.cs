using EnochianKeys;
using System.Diagnostics;
using var client=new BarClient(e=>Console.Error.WriteLine(e),"link143");
if(!SpinWait.SpinUntil(()=>client.Current!=null,6000))return 2;
var s=client.Current!;
if(s.Key!=116||s.Mods!=2||!s.Exclusive)return 3;
if(!SpinWait.SpinUntil(()=>s.Tints!=null,2000))return 7;
var before=s.Tints!;
if(s.Thundercloud)return 12;
if(before.Count!=38 || before.ContainsKey(3574) || before[3577] || !before[152] || !before[36986])return 8;
foreach(var (id,slot) in new[]{(3574,-1),(36986,0),(3577,1),(156,2),(157,3),(25880,4),(36987,119),(153,120),(153,-1),(999999,7),(152,6)})
{
    long time=Stopwatch.GetTimestamp()-(id==152?Stopwatch.Frequency:0);
    if(!s.Outbox.Writer.TryWrite((id,slot,time)))return 4;
    Thread.Sleep(14);
}
if(!SpinWait.SpinUntil(()=>s.Tints?[3577]==true && s.Tints?[36986]==false,1200))return 9;
if(!SpinWait.SpinUntil(()=>client.Current==null,3000))return 5;
if(!SpinWait.SpinUntil(()=>client.Current!=null,3000))return 6;
if(client.Current!.Tints?[3577]!=true)return 10;
if(!s.Thundercloud || s.Tints?[36986]!=true)return 11;
client.Current!.Outbox.Writer.TryWrite((152,8,Stopwatch.GetTimestamp()));
if(!SpinWait.SpinUntil(()=>!s.Thundercloud && s.Tints?[36986]==false,1200))return 13;
return 0;
