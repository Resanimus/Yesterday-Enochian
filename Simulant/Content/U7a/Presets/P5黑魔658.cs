using Simulant.Core.Environment;
using Simulant.HistoricalJobs;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;
using Job=Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(5.005)]
    internal sealed class P5黑魔658 : P5完整
    {
        public override string Name=>"P5 完整 · 6.58 黑魔（实验）";
        public override string Author=>"阿洛（原机制） / 昨日天语";
        public override DateTime LastUpdated=>new DateTime(2026,12,23);
        public override string Description=>"请用黑魔法师进入。开场击倒解除、潘多拉可选中后启动 6.58 职业包。\n"+
            "100 级场景，90 级技能规则。固定攻击潘多拉，仅计算个人 PPS。\n"+
            "首领血量和结局沿用原 P5 时间轴。中途死亡需重新开始。";
        public override List<SimOptionBase> Options { get; }=new List<SimOptionBase>{
            new ComboBoxOption<Role8>(nameof(PlayerSlot),"小队位置",Role8.D4,new Map<Role8>{
                [Role8.D1]="D1",[Role8.D2]="D2",[Role8.D3]="D3",[Role8.D4]="D4"}),
            new CheckBoxOption(nameof(ClearEnding),"播放过本收尾",true),
            new DecimalOption(nameof(Gcd),"基础 GCD（秒）",2.42,max:2.5,min:1.88,decimalPlaces:2),
            new CheckBoxOption(nameof(InstantDespair),"魔改 · 绝望瞬发",false,"绝望无需读条，仍占 GCD、消耗全部 MP，保留即刻和三连。"),
            new CheckBoxOption(nameof(UseBridge),"卫月热键栏",true,"关闭时使用独立技能栏点击施放。"),
            new CheckBoxOption(nameof(NativeDisplay),"原生亮暗和 GCD",true),
            new TextBoxOption(nameof(Key1),"激情独立键","Ctrl+F5"),
            new CheckBoxOption(nameof(Exclusive),"屏蔽游戏同键",false),
            new CheckBoxOption(nameof(AlignFacing),"GCD 转向与面向判定",true),
            new DecimalOption(nameof(FacingLimit),"允许偏转角（度）",90,max:180,min:1,decimalPlaces:0),
            new CheckBoxOption(nameof(SwapIV),"炽炎 ↔ 冰澈",true),
            new CheckBoxOption(nameof(SwapArea),"核爆 ↔ 玄冰",true),
            new CheckBoxOption(nameof(RandomProcs),"自然触发火苗 / 雷云",true),
        };

        [SimOption] public double Gcd {get;set;}=2.42;
        [SimOption(IsOptional=true)] public bool InstantDespair {get;set;}
        [SimOption] public bool UseBridge {get;set;}=true;
        [SimOption] public bool NativeDisplay {get;set;}=true;
        [SimOption] public string Key1 {get;set;}="Ctrl+F5";
        [SimOption] public bool Exclusive {get;set;}
        [SimOption] public bool AlignFacing {get;set;}=true;
        [SimOption] public double FacingLimit {get;set;}=90;
        [SimOption] public bool SwapIV {get;set;}=true;
        [SimOption] public bool SwapArea {get;set;}=true;
        [SimOption] public bool RandomProcs {get;set;}=true;

        private HistoricalJobHost session;
        internal BlackMage658Pack Pack()=>new BlackMage658Pack
        {
            Gcd=Gcd,UseBridge=UseBridge,NativeDisplay=NativeDisplay,Key1=Key1,
            InstantDespair=InstantDespair,
            Key2="",Key3="",Key4="",Exclusive=Exclusive,AlignFacing=AlignFacing,
            FacingLimit=FacingLimit,SwapIV=SwapIV,SwapArea=SwapArea,RandomProcs=RandomProcs
        };

        protected override void PrepareExercise()
        {
            if(_host.EntityProvider.GetMyself()?.Job!=Job.BLM)
                throw new InvalidOperationException("请先切换到黑魔法师，再开始 6.58 黑魔练习。");
            base.PrepareExercise();
        }

        protected override void BeforeMainTimeline()
        {
            base.BeforeMainTimeline();
            // The original timeline owns the opening stun and targetable transition at t=0.
            ScheduleAtOrNow(.05,StartWhenReady,"等待潘多拉可选中");
        }

        private void StartWhenReady()
        {
            if(session!=null || !Scheduler.IsRunning || !Boss.IsActive || !_host.FirewallEnabled ||
                _host.IsSwitchingTerritory || !ReferenceEquals(_host.PlayerActions.EncounterEntities,Scene.EntityManager))return;
            if(!Boss.Entity.IsTargetable)
            {
                if(Now<5)Scheduler.ScheduleAfter(.1,StartWhenReady,"等待黑魔职业包目标");
                else throw new InvalidOperationException("潘多拉未进入可选中状态，请重新开始。");
                return;
            }
            session=HistoricalJobHost.Attach(_host,Scheduler,Scene.Party[Self],Boss,Level,EncounterHealth.Scripted,Pack());
        }

        protected override void OnStop()
        {
            try { session?.Dispose(); }
            finally { base.OnStop(); }
        }
    }
}
