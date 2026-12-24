using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

using Simulant.Content.Training;
namespace Simulant.HistoricalJobs
{
    internal sealed class BlackMage658Pack : IHistoricalJobPack
    {
        public string Version=>"6.58";
        public Job JobId=>Job.BLM;
        public int RulesLevel=>90;
        private EwBarLink link;
        internal double Gcd { get; set; } = 2.42;
        internal bool FireStart { get; set; }
        internal bool InstantDespair { get; set; }
        internal bool UseBridge {get;set;} = true;
        internal bool NativeDisplay {get;set;} = true;
        internal bool AlignFacing {get;set;} = true;
        internal double FacingLimit {get;set;} = 90;
        internal bool SwapIV {get;set;} = true;
        internal bool SwapArea {get;set;} = true;
        internal bool Exclusive {get;set;}
        internal bool RandomProcs {get;set;} = true;
        internal bool Motion { get; set; } = true;
        internal bool HoldLoop { get; set; } = true;
        internal bool Effects { get; set; } = true;
        internal double Transition { get; set; } = .60;
        internal bool ExtraFireMotion { get; set; }
        internal bool Circle { get; set; }
        internal string Key1 { get; set; }
        internal string Key2 { get; set; }
        internal string Key3 { get; set; }
        internal string Key4 { get; set; }
        private Virtual658 trial;
        private readonly TrialPrecision precision=new TrialPrecision();

        internal Legacy658 CreateModel()
        {
            var state = new Legacy658(2.5) {
                BaseGcd=Gcd, CastHud=true, ShowClock=true, ProcMode=RandomProcs?1:0,
                Trace=s=>EwTrace.Write("[EW658] "+s)
            };
            trial = new Virtual658(state,FireStart) { Bindings=new[]{Key1,Key2,Key3,Key4},Bridge=UseBridge,
                Exclusive=Exclusive, SwapIV=SwapIV, SwapArea=SwapArea, NativeDisplay=NativeDisplay,
                InstantDespair=InstantDespair,
                AlignFacing=AlignFacing,FacingLimit=Math.Max(1,Math.Min(180,FacingLimit)) };
            return state;
        }

        public void Start(HistoricalJobHost scene)
        {
            var player=scene.Player;
            var target=scene.Target;
            var scheduler=scene.Scheduler;
            var entities=scene.Entities;
            var _host=scene.Plugin;
            if(entities.Ew!=null)throw new InvalidOperationException("已有职业扩展在运行。");
            var state=CreateModel();
            state.EncounterLevel=scene.EncounterLevel;
            var world=_host.WorldGeneration;
            var input=trial;
            input.Clock=()=>scheduler.ElapsedSeconds;
            bool SameWorld() => !_host.Disposed && _host.FirewallEnabled &&
                !_host.IsSwitchingTerritory && world==_host.WorldGeneration;
            bool SameScene() => SameWorld() &&
                ReferenceEquals(_host.PlayerActions.EncounterEntities,entities) && ReferenceEquals(entities.Ew,state);
            bool Current() => input.Active && scheduler.IsRunning && SameScene();
            bool Valid() => Current() && player.IsActive && target.IsActive && target.Entity.HP>0 &&
                player.Entity.HP>0 && player.Entity.Job==Job.BLM && player.Entity.Level==scene.EncounterLevel;

            double placed=double.NegativeInfinity;
            void Update(uint action,double received,string source,int osMs)
            {
                if (!Current()) { precision.Dispose(); input.Visuals?.Stop(scheduler.ElapsedSeconds); return; }
                if (!Valid())
                {
                    precision.Dispose();
                    input.Visuals?.Stop(scheduler.ElapsedSeconds);
                    lock(state) input.Stop();
                    _host.LogWarning("R15.0 职业模拟已结束，角色或目标已退场。");
                    return;
                }
                var pos=player.Pos;
                bool focused=_host.IsGameForeground;
                uint damage;
                double before,after;
                bool turn;
                var now=scheduler.ElapsedSeconds;
                // Read the live character rotation only on the snapshot tick, outside the model lock.
                double offset=input.FacingDue(now)
                    ? Virtual658.OffsetDegrees(player.Heading,Virtual658.Aim(pos,target.Pos)) : 0;
                lock(state)
                {
                    before=input.NextDeadline;
                    input.FacingOffset=offset;
                    if (action!=0 && focused) input.Press(action,received,now,pos,source,osMs);
                    else input.Step(now,pos,focused);
                    turn=input.TakeTurn();
                    damage=input.DrainDamage();
                    after=input.NextDeadline;
                }
                if(turn && focused && Valid() && Virtual658.Aim(pos,target.Pos) is float aim)
                {
                    player.Heading=aim;
                    state.Trace($"V1442 turn id={input.LastId} t={now:F3} aim={aim:F3}");
                }
                if (input.MoveTo.HasValue)
                {
                    var dest=input.MoveTo.Value;
                    input.MoveTo=null;
                    if (focused && Valid()) player.Pos=dest;
                }
                if (input.LeyActive && placed!=input.LeyStart && Valid())
                {
                    placed=input.LeyStart;
                    try
                    {
                        // Presentation only. No outgoing action, cast request or real cooldown.
                        var field=new ActionRequest(ActionRequestKind.Ground,0,0,Virtual658.Ley,
                            Game.FFCS.Client.Game.ActionType.Action,0,0,0,0,null,null,null);
                        entities.PlaceGroundAreaEffect(player.Entity,field,input.FieldLeft,377,3,null,
                            position:new System.Numerics.Vector3(input.LeyPoint,player.Pos3D.Z));
                    }
                    catch(Exception ex){ state.Trace("V143 field visual "+ex.Message); }
                }
                precision.Set(!double.IsInfinity(after));
                // Wake at a queue/capture deadline even if the regular polling interval is longer.
                if (after!=before && !double.IsInfinity(after) && Current())
                    scheduler.Schedule(after,()=>Update(0,0,null,0),"本地技能判定");
                if (input.Visuals!=null && Current())
                {
                    try { input.Visuals.Pump(scheduler.ElapsedSeconds,focused); }
                    catch(Exception e)
                    {
                        state.Trace("V142 playback disabled "+e.Message);
                        input.Visuals.Stop(scheduler.ElapsedSeconds);
                        input.Visuals=null;
                    }
                }
                if (damage!=0 && Valid())
                {
                    var lost=scene.Impact(damage);
                    state.Trace($"V14 impact t={scheduler.ElapsedSeconds:F6} potencyHp={lost} hits={input.HitCount}");
                }
            }
            void Poll()
            {
                Update(0,0,null,0);
                if (Current()) scheduler.ScheduleAfter(.012,Poll,"本地技能时钟");
            }
            input.Submit=(id,source,osMs)=>
            {
                var received=scheduler.ElapsedSeconds;
                if (!Current() || !_host.IsGameForeground || input.Editing) return;
                try { scheduler.ScheduleAfter(0,()=>Update(id,received,source,osMs),"虚拟栏输入"); }
                catch(InvalidOperationException) when(!scheduler.IsRunning) { }
            };
            entities.Ew=state;
            if (Motion || Effects || Circle)
            {
                try
                {
                    var playback=new EwTrialPlayback(Game.Data.GameDataService.Instance,Motion,Effects,Circle,state.Trace,Transition,ExtraFireMotion);
                    input.Visuals=playback.Attach(player.Entity,target.Entity,SameScene,input.Clock,HoldLoop,SameWorld);
                }
                catch(Exception e) { state.Trace("V142 init failed "+e.Message); }
            }
            if(UseBridge && _host.EwGamePid>0)
                link=new EwBarLink(_host.EwGamePid,input,()=>Current() && _host.IsGameForeground,state.Trace);
            _host.LogSim($"[EW658] V15 ready R15.0 gcd={Gcd:F2} fire={FireStart} swapIV={SwapIV} swapArea={SwapArea} nativeDisplay={NativeDisplay} queue=500ms direct=true motion={Motion} hold={HoldLoop} effects={Effects} circle={Circle} transition={Transition:F2} extraFireMotion={ExtraFireMotion} playback={input.Visuals!=null}");
            state.Trace($"R15 rules=6.58 level={scene.EncounterLevel} instantDespair={InstantDespair} facing={AlignFacing} limit={input.FacingLimit:F0}");
            Poll();
        }

        public void Dispose()
        {
            precision.Dispose();
            link?.Dispose();
            trial?.Visuals?.Stop(trial.Clock());
            trial?.Stop();
        }
    }
}
