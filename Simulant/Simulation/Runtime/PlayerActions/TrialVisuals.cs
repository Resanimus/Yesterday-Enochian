using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    // Hold one known loop from the end of the intro to the end of the visible bar.
    // Read back ownership once. Never reassert a pose the client has replaced.
    internal sealed class TrialPose
    {
        private readonly Func<ushort,long> acquire;
        private readonly Func<ushort,long,bool,bool> check;
        private readonly Action<string> trace;
        private int owner;
        private long version;
        private ushort track;
        private double probeAt;
        internal TrialPose(Func<ushort,long> acquire,Func<ushort,long,bool,bool> check,Action<string> trace)
        {
            this.acquire=acquire;
            this.check=check;
            this.trace=trace;
        }
        internal void Hold(int n,ushort id,double now)
        {
            if ((id!=95 && id!=107) || n<=0 || version!=0) return;
            try
            {
                owner=n;
                track=id;
                probeAt=now+.25;
                version=acquire(id);
                trace($"V142 pose begin n={n} track={id} acquired={version!=0}");
            }
            catch(Exception e) { trace($"V142 pose begin failed n={n} {e.Message}"); }
        }
        internal void Probe(double now)
        {
            if (version==0 || now<probeAt) return;
            probeAt=double.PositiveInfinity;
            try { trace($"V142 pose check n={owner} track={track} held={check(track,version,false)}"); }
            catch(Exception e) { trace($"V142 pose check failed n={owner} {e.Message}"); }
        }
        internal void Release(int n=0)
        {
            if (version==0 || (n!=0 && n!=owner)) return;
            try
            {
                bool released=check(track,version,true);
                version=0;
                trace($"V142 pose end n={owner} track={track} released={released}");
            }
            catch(Exception e) { trace($"V142 pose cleanup failed n={owner} {e.Message}"); }
        }
    }

    // Own only a change made by this trial. Do not replay the idle timeline over a release.
    internal sealed class TrialWeapon
    {
        private readonly Func<bool> valid,drawn;
        private readonly Action<bool> toggle;
        private readonly Action<string> trace;
        private bool started,restore,stopped,failed;
        private double probe;
        internal TrialWeapon(Func<bool> valid,Func<bool> drawn,Action<bool> toggle,Action<string> trace)
        {
            this.valid=valid;this.drawn=drawn;this.toggle=toggle;this.trace=trace;
        }
        internal void Ensure(double now,bool action)
        {
            if(stopped || failed || (!action && (!started || now<probe)))return;
            try
            {
                if(!valid())return;
                bool active=drawn();
                if(!started){started=true;restore=!active;}
                probe=now+(action ? .35 : 1);
                if(!active)toggle(true);
                if(!active || action)trace?.Invoke($"V1432 stance t={now:F3} action={action} before={active} drawn={active || drawn()}");
            }
            catch(Exception e){failed=true;trace?.Invoke("V1432 stance disabled "+e.Message);}
        }
        internal void Stop()
        {
            if(stopped)return;
            stopped=true;
            try { if(restore && valid() && drawn())toggle(false); }
            catch(Exception e){trace?.Invoke("V1432 stance cleanup "+e.Message);}
        }
    }

    // Single producer and consumer on the simulation thread. No dependency on a client.
    // An early snapshot commits costs, but cannot release a spell before the bar ends.
    internal sealed class TrialVisuals
    {
        internal enum Phase { Intro, Loop, Release, Cancel }
        private enum Kind { Begin, Confirm, Instant, Cancel }
        private readonly Queue<(Kind kind,int n,uint id,double time,double length)> events =
            new Queue<(Kind,int,uint,double,double)>();
        private readonly Action<Phase,int,uint,double> play;
        private readonly Func<uint,double> intro;
        private readonly Action<string> trace;
        private int current;
        private uint action;
        private double end,loop;
        private bool committed, stopped;
        internal TrialPose Pose;
        internal TrialWeapon Weapon;

        internal TrialVisuals(Action<Phase,int,uint,double> play, Func<uint,double> intro, Action<string> trace)
        {
            this.play=play;
            this.intro=intro;
            this.trace=trace;
        }
        internal void Begin(int n,uint id,double now,double length)
        {
            if (!stopped) events.Enqueue((Kind.Begin,n,id,now,length));
        }
        internal void Confirm(int n,uint id,double now,bool instant)
        {
            if (!stopped) events.Enqueue((instant?Kind.Instant:Kind.Confirm,n,id,now,0));
        }
        internal void Cancel(int n)
        {
            if (!stopped) events.Enqueue((Kind.Cancel,n,0,0,0));
        }

        private void Emit(Phase phase,int n,uint id,double due)
        {
            if(phase==Phase.Intro || phase==Phase.Release)Weapon?.Ensure(due,true);
            try { play(phase,n,id,due); }
            catch(Exception e) { trace?.Invoke($"V142 error phase={phase} n={n} id={id} {e.Message}"); }
        }
        private void Finish(bool release,double now)
        {
            if (current==0) return;
            int n=current;
            current=0;
            Pose?.Release(n);
            Emit(release ? Phase.Release : Phase.Cancel,n,action,release ? end : now);
        }
        internal void Pump(double now,bool focused)
        {
            if (stopped) return;
            if (!focused)
            {
                events.Clear();
                Finish(false,now);
                Pose?.Release();
                return;
            }
            while (events.Count!=0)
            {
                var e=events.Dequeue();
                if (e.kind==Kind.Cancel)
                {
                    if (current==e.n) Finish(false,now);
                    continue;
                }
                if (e.kind==Kind.Begin)
                {
                    Finish(committed && now>=end && now-end<=.15,now);
                    current=e.n;
                    action=e.id;
                    committed=false;
                    end=e.time+e.length;
                    loop=e.time+intro(action);
                    if (now<end) Emit(Phase.Intro,current,action,e.time);
                }
                else if (current==e.n && e.id==action) committed=true;
                else if (e.kind==Kind.Instant && now-e.time<=.15)
                {
                    // A proc or an ability has no preceding cast. Finish a due cast first.
                    Finish(committed && now>=end && now-end<=.15,now);
                    Emit(Phase.Release,e.n,e.id,e.time);
                }
            }
            if (current==0) { Pose?.Release(); Weapon?.Ensure(now,false); return; }
            if (now>=end) Finish(committed && now-end<=.15,now);
            else if (now>=loop)
            {
                if (end-now>.10) Emit(Phase.Loop,current,action,loop);
                loop=double.PositiveInfinity;
            }
            else Pose?.Probe(now);
        }
        internal void Stop(double now)
        {
            stopped=true;
            events.Clear();
            Finish(false,now);
            Pose?.Release();
            Weapon?.Stop();
        }
    }
}
