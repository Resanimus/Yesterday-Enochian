using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Generic;

namespace Simulant.Content.Training
{
    // StrikingDummy owns the unique territory registration. Presets share its ID.
    [PhaseSelectionOrder(1)]
    internal sealed class EwPractice : StrikingDummy
    {
        public override string Name => "6.58 黑魔练习";
        public override string Author => "仿生石社区改版 · R13.1";
        public override DateTime LastUpdated => new DateTime(2026, 12, 16);
        public override int Level => 90;
        protected override bool Endwalker => true;
        public override string Description =>
            "昨日天语   /   Demo 0.1.0   ·   90 级单桩\n" +
            "催眠 → 暴雷　崩溃 → 霹雷　魔罩 → 激情咏唱\n" +
            "按住 Ctrl + Alt，左拖移动，右拖缩放，中键显隐。\n" +
            "界面开关即时生效。战斗设置在重置后生效。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new DecimalOption(nameof(EwGcd), "基础 GCD（秒）", 2.42, max: 2.50, min: 1.88, decimalPlaces: 2,
                hint: "输入不含魔纹的公共冷却。跟随装备时忽略此值。"),
            new ComboBoxOption<int>(nameof(FirstTick), "首次回蓝", 2500, new Map<int>
            {
                [2500] = "2.50 秒", [1200] = "1.20 秒", [500] = "0.50 秒",
                [1500] = "1.50 秒", [2000] = "2.00 秒", [3000] = "3.00 秒",
                [0] = "诊断 · 暂停自然回蓝"
            }),
            new ComboBoxOption<int>(nameof(EwProcs), "技能触发", 1, new Map<int>
            {
                [1] = "随机触发", [0] = "仅激情保证", [2] = "诊断 · 每跳雷云"
            }, "随机模式下暴雷 10%，霹雷 3%，火苗 40%。"),
            new CheckBoxOption(nameof(EwCastHud), "统一咏唱条", true),
            new CheckBoxOption(nameof(EwElementHud), "冰火倒计时", true),
            new CheckBoxOption(nameof(EwKeyHud), "暴雷图标", true),
            new CheckBoxOption(nameof(EwThunder4Hud), "霹雷图标", true),
            new CheckBoxOption(nameof(EwSharpHud), "激情图标", true),
            new CheckBoxOption(nameof(EwTickHud), "独立跳蓝条", true),
            new CheckBoxOption(nameof(EwPpsHud), "独立 PPS", true, "每秒更新一次，只统计主目标。"),
            new CheckBoxOption(nameof(EwClock), "完整计时面板", false),
            new CheckBoxOption(nameof(EwGearSpeed), "跟随装备咏速", false),
            new CheckBoxOption(nameof(EwCountdown), "咏唱数字倒计时", true, "始终正向填充。关闭时数字显示已咏唱秒数。"),
            new CheckBoxOption(nameof(EwLowMp), "低蓝雷系辅助", true, "低于 800 MP 时帮助雷系技能通过原生费用检查，其他图标也可能短暂变亮。")
        };

        [SimOption] public bool EwPpsHud { get; set; } = true;
        [SimOption] public int FirstTick { get; set; }
        [SimOption] public bool EwClock { get; set; }
        [SimOption] public bool EwCountdown { get; set; } = true;
        [SimOption] public bool EwCastHud { get; set; } = true;
        [SimOption] public bool EwKeyHud { get; set; } = true;
        [SimOption] public bool EwSharpHud { get; set; } = true;
        [SimOption] public bool EwTickHud { get; set; } = true;
        [SimOption] public bool EwElementHud { get; set; } = true;
        [SimOption] public bool EwThunder4Hud { get; set; } = true;
        [SimOption] public int EwProcs { get; set; }
        [SimOption] public bool EwLowMp { get; set; }
        [SimOption] public double EwGcd { get; set; } = 2.42;
        [SimOption] public bool EwGearSpeed { get; set; }
        internal Legacy658 CreateModel()
        {
            return new Legacy658(FirstTick / 1000.0)
            {
                ShowClock = EwClock,
                CountDown = EwCountdown,
                CastHud = EwCastHud,
                KeyHud = EwKeyHud,
                SharpHud = EwSharpHud,
                TickHud = EwTickHud,
                ElementHud = EwElementHud,
                Thunder4Hud = EwThunder4Hud,
                ProcMode = EwProcs,
                LowMpAssist = EwLowMp,
                BaseGcd = EwGearSpeed ? 0 : EwGcd,
                Trace = message => EwTrace.Write("[EW658] " + message)
            };
        }

        protected override void OnSoloReady(SimActor player, SimActor dummy)
        {
            if (player.Entity.Job != Game.FFCS.Client.Game.Character.Job.BLM || player.Entity.Level != 90)
            {
                _host.LogWarning("[EW658] 请切换至黑魔法师后重置木桩。本轮未启用旧规则。");
                return;
            }
            Scene.EntityManager.Ew = CreateModel();
            var mode = FirstTick == 0 ? "诊断：自然回蓝已暂停" : $"首跳 {FirstTick} ms";
            var speed = EwGearSpeed ? "跟随装备" : $"{EwGcd:F2} 秒";
            _host.LogSim($"[EW658] R13.1 90 级单桩就绪。基础 GCD={speed}。{mode}。原生悖论亮标，读条层={EwCastHud}，暴雷={EwKeyHud} 激情={EwSharpHud} 跳蓝={EwTickHud} 霹雷={EwThunder4Hud} 冰火={EwElementHud} PPS={EwPpsHud}。低蓝雷系={EwLowMp}。触发模式 {EwProcs}。日志 %LOCALAPPDATA%\\Simulant\\EW658。");
        }
    }
}
