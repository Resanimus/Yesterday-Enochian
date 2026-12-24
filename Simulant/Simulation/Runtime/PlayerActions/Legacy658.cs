// 2026-12-15. Single-target Endwalker model for the opt-in training session.
// Port of miyehn/ffxiv-blm-rotation-endwalker (38c81a2). See Legacy658.MIT.txt.
using System;
namespace Simulant.Simulation.Runtime.PlayerActions
{
    // All times are seconds on one monotonic encounter clock. No global or client state.
    internal sealed partial class Legacy658
    {
        internal int Mp = 10000, Element, Hearts, Poly, Charges = 2;
        internal bool Paradox, EnhancedFlare;
        private double leyReady;
        internal double LeyRemaining => Math.Max(0,leyReady-Time);
        internal const float FontCooldown=120;
        internal double FontRemaining => Math.Max(0,fontReady-Time);
        internal static bool MirrorFont(uint action,bool active,int max,float total,float elapsed,double age)
            => action==158 && active && max==1 && Math.Abs(total-100)<.02 &&
               elapsed>=0 && elapsed<2 && age>=0 && age<2;
        // Reusing at 208s can leave 88s on the native two-charge timer.
        internal static float LeyElapsed(int max,float total,float elapsed,double age)
        {
            if (max!=2 || !(Math.Abs(total-240)<.01 && elapsed>=0 && elapsed<total && age>=0 && age<2))
                return elapsed;
            return (float)age;
        }
        internal double Time, Expires, NextPoly = double.PositiveInfinity;
        internal double SharpEnd, FireEnd, ThunderEnd;
        internal double LucidStart, LucidEnd;
        internal bool Lucid => Time >= LucidStart && Time < LucidEnd;
        internal int ProcMode; // 0 guaranteed only, 1 random, 2 force Thundercloud on DoT tick
        private readonly Random rng = new Random();
        private double lucidReady, dotEnd, pendingDot = double.PositiveInfinity;
        private double lucidTick = double.PositiveInfinity, dotTick = double.PositiveInfinity;
        private int lucidCount;
        private bool clocksStarted;
        private double nextTick = double.PositiveInfinity, chargeAt = double.PositiveInfinity;
        private double fontAt = double.PositiveInfinity, fontReady, transposeReady, amplifierReady;
        private readonly double phase;
        internal Action<string> Trace;
        internal double TickIn => nextTick-Time;
        internal double TickLength { get; private set; }
        internal bool TickPaused => phase <= 0;
        internal bool ShowClock;
        internal bool CountDown=true;
        internal bool CastHud, KeyHud, SharpHud, TickHud, ElementHud, Thunder4Hud;
        internal double BaseGcd; // 0 keeps the equipped value
        internal int ObservedBaseMs;
        // Invert the 6.58 speed tier. Choose an exact hundredth when possible.
        internal static int SpeedForGcd(double gcd,int baseline,int divisor)
        {
            if (!(gcd >= 1.88 && gcd <= 2.50) || divisor <= 0 || baseline <= 0)
                throw new ArgumentOutOfRangeException(nameof(gcd));
            int tier=Math.Min(246,(250-(int)Math.Round(gcd*100,MidpointRounding.AwayFromZero))*4);
            return baseline+(tier*divisor+129)/130;
        }
        internal static bool GcdMatches(double target,int ms)
            => ms/10 == (int)Math.Round(target*100,MidpointRounding.AwayFromZero);
        internal static int ExpectedRecast(int speed,int baseline,int divisor)
            => (1000-(int)Math.Floor((speed-baseline)*130.0/divisor))*5/2;
        internal bool SampledGcd;
        internal double CastEnd, GcdEnd, CastLength, GcdLength;
        internal ushort LastSequence;
        internal uint LastSpell;
        internal void BeginSpell(uint id, ushort sequence, double now, double cast, double gcd)
        {
            LastSpell=id;
            SampledGcd=false;
            LastSequence=sequence;
            CastLength=cast;
            GcdLength=gcd;
            CastEnd=now+cast;
            GcdEnd=now+gcd;
        }
        internal bool SampleGcd(ushort sequence, double now, double total, double elapsed)
        {
            if (LastSequence!=sequence || LastSpell==0 || !(total>=1.3 && total<=2.55 && elapsed>=0 && elapsed<=total)) return false;
            var remaining=total-elapsed;
            if (Math.Abs(now+remaining-GcdEnd)>.3) return false;
            GcdLength=total;
            GcdEnd=now+remaining;
            SampledGcd=true;
            return true;
        }
        internal bool SampleCast(ushort sequence,double now,double total,double progress)
        {
            if (sequence!=LastSequence || LastSpell==0 || CastLength<=0 ||
                !(progress>=0 && progress<=total && Math.Abs(total-CastLength)<.002)) return false;
            CastEnd=now+total-progress;
            return true;
        }
        internal void CancelSpell(ushort sequence)
        {
            if (LastSequence != sequence) return;
            CastEnd=GcdEnd=CastLength=GcdLength=0;
            LastSpell=0;
            SampledGcd=false;
        }
        internal Legacy658(double firstTick) { phase = firstTick; }
        internal bool Sharp => SharpEnd > Time;
        internal bool FireProc => FireEnd > Time;
        internal bool ThunderProc => ThunderEnd > Time;
        internal const int ThunderBaseCost = 400;
        internal int ThunderCost => ThunderProc ? 0 : ThunderBaseCost;
        // Only bridge a native rejection of an otherwise affordable Thunder III.
        internal bool LowMpAssist = true;
        internal int ThunderModifier => !LowMpAssist || Mp >= 800 || Mp < ThunderCost
            ? 0 : ThunderProc ? -100 : -50;
        internal bool FireParadox => Paradox && Element > 0;
        internal bool NativeParadox => Paradox && Element != 0;
        internal uint PlanKey(uint key) => key == 141 && FireParadox ? 25797u : Translate(key);
        internal double NextCharge => Charges >= 2 ? 0 : Math.Max(0,chargeAt-Time);
        internal double KeyDelay => Charges > 0 ? 0 : NextCharge;
        internal string State => $"MP={Mp} AF/UI={Element} UH={Hearts} PD={Paradox} Poly={Poly} SC={Sharp}/{Charges} F3P={FireProc} T3P={ThunderProc}";
        internal void Start(double now)
        {
            if (!clocksStarted)
            {
                clocksStarted = true;
                // These actor ticks continue even in the natural-MP diagnostic mode.
                lucidTick = now + rng.NextDouble()*3;
                dotTick = now + rng.NextDouble()*3;
                Trace?.Invoke($"clocks lucid={lucidTick:F3} thunder={dotTick:F3} mode={ProcMode}");
            }
            if (phase > 0 && double.IsPositiveInfinity(nextTick))
            {
                TickLength = phase;
                nextTick = now + phase;
            }
            Advance(now);
        }
        private void Drop()
        {
            Element = Hearts = 0;
            EnhancedFlare = false;
            Paradox = false;
            Expires = 0;
            NextPoly = double.PositiveInfinity;
        }
        private void Set(int stance)
        {
            if (stance == 0) { Drop(); return; }
            if (Element == 0) NextPoly = Time + 30;
            if ((Element == 3 && stance < 0) || (Element == -3 && Hearts == 3 && stance > 0))
            {
                Trace?.Invoke($"paradox t={Time:F3} from={Element} to={stance} hearts={Hearts} held={Paradox} available=True");
                Paradox = true;
            }
            if (stance < 0) EnhancedFlare = false;
            Element = Math.Max(-3,Math.Min(3,stance));
            Expires = Time + 15;
        }
        internal void Advance(double now)
        {
            if (now <= Time) return;
            while (true)
            {
                var due = Math.Min(Math.Min(nextTick,NextPoly), Math.Min(fontAt,chargeAt));
                due = Math.Min(due,Math.Min(pendingDot,Math.Min(lucidTick,dotTick)));
                if (Element != 0) due = Math.Min(due,Expires);
                if (due > now) break;
                Time = due;
                if (due == Expires) Drop();
                if (due == NextPoly) { Poly = Math.Min(2, Poly+1); NextPoly += 30; }
                if (due == chargeAt) { Charges++; chargeAt = Charges == 2 ? double.PositiveInfinity : due + 30; }
                if (due == pendingDot)
                {
                    dotPotency = pendingDotPotency;
                    dotIsArea = pendingAreaDot;
                    dotEnd = Time+(dotIsArea?18:30);
                    pendingDot = double.PositiveInfinity;
                }
                if (due == dotTick)
                {
                    dotTick += 3;
                    if (Time < dotEnd) AddPotency(Time,dotPotency);
                    if (Time < dotEnd && ProcMode != 0)
                    {
                        var roll = rng.NextDouble();
                        bool proc = ProcMode == 2 || roll < (dotIsArea ? .03 : .10);
                        if (proc) ThunderEnd = Time+40;
                        Trace?.Invoke($"thunder-dot t={Time:F3} roll={roll:F5} proc={proc} until={ThunderEnd:F3}");
                    }
                }
                if (due == lucidTick)
                {
                    lucidTick += 3;
                    if (Lucid && lucidCount < 7)
                    {
                        int old = Mp;
                        lucidCount++;
                        if (Element <= 0) Mp = Math.Min(10000,Mp+550);
                        Trace?.Invoke($"lucid t={Time:F3} tick={lucidCount}/7 el={Element} mp={old}->{Mp}");
                    }
                }
                if (due == fontAt)
                {
                    int old = Mp;
                    Mp = Math.Min(10000,Mp+3000);
                    fontAt = double.PositiveInfinity;
                    Trace?.Invoke($"font t={Time:F3} mp={old}->{Mp}");
                }
                if (due == nextTick)
                {
                    int regen = Element == -3 ? 6200 : Element == -2 ? 4700 : Element == -1 ? 3200 : Element == 0 ? 200 : 0;
                    int old = Mp;
                    Mp = Math.Min(10000,Mp+regen);
                    Trace?.Invoke($"tick t={Time:F3} el={Element} mp={old}->{Mp} gain={Mp-old}");
                    TickLength = 3;
                    nextTick += TickLength;
                }
            }
            Time = now;
            RefreshPps(now);
        }
        internal static bool IsProxy(uint id) => id == 157;
        // One DoT per target. Keep the old snapshot until the replacement lands.
        private bool dotIsArea, pendingAreaDot;
        internal const double T4Delay=34.0/30;
        internal static bool IsThunderKey(uint native) => native == 25880 || native == 156;
        internal static bool IsThunder(uint id) => id==153 || id==7420;
        internal static uint Translate(uint native) => native==156?7420u:native==25880?153u:native;
        internal static bool IsSpell(uint id)
        {
            switch (id)
            {
                case 141: case 142: case 152: case 153: case 154: case 3576: case 3577:
                case 159: case 162: case 25794: case 25795: case 7420:
                case 16505: case 16507: case 25797: case 7422: return true;
                default: return false;
            }
        }
        internal static bool Handles(uint id) => IsSpell(id) || IsProxy(id) || id == Virtual658.Sharp || id == 149 || id == 25796 || id == 16506 || id == 158 || id == 7562 || id == 3573;
        internal static bool IsFire(uint id) => id == 141 || id == 152 || id == 3577 || id == 25794 || id == 162;
        internal static bool IsIce(uint id) => id == 142 || id == 154 || id == 3576 || id == 25795 || id == 159;
        internal double Cast(uint id, bool freeCast, double speed)
        {
            if (freeCast || (id == 152 && FireProc) || (IsThunder(id) && ThunderProc) || (id == 25797 && Element < 0)) return 0;
            double seconds;
            switch(id)
            {
                case 152: case 154: seconds = 3.5; break;
                case 159: case 3577: seconds = 2.8; break;
                case 162: seconds = 4; break;
                case 25794: case 25795: case 16505: seconds = 3; break;
                case 141: case 142: case 153: case 7420: case 3576: case 25797: seconds = 2.5; break;
                default: return 0;
            }
            double adjusted = Math.Floor(seconds*speed*100+1e-7)/100;
            return (Element == -3 && IsFire(id)) || (Element == 3 && IsIce(id)) ? adjusted/2 : adjusted;
        }
        internal int Cost(uint id)
        {
            if (id == 16505) return Mp;
            if (id == 162) return Hearts>0 ? Mp*66/100 : Mp;
            if (IsThunder(id)) return ThunderCost;
            if (id == 25797) return Element > 0 ? 1600 : 0;
            if (IsFire(id)) return Element < 0 || (id == 152 && FireProc) ? 0 :
                (id == 152 ? 2000 : id == 25794 ? 1500 : 800) * (Element > 0 && Hearts == 0 ? 2 : 1);
            if (IsIce(id)) return Element > 0 ? 0 : (id == 142 ? 400 : id == 159 ? 1000 : 800) *
                (Element == -3 ? 0 : Element == -2 ? 2 : Element == -1 ? 3 : 4)/4;
            return 0;
        }
        internal string Check(uint id) => CheckCost(id,Cost(id));
        private string CheckCost(uint id,int cost)
        {
            if (!Handles(id)) return "未支持";
            if ((id == 3577 || id == 16505 || id == 162) && Element <= 0) return "缺少星极火";
            if ((id == 3576 || id == 16506 || id == 159) && Element >= 0) return "缺少灵极冰";
            if (id == 3573 && LeyRemaining>0) return "黑魔纹冷却中";
            if (id == 25797 && (!Paradox || Element == 0)) return "无悖论";
            if (id == 149 && (Element == 0 || Time+0.025 < transposeReady)) return "移位不可用";
            if (id == 25796 && (Element == 0 || Time < amplifierReady)) return "详述不可用";
            if ((id == 16507 || id == 7422) && Poly == 0) return "无通晓";
            if (id == 158 && FontRemaining>0) return $"魔泉冷却中，剩余 {FontRemaining:F2}s";
            if (id == 7562 && Time+.025 < lucidReady) return "醒梦冷却中";
            if ((IsProxy(id) || id == Virtual658.Sharp) && Charges < 1) return "激情咏唱无充能";
            return Mp < cost || ((id == 16505 || id == 162) && Mp < 800) ? "MP 不足" : null;
        }
        internal string Resolve(uint id) => ResolveQueued(id,IsThunder(id) && ThunderProc);
        // A Thundercloud accepted on the final frame stays free through the local queue.
        internal string ResolveQueued(uint id,bool thundercloud)
        {
            int cost = IsThunder(id) ? (thundercloud ? 0 : ThunderBaseCost) : Cost(id);
            var error = CheckCost(id,cost);
            if (error != null) return error;
            // Snapshot before the spell changes stance, buffs or hearts.
            if (IsSpell(id)) CapturePotency(id,thundercloud);
            Mp -= cost;
            if (IsFire(id) && id != 162 && Element > 0 && Hearts > 0 && cost != 0) Hearts--;
            switch (id)
            {
                case 7562:
                    lucidReady = Time+60;
                    LucidStart = Time+.623;
                    LucidEnd = LucidStart+21;
                    lucidCount = 0;
                    break;
                case Virtual658.Sharp:
                case 157:
                    if (Charges-- == 2) chargeAt = Time + 30;
                    SharpEnd = Time+30;
                    break;
                case 141:
                    if (Element < 0) Drop();
                    else { Set(Element+1); TryFireProc(); }
                    break;
                case 142: Set(Element > 0 ? 0 : Element-1); break;
                case 149: Set(-Math.Sign(Element)); transposeReady = Time+5; break;
                case 152: FireEnd = 0; Set(3); break;
                case 154: Set(-3); break;
                case 153: case 7420:
                    // A proc gained while a normal cast was in flight was not spent at input.
                    if (thundercloud) ThunderEnd = 0;
                    if (Sharp) ThunderEnd = Time+40;
                    SharpEnd = 0;
                    pendingAreaDot=id==7420;
                    pendingDot = Time+(pendingAreaDot?T4Delay:1.025);
                    break;
                case 158: fontAt = Time+.88; fontReady = Time+FontCooldown; break;
                case 3573: leyReady = Time+120; break;
                case 159: case 3576: Hearts = 3; break;
                case 25795: Set(-3); break;
                case 25794:
                    if (Element > 0) EnhancedFlare = true;
                    Set(3);
                    break;
                case 162: Hearts = 0; Set(3); break;
                case 16505: Set(3); break;
                case 16506: Set(Element-1); Hearts = Math.Min(3,Hearts+1); break;
                case 16507: case 7422: Poly--; break;
                case 25796: Poly = Math.Min(2,Poly+1); amplifierReady = Time+120; break;
                case 25797:
                    Paradox = false;
                    if (Element > 0) TryFireProc();
                    Set(Element+Math.Sign(Element));
                    break;
            }
            return null;
        }
        private void TryFireProc()
        {
            if (!Sharp && (ProcMode != 1 || rng.NextDouble() >= .40)) return;
            SharpEnd = 0;
            FireEnd = Time+30;
        }
    }
}
