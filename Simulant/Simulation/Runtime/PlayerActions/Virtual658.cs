using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    internal sealed partial class Legacy658
    {
        internal Virtual658 Virtual;
        internal int EncounterLevel=90;
        internal void BeginTrial(double now, bool fire)
        {
            Start(now);
            if (fire) Set(3);
            BeginPps(now);
        }
    }

    // This file and the two Legacy658 files build without ACT, game assemblies or action data.
    // Step and Press have a single writer, the encounter scheduler. UI reads under lock(Model).
    internal sealed partial class Virtual658
    {
        internal const uint Sharp = 3574, Thunder = 153, Fire4 = 3577, Fire3 = 152;
        internal const double Window = .5, Tax = .06, Lock = .66;
        private const double Epsilon = .0000001;
        private readonly bool fireStart;
        private readonly Legacy658 m;
        private readonly List<(double at, decimal potency)> hits = new List<(double,decimal)>();
        private Vector2 origin;
        private bool started, proc;
        private bool queuedBar;
        private int serial, queuedNumber, castNumber;
        private double locked, snapshot;
        private uint casting;
        internal uint Pending { get; private set; }
        internal bool SwapIV=true, SwapArea=true;
        internal bool AlignFacing;
        internal double FacingLimit=90;
        internal double FacingOffset;
        private bool turnRequested;
        private bool NeedsTarget(uint id)=>AlignFacing && Gcd(id) && !Self(id);
        internal bool FacingDue(double now)=>Active && casting!=0 && NeedsTarget(casting) &&
            FacingLimit<180 && now+Epsilon>=snapshot;
        internal bool TakeTurn()
        {
            bool turn=turnRequested;
            turnRequested=false;
            return turn && Active;
        }
        // Arena coordinates use south as 0 and east as +pi/2. No direction at zero distance.
        internal static float? Aim(Vector2 from,Vector2 target)
        {
            var d=target-from;
            if(!(d.LengthSquared()>.0001f))return null;
            return (float)Math.Atan2(d.X,d.Y);
        }
        internal static double OffsetDegrees(float heading,float? aim)
        {
            if(!aim.HasValue)return 0;
            return Math.Abs(Math.IEEERemainder((double)heading-aim.Value,Math.PI*2))*180/Math.PI;
        }
        internal uint PendingDisplay => queuedBar ? BarAction(Pending) : Pending;
        internal uint BarAction(uint id)
        {
            int element=FirePrepared ? 3 : m.Element;
            if(element==0)return id;
            if(SwapIV && (id==Fire4 || id==3576))return element>0 ? Fire4 : 3576u;
            if(SwapArea && (id==162 || id==159))return element>0 ? 162u : 159u;
            return id;
        }
        internal double Due { get; private set; }
        internal double DispatchMs, LateMs, OsMs, WaitMs;
        internal int Starts, Resolved, Queued, Fired, Dropped, Rejected, Blocked, HitCount;
        internal string Notice = "等待输入";
        internal double LastStart;
        internal uint LastId;
        internal Func<double> Clock;
        internal Action<uint,string,int> Submit;
        internal string[] Bindings;
        // This outbox is optional. No presentation code runs under the model lock.
        internal TrialVisuals Visuals;
        internal volatile bool Active = true;
        internal bool FirePrepared => !started && fireStart;
        internal double NextDeadline => casting != 0 ? snapshot : Pending != 0 ? Due : double.PositiveInfinity;
        internal double Ready(uint id) => Math.Max(locked,m.Time+Cd(id));

        internal Virtual658(Legacy658 model, bool fire)
        {
            m = model;
            fireStart = fire;
            m.Virtual = this;
            m.LowMpAssist = false;
            Notice = fire ? "首键预置满蓝火 III" : "无属性 · 等待起手";
        }

        private void Log(string s) => m.Trace?.Invoke("V14 " + s);
        internal void NativeRejected(uint id)
        {
            Interlocked.Increment(ref Blocked);
            Log($"native-block id={id}");
        }
        internal void AddImpact(double at, decimal amount) => hits.Add((at,amount));
        internal uint DrainDamage()
        {
            uint sum = 0;
            for (int i=hits.Count-1; i>=0; --i)
            {
                if (hits[i].at > m.Time) continue;
                sum += (uint)Math.Round(hits[i].potency, MidpointRounding.AwayFromZero);
                hits.RemoveAt(i);
                HitCount++;
            }
            return sum;
        }

        private void Reject(int n, uint id, string why)
        {
            Rejected++;
            Notice = Name(id) + " · " + why;
            Log($"reject n={n} id={id} t={m.Time:F6} reason={why}");
        }
        private void ClearQueue(string why)
        {
            if (Pending == 0) return;
            Dropped++;
            Reject(queuedNumber,Pending,why);
            Pending = 0;
            Due = 0;
        }

        // The timestamp of the key event determines admission, not how late this thread ran.
        internal void Press(uint id, double received, double now, Vector2 pos, string source, int osMs)
        {
            if (!Active) return;
            Step(now,pos,true);
            int n = ++serial;
            DispatchMs = Math.Max(0,now-received)*1000;
            OsMs = osMs;
            Log($"input n={n} id={id} src={source} t={now:F6} osMs={osMs} dispatchMs={DispatchMs:F3}");
            if (Array.IndexOf(Slots,id)<0) { Reject(n,id,"非实验技能"); return; }
            if (DispatchMs>150 || osMs>150) { Reject(n,id,"输入超时"); return; }
            if (Pending != 0) { Reject(n,id,id==Pending ? "已排队" : "队列已占用"); return; }
            bool bar=source!=null && source.StartsWith("bar",StringComparison.Ordinal);
            double ready = Ready(id);
            if (ready-received > Window+Epsilon) { Reject(n,id,"过早"); return; }
            if (ready>now+Epsilon)
            {
                queuedNumber = n;
                queuedBar = bar;
                Queued++;
                Pending = id;
                Due = ready;
                WaitMs = (ready-received)*1000;
                Notice = Name(id)+" 已排队";
                Log($"queue n={n} id={id} due={Due:F6} waitMs={WaitMs:F3}");
                return;
            }
            Start(n,id,now,pos,false,bar);
        }

        private void Start(int n,uint id,double now,Vector2 pos,bool queued,bool bar)
        {
            // Bar slots report the base action. Resolve stance at execution, after
            // the preceding snapshot, while standalone buttons stay literal.
            if(bar)
            {
                var mapped=BarAction(id);
                if(mapped!=id)Log($"bar-swap n={n} base={id} id={mapped} af={m.Element} queued={queued}");
                id=mapped;
            }
            id=Plan(id);
            string error=Check(id);
            if(id==Aether && PartyPoint.HasValue && Vector2.Distance(PartyPoint.Value,pos)>25)error="超出以太步范围";
            if(id==Return && LeyActive && Vector2.Distance(LeyPoint,pos)>25)error="超出魔纹步范围";
            if (error!=null)
            {
                if (queued) Dropped++;
                Reject(n,id,error);
                return;
            }
            if (!started) { m.BeginTrial(now,fireStart); started=true; }
            double cast=CastTime(id);
            proc=Legacy658.IsThunder(id) && m.ThunderProc;
            LastStart = now;
            LastId = id;
            Starts++;
            // A queued key turns only when it actually starts, never on queue admission.
            if(NeedsTarget(id))turnRequested=true;
            if (queued) Fired++;
            if (Gcd(id)) m.BeginSpell(id,unchecked((ushort)n),now,cast,GcdNow);
            locked = now+(cast>0 ? cast+Tax : (id==Return||id==Aether) ? .8 : Lock);
            Notice = Name(id)+(cast>0 ? " 咏唱中" : " 瞬发");
            Log($"start n={n} id={id} t={now:F6} queued={queued} cast={cast:F3} gcd={GcdNow:F3} tc={proc} af={m.Element}");
            if (cast<=0) { Confirm(n,id,pos); return; }
            casting = id;
            castNumber = n;
            snapshot = now+Math.Max(0,cast-Window);
            origin = pos;
            Visuals?.Begin(n,id,now,cast);
        }

        private void Confirm(int n,uint id, Vector2 pos)
        {
            int before=m.Mp;
            string error=Resolve(id,pos);
            if (error!=null) { Visuals?.Cancel(n); Reject(n,id,error); return; }
            Resolved++;
            Visuals?.Confirm(n,id,m.Time,casting==0);
            Notice=Name(id)+" 已结算";
            Log($"resolve n={n} id={id} t={m.Time:F6} mp={before}->{m.Mp} af={m.Element} sharp={m.Sharp} charges={m.Charges} cloud={m.ThunderProc}");
        }

        private void Interrupt(string reason)
        {
            m.CancelSpell(unchecked((ushort)castNumber));
            Visuals?.Cancel(castNumber);
            locked=0;
            ClearQueue(reason);
            Reject(castNumber,casting,reason);
            casting=0;
        }

        internal void Step(double now,Vector2 pos,bool accept)
        {
            if (!Active) return;
            if (!accept) ClearQueue("切出或场景无效");
            if (casting!=0 && now+Epsilon < snapshot && (!accept || Vector2.DistanceSquared(pos,origin)>.0001f))
            {
                Interrupt("读条取消");
            }
            if (casting!=0 && now+Epsilon>=snapshot)
            {
                m.Advance(snapshot);
                if(FacingDue(now) && FacingOffset>FacingLimit+.0001)
                {
                    Log($"facing-interrupt id={casting} t={snapshot:F3} offset={FacingOffset:F1} limit={FacingLimit:F1}");
                    Interrupt("面向偏离 · 咏唱中断");
                }
                else
                {
                    Confirm(castNumber,casting,pos);
                    casting=0;
                }
            }
            m.Advance(now);
            RefreshExtras(pos);
            if (Pending==0 || now+Epsilon<Due) return;
            LateMs=Math.Max(0,now-Due)*1000;
            if (LateMs>150) { ClearQueue("队列超时"); return; }
            var id=Pending;
            var at=Due;
            Pending=0;
            Due=0;
            Log($"dequeue n={queuedNumber} id={id} due={at:F6} actual={now:F6} lateMs={LateMs:F3}");
            Start(queuedNumber,id,now,pos,true,queuedBar);
        }

        internal void Stop()
        {
            Active=false;
            ClearQueue("已停止");
            casting=0;
            hits.Clear();
            Log($"end starts={Starts} resolved={Resolved} queued={Queued} fired={Fired} dropped={Dropped} rejected={Rejected} blocked={Blocked} hits={HitCount}");
        }
    }
}
