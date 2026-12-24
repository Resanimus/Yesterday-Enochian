using Simulant.Core;
using Simulant.HistoricalJobs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Content.Training
{
    // Request shorter OS timer intervals only while a cast or queued key has a deadline.
    // This is a matched, temporary request. It does not spin or change the host's scheduler.
    internal sealed class TrialPrecision : IDisposable
    {
        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint ms);
        private bool held;
        internal void Set(bool needed)
        {
            if (held==needed) return;
            if (needed) held=timeBeginPeriod(1)==0;
            else { timeEndPeriod(1); held=false; }
        }
        public void Dispose() => Set(false);
    }

    [PhaseSelectionOrder(2)]
    internal sealed class EwVirtualTrial : StrikingDummy
    {
        protected override bool Endwalker => true;
        public override int Level => 90;
        public override DateTime LastUpdated => new DateTime(2026,12,23);
        public override string Name => "R15.0 α 6.58 黑魔 · 独立技能栏";
        public override string Author => "昨日天语 · 实验";
        public override string Description =>
            "32 个本地技能，进入时无属性。左键释放，右键以太步标记落点。\n"+
            "卫月桥接读取标准热键栏，激情单独设键。不覆盖已保存配置。\n"+
            "左键点悬浮激情。雷云时原生雷系键显示金色虚线。\n"+
            "Ctrl + Alt 拖动、缩放或中键隐藏。设置重置后应用。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new DecimalOption(nameof(Gcd),"基础 GCD（秒）",2.42, max:2.5,min:1.88,decimalPlaces:2),
            new CheckBoxOption(nameof(InstantDespair),"魔改 · 绝望瞬发",false,"绝望无需读条，仍占 GCD、消耗全部 MP，保留即刻和三连。"),
            new CheckBoxOption(nameof(UseBridge),"卫月热键栏",true,"配合 EnochianKeys 使用。开启时不注册备用热键。"),
            new CheckBoxOption(nameof(NativeDisplay),"原生亮暗和 GCD",true,"同步公共冷却。技能亮暗和雷云边框需新版卫月桥接。"),
            new CheckBoxOption(nameof(AlignFacing),"GCD 转向与面向判定",true,"对敌 GCD 实际起手时转向木桩。读条剩 0.5 秒时检查一次，关闭后两项均停用。"),
            new DecimalOption(nameof(FacingLimit),"允许偏转角（度）",90,max:180,min:1,decimalPlaces:0,hint:"从正对木桩算起，向左或向右超过这个角度时中断。180 度仅保留自动转向。"),
            new CheckBoxOption(nameof(SwapIV),"炽炎 ↔ 冰澈",true,"原生键位随冰火自动切换，火用炽炎，冰用冰澈。"),
            new CheckBoxOption(nameof(SwapArea),"核爆 ↔ 玄冰",true,"原生键位随冰火自动切换，火用核爆，冰用玄冰。"),
            new TextBoxOption(nameof(Key1),"激情独立键","Ctrl+F5"),
            new CheckBoxOption(nameof(Exclusive),"屏蔽游戏同键",false,"仅卫月联动时生效，仅针对激情的组合键。"),
            new CheckBoxOption(nameof(RandomProcs),"自然触发火苗 / 雷云",true,"关闭后仅激情确保触发。"),
            new CheckBoxOption(nameof(FireStart),"首键预置满蓝火 III",false,"仅供火阶段测试。"),
            new CheckBoxOption(nameof(Motion),"角色咏唱和释放动作",true,"只播放本机动作时间轴。"),
            new CheckBoxOption(nameof(HoldLoop),"保持蓄力姿势",true,"只在起手后至读条结束期间保持姿势。关闭后恢复 R14.2 单次播放。"),
            new CheckBoxOption(nameof(Effects),"释放与命中特效",true,"按技能播放自身或目标特效。关闭可单测动作。"),
            new DecimalOption(nameof(Transition),"蓄力切入（秒）",.60,max:1,min:.30,decimalPlaces:2),
            new CheckBoxOption(nameof(ExtraFireMotion),"炽炎补播自身动作",false,"仅供对照。开启后会再次播放含特效的自身动作，可能出现双重爆炸。"),
            new CheckBoxOption(nameof(Circle),"咏唱法阵（实验）",false,"固定在起手位置。建议先验证动作和命中，再单独开启。"),
            new TextBoxOption(nameof(Key2),"备用 · 暴雷","Ctrl+F6"),
            new TextBoxOption(nameof(Key3),"备用 · 炽炎","Ctrl+F7"),
            new TextBoxOption(nameof(Key4),"备用 · 爆炎","Ctrl+F8")
        };
        [SimOption] public double Gcd { get; set; } = 2.42;
        [SimOption] public bool FireStart { get; set; }
        [SimOption(IsOptional=true)] public bool InstantDespair { get; set; }
        [SimOption] public bool UseBridge {get;set;} = true;
        [SimOption] public bool NativeDisplay {get;set;} = true;
        [SimOption(IsOptional=true)] public bool AlignFacing {get;set;} = true;
        [SimOption(IsOptional=true)] public double FacingLimit {get;set;} = 90;
        [SimOption] public bool SwapIV {get;set;} = true;
        [SimOption] public bool SwapArea {get;set;} = true;
        [SimOption] public bool Exclusive {get;set;}
        [SimOption] public bool RandomProcs {get;set;} = true;
        [SimOption(IsOptional=true)] public bool Motion { get; set; } = true;
        [SimOption(IsOptional=true)] public bool HoldLoop { get; set; } = true;
        [SimOption(IsOptional=true)] public bool Effects { get; set; } = true;
        [SimOption(IsOptional=true)] public double Transition { get; set; } = .60;
        [SimOption(IsOptional=true)] public bool ExtraFireMotion { get; set; }
        [SimOption(IsOptional=true)] public bool Circle { get; set; }
        [SimOption] public string Key1 { get; set; }
        [SimOption] public string Key2 { get; set; }
        [SimOption] public string Key3 { get; set; }
        [SimOption] public string Key4 { get; set; }
        private HistoricalJobHost session;
        private BlackMage658Pack Pack()=>new BlackMage658Pack
        {
            Gcd=Gcd,
            FireStart=FireStart,
            InstantDespair=InstantDespair,
            UseBridge=UseBridge,
            NativeDisplay=NativeDisplay,
            AlignFacing=AlignFacing,
            FacingLimit=FacingLimit,
            SwapIV=SwapIV,
            SwapArea=SwapArea,
            Exclusive=Exclusive,
            RandomProcs=RandomProcs,
            Motion=Motion,
            HoldLoop=HoldLoop,
            Effects=Effects,
            Transition=Transition,
            ExtraFireMotion=ExtraFireMotion,
            Circle=Circle,
            Key1=Key1,
            Key2=Key2,
            Key3=Key3,
            Key4=Key4
        };
        internal Legacy658 CreateModel()=>Pack().CreateModel();
        protected override void OnSoloReady(SimActor player,SimActor dummy)
            =>session=HistoricalJobHost.Attach(_host,Scheduler,player,dummy,Level,EncounterHealth.TrainingDummy,Pack());
        protected override void OnStop()=>session?.Dispose();
    }
}
