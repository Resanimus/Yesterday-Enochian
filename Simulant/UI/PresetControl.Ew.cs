using Simulant.Content.Training;
using System;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    public partial class PresetControl
    {
        private bool _changingProfile;

        // The component switches are the only persisted source of visibility.
        // A profile is just a shortcut, so middle-click always survives a restart.
        private void ConfigurePractice(EwPractice practice)
        {
            var options = practice.Options;
            Control Find(string name) => options.Single(o => o.PropertyName == name).Control;
            var advanced = new[] { "EwGearSpeed", "EwCountdown", "EwLowMp" };
            var details = options.Skip(3).Where(o => !advanced.Contains(o.PropertyName)).ToList();
            var switches = details.Where(o => o.Control is CheckBox).ToArray();
            var gear = (CheckBox)Find("EwGearSpeed");
            var gcd = (TextBox)Find("EwGcd");
            gcd.TextAlign = HorizontalAlignment.Left;
            gcd.BorderStyle = BorderStyle.FixedSingle;
            gcd.Margin = new Padding(0, 6, 0, 3);
            var tick = (ComboBox)Find("FirstTick");
            var procs = (ComboBox)Find("EwProcs");
            var tickDiagnostic = tick.Items[tick.Items.Count - 1];
            var procDiagnostic = procs.Items[procs.Items.Count - 1];

            var mode = new ComboBoxEx { Name = "ewProfile", AccessibleName = "界面模式" };
            _optionEditor.ApplyStyle(mode);
            mode.Items.AddRange(new object[] { "原版沉浸", "非标练习", "完整监控", "自定义" });
            var label = new Label { Text = "界面模式" };
            _optionEditor.ApplyStyle(label);
            var more = new ButtonEx { Name = "ewDetails", Height = 30, Dock = DockStyle.Fill };
            var reset = new ButtonEx { Name = "ewResetLayout", Text = "重置位置", Height = 30, Dock = DockStyle.Fill };
            var extra = new ButtonEx { Name = "ewAdvanced", Height = 30, Dock = DockStyle.Fill };
            toolTip.SetToolTip(reset, "恢复全部八个组件的位置和尺寸，保留显示开关和本轮成绩。");
            toolTip.SetToolTip(mode, "原版沉浸显示图标、冰火秒数和咏唱条。非标练习增加跳蓝和 PPS。完整监控再加计时面板。");
            bool expanded = false, showAdvanced = false, reflecting = false;

            bool Included(string name, int profile)
            {
                if (name == "EwClock") return profile == 2;
                if (name == "EwTickHud" || name == "EwPpsHud") return profile >= 1;
                return true;
            }
            void ReflectMode()
            {
                if (_changingProfile) return;
                int index = 0;
                while (index < 3 && switches.Any(o => ((CheckBox)o.Control).Checked != Included(o.PropertyName, index)))
                    index++;
                reflecting = true;
                try { mode.SelectedIndex = index; }
                finally { reflecting = false; }
            }
            void Diagnostic(ComboBox combo, object item)
            {
                if (showAdvanced && !combo.Items.Contains(item)) combo.Items.Add(item);
                if (!showAdvanced && !Equals(combo.SelectedItem, item) && combo.Items.Contains(item))
                    combo.Items.RemoveAt(combo.Items.Count - 1);
            }
            void Arrange()
            {
                tableOptions.SuspendLayout();
                try
                {
                    more.Text = (expanded ? "−  " : "＋  ") + "组件显隐";
                    extra.Text = (showAdvanced ? "−  " : "＋  ") + "高级设置与诊断";
                    foreach (var option in options.Skip(3))
                    {
                        bool visible = details.Contains(option) ? expanded : showAdvanced;
                        var style = tableOptions.RowStyles[tableOptions.GetRow(option.Control)];
                        style.SizeType = visible ? SizeType.AutoSize : SizeType.Absolute;
                        style.Height = 0;
                        option.Label.Visible = option.Control.Visible = visible;
                    }
                    Diagnostic(tick, tickDiagnostic);
                    Diagnostic(procs, procDiagnostic);
                    gcd.Enabled = !gear.Checked;
                    options[0].Label.Text = gear.Checked ? "跟随装备咏速" : "基础 GCD（秒）";
                }
                finally { tableOptions.ResumeLayout(true); }
            }

            tableOptions.SuspendLayout();
            try
            {
                tableOptions.RowCount += 3;
                for (var i = 0; i < 3; i++) tableOptions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                int advancedRow = 6 + details.Count;
                foreach (var option in options.Skip(3).Reverse())
                {
                    int row = tableOptions.GetRow(option.Control) + (details.Contains(option) ? 2 : 3);
                    tableOptions.SetRow(option.Label, row);
                    tableOptions.SetRow(option.Control, row);
                }
                tableOptions.Controls.Add(label, 0, 4);
                tableOptions.Controls.Add(mode, 1, 4);
                tableOptions.Controls.Add(reset, 0, 5);
                tableOptions.Controls.Add(more, 1, 5);
                tableOptions.Controls.Add(extra, 0, advancedRow);
                tableOptions.SetColumnSpan(extra, 2);
                Arrange();
                ReflectMode();
            }
            finally { tableOptions.ResumeLayout(true); }

            more.Click += (_, __) => { expanded = !expanded; Arrange(); };
            extra.Click += (_, __) => { showAdvanced = !showAdvanced; Arrange(); };
            gear.CheckedChanged += (_, __) => Arrange();
            foreach (var option in switches)
                ((CheckBox)option.Control).CheckedChanged += (_, __) => ReflectMode();
            mode.SelectedIndexChanged += (_, __) =>
            {
                if (reflecting || mode.SelectedIndex < 0) return;
                if (mode.SelectedIndex == 3) { expanded = true; Arrange(); return; }
                _changingProfile = true;
                try
                {
                    foreach (var option in switches)
                        ((CheckBox)option.Control).Checked = Included(option.PropertyName, mode.SelectedIndex);
                }
                finally { _changingProfile = false; }
                SavePresetOptions();
            };
            reset.Click += (_, __) =>
            {
                if (_host == null || _host.Disposed) return;
                try
                {
                    _host.ResetEwLayout();
                    _ewHud?.Dispose();
                    _ewHud = null; // the next UI tick binds the same running model
                    _host.LogSim("[EW658] 已恢复组件位置和尺寸。");
                }
                catch (Exception error) { _host.LogWarning("重置界面失败：" + error.Message); }
            };
        }
    }
}
