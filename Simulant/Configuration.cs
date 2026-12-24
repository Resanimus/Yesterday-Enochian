using Simulant.Core.Environment;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

namespace Simulant
{
    /// <summary>插件全局配置；窗口编辑副本，保存成功后才替换当前配置。</summary>
    [XmlRoot("Simulant")]
    public sealed class Configuration
    {
        public SimActorBehaviorOptions SimulatedParty { get; set; } = new SimActorBehaviorOptions();
        public bool AutoInstallUpdates { get; set; } = true;
        public bool QuickControlsEnabled { get; set; } = true;
        public Keys GroundTeleportKey { get; set; } = Keys.OemSemicolon;
        public Point? QuickControlsLocation { get; set; }
        public bool ShouldSerializeQuickControlsLocation() => QuickControlsLocation.HasValue;
        // Pixel coordinates relative to the game client, never the saved game hotbar.
        public Rectangle? EwCastBounds { get; set; }
        public Rectangle? EwClockBounds { get; set; }
        public Rectangle? EwTickBounds { get; set; }
        public Rectangle? EwPpsBounds { get; set; }
        public Rectangle? EwVirtualBounds { get; set; }
        public Rectangle? EwTargetBounds { get; set; }
        public Rectangle? EwTrialSharpBounds { get; set; }
        public bool ShouldSerializeEwTargetBounds() => EwTargetBounds.HasValue;
        public bool ShouldSerializeEwTrialSharpBounds() => EwTrialSharpBounds.HasValue;
        public bool ShouldSerializeEwVirtualBounds() => EwVirtualBounds.HasValue;
        public bool ShouldSerializeEwPpsBounds() => EwPpsBounds.HasValue;
        public Rectangle? EwElementBounds { get; set; }
        public Rectangle? EwThunder4Bounds { get; set; }
        public bool ShouldSerializeEwElementBounds() => EwElementBounds.HasValue;
        public bool ShouldSerializeEwThunder4Bounds() => EwThunder4Bounds.HasValue;
        public bool ShouldSerializeEwTickBounds() => EwTickBounds.HasValue;
        public bool ShouldSerializeEwClockBounds() => EwClockBounds.HasValue;
        public Rectangle? EwThunderBounds { get; set; }
        public Rectangle? EwSharpBounds { get; set; }
        public bool ShouldSerializeEwCastBounds() => EwCastBounds.HasValue;
        public bool ShouldSerializeEwThunderBounds() => EwThunderBounds.HasValue;
        public bool ShouldSerializeEwSharpBounds() => EwSharpBounds.HasValue;
        public int SelectedTerritoryId { get; set; }
        public bool ShouldSerializeSelectedTerritoryId() => SelectedTerritoryId > 0;
        public string SelectedPhaseKey { get; set; }
        public double SimLatency { get; set; } = 0.35;
        public double SlidecastWindow { get; set; } = 0.50;
        public bool GenerateActLogs { get; set; }
        public bool DeveloperMode { get; set; }
        public string FfxivPath { get; set; } = string.Empty;
        public GameDataLanguage GameDataLanguage { get; set; } = GameDataLanguage.Auto;

        public StudioSettings Studio { get; set; } = StudioSettings.Default;

        public bool ShouldSerializeStudio() => !Studio.Equals(StudioSettings.Default);

        [XmlArrayItem("Preset")]
        public List<PresetConfiguration> Presets { get; set; } = new List<PresetConfiguration>();

        public bool ShouldSerializePresets() => Presets.Count != 0;

        /// <summary>读取指定单练保存的选项。使用默认设置的单练在配置中没有记录。</summary>
        internal PresetConfiguration OptionsFor<TPreset>() where TPreset : SimPresetBase
            => Presets.Find(preset => preset.Id == typeof(TPreset).FullName) ?? new PresetConfiguration();

        internal Configuration Copy()
        {
            if (SimulatedParty == null)
                throw new InvalidOperationException("全局配置缺少模拟队员设置。");

            if (double.IsNaN(SimLatency) || SimLatency < 0 || SimLatency > 1)
                throw new InvalidOperationException("模拟延迟必须在 0 到 1 秒之间。");

            if (double.IsNaN(SlidecastWindow) || SlidecastWindow < 0 || SlidecastWindow > 1)
                throw new InvalidOperationException("滑步窗口必须在 0 到 1 秒之间。");

            return new Configuration
            {
                SimulatedParty = SimulatedParty.Copy(),
                AutoInstallUpdates = AutoInstallUpdates,
                QuickControlsEnabled = QuickControlsEnabled,
                GroundTeleportKey = GroundTeleportKey,
                QuickControlsLocation = QuickControlsLocation,
                EwCastBounds = EwCastBounds,
                EwClockBounds = EwClockBounds,
                EwTickBounds = EwTickBounds,
                EwPpsBounds = EwPpsBounds,
                EwVirtualBounds = EwVirtualBounds,
                EwTargetBounds = EwTargetBounds,
                EwTrialSharpBounds = EwTrialSharpBounds,
                EwElementBounds = EwElementBounds,
                EwThunder4Bounds = EwThunder4Bounds,
                EwThunderBounds = EwThunderBounds,
                EwSharpBounds = EwSharpBounds,
                SelectedTerritoryId = SelectedTerritoryId,
                SelectedPhaseKey = SelectedPhaseKey,
                SimLatency = SimLatency,
                SlidecastWindow = SlidecastWindow,
                GenerateActLogs = GenerateActLogs,
                DeveloperMode = DeveloperMode,
                FfxivPath = FfxivPath?.Trim() ?? string.Empty,
                GameDataLanguage = GameDataLanguage,
                Studio = Studio.WithClampedSize(),
                Presets = (Presets ?? new List<PresetConfiguration>()).Where(preset => preset.Options.Count != 0)
                    .Select(preset => new PresetConfiguration
                    {
                        Id = preset.Id,
                        Options = preset.Options.Select(option => new PresetOptionConfiguration
                        {
                            Name = option.Name,
                            Value = option.Value
                        }).ToList()
                    }).ToList()
            };
        }

        /// <summary>只记录非默认选项；全部恢复默认时连同预设节点一起移除。</summary>
        internal bool UpdatePreset(string id, IEnumerable<KeyValuePair<string, string>> values)
        {
            var options = values.Where(value => !string.IsNullOrEmpty(value.Key) && value.Value != null)
                .Select(value => new PresetOptionConfiguration
                {
                    Name = value.Key,
                    Value = value.Value
                }).ToList();
            var previous = Presets.Find(preset => preset.Id == id);
            if (options.Count == (previous?.Options.Count ?? 0) && (previous == null ||
                options.Zip(previous.Options, (a, b) => a.Name == b.Name && a.Value == b.Value).All(equal => equal)))
                return false;

            Presets.RemoveAll(preset => preset.Id == id);
            if (options.Count != 0)
                Presets.Add(new PresetConfiguration
                {
                    Id = id,
                    Options = options
                });
            return true;
        }

        internal static Configuration Load(string path)
        {
            if (!File.Exists(path))
                return new Configuration();

            using (var reader = XmlReader.Create(path, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            }))
            {
                var config = ((Configuration)new XmlSerializer(typeof(Configuration)).Deserialize(reader)).Copy();
                config.MigrateEwPractice();
                return config;
            }
        }

        private void MigrateEwPractice()
        {
            string oldId = typeof(Content.Training.StrikingDummy).FullName;
            string newId = typeof(Content.Training.EwPractice).FullName;
            // Retired label settings must not reappear after upgrading either preset.
            foreach (var p in Presets.Where(p => p.Id == oldId || p.Id == newId))
                p.Options.RemoveAll(o => o.Name == "EwThunderLabel" || o.Name == "EwThunder4Label" || o.Name == "EwSharpLabel");
            var old = Presets.Find(p => p.Id == oldId);
            if (old == null) return;
            bool active = old.Options.Exists(o => o.Name == "Endwalker" && bool.TryParse(o.Value, out var on) && on);
            var moved = old.Options.Where(o => o.Name == "FirstTick" || o.Name?.StartsWith("Ew", StringComparison.Ordinal) == true).ToList();
            if (!active && moved.Count == 0) return;
            if (!Presets.Exists(p => p.Id == newId))
            {
                // R12 only serialized deviations from its defaults.
                void Default(string name, string value)
                {
                    if (!moved.Exists(o => o.Name == name))
                        moved.Add(new PresetOptionConfiguration { Name = name, Value = value });
                }
                Default("EwClock", "True");
                Default("EwPpsHud", "False");
                Presets.Add(new PresetConfiguration { Id = newId, Options = moved });
            }
            old.Options.RemoveAll(o => o.Name == "Endwalker" || moved.Contains(o));
            if (old.Options.Count == 0) Presets.Remove(old);
            if (active && SelectedPhaseKey == oldId) SelectedPhaseKey = newId;
        }

        internal void ClearEwLayout()
        {
            EwClockBounds = EwTickBounds = EwElementBounds = EwPpsBounds = null;
            EwTargetBounds = EwTrialSharpBounds = null;
            EwThunderBounds = EwThunder4Bounds = EwSharpBounds = EwCastBounds = null;
        }

        internal void Save(string path)
        {
            var snapshot = Copy();
            var fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            var temporary = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                using (var writer = XmlWriter.Create(temporary, new XmlWriterSettings
                {
                    Indent = true
                }))
                    new XmlSerializer(typeof(Configuration)).Serialize(writer, snapshot);

                // 完整写入临时文件后再替换，保存失败时保留上一份有效配置。
                if (File.Exists(fullPath))
                    File.Replace(temporary, fullPath, null);
                else
                    File.Move(temporary, fullPath);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }
    }

    public sealed class PresetConfiguration
    {
        [XmlAttribute]
        public string Id { get; set; }

        [XmlElement("Option")]
        public List<PresetOptionConfiguration> Options { get; set; } = new List<PresetOptionConfiguration>();

        internal T Read<T>(string name, T fallback) where T : struct, Enum
            => Enum.TryParse(Value(name), out T value) && Enum.IsDefined(typeof(T), value) ? value : fallback;

        internal bool Read(string name, bool fallback)
            => bool.TryParse(Value(name), out var value) ? value : fallback;

        private string Value(string name) => Options.Find(option => option.Name == name)?.Value;
    }

    public sealed class PresetOptionConfiguration
    {
        [XmlAttribute]
        public string Name { get; set; }

        [XmlText]
        public string Value { get; set; } = string.Empty;
    }
}
