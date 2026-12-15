// 2026-12-15. Single-target adapter; dummy receives ordinary placeholder damage.
using System;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Geometry;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    internal sealed partial class BlackMageActions
    {
        private enum EwStatus : ushort { 雷云 = 164, 激情咏唱 = 867, 醒梦 = 1204 }

        // Owned by this training session. No changes to action data or the saved hotbar.
        private sealed class LowMpView
        {
            internal int Applied;
            internal double RefreshAt, SampleAt = double.PositiveInfinity;
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Legacy658,LowMpView>
            LowMpViews = new System.Runtime.CompilerServices.ConditionalWeakTable<Legacy658,LowMpView>();

        private static void SyncThunderCost(Character player,Legacy658 state,int modifier)
        {
            const WhiteMageActions.StatusId aid = WhiteMageActions.StatusId.无中生有;
            if (!LowMpViews.TryGetValue(state,out var view))
            {
                if (modifier == 0) return;
                view = LowMpViews.GetValue(state,_ => new LowMpView());
            }
            var now = state.Time;
            if (modifier != view.Applied || (modifier != 0 && now >= view.RefreshAt))
            {
                bool visible = TryGetStatus(player,aid,out var current,player);
                if (visible && (view.Applied == 0 || current.Param != unchecked((ushort)view.Applied)))
                {
                    // Leave unrelated status instances alone.
                    view.Applied = 0;
                    return;
                }
                if (modifier != 0)
                    ApplyStatus(player,aid,8f,unchecked((ushort)modifier));
                else if (visible)
                    RemoveStatus(player,aid);
                view.Applied = modifier;
                view.RefreshAt = now+7;
                view.SampleAt = now+.06;
            }
            if (now < view.SampleAt) return;
            view.SampleAt = double.PositiveInfinity;
            int native = ActionManager.GetActionCostFuncPtr == IntPtr.Zero ? -1 :
                ActionManager.GetActionCost(ActionType.Action,25880,1,0,1,0);
            EwTrace.Write($"[EW658] thunder-cost t={now:F3} mp={state.Mp} model={state.ThunderCost} modifier={view.Applied} native={native}");
        }

        private static void MirrorEwStatus(Character player,EwStatus id,double remaining)
        {
            bool visible = TryGetStatus(player,id,out var current,player);
            if (remaining <= 0)
            {
                if (visible) RemoveStatus(player,id);
                return;
            }
            if (!visible || remaining > current.RemainingTime + .35)
                ApplyStatus(player,id,(float)remaining);
        }

        private void AdvanceEw(Character player, Legacy658 state)
        {
            var host = PluginHost.Instance;
            string change = null;
            lock (state)
            {
                int mp = state.Mp, el = state.Element, poly = state.Poly;
                state.Advance(host.PlayerActions.EwNow);
                if (mp != state.Mp || el != state.Element || poly != state.Poly)
                    change = state.State;
            }
            if (change != null) host.LogSim("[EW658] 时钟 " + change);
            SyncEw(player,state);
        }

        private void SyncEw(Character player, Legacy658 state)
        {
            if (!ReferenceEquals(PluginHost.Instance.PlayerActions.ActiveEw(player),state)) return;
            var gauge = GetGauge();
            int mp, el, uh, poly, timer, modifier;
            bool pd;
            double fire,sharp,cloud,lucid;
            lock (state)
            {
                // Both phases expose the native key. AF cast timing belongs to the training clock.
                mp = state.Mp; el = state.Element; uh = state.Hearts; pd = state.NativeParadox; poly = state.Poly;
                modifier = state.ThunderModifier;
                timer = el == 0 ? 0 : Math.Min(30000,Math.Max(1,(int)((state.NextPoly-state.Time)*1000)));
                fire = state.FireEnd-state.Time;
                sharp = state.SharpEnd-state.Time;
                cloud = state.ThunderEnd-state.Time;
                lucid = state.Lucid ? state.LucidEnd-state.Time : 0;
            }
            // Publish one absolute value. Never add a delta computed from an older client sample.
            var observed = player.MP;
            if (observed != mp && mp >= 0 && mp <= player.MaxMp)
            {
                player.SetNetworkVitals(player.HP,checked((ushort)mp));
                EwTrace.Write($"[EW658] sync t={state.Time:F3} client={observed} model={mp} readback={player.MP}");
            }
            if ((sbyte)gauge.ElementStance != el) gauge.ElementStance.Set((sbyte)el);
            if ((byte)gauge.UmbralHearts != uh) gauge.UmbralHearts.Set((byte)uh);
            if ((byte)gauge.PolyglotStacks != poly) gauge.PolyglotStacks.Set((byte)poly);
            if ((bool)gauge.ParadoxActive != pd)
            {
                if (pd) gauge.ParadoxActive.Enable(); else gauge.ParadoxActive.Disable();
                EwTrace.Write($"[EW658] paradox-gauge t={state.Time:F3} el={el} hearts={uh} expected={pd} actual={(bool)gauge.ParadoxActive}");
            }
            if ((bool)gauge.EnochianActive != (el != 0))
            {
                if (el != 0) gauge.EnochianActive.Enable(); else gauge.EnochianActive.Disable();
            }
            if (Math.Abs((short)gauge.EnochianTimer - timer) > 300 || (timer == 0 && (short)gauge.EnochianTimer != 0))
                gauge.EnochianTimer.Set((short)timer);
            if (fire > 0 && !HasStatus(player,StatusId.火苗)) ApplyStatus(player,StatusId.火苗,(float)fire);
            if (fire <= 0 && HasStatus(player,StatusId.火苗)) RemoveStatus(player,StatusId.火苗);
            MirrorEwStatus(player,EwStatus.激情咏唱,sharp);
            MirrorEwStatus(player,EwStatus.雷云,cloud);
            MirrorEwStatus(player,EwStatus.醒梦,lucid);
            // Legacy Thunder III is unconditional. Never use Thunderhead, even during Thundercloud.
            if (HasStatus(player,StatusId.云砧)) RemoveStatus(player,StatusId.云砧);
            SyncThunderCost(player,state,modifier);
        }

        // Only adjust the timer just started by this accepted local use. The simulator
        // clears recasts on exit. Leave unknown groups or totals alone.
        private static void SyncEwRecast(Character player, Legacy658 state,uint key)
        {
            if (key!=3573 && key!=158) return;
            var tag=key==158?"font-cd":"ley";
            if (ActionManager.SetCooldownFuncPtr==IntPtr.Zero || ActionManager.GetMaxChargesFuncPtr==IntPtr.Zero) return;
            try
            {
                GameInterop.Connection?.RunInFrame(() =>
                {
                    if (!ReferenceEquals(PluginHost.Instance.PlayerActions.ActiveEw(player),state)) return;
                    var manager=ActionManager.Instance;
                    int group=manager.GetRecastGroup((int)ActionType.Action,key);
                    var timers=manager._cooldowns;
                    if ((uint)group >= (uint)timers.Length) return;
                    var ptr=timers.Ptr + group*RecastDetail.Size;
                    var before=ptr.Read<RecastDetail>();
                    var max=ActionManager.GetMaxCharges(key,0);
                    double started;
                    lock (state) started=state.Time+(key==158?state.FontRemaining-Legacy658.FontCooldown:state.LeyRemaining-120);
                    var age=PluginHost.Instance.PlayerActions.EwNow-started;
                    if(key==158)
                    {
                        if(Legacy658.MirrorFont(before.ActionId,before.IsActive,max,before.Total,before.Elapsed,age))
                            manager.SetCooldown(ActionType.Action,key,(float)age,Legacy658.FontCooldown);
                    }
                    else
                    {
                        float corrected=Legacy658.LeyElapsed(max,before.Total,before.Elapsed,age);
                        if (before.IsActive && before.ActionId==key && Math.Abs(before.Elapsed-corrected)>.001f)
                            manager.SetCooldown(ActionType.Action,key,corrected,before.Total);
                    }
                    var after=ptr.Read<RecastDetail>();
                    EwTrace.Write($"[EW658] {tag} max={max} total={before.Total:F3}->{after.Total:F3} elapsed={before.Elapsed:F3}->{after.Elapsed:F3}");
                });
            }
            catch (Exception ex) { EwTrace.Write($"[EW658] {tag} display {ex.GetType().Name}"); }
        }

        private bool BuildEw(ActionEffects main, Legacy658 state)
        {
            var host = PluginHost.Instance;
            var player = main.Caster;
            var request = main.Request;
            var id = request.EwPlannedId != 0 ? request.EwPlannedId : Legacy658.Translate(main.ActionId);
            var target = player;
            if (Legacy658.IsSpell(id) && !TryGetEnemy(player,request,out target)) return false;
            string failed, summary;
            double recharge;
            int prev, next, before;
            lock (state)
            {
                state.Advance(host.PlayerActions.EwNow);
                prev = state.Element;
                before = state.Mp;
                failed = state.ResolveQueued(id,request.EwThundercloud);
                if (id==159 || id==162 || id==25794 || id==25795 || id==7420)
                    EwTrace.Write($"[EW658] area seq={request.SourceSequence} id={id} ok={failed==null} el={prev}->{state.Element} hearts={state.Hearts} enhanced={state.EnhancedFlare}");
                EwTrace.Write($"[EW658] resolve t={state.Time:F3} seq={request.SourceSequence} id={id} mp={before}->{state.Mp} nextTick={state.TickIn:F3} client={player.MP}");
                recharge = state.KeyDelay;
                next = state.Element;
                summary = state.State;
            }
            if (failed != null)
            {
                player.RejectActionResult(request,572);
                host.LogSim($"[EW658] {id} 快照失败 {failed} {summary}");
                return false;
            }
            if (id==158) SyncEwRecast(player,state,id);
            if (id==3573)
            {
                PlaceLeyLines(main,30);
                SyncEwRecast(player,state,id);
                return true;
            }
            if (Legacy658.IsSpell(id))
            {
                if (main.ActionId != id) main.ActionId = id;
                if (id==7420)
                {
                    var hits=AddAreaDamage(player,request,WeaponAttackType,areaOrigin:target.Pos,
                        shape:ActionArea.Circle(5),selectedTarget:target,damageActionId:id);
                    main.AddHits(hits);
                    foreach(var hit in hits) ApplyThunder(main,hit.Target,(StatusId.霹雷,18f,(ushort)2000));
                }
                else if (id==159 || id==162 || id==25794 || id==25795)
                    main.AddHits(AddAreaDamage(player,request,WeaponAttackType,decayPercent:(byte)(id==162?40:0),selectedTarget:target));
                else main.AddDamage(target,WeaponAttackType);
                main.AddCombo(target);
                if (id == 153) ApplyThunder(main,target,(StatusId.暴雷,30f,(ushort)5000));
            }
            else main.EffectsFor(player);
            // One native key, two serial charges. Only block the key when both are spent.
            if (Legacy658.IsProxy(id))
            {
                if (recharge <= 0) RestoreCharges((ActionId)id);
                else ReduceCooldown((ActionId)id,(float)Math.Max(0,120-recharge));
                EwTrace.Write($"[EW658] sharp key={id} keyDelay={recharge:F3} {summary}");
            }
            if (prev != next) main.AddGauge(target,67,unchecked((byte)next));
            if (id == 25796) main.AddGauge(player,268,0);
            if (!request.EwThundercloud && request.EffectiveCastProc == ActionManager.CastTimeProc.Triplecast)
                ConsumeStatusStack(player,StatusId.三连咏唱);
            main.AnimationTarget = target;
            SyncEw(player,state);
            var label = Legacy658.IsProxy(id) ? "激情咏唱" : id == 7562 ? "醒梦" : ((ActionId)id).ToString();
            host.LogSim($"[EW658] t={host.PlayerActions.EwNow:F3} {label} ({request.ActionId}→{id}) {summary}");
            return true;
        }
    }
}
