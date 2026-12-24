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
                // The isolated trial owns its timeline. Here we only mirror its latest state.
                if (state.Virtual == null) state.Advance(host.PlayerActions.EwNow);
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
            if(state.Virtual!=null)
            {
                SyncTrialLey(player,state);
                SyncTrialBuffs(player,state);
                SyncTrialBar(player,state);
            }
        }

        // 737 is the timed field; 738 is an untimed presence flag. Do not infer either
        // from the visual effect or from the current client's ability cooldown.
        private static void SyncTrialLey(Character player,Legacy658 state)
        {
            var view=BarViews.GetValue(state,_=>new BarView());
            double now,left;
            bool inside;
            lock(state)
            {
                now=state.Time;
                left=state.Virtual.LeyStatusLeft;
                inside=state.Virtual.LeyBuff;
            }
            bool active=left>0;
            bool changed=active!=view.LeyPlaced || inside!=view.LeyInside;
            if(!changed && (!active || now<view.LeyProbe))return;
            if(now<view.LeyRetry)return;
            try
            {
                bool placed=TryGetStatus(player,StatusId.黑魔纹,out var field,player);
                bool ring=TryGetStatus(player,StatusId.魔纹环,out _,player);
                if(!inside && ring)RemoveStatus(player,StatusId.魔纹环,player);
                if(active && (!placed || left>field.RemainingTime+.35))
                    ApplyStatus(player,StatusId.黑魔纹,(float)left);
                else if(!active && placed)RemoveStatus(player,StatusId.黑魔纹,player);
                if(inside && !ring)ApplyStatus(player,StatusId.魔纹环,0);
                if(changed || active!=placed || inside!=ring)
                    EwTrace.Write($"[EW658] V1442 ley t={now:F3} remaining={left:F2} inside={inside} prior737={placed} prior738={ring}");
                view.LeyPlaced=active;
                view.LeyInside=inside;
                view.LeyProbe=now+.5;
            }
            catch(InvalidOperationException ex)
            {
                view.LeyRetry=now+1;
                EwTrace.Write("[EW658] V1442 ley sync "+ex.Message);
            }
        }

        private struct BuffView
        {
            internal double End,Probe,Retry;
            internal ushort Stacks;
        }

        private static void SyncTrialBuffs(Character player,Legacy658 state)
        {
            var view=BarViews.GetValue(state,_=>new BarView());
            Virtual658.TimedBuff triple,swift,ward;
            double now;
            lock(state)
            {
                now=state.Time;
                var trial=state.Virtual;
                triple=trial.PlayerBuff(Virtual658.Triple);
                swift=trial.PlayerBuff(Virtual658.Swift);
                ward=trial.PlayerBuff(Virtual658.Ward);
            }
            SyncTrialBuff(player,StatusId.三连咏唱,now,triple,ref view.Triple);
            SyncTrialBuff(player,GeneralActions.StatusId.即刻咏唱,now,swift,ref view.Swift);
            SyncTrialBuff(player,StatusId.魔罩,now,ward,ref view.Ward);
        }

        private static void SyncTrialBuff<T>(Character player,T id,double now,Virtual658.TimedBuff buff,
            ref BuffView view) where T:struct,Enum
        {
            double end=buff.Left>0 ? now+buff.Left : 0;
            bool changed=Math.Abs(end-view.End)>.001 || view.Stacks!=buff.Stacks;
            if(now<view.Retry || (!changed && (end==0 || now<view.Probe)))return;
            try
            {
                bool present=TryGetStatus(player,id,out var native,player);
                if(buff.NeedsWrite(present,native.Param,native.RemainingTime))
                {
                    if(buff.Left>0)ApplyStatus(player,id,(float)buff.Left,buff.Stacks,player);
                    else RemoveStatus(player,id,player);
                    EwTrace.Write($"[EW658] V1443 buff id={Convert.ToUInt16(id)} t={now:F3} left={buff.Left:F2} stacks={buff.Stacks}");
                }
                view.End=end;
                view.Stacks=buff.Stacks;
                view.Probe=now+.5;
            }
            catch(InvalidOperationException ex)
            {
                view.Retry=now+1;
                EwTrace.Write($"[EW658] V1443 buff {id} sync {ex.Message}");
            }
        }

        private sealed class BarView
        {
            internal BuffView Triple,Swift,Ward;
            internal bool LeyPlaced,LeyInside;
            internal double LeyProbe,LeyRetry;
            internal double CheckAt;
            internal double GcdProbe;
            internal uint GcdKey;
            internal ushort Sequence;
            internal int Blocked;
            internal readonly double[] Ends=new double[Virtual658.Slots.Length];
            internal readonly double[] Probes=new double[Virtual658.Slots.Length];
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Legacy658,BarView>
            BarViews=new System.Runtime.CompilerServices.ConditionalWeakTable<Legacy658,BarView>();

        private static void SyncTrialBar(Character player,Legacy658 state)
        {
            var trial=state.Virtual;
            if(!trial.Active || ActionManager.SetCooldownFuncPtr==IntPtr.Zero ||
                ActionManager.GetRecastGroupFuncPtr==IntPtr.Zero || ActionManager.GetMaxChargesFuncPtr==IntPtr.Zero)return;
            var view=BarViews.GetValue(state,_=>new BarView());
            System.Collections.Generic.List<(uint id,double elapsed,double period)> updates=null;
            bool checkGcd=false;
            uint spell=0;
            double spent=0,duration=0;
            lock(state)
            {
                var now=state.Time;
                if(now<view.CheckAt && view.Sequence==state.LastSequence &&
                    !(view.GcdKey!=0 && state.LastSpell==0))return;
                view.CheckAt=now+.06;
                int blocked=System.Threading.Volatile.Read(ref trial.Blocked);
                if(trial.BarGcd(out spell,out spent,out duration))
                {
                    checkGcd=view.Sequence!=state.LastSequence || view.GcdKey!=spell ||
                        blocked!=view.Blocked || now>=view.GcdProbe;
                    if(checkGcd)
                    {
                        view.GcdKey=spell;
                        view.GcdProbe=now+.16;
                    }
                }
                else if(view.GcdKey!=0)
                {
                    // CancelSpell clears LastSpell. On a normal expiry also finish any delayed mirror.
                    spell=view.GcdKey;
                    view.GcdKey=0;
                    duration=0;
                    checkGcd=true;
                }
                view.Sequence=state.LastSequence;
                for(int i=0;i<Virtual658.Slots.Length;i++)
                {
                    uint id=Virtual658.Slots[i];
                    if(!trial.BarTimer(id,out double elapsed,out double period))continue;
                    double end=now+period*(id==Virtual658.Triple?2:1)-elapsed;
                    bool changed=Math.Abs(view.Ends[i]-end)>.001;
                    // A later native rejection can clear a timer that was just mirrored.
                    if(!changed && blocked==view.Blocked && now<view.Probes[i])continue;
                    view.Ends[i]=end;
                    view.Probes[i]=now+(changed || blocked!=view.Blocked ? .22 : 3);
                    if(updates==null)updates=new System.Collections.Generic.List<(uint,double,double)>();
                    updates.Add((id,elapsed,period));
                }
                view.Blocked=blocked;
            }
            if(updates==null && !checkGcd)return;
            try
            {
                GameInterop.Connection?.RunInFrame(() =>
                {
                    var host=PluginHost.Instance;
                    if(!trial.Active || host==null || host.Disposed || !host.FirewallEnabled || host.IsSwitchingTerritory ||
                        !ReferenceEquals(host.PlayerActions.ActiveEw(player),state))return;
                    var manager=ActionManager.Instance;
                    var timers=manager._cooldowns;
                    if(checkGcd)
                    {
                        try { SyncTrialGcd(player,manager,spell,spent,duration); }
                        catch(Exception e) { EwTrace.Write($"[EW658] V1433 gcd error {e.Message}"); }
                    }
                    if(updates==null)return;
                    foreach(var update in updates)
                    {
                        var key=update.id;
                        int group=manager.GetRecastGroup((int)ActionType.Action,key);
                        // Keep ability timers separate from the shared spell group.
                        if((uint)group>=57 || group>=timers.Length)continue;
                        var ptr=timers.Ptr+group*RecastDetail.Size;
                        var before=ptr.Read<RecastDetail>();
                        if(before.IsActive && before.ActionId!=key && !(key==Virtual658.Ley && before.ActionId==36988))continue;
                        int max=Math.Max(1,(int)ActionManager.GetMaxCharges(key,0));
                        if(key==Virtual658.Triple ? max!=2 : key==Virtual658.Ley ? max>2 : max!=1)continue;
                        float total=(float)(update.period*max);
                        float elapsed=(float)Math.Max(.001,update.elapsed);
                        if(elapsed>=total || (before.IsActive && Math.Abs(before.Elapsed-elapsed)<.15 &&
                            Math.Abs(before.Total-total)<.01))continue;
                        manager.SetCooldown(ActionType.Action,key,elapsed,total);
                        var after=ptr.Read<RecastDetail>();
                        EwTrace.Write($"[EW658] V1432 bar-cd id={key} group={group} goal={elapsed:F2}/{total:F2} active={after.IsActive} read={after.Elapsed:F2}/{after.Total:F2}");
                    }
                });
            }
            catch(Exception e) { EwTrace.Write($"[EW658] V1432 bar-cd error {e.Message}"); }
        }

        private static void SyncTrialGcd(Character player,ActionManager manager,uint spell,double elapsed,double duration)
        {
            const int shared=57;
            var timers=manager._cooldowns;
            if(timers.Length<=shared || !Virtual658.Gcd(spell) ||
                manager.GetRecastGroup((int)ActionType.Action,spell)!=shared)return;
            var ptr=timers.Ptr+shared*RecastDetail.Size;
            var before=ptr.Read<RecastDetail>();
            bool finish=duration==0;
            if(finish)
            {
                if(!before.IsActive || before.ActionId!=spell || before.Total<1.3f || before.Total>2.55f)return;
                elapsed=duration=before.Total;
            }
            else if(before.IsActive)
            {
                if(before.ActionId!=0 && !Virtual658.Gcd(Virtual658.FromBar(before.ActionId)))return;
                if(Math.Abs(before.Elapsed-elapsed)<.075 && Math.Abs(before.Total-duration)<.005)return;
            }
            manager.SetCooldown(ActionType.Action,spell,(float)Math.Max(.001,elapsed),(float)duration);
            var after=ptr.Read<RecastDetail>();
            var cast=player.Native.CastInfo;
            EwTrace.Write($"[EW658] V1433 gcd id={spell} finish={finish} goal={elapsed:F3}/{duration:F3} active={after.IsActive} read={after.Elapsed:F3}/{after.Total:F3} casting={(bool)cast.IsCasting} lock={manager.AnimationLock.Get():F3}");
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
