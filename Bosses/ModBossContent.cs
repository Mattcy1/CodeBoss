using BTD_Mod_Helper.Api.Bloons;
using BTD_Mod_Helper.Api.Components;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Bloons;
using Il2CppAssets.Scripts.Models.Bloons.Behaviors;
using Il2CppAssets.Scripts.Simulation.Bloons;
using Il2CppAssets.Scripts.Unity;

namespace Bosses.BossAPI;

public abstract class ModBoss : ModBloon
{
    public abstract int SkullCount { get; }
    public abstract string HealthBar { get; }
    public virtual string IconGuid => GetTextureGUID(Icon);
    public virtual string PreviewIconGuid => GetTextureGUID(PreviewIcon);
    public abstract int Stars { get; }
    public abstract string CustomSkullIcon { get; }
    public abstract string HealthBarBackground { get; }
    public abstract string BossName { get; }
    public abstract int SpawnsRound { get; }
    public virtual int Prio { get; }
    static ModBoss()
    {
    }

    public override void Register()
    {
        base.Register();

        BloonModel bossBloonModel = Game.instance.model.GetBloon(Id);

        bossBloonModel.isBoss = true;
        bossBloonModel.tags = new string[] { "Moabs", "Bad", "Boss", "Sandbox" };

        bossBloonModel.BecomeModdedBoss(BossName);
        string registeredBossId = bossBloonModel.GetBossID();

        if (SkullCount > 0)
        {
            float[] skullPercentageValues = Hooks.CalculateHealthTriggerPercentages(SkullCount);
            HealthPercentTriggerModel skullTriggerModel = Game.instance.model.GetBloon("Bloonarius1").GetBehavior<HealthPercentTriggerModel>().Duplicate();
            skullTriggerModel.percentageValues = skullPercentageValues;
            skullTriggerModel.actionIds = new string[] { "ModdedSkull" + bossBloonModel.baseId };
            bossBloonModel.AddBehavior(skullTriggerModel);
        }

        float[] healthBarPercentageValues = Hooks.CalculateHealthTriggerPercentages(10);
        HealthPercentTriggerModel healthBarTriggerModel = Game.instance.model.GetBloon("Bloonarius1").GetBehavior<HealthPercentTriggerModel>().Duplicate();
        healthBarTriggerModel.percentageValues = healthBarPercentageValues;
        healthBarTriggerModel.actionIds = new string[] { "HealthBar" + bossBloonModel.GetBossID()};
        bossBloonModel.AddBehavior(healthBarTriggerModel);

        bossBloonModel.disallowCosmetics = true;
        bossBloonModel.AddInfo(SkullCount > 0, SkullCount, CustomSkullIcon, Stars, HealthBar, HealthBarBackground, BossName, Icon, registeredBossId, SpawnsRound, Id, Description, Prio, PreviewIcon);
    }
    public virtual void OnSpawn(Bloon bloon) { }
    public virtual void OnPop(Bloon bloon) { }
    public virtual void OnDamage(Bloon bloon) { }
    public virtual void OnLeak(Bloon bloon) { }
    public virtual void OnSkull(Bloon bloon) { }

    public override string Icon => Name + "-Icon";
    public virtual string PreviewIcon => Icon;
    public virtual string Description => "Default description for Boss " + Id + ".";
}