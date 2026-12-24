// 2026-12-15. The opt-in pack retains its own rule level in a synced encounter.
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Runtime.PlayerActions.Jobs;
using CastTimeProc = Simulant.Game.FFCS.Client.Game.ActionManager.CastTimeProc;
using System;
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
namespace Simulant.Core
{
    internal sealed partial class SimActionService
    {
        internal Legacy658 ActiveEw(Character player)
        {
            var state = EncounterEntities?.Ew;
            return state != null && Enabled && player.Job == Job.BLM && player.Level == state.EncounterLevel ? state : null;
        }
        internal double EwNow => _scheduler?.ElapsedSeconds ?? 0;
        private (GameConnection Connection, EntityIdentity Player, Legacy658 Owner, int Before, int Applied)? _ewSpeed;

        private void RestoreEwSpeed()
        {
            var saved = _ewSpeed;
            _ewSpeed = null;
            if (!saved.HasValue || !GameInterop.IsReady ||
                !ReferenceEquals(saved.Value.Connection,GameInterop.Connection) ||
                _host.EntityProvider.GetMyself()?.Identity != saved.Value.Player) return;
            var speed = PlayerState.Instance().GetAttribute(PlayerAttribute.SpellSpeed);
            if (speed.Get() == saved.Value.Applied)
            {
                speed.Set(saved.Value.Before);
                EwTrace.Write($"[EW658] gcd-restored speed={saved.Value.Before}");
            }
        }

        // Scope the simulated spell-speed attribute to this encounter. Ley Lines still owns haste.
        private void UpdateEwSpeed(Character player)
        {
            var state = ActiveEw(player);
            if (_ewSpeed.HasValue && (_ewSpeed.Value.Owner != state || _ewSpeed.Value.Player != player.Identity))
                RestoreEwSpeed();
            if (state == null || state.Virtual != null || state.SpeedSampled || _ewSpeed.HasValue || !GameInterop.IsReady ||
                ActionManager.GetAdjustedRecastTimeFuncPtr == IntPtr.Zero) return;
            var ps = PlayerState.Instance();
            var speed = ps.GetAttribute(PlayerAttribute.SpellSpeed);
            int original = speed.Get();
            state.SpeedSampled = true;
            if (state.BaseGcd <= 0)
            {
                int ms = ActionManager.GetAdjustedRecastTime(ActionType.Action,141);
                if (ms >= 1300 && ms <= 2500)
                    lock (state) state.GearSpeedTier = 1000-(ms*2+2)/5;
                return;
            }
            int desired = Legacy658.SpeedForGcd(state.BaseGcd,400,1900);
            _ewSpeed = (GameInterop.Connection,player.Identity,state,original,desired);
            speed.Set(desired);
            int actual = ActionManager.GetAdjustedRecastTime(ActionType.Action,141);
            // Some level-synced profiles use the unsynced speed divisor. Only select that
            // profile if the measured, unbuffed recast agrees with it.
            if (ps.GetAttribute(PlayerAttribute.Haste).Get()==100)
            {
                if (!Legacy658.GcdMatches(state.BaseGcd,actual) && ps.CurrentLevel.Get()==100 &&
                    Math.Abs(actual-Legacy658.ExpectedRecast(desired,420,2780))<=1)
                {
                    desired = Legacy658.SpeedForGcd(state.BaseGcd,420,2780);
                    _ewSpeed = (GameInterop.Connection,player.Identity,state,original,desired);
                    speed.Set(desired);
                    actual = ActionManager.GetAdjustedRecastTime(ActionType.Action,141);
                }
                lock (state) state.ObservedBaseMs = actual;
                if (!Legacy658.GcdMatches(state.BaseGcd,actual))
                    _host.LogSim($"[EW658] 基础 GCD 设为 {state.BaseGcd:F2}，客户端回读 {actual} ms，请核对面板。");
            }
            EwTrace.Write($"[EW658] gcd-setting base={state.BaseGcd:F2} original={original} speed={desired} actualMs={actual}");
        }
        private sealed class LocalCast
        {
            internal Legacy658 Owner;
            internal ActionRequest Request;
            internal EntityIdentity Player;
            internal Vector2 Origin;
            internal double Snapshot;
        }
        private LocalCast _localCast;
        private double _ewRecovery;

        // Reuse Simulant's existing recast group. Only read the timer belonging to this spell.
        private void SampleEwGcd(Legacy658 state, ActionRequest request)
        {
            if (ActionManager.InstancePtr == IntPtr.Zero || ActionManager.GetRecastGroupFuncPtr == IntPtr.Zero) return;
            try
            {
                var manager=ActionManager.Instance;
                int group=manager.GetRecastGroup((int)ActionType.Action,request.ActionId);
                var timers=manager._cooldowns;
                if ((uint)group >= (uint)timers.Length) return;
                var value=(timers.Ptr + group*RecastDetail.Size).Read<RecastDetail>();
                if (!value.IsActive || value.ActionId!=request.ActionId) return;
                var now=EwNow;
                lock (state)
                    if (state.SampleGcd(request.SourceSequence,now,value.Total,value.Elapsed))
                        EwTrace.Write($"[EW658] gcd t={now:F3} seq={request.SourceSequence} total={value.Total:F3} elapsed={value.Elapsed:F3}");
            }
            catch (Exception ex)
            {
                EwTrace.Write($"[EW658] GCD estimate seq={request.SourceSequence} cause={ex.GetType().Name}");
            }
        }

        // Native Paradox is always instant, so the client may report no cast proc.
        // Ice needs neither buff. Fire spends Swiftcast before a Triplecast charge.
        internal static CastTimeProc ParadoxProc(int element,bool swift,bool triple)
            => element <= 0 ? CastTimeProc.None : swift ? CastTimeProc.Swiftcast :
                triple ? CastTimeProc.Triplecast : CastTimeProc.None;

        // Called under the service gate. No action is generated without a real local request.
        private bool PlanEw(Character player, ActionRequest request)
        {
            var state = ActiveEw(player);
            if (state == null) return false;
            var now = EwNow;
            var id = Legacy658.Translate(request.ActionId);
            if (_localCast != null || now + .025 < _ewRecovery)
            {
                player.RejectActionResult(request,572);
                _host.LogSim($"[EW658] 拒绝 {id}，仍在读条。");
                return true;
            }
            if (!Legacy658.Handles(id)) return false;
            bool checkParadox = request.ActionId == 25797 || request.ActionId == 141 || request.ActionId==156;
            bool swift = request.CastProc == CastTimeProc.Swiftcast ||
                (checkParadox && PlayerActionRules.HasStatus(player,GeneralActions.StatusId.即刻咏唱));
            bool triple = request.CastProc == CastTimeProc.Triplecast ||
                (checkParadox && PlayerActionRules.HasStatus(player,BlackMageActions.StatusId.三连咏唱));
            // Estimate spell-speed and Ley Lines using the existing spell GCD, never a weapon skill.
            int ms = Legacy658.IsSpell(id) && ActionManager.GetAdjustedRecastTimeFuncPtr != IntPtr.Zero ?
                ActionManager.GetAdjustedRecastTime(ActionType.Action, 141) :
                state.BaseGcd > 0 ? (int)Math.Round(state.BaseGcd*1000) : 2500;
            double ratio = ms >= 1300 && ms <= 2500 ? ms / 2500.0 : 1;
            string reason;
            lock (state)
            {
                state.Start(now);
                // Lock in the key mapping for this cast. Never re-interpret it after a stance timeout.
                id = state.PlanKey(request.ActionId);
                request.EwPlannedId = id;
                reason = state.Check(id);
                if (id == 25797) request.EwParadoxProc = ParadoxProc(state.Element,swift,triple);
                // Scathe is instant in the client. Check available cast buffs for Thunder IV.
                if (id==7420) request.EwParadoxProc = ParadoxProc(1,swift,triple);
                bool instant = request.EffectiveCastProc == CastTimeProc.Swiftcast ||
                    request.EffectiveCastProc == CastTimeProc.Triplecast;
                request.EwThundercloud = Legacy658.IsThunder(id) && state.ThunderProc;
                request.EwSeconds = (float)state.Cast(id,instant,ratio);
                request.EwStart = now;
                if (reason == null) state.BeginPps(now);
                if (reason == null && (Legacy658.IsSpell(id) || id == 16506))
                    state.BeginSpell(id,request.SourceSequence,now,request.EwSeconds,ratio*2.5);
                EwTrace.Write($"[EW658] input t={now:F3} seq={request.SourceSequence} id={id} el={state.Element} gcdMs={ms} planned={request.EwSeconds:F3} nativeCast={request.RequiresCast} proc={request.EffectiveCastProc} nextTick={state.TickIn:F3} key={request.ActionId} T3P={state.ThunderProc}");
            }
            if (reason != null)
            {
                player.RejectActionResult(request, reason == "MP 不足" ? 568u : 572u);
                _host.LogSim($"[EW658] {id} 未开始，{reason}");
                return true;
            }
            if (Legacy658.IsSpell(id) || id == 16506) SampleEwGcd(state,request);
            if (request.EwSeconds <= 0)
            {
                // Keep tracking a native Sleep cast until its own sequence appears.
                if (request.EwThundercloud && request.ActionId == 25880 && request.RequiresCast) return false;
                request.RequiresCast = false;
                return false;
            }
            if (request.RequiresCast) return false;
            // Current instant actions (Thunder and fire Paradox) have no native cast to resize.
            // Never construct a fake native cast. Confirm on the local timeline after the slide window.
            request.RequiresCast = true;
            _localCast = new LocalCast {
                Owner = state, Player = player.Identity, Request = request, Origin = player.Pos,
                Snapshot = now + Math.Max(0, request.EwSeconds - _host.Configuration.SlidecastWindow)
            };
            _ewRecovery = now + request.EwSeconds;
            _host.LogSim($"[EW658] 本地计时 {id} {request.EwSeconds:F3}s，非原生读条");
            return true;
        }

        private void UpdateEwCast(Character player, ushort cancel, uint dropped)
        {
            var pending = _localCast;
            if (pending == null) return;
            if (player.Identity != pending.Player || !ReferenceEquals(ActiveEw(player),pending.Owner))
            {
                _localCast = null;
                _ewRecovery = 0;
                return;
            }
            var now = EwNow;
            if (dropped != 0 || cancel == pending.Request.SourceSequence || player.HP == 0 ||
                (now < pending.Snapshot && Vector2.DistanceSquared(player.Pos,pending.Origin) > .0001f))
            {
                _localCast = null;
                _ewRecovery = 0;
                lock (pending.Owner) pending.Owner.CancelSpell(pending.Request.SourceSequence);
                player.RejectActionResult(pending.Request,572);
                _host.LogSim($"[EW658] 本地读条取消 {pending.Request.ActionId}");
                return;
            }
            if (now < pending.Snapshot) return;
            _localCast = null;
            QueueCapturedResult(player,pending.Request);
        }

        internal static float EwNativeDuration(float planned,float before,float progress,bool instantSleep)
        {
            if (!(before > 0 && before <= 6 && progress >= 0 && progress < before)) return 0;
            if (instantSleep) return Math.Min(before,progress+.01f);
            return progress < planned ? planned : 0;
        }

        private void AdjustEwCast(Character player, ActionRequest request)
        {
            bool instantSleep = request.EwThundercloud && request.ActionId == 25880;
            if (request.EwSeconds <= 0 && !instantSleep) return;
            var state = ActiveEw(player);
            if (state == null) return;
            var cast = player.Native.CastInfo;
            if (request.EwAdjusted && Math.Abs(cast.TotalCastTime.Get()-request.EwSeconds) <= .001f) return;
            if (request.EwAttempts >= 2) return;
            request.EwAttempts++;
            request.EwAdjusted = false;
            float before = 0;
            float progress = 0;
            float duration = 0;
            GameInterop.Connection?.RunInFrame(() =>
            {
                if (!Enabled || EncounterEntities?.Ew != state || !cast.IsCasting ||
                    cast.SourceSequence.Get() != request.SourceSequence ||
                    cast.ActionId.Get() != request.ActionId ||
                    (ushort)cast.ResponseSourceSequence.Get() == request.SourceSequence) return;
                before = cast.TotalCastTime.Get();
                progress = cast.CurrentCastTime.Get();
                duration = EwNativeDuration(request.EwSeconds,before,progress,instantSleep);
                if (duration <= 0) return;
                if (Math.Abs(before-duration) > .001f)
                {
                    cast.BaseCastTime.Set(duration);
                    cast.TotalCastTime.Set(duration);
                }
                request.EwAdjusted = true;
            });
            if (request.EwAdjusted)
            {
                var now = EwNow;
                lock (state)
                {
                    if (state.LastSequence == request.SourceSequence)
                        state.CastEnd=now-progress+request.EwSeconds;
                }
                SampleEwGcd(state,request);
                _host.LogSim($"[EW658] 原生 {request.ActionId} {before:F3}s → {duration:F3}s，回读 {cast.TotalCastTime.Get():F3}s progress={progress:F3} TC={instantSleep} seq={request.SourceSequence}");
            }
        }
    }
}
