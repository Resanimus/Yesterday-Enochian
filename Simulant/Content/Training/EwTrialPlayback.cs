using System;
using System.Collections.Generic;
using System.Diagnostics;
using Lumina.Data;
using Lumina.Excel.Sheets;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Simulation.Runtime.PlayerActions;
using Phase = Simulant.Simulation.Runtime.PlayerActions.TrialVisuals.Phase;
using ActionRow = Lumina.Excel.Sheets.Action;
using Actor = Simulant.Core.Entity.Character;

namespace Simulant.Content.Training
{
    // Resolves only animation resources. Never reads MP, cast/recast, charges or availability.
    internal sealed class EwTrialPlayback
    {
        private static readonly Dictionary<uint,string> Expected=new Dictionary<uint,string>
        {
            [141]="magic/thm_black/fire",
            [142]="magic/thm_black/blizzard",
            [149]="ability/thm_black/abl002",
            [152]="magic/thm_black/firega",
            [153]="magic/thm_black/thunderga",
            [154]="magic/thm_black/blizzarga",
            [155]="ability/thm_black/abl008",
            [156]="magic/thm_black/photonstrike",
            [157]="ability/thm_black/abl009",
            [158]="ability/thm_black/abl003",
            [159]="magic/thm_black/freeze",
            [162]="magic/thm_black/flare",
            [3573]="ability/thm_black/abl012",
            [3574]="ability/thm_black/abl013",
            [3576]="magic/thm_black/mgc001",
            [3577]="magic/thm_black/mgc002",
            [7419]="ability/thm_black/abl015",
            [7420]="magic/thm_black/mgc004",
            [7421]="ability/thm_black/abl016",
            [7422]="magic/thm_black/mgc005",
            [16505]="magic/thm_black/mgc006",
            [16506]="ability/thm_black/abl017",
            [16507]="magic/thm_black/mgc007",
            [25794]="magic/thm_black/mgc008",
            [25795]="magic/thm_black/mgc009",
            [25796]="ability/thm_black/abl018",
            [25797]="magic/thm_black/mgc010",
            [7559]="rol_common/rol029",
            [7560]="rol_common/rol030",
            [7561]="rol_common/rol031",
            [7562]="rol_common/rol032",
            [25880]="rol_common/rol045",
        };
        private sealed class Track
        {
            internal ushort Start,Loop,End;
            internal double Duration=double.PositiveInfinity;
            internal bool HasEffect;
            internal string Circle;
        }
        private readonly Dictionary<uint,Track> tracks = new Dictionary<uint,Track>();
        private readonly Action<string> log;
        private readonly bool motion,effects,extraFireMotion;
        private ushort idle,drawnIdle;
        private int posing;
        internal EwTrialPlayback(GameDataService data,bool motion,bool effects,bool circle,Action<string> log,
            double transition,bool extraFireMotion)
        {
            this.log=log;
            this.motion=motion;
            this.effects=effects;
            this.extraFireMotion=extraFireMotion;
            if (!(transition>=.30 && transition<=1)) transition=.60;
            var timelines=data.GetSheet<ActionTimeline>();
            var actions=data.GetSheet<ActionRow>();
            ushort Find(uint id,string key,out double seconds)
            {
                seconds=double.PositiveInfinity;
                if (id==0 || id>ushort.MaxValue || !timelines.TryGetRow(id,out var row) ||
                    row.Key.ExtractText()!=key) return 0;
                var file=data.GetFile<FileResource>("chara/action/"+key+".tmb");
                if (file==null) return 0;
                using(file.Reader)
                {
                    var info=ActionTimelineModel.ReadTimeline(file.Data);
                    if (info.LengthUnits>0) seconds=info.LengthUnits/30d;
                    log($"V142 track id={id} key={key} frames={info.LengthUnits} motion={info.HasAnimation} vfxRefs={ActionResource.ExtractVfxPaths(file.Data).Length}");
                }
                return (ushort)id;
            }
            idle=Find(3,"normal/idle",out _);
            drawnIdle=Find(34,"battle/idle",out _);
            foreach (var id in Virtual658.Slots)
            {
                var t=new Track();
                tracks[id]=t;
                try
                {
                    if (Virtual658.Gcd(id) && id!=16506 && id!=156 && id!=16507 && id!=7422)
                    {
                        bool raised=id!=141 && id!=142 && id!=152 && id!=153 && id!=154 && id!=Virtual658.Sleep;
                        var key=raised?"battle/magic_blk":"battle/magic_thm";
                        t.Start=Find(raised?94u:106u,key+"_start",out t.Duration);
                        t.Loop=Find(raised?95u:107u,key+"_loop",out _);
                        if (t.Start!=0 && t.Loop!=0) t.Duration=Math.Min(transition,t.Duration);
                        if (circle)
                        {
                            string path="vfx/common/eff/"+(raised?"cmbl":"cmth")+"_castx0c.avfx";
                            if (data.FileExists(path)) t.Circle=path;
                        }
                    }
                    var expected=Expected[id];
                    if (actions.TryGetRow(id,out var row))
                        t.End=Find(row.AnimationEnd.RowId,expected,out _);
                    // Do not play another action if this version has reassigned the id.
                    t.HasEffect=t.End!=0;
                    log($"V142 map id={id} intro={t.Start} loop={t.Loop} end={t.End} at={t.Duration:F3} effect={t.HasEffect} circle={t.Circle!=null}");
                }
                catch(Exception e) { log($"V142 map failed id={id} {e.Message}"); }
            }
        }
        internal double Intro(uint id) => tracks[id].Duration;
        // Fire IV's end timeline also contains VFX. A local replay without
        // target context can put a second explosion on the caster.
        internal bool ReplayEnd(uint id,bool targetSent) =>
            motion && tracks[id].End!=0 && (!targetSent || (id==Virtual658.Fire4 ? extraFireMotion :
                id==Virtual658.Fire3 || id==Virtual658.Thunder || Virtual658.Self(id)));
        internal TrialVisuals Attach(Actor player,Actor dummy,Func<bool> scene,Func<double> clock,
            bool holdLoop,Func<bool> sameWorld)
        {
            TrialPose pose=null;
            if (motion && holdLoop)
                pose=new TrialPose(player.TryHoldCastPose,
                    (track,version,release)=>sameWorld() && player.IsAlive && player.CheckCastPose(track,version,release),log);
            var weapon=motion ? new TrialWeapon(
                ()=>sameWorld() && player.IsAlive && player.Identity.Slot==0 && player.HP>0,
                ()=>player.IsWeaponDrawn,
                draw=>player.ActorControl(Simulant.Game.ActorControlCategory.ToggleWeapon,draw?1u:0u,1,1),log) : null;
            return new TrialVisuals((phase,n,id,due)=>
            {
                if (!scene() || !player.IsAlive || player.Identity.Slot!=0 || player.HP==0) return;
                var t=tracks[id];
                double now=clock();
                var watch=Stopwatch.StartNew();
                if (t.Circle!=null && phase!=Phase.Loop)
                {
                    try
                    {
                        VfxManager.Remove(this);
                        // Optional stationary preview only. A separate timeout also covers teardown.
                        if (phase==Phase.Intro)
                            VfxManager.ShowGroundEffect(t.Circle,player.Pos3D,player.Heading,this,4.0);
                    }
                    catch(Exception e) { log($"V142 circle failed n={n} {e.Message}"); }
                }
                ushort played=0;
                bool sent=false;
                void Motion(ushort track)
                {
                    if (!motion || track==0) return;
                    player.PlayBlendTimeline(track);
                    played=track;
                }
                void Idle()
                {
                    if (posing!=n) return;
                    posing=0;
                    Motion(player.IsWeaponDrawn?drawnIdle:idle);
                }
                if (phase==Phase.Cancel) Idle();
                else if (phase==Phase.Release)
                {
                    if (!dummy.IsAlive || dummy.HP==0) { Idle(); return; }
                    // Same visual-only path used by Simulant for a self timeline:
                    // empty effects, no request sequence, zero lock, then self motion.
                    if (effects && t.HasEffect)
                    {
                        try
                        {
                            player.ExecuteActionEffect(id,Virtual658.Self(id) || id==Virtual658.Aether ? player : dummy);
                            sent=true;
                        }
                        catch(Exception e) { log($"V142 effect failed n={n} id={id} {e.Message}"); }
                    }
                    if (ReplayEnd(id,sent))
                    {
                        try { Motion(t.End); posing=0; }
                        catch { Idle(); throw; }
                    }
                    else if (sent) posing=0; // Never cover a target-driven release with idle.
                    else Idle();
                }
                else if (motion && idle!=0 && drawnIdle!=0 && t.End!=0 && t.Start!=0)
                {
                    if (phase==Phase.Intro)
                    {
                        Motion(t.Start);
                        posing=n;
                    }
                    else if (posing==n)
                    {
                        pose?.Hold(n,t.Loop,now);
                        Motion(t.Loop);
                        log($"V142 loop n={n} mode={player.Mode} drawn={player.IsWeaponDrawn}");
                    }
                }
                log($"V142 play n={n} id={id} phase={phase} track={played} effect={sent} lateMs={(now-due)*1000:F2} callMs={watch.Elapsed.TotalMilliseconds:F2}");
            },Intro,log) { Pose=pose,Weapon=weapon };
        }
    }
}
