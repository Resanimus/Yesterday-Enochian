using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    internal sealed partial class Legacy658
    {
        internal double DotLeft => Math.Max(0,dotEnd-Time);
        internal uint DotAction => DotLeft<=0 ? 0u : dotIsArea ? 7420u : 153u;
        internal double ExistingDelay(uint id)
        {
            switch(id)
            {
                case 149:return Math.Max(0,transposeReady-Time);
                case 158:return FontRemaining;
                case 3573:return LeyRemaining;
                case 25796:return Math.Max(0,amplifierReady-Time);
                case 7562:return Math.Max(0,lucidReady-Time);
                default:return 0;
            }
        }
        internal void Scathe()
        {
            Mp-=800;
            var boosted=Sharp || (ProcMode==1 && rng.NextDouble()<.20);
            SharpEnd=0;
            AddPotency(Time+.7,(boosted?200m:100m)*(Element==0?1m:1.23m));
        }
    }

    internal sealed partial class Virtual658
    {
        internal const uint Ward=157,Scathe=156,Sleep=25880,Triple=7421,Swift=7561,Ley=3573,Return=7419,Aether=155;
        internal static readonly uint[] Slots={
            141,152,3577,16505,25797,153,16507,156,
            142,154,3576,16506,149,7420,7422,159,
            25794,25795,162,158,25796,7421,7561,3574,
            3573,7419,155,157,7562,7559,7560,25880
        };
        internal static readonly uint[] Quick={Sharp,Thunder,Fire4,Fire3};
        private static readonly string[] Labels={
            "火炎","爆炎","炽炎","绝望","悖论","暴雷","异言","崩溃",
            "冰结","冰封","冰澈","灵极魂","移位","霹雷","秽浊","玄冰",
            "高烈炎","高冰冻","核爆","魔泉","详述","三连","即刻","激情",
            "黑魔纹","魔纹步","以太步","魔罩","醒梦","沉稳","昏乱","催眠"
        };
        internal static string Name(uint id){ int i=Array.IndexOf(Slots,id);return i<0?"—":Labels[i]; }
        internal static bool Gcd(uint id)=> Legacy658.IsSpell(id)||id==16506||id==Sleep||id==Scathe;
        internal static bool Self(uint id)=>id==16506 || (!Gcd(id) && id!=7560 && id!=Aether);
        internal static uint FromBar(uint id)
        {
            switch(id)
            {
                case 144:case 36986:return Thunder;
                case 7447:case 36987:return 7420;
                case 147:return 25794;
                case 25793:return 25795;
                case 36988:return Ley;
                default:return Array.IndexOf(Slots,id)>=0?id:0;
            }
        }
        internal uint Plan(uint id)=> (id==141||id==142)&&m.Paradox&&m.Element!=0?25797u:id;
        private readonly Dictionary<uint,double> cds=new Dictionary<uint,double>();
        internal int TripleCharges=2;
        private int tripleStacks;
        private double tripleEnd,tripleNext,swiftEnd,wardEnd,addleEnd,sureEnd,sleepEnd;
        internal int TripleStacks=>m.Time<tripleEnd?tripleStacks:0;
        internal double SwiftLeft=>Math.Max(0,swiftEnd-m.Time);
        internal double TripleLeft=>Math.Max(0,tripleEnd-m.Time);
        internal double LeyStart=double.PositiveInfinity;
        internal Vector2 LeyPoint;
        internal Vector2? MoveTo,PartyPoint;
        internal bool InLey;
        internal bool LeyActive=>m.Time>=LeyStart && m.Time<LeyStart+30;
        internal double FieldLeft=>LeyActive?LeyStart+30-m.Time:0;
        internal double LeyStatusLeft=>Active?FieldLeft:0;
        internal bool LeyBuff=>Active && LeyActive && InLey;
        internal volatile bool Linked,Editing;
        internal bool Exclusive,Bridge;
        internal bool NativeDisplay=true;
        internal bool HasTargetEffect(double now)
            => Active && (m.DotLeft>Math.Max(0,now-m.Time) || addleEnd>Math.Max(m.Time,now) ||
                sleepEnd>Math.Max(m.Time,now));
        internal double TargetLeft(uint id,double now)
        {
            if(!Active)return 0;
            double left=id==m.DotAction && id!=0 ? m.DotLeft :
                id==7560 || id==Sleep ? Buff(id) : 0;
            return Math.Max(0,left-Math.Max(0,now-m.Time));
        }
        private static readonly uint[] Aliases={144,36986,7447,36987,147,25793,36988};
        // Only the icon's base tint. The rotating overlay is a separate native clock.
        internal bool BarReady(uint raw)
        {
            uint id=Plan(BarAction(FromBar(raw)));
            return id!=0 && Check(id)==null && (Gcd(id) || Cd(id)<=.000001);
        }
        internal static int TintCount=>Slots.Length-1+Aliases.Length;
        internal void WriteTints(byte[] buffer,bool procFrames=false)
        {
            int index=2;
            void Add(uint id)
            {
                buffer[index++]=(byte)id;
                buffer[index++]=(byte)(id>>8);
                buffer[index++]=(byte)(BarReady(id)?1:0);
            }
            lock(m)
            {
                buffer[0]=(byte)(procFrames && m.ThunderProc ? 3 : 2);
                buffer[1]=(byte)TintCount;
                foreach(uint id in Slots)if(id!=Sharp)Add(id);
                foreach(uint id in Aliases)Add(id);
            }
        }
        internal bool BarGcd(out uint key,out double elapsed,out double duration)
        {
            key=m.LastSpell;
            duration=m.GcdLength;
            elapsed=duration-(m.GcdEnd-m.Time);
            return Active && NativeDisplay && Gcd(key) && duration>=1.3 && duration<=2.55 &&
                elapsed>=-.00001 && m.GcdEnd>m.Time;
        }
        internal volatile bool SetAnchor;
        internal string LinkStatus="仅点击";
        internal double GcdNow=>InLey?Math.Floor(m.BaseGcd*85+.00001)/100:m.BaseGcd;
        private void RefreshExtras(Vector2 pos)
        {
            if(SetAnchor){ SetAnchor=false;PartyPoint=pos;Notice="已标记以太步落点"; }
            while (TripleCharges<2 && m.Time>=tripleNext)
            {
                TripleCharges++;tripleNext+=60;
            }
            InLey=LeyActive && Vector2.DistanceSquared(pos,LeyPoint)<=9;
        }
        internal static double Total(uint id)
        {
            switch(id)
            {
                case 149:return 5;
                case Return:return 3;
                case Aether:return 10;
                case Triple:case Swift:case 7562:return 60;
                case Sharp:return 30;
                case 7560:return 90;
                default:return 120;
            }
        }
        internal double Buff(uint id)
        {
            switch(id)
            {
                case Sharp:return m.SharpEnd-m.Time;
                case Ley:return FieldLeft;
                case Swift:return SwiftLeft;
                case Triple:return TripleLeft;
                case Ward:return wardEnd-m.Time;
                case 7559:return sureEnd-m.Time;
                case 7560:return addleEnd-m.Time;
                case 7562:return m.Lucid?m.LucidEnd-m.Time:0;
                case Sleep:return sleepEnd-m.Time;
                default:return 0;
            }
        }
        // A status count is independent of action charges. The expiry stays fixed
        // when one Triplecast stack is spent, but moves on a second activation.
        internal readonly struct TimedBuff
        {
            internal readonly double Left;
            internal readonly ushort Stacks;
            internal TimedBuff(double left,ushort stacks)
            {
                Left=Math.Max(0,left);
                Stacks=Left>0?stacks:(ushort)0;
            }
            internal bool NeedsWrite(bool visible,ushort param,float remaining)
                => Left<=0 ? visible : !visible || Stacks!=param || Math.Abs(Left-remaining)>.35;
        }
        internal TimedBuff PlayerBuff(uint id)
            => Active ? new TimedBuff(Buff(id),id==Triple?(ushort)TripleStacks:(ushort)0) : default;

        internal double Cd(uint id,bool visible=false)
        {
            if(Gcd(id))return Math.Max(0,m.GcdEnd-m.Time);
            if(id==Sharp)return visible?m.NextCharge:m.KeyDelay;
            if(id==Triple)return TripleCharges<(visible?2:1)?Math.Max(0,tripleNext-m.Time):0;
            return cds.TryGetValue(id,out var end)?Math.Max(0,end-m.Time):m.ExistingDelay(id);
        }
        // Display only. The local queue never consults the client's timers.
        internal bool BarTimer(uint id,out double elapsed,out double perCharge)
        {
            elapsed=perCharge=0;
            if(!Active || id==Sharp || Gcd(id) || Array.IndexOf(Slots,id)<0)return false;
            double next=Cd(id,true);
            if(next<=0)return false;
            perCharge=Total(id);
            // Triplecast retains its unspent charge. Ley Lines has no spare charge in 6.58.
            elapsed=Math.Max(0,perCharge-next)+(id==Triple?TripleCharges*perCharge:0);
            return true;
        }
        internal int Price(uint id)
        {
            if(id==Scathe||id==Sleep)return 800;
            if(FirePrepared && Legacy658.IsFire(id) && id!=162)return 2*m.Cost(id);
            return m.Cost(id);
        }
        internal string Check(uint id)
        {
            if(FirePrepared && (id==Fire4||id==16505||id==162||id==149||id==25796))return null;
            if(id==Sleep||id==Scathe)return m.Mp<800?"MP 不足":null;
            if(id==Return && !LeyActive)return "场上无魔纹";
            if(id==Aether && !PartyPoint.HasValue)return "右键标记以太步落点";
            if(id==Ward||id==Triple||id==Swift||id==7559||id==7560||id==Return||id==Aether)
                return Cd(id)>.000001?"冷却中":null;
            return m.Check(id);
        }
        private string Resolve(uint id,Vector2 pos)
        {
            switch(id)
            {
                case Scathe:m.Scathe();return null;
                case Sleep:m.Mp-=800;sleepEnd=m.Time+30;return null;
                case Triple:
                    if(TripleCharges--==2)tripleNext=m.Time+60;
                    tripleStacks=3;tripleEnd=m.Time+15;return null;
                case Swift:swiftEnd=m.Time+10;break;
                case Ward:wardEnd=m.Time+20;break;
                case 7559:sureEnd=m.Time+6;break;
                case 7560:addleEnd=m.Time+10;break;
                case Return:MoveTo=LeyPoint;break;
                case Aether:MoveTo=PartyPoint;break;
                default:
                    var error=m.ResolveQueued(id,proc);
                    if(error==null && id==Ley){LeyPoint=pos;LeyStart=m.Time+.49;}
                    return error;
            }
            cds[id]=m.Time+Total(id);
            return null;
        }
        internal bool InstantDespair;
        private double CastTime(uint id)
        {
            if(!Gcd(id))return 0;
            // This optional variant bypasses only cast time. Do not spend either instant buff.
            if(InstantDespair && id==16505)return 0;
            var duration=id==Sleep?m.BaseGcd:m.Cast(id,false,m.BaseGcd/2.5);
            if(duration<=0)return 0;
            if(SwiftLeft>0){swiftEnd=0;return 0;}
            if(TripleStacks>0){if(--tripleStacks==0)tripleEnd=0;return 0;}
            if(!InLey)return duration;
            bool half=m.Element==-3 && Legacy658.IsFire(id) || m.Element==3 && Legacy658.IsIce(id);
            return half?Math.Floor(duration*170+.00001)/200:Math.Floor(duration*85+.00001)/100;
        }
    }
}
