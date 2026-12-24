// Single-target 6.58 potency, from miyehn/ffxiv-blm-rotation-endwalker 38c81a2.
// See Legacy658.MIT.txt. No training dummy HP, combat-log damage or random multipliers.
using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    internal sealed partial class Legacy658
    {
        private readonly List<(double At,decimal Amount)> pendingHits = new List<(double,decimal)>();
        private double ppsStart = double.NaN;
        private long ppsSeconds;
        private decimal totalPotency, dotPotency, pendingDotPotency;
        internal decimal Pps { get; private set; }
        internal int GearSpeedTier;
        internal bool SpeedSampled;

        internal void BeginPps(double now)
        {
            if (double.IsNaN(ppsStart)) ppsStart=now;
        }

        private void AddPotency(double at,decimal amount)
        {
            if (amount>0 && !double.IsNaN(ppsStart))
            {
                pendingHits.Add((at,amount));
                Virtual?.AddImpact(at,amount);
            }
        }

        private void CapturePotency(uint id,bool thundercloud)
        {
            decimal potency;
            double delay;
            switch(id)
            {
                case 141: potency=180; delay=1.871; break;
                case 142: potency=180; delay=.846; break;
                case 152: potency=260; delay=1.292; break;
                case 153: potency=thundercloud ? 400 : 50; delay=1.025; break;
                case 7420: potency=thundercloud ? 170 : 50; delay=T4Delay; break;
                case 154: potency=260; delay=.890; break;
                case 159: potency=120; delay=.664; break;
                case 162: potency=EnhancedFlare ? 280 : 220; delay=1.157; break;
                case 25794: potency=140; delay=1.154; break;
                case 25795: potency=140; delay=1.158; break;
                case 3576: potency=310; delay=1.156; break;
                case 3577: potency=310; delay=1.159; break;
                case 7422: potency=600; delay=1.158; break;
                case 16505: potency=340; delay=.556; break;
                case 16507: potency=880; delay=.630; break;
                case 25797: potency=500; delay=.624; break;
                default: return;
            }
            decimal mod=Element==0 ? 1m : 1.23m;
            // Despair is fire-aspected even though it has a separate all-MP rule.
            if (IsFire(id) || id==16505)
                mod*=Element>0 ? 1.2m+.2m*Element : 1m+.1m*Element;
            else if (IsIce(id) && Element>0)
                mod*=1m-.1m*Element;
            if (IsThunder(id))
            {
                int tier = BaseGcd>0 ? (SpeedForGcd(BaseGcd,400,1900)-400)*130/1900 : GearSpeedTier;
                pendingDotPotency = (id==7420?20m:35m)*mod*(1000+tier)/1000m;
            }
            AddPotency(Time+delay,potency*mod);
        }

        // Keep just the current partial second and projectiles still in flight.
        // The same half-open interval [start,end) is used by the standalone calculator.
        internal decimal PotencyBefore(double end)
        {
            decimal result=totalPotency;
            foreach(var hit in pendingHits) if(hit.At<end) result+=hit.Amount;
            return result;
        }

        private void RefreshPps(double now)
        {
            if (double.IsNaN(ppsStart)) return;
            long seconds=(long)Math.Floor(now-ppsStart);
            if (seconds<=ppsSeconds) return;
            var end=ppsStart+seconds;
            for(int i=pendingHits.Count-1;i>=0;i--)
            {
                if(pendingHits[i].At>=end) continue;
                totalPotency+=pendingHits[i].Amount;
                pendingHits.RemoveAt(i);
            }
            ppsSeconds=seconds;
            Pps=totalPotency/seconds;
            Trace?.Invoke($"pps t={end:F3} seconds={seconds} potency={totalPotency:F5} value={Pps:F2}");
        }
    }
}
