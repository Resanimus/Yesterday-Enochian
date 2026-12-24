using System.Diagnostics;
using System.IO.Pipes;
using System.Threading.Channels;
using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.IO;
using Microsoft.Win32.SafeHandles;

namespace EnochianKeys;

internal sealed class BarClient : IDisposable
{
    private readonly Action<Exception> error;
    private readonly string expected;
    [DllImport("kernel32.dll")] private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out uint pid);
    internal BarClient(Action<Exception> error,string expected="Advanced Combat Tracker")
    {
        this.error=error; this.expected=expected;
        worker=Task.Run(()=>Connect(cancel.Token));
    }
    private readonly CancellationTokenSource cancel=new();
    private readonly Task worker;
    private volatile Session? current;
    internal Session? Current
    {
        get
        {
            var s=current;
            return s!=null && Stopwatch.GetElapsedTime(Interlocked.Read(ref s.LastPulse)).TotalMilliseconds<=450?s:null;
        }
    }

    internal sealed class Session
    {
        public int Key,Mods;
        public bool Exclusive;
        public volatile Dictionary<uint,bool>? Tints;
        public long LastPulse;
        public volatile bool Thundercloud;
        public readonly Channel<(int id,int slot,long when)> Outbox=Channel.CreateBounded<(int,int,long)>(16);
    }

    private static async Task Send(NamedPipeClientStream pipe,Session s,CancellationToken token)
    {
        var data=new byte[16];
        await foreach(var e in s.Outbox.Reader.ReadAllAsync(token).ConfigureAwait(false))
        {
            BinaryPrimitives.WriteInt32LittleEndian(data,e.id);
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4),e.slot);
            BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(8),e.when);
            await pipe.WriteAsync(data,token).ConfigureAwait(false);
        }
    }
    private async Task Connect(CancellationToken token)
    {
        while(!token.IsCancellationRequested)
        {
            try
            {
                using var pipe=new NamedPipeClientStream(".","EW658-R143-"+Environment.ProcessId,PipeDirection.InOut,
                    PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
                await pipe.ConnectAsync(600,token).ConfigureAwait(false);
                if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out var pid))throw new InvalidDataException();
                using(var host=Process.GetProcessById((int)pid))
                    if(!string.Equals(host.ProcessName,expected,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                using var link=CancellationTokenSource.CreateLinkedTokenSource(token);
                var config=new byte[16];
                await pipe.ReadExactlyAsync(config,link.Token).ConfigureAwait(false);
                if(BitConverter.ToInt32(config)!=143)throw new InvalidDataException();
                var s=new Session{ Key=BitConverter.ToInt32(config,4),Mods=BitConverter.ToInt32(config,8),Exclusive=BitConverter.ToInt32(config,12)==1 };
                if(s.Key!=0 && !(s.Key>=48 && s.Key<=57 || s.Key>=65 && s.Key<=90 || s.Key>=112 && s.Key<=122))throw new InvalidDataException();
                var send=Send(pipe,s,link.Token);
                try
                {
                    // An old ACT receiver discards this reserved slot and keeps normal input working.
                    s.Outbox.Writer.TryWrite((-1433,-2,Stopwatch.GetTimestamp()));
                    s.Outbox.Writer.TryWrite((-1440,-2,Stopwatch.GetTimestamp()));
                    var pulse=new byte[1];
                    var bytes=new byte[3*64];
                    while(!send.IsCompleted && await pipe.ReadAsync(pulse,link.Token).ConfigureAwait(false)==1)
                    {
                        bool proc=pulse[0]==3;
                        if(pulse[0]==2 || proc)
                        {
                            await pipe.ReadExactlyAsync(pulse,link.Token).ConfigureAwait(false);
                            int size=pulse[0]*3;
                            if(size==0 || size>bytes.Length)throw new InvalidDataException();
                            await pipe.ReadExactlyAsync(bytes.AsMemory(0,size),link.Token).ConfigureAwait(false);
                            bool changed=s.Tints?.Count!=size/3;
                            for(int i=0;i<size && !changed;i+=3)
                                changed=!s.Tints!.TryGetValue(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i)),out var value) ||
                                    value!=(bytes[i+2]!=0);
                            if(changed)
                            {
                                var tints=new Dictionary<uint,bool>(size/3);
                                for(int i=0;i<size;i+=3)
                                {
                                    uint id=BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i));
                                    if(id==0 || bytes[i+2]>1 || !tints.TryAdd(id,bytes[i+2]!=0))throw new InvalidDataException();
                                }
                                s.Tints=tints;
                            }
                            pulse[0]=1;
                        }
                        else s.Tints=null;
                        s.Thundercloud=proc;
                        Interlocked.Exchange(ref s.LastPulse,Stopwatch.GetTimestamp());
                        current=pulse[0]==1?s:null;
                    }
                }
                finally
                {
                    current=null;link.Cancel();
                    try { await send.ConfigureAwait(false); } catch(OperationCanceledException) { }
                }
            }
            catch(OperationCanceledException) { break; }
            catch(Exception e) when(e is IOException or TimeoutException or UnauthorizedAccessException or InvalidDataException){ }
            catch(Exception e) { error(e); }
            try { await Task.Delay(450,token).ConfigureAwait(false); } catch(OperationCanceledException){break;}
        }
    }

    public void Dispose()
    {
        current=null;
        cancel.Cancel();
        _=worker.ContinueWith(_=>cancel.Dispose(),TaskScheduler.Default);
    }
}
