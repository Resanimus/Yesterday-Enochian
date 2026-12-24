using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.HistoricalJobs
{
    // One instance per run. No static process-wide job or level overrides.
    internal interface IHistoricalJobPack : IDisposable
    {
        string Version { get; }
        Job JobId { get; }
        int RulesLevel { get; }
        void Start(HistoricalJobHost scene);
    }

    internal enum EncounterHealth { Scripted, TrainingDummy }

    internal sealed class HistoricalJobHost : IDisposable
    {
        internal readonly PluginHost Plugin;
        internal readonly SimScheduler Scheduler;
        internal readonly SimActor Player,Target;
        internal readonly int EncounterLevel;
        internal readonly EncounterHealth Health;
        private readonly IHistoricalJobPack pack;
        private bool disposed;
        internal SimEntityManager Entities=>Player.Manager;

        private HistoricalJobHost(PluginHost plugin,SimScheduler scheduler,SimActor player,SimActor target,
            int level,EncounterHealth health,IHistoricalJobPack pack)
        {
            Plugin=plugin; Scheduler=scheduler; Player=player; Target=target;
            EncounterLevel=level; Health=health; this.pack=pack;
        }
        internal static HistoricalJobHost Attach(PluginHost plugin,SimScheduler scheduler,
            SimActor player,SimActor target,int level,EncounterHealth health,IHistoricalJobPack pack)
        {
            if(player==null || target==null || !player.IsActive || !target.IsActive ||
               !ReferenceEquals(player.Manager,target.Manager) || !ReferenceEquals(player.Manager,plugin.PlayerActions.EncounterEntities) ||
               !plugin.FirewallEnabled || plugin.IsSwitchingTerritory || !scheduler.IsRunning ||
               player.Entity.Identity!=plugin.EntityProvider.GetMyself()?.Identity)
                throw new InvalidOperationException("本地模拟场景或角色不可用。");
            if(player.Entity.Job!=pack.JobId || player.Entity.Level!=level)
                throw new InvalidOperationException($"当前扩展需要 {pack.JobId}，场景等级 {level}。请切换职业后重试。");
            var scene=new HistoricalJobHost(plugin,scheduler,player,target,level,health,pack);
            try
            {
                pack.Start(scene);
                plugin.LogSim($"[EW658] R15 attach job={pack.JobId} version={pack.Version} rules={pack.RulesLevel} level={level} health={health}");
                return scene;
            }
            catch { scene.Dispose(); throw; }
        }

        internal static uint DamageToApply(EncounterHealth health,uint potency)
            => health==EncounterHealth.TrainingDummy ? potency : 0;
        internal uint Impact(uint potency)
        {
            var amount=DamageToApply(Health,potency);
            return !disposed && amount>0 && Target.IsActive ? Target.TakeDamage(amount) : 0;
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            pack.Dispose();
        }
    }
}
