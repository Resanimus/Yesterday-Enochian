using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using static Simulant.Utils.Maths;

namespace Simulant.Content.Training
{
    [SimTerritory(ArenaTerritoryId)]
    internal class StrikingDummy : SimPresetBase<SimScene>
    {
        protected override SimScene CreateScene(SimEntityManager entities) => new SimScene(_host, entities);

        internal const int ArenaTerritoryId = 1083;

        public override int TerritoryId => ArenaTerritoryId;
        public override string Name => "打木桩";
        public override string Author => "Simulant";
        public override DateTime LastUpdated => new DateTime(2026, 12, 4);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        protected virtual bool Endwalker => false;
        public override int Level => Probe90 || Options.OfType<CheckBoxOption>()
            .Any(o => o.PropertyName == nameof(Probe90) && o.GetValue()) ? 90 : 100;
        public override string Description => "用于测试战斗循环";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new CheckBoxOption(nameof(Probe90), "90 级单桩测试（现版规则）", false,
                "固定一只，不跟随、不反击。记录施法和 MP 变化。不会恢复历史技能。"),
            new CheckBoxOption(nameof(FollowPlayer), "跟随玩家", false),
            new ComboBoxOption<int>(nameof(SheepCount), "羊的数量", 1, new Map<int>
            {
                [1] = "1 只",
                [2] = "2 只",
                [4] = "4 只",
                [9] = "9 只",
                [25] = "你不要过来啊"
            })
        };

        private const uint SheepBaseId = 18344;
        private const uint SheepNameId = 13832;
        private const uint SheepMaxHp = 2_835_798;
        private const uint SheepAutoAttack = 0x9420;
        private const int GridSize = 10;
        private const int HalfGrid = GridSize / 2;
        private const float SheepHitboxRadius = 6;
        private const float AttackReach = 5;
        private const double AttackInterval = 3;
        private const double RangeCheckInterval = 0.1;
        private static readonly Vector2 Center = new Vector2(100, 100);

        [SimOption(IsOptional = true)] public bool Probe90 { get; set; }
        [SimOption(IsOptional = true)] public bool FollowPlayer { get; set; }
        [SimOption(IsOptional = true)] public int SheepCount { get; set; }

        protected override void BuildTimeline(SimTimeline timeline)
            => timeline.At(0, SpawnSheep, "生成羊");

        private void SpawnSheep()
        {
            var player = Scene.PrepareSoloParty(enterCombatOnHostileAction: true);
            Scene.EntityManager.TraceDummy90 = Probe90 || Endwalker;
            Scene.EntityManager.Ew = null;
            if (Probe90 || Endwalker)
            {
                Scene.SpawnEnemy(SheepBaseId, SheepNameId, 90, new Vector3(Center, 0),
                    (float)Center.HeadingTo(player.Pos), actor =>
                    {
                        actor.Entity.HitboxRadius = SheepHitboxRadius;
                        actor.SetPartyEnmity(alsoSetCombatTarget: false, 100);
                        actor.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                        OnSoloReady(player,actor);
                        Observe(player, null);
                    }, maxHp: 99_999_999);
                return;
            }
            var playerPosition = player.Pos;
            var offsets = GetSheepOffsets().ToArray();
            var sheep = new List<(SimActor Actor, double? AttackAt)>(offsets.Length);
            var allReady = SimScene.WhenAllActorsReady(offsets.Length, () => CheckAttacks(player, sheep));
            var followMode = FollowPlayer ? EnmityFollowMode.MoveAndFace : EnmityFollowMode.FacingOnly;

            foreach (var offset in offsets)
            {
                var position = Center + offset;
                Scene.SpawnEnemy(SheepBaseId, SheepNameId, 100, new Vector3(position, 0), (float)position.HeadingTo(playerPosition), actor =>
                {
                    actor.Entity.HitboxRadius = SheepHitboxRadius;
                    actor.SetPartyEnmity(alsoSetCombatTarget: false, 100);
                    actor.FollowTopEnmity = followMode;
                    sheep.Add((actor, null));
                    allReady();
                }, maxHp: SheepMaxHp);
            }
        }

        protected virtual void OnSoloReady(SimActor player, SimActor dummy)
            => _host.LogSim("[BLM90] 90 级单桩，当前版本技能。仅采样，不修改施法。");

        private void Observe(SimActor player, string previous)
        {
            if (!player.IsActive) return;
            var entity = player.Entity;
            var cast = entity.Native.CastInfo;
            string state = $"lv={entity.Level} mp={entity.MP}";
            if (cast.IsCasting)
                state += $" cast={cast.ActionId.Get()} total={cast.TotalCastTime.Get():F3}";
            var job = entity.Job;
            if (job == Game.FFCS.Client.Game.Character.Job.BLM)
            {
                try
                {
                    var gauge = PlayerActionRules.GetGauge<Game.FFCS.Client.Game.Gauge.BlackMageGauge>(job);
                    state += $" element={(sbyte)gauge.ElementStance} eno={(bool)gauge.EnochianActive}";
                }
                catch (InvalidOperationException) { state += " gauge=unavailable"; }
            }
            if (state != previous) _host.LogSim($"[BLM90] t={Scheduler.ElapsedSeconds:F3} {state}");
            Scheduler.Schedule(Scheduler.ElapsedSeconds + 0.1, () => Observe(player, state), "单桩采样");
        }

        private IEnumerable<Vector2> GetSheepOffsets()
        {
            switch (SheepCount)
            {
                case 2:
                    return new[] { new Vector2(-HalfGrid, 0), new Vector2(HalfGrid, 0) };
                case 4:
                    return new[]
                    {
                        new Vector2(0, -HalfGrid),
                        new Vector2(HalfGrid, 0),
                        new Vector2(0, HalfGrid),
                        new Vector2(-HalfGrid, 0)
                    };
                case 9:
                    return GridOffsets(HalfGrid, HalfGrid);
                case 25:
                    return GridOffsets(GridSize + HalfGrid, GridSize).Concat(GridOffsets(GridSize, GridSize));
                default:
                    return new[] { Vector2.Zero };
            }
        }

        private static IEnumerable<Vector2> GridOffsets(int halfWidth, int spacing)
        {
            for (var x = -halfWidth; x <= halfWidth; x += spacing)
            {
                for (var y = -halfWidth; y <= halfWidth; y += spacing)
                    yield return new Vector2(x, y);
            }
        }

        private void CheckAttacks(SimActor player, List<(SimActor Actor, double? AttackAt)> sheep)
        {
            if (!player.IsActive)
                return;

            var position = player.Pos;
            var hp = player.Entity.HP;
            var now = Scheduler.ElapsedSeconds;
            var nextCheck = now + RangeCheckInterval;
            for (var index = 0; index < sheep.Count; index++)
            {
                var (actor, attackAt) = sheep[index];
                // 每只羊在玩家进入自己的攻击范围后起算，出圈后重置。
                if (hp == 0 || !actor.IsActive || !IsInAttackRange(actor, position))
                {
                    sheep[index] = (actor, null);
                    continue;
                }

                var due = attackAt ?? now + AttackInterval;
                if (now >= due)
                {
                    Attack(actor, player);
                    hp = player.Entity.HP;
                    due = Scheduler.ElapsedSeconds + AttackInterval;
                }
                sheep[index] = (actor, due);
                nextCheck = Math.Min(nextCheck, due);
            }
            Scheduler.Schedule(nextCheck, () => CheckAttacks(player, sheep), "检查羊的普攻");
        }

        private static bool IsInAttackRange(SimActor sheep, Vector2 playerPosition)
        {
            var range = sheep.Entity.HitboxRadius + AttackReach;
            return Vector2.DistanceSquared(sheep.Pos, playerPosition) <= range * range;
        }

        private void Attack(SimActor sheep, SimActor player)
        {
            // 当前血量的 2%，舍去不足 1 点的部分。
            var damage = player.Entity.HP / 50;
            var effects = new List<ActionEffect>(1);
            PlayerActionRules.AddDamage(effects, SheepAutoAttack, weaponAttackType: 3, amount: damage);
            Scene.EntityManager.ResolveActionResults(sheep.Entity, null, player.Entity, SheepAutoAttack,
                new[] { (player.Entity, effects) }, animationLockOverride: 0.1f);
            player.TakeDamage(damage);
        }
    }
}
