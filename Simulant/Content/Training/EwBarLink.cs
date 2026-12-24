using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.UI;

namespace Simulant.Content.Training
{
    internal sealed class EwBarLink : IDisposable
    {
        private readonly Virtual658 input;
        private readonly int pid;
        private readonly Func<bool> allowed;
        private readonly Action<string> log;
        private readonly object gate=new object();
        private NamedPipeServerStream stream;
        private volatile bool stopped;
        private readonly byte[] hello=new byte[16];
        [DllImport("kernel32.dll",SetLastError=true)]
        private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe,out uint processId);
        internal EwBarLink(int gamePid, Virtual658 trial,Func<bool> enabled,Action<string> trace)
        {
            pid=gamePid;input=trial;allowed=enabled;log=trace;
            bool valid=EwVirtualBar.ParseSharp(input.Bindings[0],out var mods,out var key);
            Buffer.BlockCopy(new int[]{143,valid?(int)key:0,(int)mods,input.Exclusive?1:0},0,hello,0,16);
            input.LinkStatus="等待卫月";
            Task.Run((Action)Listen);
        }
        private void Listen()
        {
            while(!stopped && input.Active)
            {
                try
                {
                    var acl=new PipeSecurity();
                    SecurityIdentifier user;
                    using(var identity=WindowsIdentity.GetCurrent())user=identity.User;
                    acl.SetOwner(user);
                    acl.SetAccessRuleProtection(true,false);
                    acl.AddAccessRule(new PipeAccessRule(user,PipeAccessRights.FullControl,AccessControlType.Allow));
                    using(var pipe=new NamedPipeServerStream("EW658-R143-"+pid,PipeDirection.InOut,1,
                        PipeTransmissionMode.Byte,PipeOptions.Asynchronous,512,512,acl))
                    {
                        lock(gate){if(stopped)return;stream=pipe;}
                        pipe.WaitForConnection();
                        if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out var id)||id!=pid)continue;
                        pipe.Write(hello,0,hello.Length);
                        input.Linked=true;
                        input.LinkStatus="卫月已连接";
                        log("V143 link connected");
                        var data=new byte[16];
                        var pulse=new byte[1];
                        var display=new byte[2+3*Virtual658.TintCount];
                        bool tints=false,procFrames=false;
                        int used=0;
                        var pending=pipe.ReadAsync(data,0,16);
                        long last=0;
                        while(!stopped && input.Active)
                        {
                            long now=Stopwatch.GetTimestamp();
                            if(now-last>=Stopwatch.Frequency/(tints?25:8))
                            {
                                pulse[0]=(byte)(Open()?1:0);
                                if(tints && pulse[0]!=0)
                                {
                                    input.WriteTints(display,procFrames);
                                    pipe.Write(display,0,display.Length);
                                }
                                else pipe.Write(pulse,0,1);
                                last=now;
                            }
                            if(!pending.Wait(tints?40:100))continue;
                            int read=pending.Result;
                            if(read==0)break;
                            used+=read;
                            if(used==16)
                            {
                                // Older companions only understand one-byte heartbeats.
                                if(BitConverter.ToInt32(data,0)==-1433 && BitConverter.ToInt32(data,4)==-2)
                                {
                                    tints=input.NativeDisplay;
                                    input.LinkStatus=tints?"卫月 · 亮暗同步":"卫月已连接";
                                    log($"V1433 tint negotiated enabled={tints}");
                                    last=0;
                                }
                                else if(BitConverter.ToInt32(data,0)==-1440 && BitConverter.ToInt32(data,4)==-2)
                                {
                                    procFrames=tints;
                                    log($"V144 Thundercloud frames enabled={procFrames}");
                                    last=0;
                                }
                                else Receive(data,Stopwatch.GetTimestamp());
                                used=0;
                            }
                            pending=pipe.ReadAsync(data,used,16-used);
                        }
                    }
                }
                catch(Exception e)
                {
                    if(!stopped){log("V143 link "+e.GetBaseException().Message);Thread.Sleep(300);}
                }
                finally {input.Linked=false;input.LinkStatus="等待卫月";lock(gate)stream=null;}
            }
        }
        private bool Open()=>!stopped && input.Active && !input.Editing && allowed();
        internal static uint Decode(byte[] bytes,long now,out int slot,out double age)
        {
            slot=BitConverter.ToInt32(bytes,4);
            long stamp=BitConverter.ToInt64(bytes,8);
            age=(now-stamp)*1000d/Stopwatch.Frequency;
            if(stamp<=0||age<0||age>150||slot < -1 || slot>=120)return 0;
            var id=BitConverter.ToUInt32(bytes,0);
            if(slot==-1 && id!=Virtual658.Sharp)return 0;
            return Virtual658.FromBar(id);
        }
        private void Receive(byte[] bytes,long now)
        {
            var id=Decode(bytes,now,out var slot,out var ms);
            if(id==0|| !Open())return;
            var source=slot<0?"sharp":"bar"+(slot/12+1)+"."+(slot%12+1);
            log($"V143 press src={source} id={id} transitMs={ms:F3}");
            input.Submit?.Invoke(id,source,(int)ms);
        }
        public void Dispose()
        {
            stopped=true;
            lock(gate)stream?.Dispose();
        }
    }
}
