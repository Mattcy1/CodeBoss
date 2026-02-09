using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.Components;
using BTD_Mod_Helper.Api.Enums;
using BTD_Mod_Helper.Api.Hooks;
using BTD_Mod_Helper.Api.Hooks.BloonHooks;
using BTD_Mod_Helper.Extensions;
using CodeBoss;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Data;
using Il2CppAssets.Scripts.Data.Legends;
using Il2CppAssets.Scripts.Models.Bloons;
using Il2CppAssets.Scripts.Models.Profile;
using Il2CppAssets.Scripts.Models.Rounds;
using Il2CppAssets.Scripts.Simulation.Bloons;
using Il2CppAssets.Scripts.Simulation.Bloons.Behaviors;
using Il2CppAssets.Scripts.Simulation.Factory;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Simulation.Towers.Projectiles;
using Il2CppAssets.Scripts.Simulation.Track;
using Il2CppAssets.Scripts.Unity;
using Il2CppAssets.Scripts.Unity.UI_New.Achievements;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppAssets.Scripts.Unity.UI_New.InGame.BloonMenu;
using Il2CppNewtonsoft.Json;
using Il2CppTMPro;
using MelonLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Bosses.BossAPI.BossAPI;
using static Il2CppAssets.Scripts.Utils.ObjectCache;
using Info = BTD_Mod_Helper.Api.Components.Info;

namespace Bosses.BossAPI;

public class BossAPI
{
    //Store the skulls
    public static List<ModHelperImage> skullUIs = new List<ModHelperImage>();

    //Creates the infos
    public class BossInfo
    {
        public Bloon Boss { get; set; }
        public bool HasSkull { get; set; }
        public int SkullsCount { get; set; }
        public string SkullIcon { get; set; }
        public int StarsCount { get; set; }
        public string HealthBarIcon { get; set; }
        public string HealthBarBackground { get; set; }
        public string DisplayName { get; set; }
        public string BossIcon { get; set; }
        public string BossPreviewIcon { get; set; }
        public string BossID { get; set; }
        public int SpawnRound { get; set; }
        public string BossToSpawn { get; set; }
        public string Description { get; set; }
        public int Prio { get; set; }
    }

    public static List<BossInfo> BossInfos = new List<BossInfo>();

    public static Dictionary<int, BossInfo> roundsSpawn = new Dictionary<int, BossInfo>();

    public static int RoundsUntilNextBoss = 0;

    public static int NearestBoss = 0;

    public static int elaspedRound = 0;

    public static BossInfo diedTo = null;

    public static List<int> HighestPrio = new List<int>();
}
public class Hooks
{
    //Updates Health Bar
    [HookTarget(typeof(BloonDamageHook), HookTargetAttribute.EHookType.Postfix)]
    [HookPriority(HookPriorityAttribute.Higher)]
    public static bool BloonDamagePostfix(Bloon @this, ref float totalAmount, Projectile projectile, ref bool distributeToChildren, ref bool overrideDistributeBlocker, ref bool createEffect, Tower tower, BloonProperties immuneBloonProperties, BloonProperties originalImmuneBloonProperties, ref bool canDestroyProjectile, ref bool ignoreNonTargetable, ref bool blockSpawnChildren, HookNullable<int> powerActivatedByPlayerId)
    {
        foreach (var bossInfo in BossInfos)
        {
            if (@this.bloonModel.IsModdedBoss())
            {
                if (@this.bloonModel.GetPrio() == HighestPrio[0])
                {
                    if(BossUI.instance == null)
                    {
                        BossUI.CreateBossBar(bossInfo);
                    }

                    BossUI.HandleUI(@this);
                }

                foreach (var boss in ModContent.GetContent<ModBoss>())
                {
                    if (boss.Id == @this.bloonModel.baseId)
                    {
                        boss.OnDamage(@this);
                    }
                }
            }
        }

        return true;
    }
    public static T StartMonobehavior<T>() where T : MonoBehaviour
    {
        var obj = InGame.instance.GetInGameUI().AddComponent<T>();

        return obj as T;
    }

    //Handle spawn
    [HarmonyPatch(typeof(InGame), nameof(InGame.RoundStart))]
    public class MakeBossSpawn
    {
        [HarmonyPostfix]

        public static void Postfix(InGame __instance)
        {
            foreach (var bossInfo in BossInfos)
            {
                var r = __instance.bridge.GetCurrentRound();

                var upcoming = BossInfos.Where(b => b.SpawnRound > r).Select(b => b.SpawnRound);

                if (!upcoming.Any())
                    return;

                int nearestBoss = upcoming.Min();

                RoundsUntilNextBoss = nearestBoss - r - 1;

                RoundBossUI.UpdateRoundsUI();

                if (r == bossInfo.SpawnRound - 1)
                {
                    InGame.instance.SpawnBloons(bossInfo.BossToSpawn, 1, 0);
                }
            }
        }
    }

    //Create Round UI
    [HarmonyPatch(typeof(InGame), nameof(InGame.StartMatch))]
    public class RoundUIHandler
    {
        [HarmonyPostfix]

        public static void Postfix(InGame __instance)
        {
            roundsSpawn.Clear();

            foreach (var bossInfo in BossInfos)
            {
                if (!roundsSpawn.ContainsKey(bossInfo.SpawnRound))
                {
                    roundsSpawn.Add(bossInfo.SpawnRound, bossInfo);
                }

                if (!HighestPrio.Contains(bossInfo.Prio))
                {
                    HighestPrio.Add(bossInfo.Prio);

                    HighestPrio = HighestPrio.OrderByDescending(p => p).ToList();
                }
            }

            if (roundsSpawn.Count == 0)
            {
                MelonLogger.Warning("RoundSpawn dictionary is empty!");
                return;
            }

            int lowestRound = roundsSpawn.Keys.Min();
            BossInfo FirstBossToSpawn = roundsSpawn[lowestRound];

            if (RoundBossUI.instance != null)
                RoundBossUI.instance.Close();

            elaspedRound = __instance.bridge.GetCurrentRound();

            RoundBossUI.CreateRoundsUI(FirstBossToSpawn);

            NearestBoss = lowestRound - elaspedRound;
        }
    }

    //Create Round UI
    [HarmonyPatch(typeof(InGame), nameof(InGame.Restart))]
    public class Restart
    {
        [HarmonyPostfix]

        public static void Postfix(InGame __instance)
        {
            foreach (var bossInfo in BossInfos)
            {
                if (!roundsSpawn.ContainsKey(bossInfo.SpawnRound))
                {
                    roundsSpawn.Add(bossInfo.SpawnRound, bossInfo);
                }

                if (!HighestPrio.Contains(bossInfo.Prio))
                {
                    HighestPrio.Add(bossInfo.Prio);

                    HighestPrio = HighestPrio.OrderByDescending(p => p).ToList();
                }
            }

            if (roundsSpawn.Count == 0)
            {
                MelonLogger.Warning("RoundSpawn dictionary is empty!");
                return;
            }

            int lowestRound = roundsSpawn.Keys.Min();
            BossInfo FirstBossToSpawn = roundsSpawn[lowestRound];

            if (RoundBossUI.instance != null)
                RoundBossUI.instance.Close();

            elaspedRound = __instance.bridge.GetCurrentRound();

            RoundBossUI.CreateRoundsUI(FirstBossToSpawn);

            NearestBoss = lowestRound - elaspedRound;
        }
    }



    //Runs on boss spawn function and create the ui
    [HarmonyPatch(typeof(Bloon), nameof(Bloon.OnSpawn))]
    public class HandleBossSpawn_Pacth
    {
        [HarmonyPostfix]

        public static void Postfix(Bloon __instance)
        {
            foreach (var bossInfo in BossInfos)
            {
                if (!HighestPrio.Contains(bossInfo.Prio))
                {
                    HighestPrio.Add(bossInfo.Prio);

                    HighestPrio = HighestPrio.OrderByDescending(p => p).ToList();
                }

                if (__instance.bloonModel.IsModdedBoss() && bossInfo.BossToSpawn == __instance.bloonModel.baseId)
                {
                    bossInfo.Boss = __instance;

                    bool anyModdedBossAlive = InGame.instance.GetBloons().Any(b => b.bloonModel.IsModdedBoss());

                    if (!anyModdedBossAlive && BossUI.instance != null)
                    {
                        BossUI.instance.Close();
                    }

                    BossUI.CreateBossBar(bossInfo);

                    if (RoundBossUI.instance != null)
                        RoundBossUI.instance.Close();

                    break;
                }
            }

            foreach (var boss in ModContent.GetContent<ModBoss>())
            {
                if (boss.Id == __instance.bloonModel.baseId)
                {
                    boss.OnSpawn(__instance);
                }
            }
        }
    }

    //Credit doombubbles add bosses to sandbox
    [HarmonyPatch(typeof(BloonMenu), nameof(BloonMenu.CreateBloonButtons))]
    public class BloonMenu_CreateBloonButtons
    {
        [HarmonyPrefix]
        public static void Prefix(Il2CppSystem.Collections.Generic.List<BloonModel> sortedBloons)
        {
            foreach (var bloon in InGame.Bridge.Model.bloons)
            {
                if (bloon.HasTag("Sandbox") && !sortedBloons.Contains(bloon) && bloon.legendsType == LegendsType.None)
                {
                    sortedBloons.Add(bloon);
                }
            }
        }
    }

    //Destroy ui on popped
    [HarmonyPatch(typeof(Bloon), nameof(Bloon.OnDestroy))]
    public class HandlePopped
    {
        [HarmonyPostfix]

        public static void Postfix(Bloon __instance)
        {
            foreach (var bossInfo in BossInfos)
            {
                if (__instance.bloonModel.IsModdedBoss() && __instance.bloonModel.GetPrio() == HighestPrio[0])
                {
                    bossInfo.Boss = __instance;

                    if (BossUI.instance != null)
                    {
                        BossUI.instance.Close();
                    }

                    if (roundsSpawn.Count > 0)
                    {
                        int lowestRound = roundsSpawn.Keys.Min();

                        if (RoundBossUI.instance != null)
                            RoundBossUI.instance.Close();

                        roundsSpawn.Remove(lowestRound);

                        if (roundsSpawn.Count > 0)
                        {
                            int nextLowest = roundsSpawn.Keys.Min();

                            BossInfo nextBoss = roundsSpawn[nextLowest];
                            RoundBossUI.CreateRoundsUI(nextBoss);

                            NearestBoss = nextLowest;
                        }
                    }

                    break;
                }
            }

            foreach (var boss in ModContent.GetContent<ModBoss>())
            {
                if (boss.Id == __instance.bloonModel.baseId)
                {
                    boss.OnPop(__instance);
                }
            }
        }
    }


    //Destroy the ui on leak
    [HarmonyPatch(typeof(Bloon), nameof(Bloon.Leaked))]
    public class HandeBossLeaks_Pacth
    {
        [HarmonyPostfix]

        public static void Postfix(Bloon __instance)
        {
            foreach (var bossInfo in BossInfos)
            {
                if (__instance.bloonModel.IsModdedBoss())
                {
                    if (BossUI.instance != null)
                    {
                        BossUI.instance.Close();
                    }

                    diedTo = __instance.GetInfo();
                    break;
                }
            }

            foreach (var boss in ModContent.GetContent<ModBoss>())
            {
                if (boss.Id == __instance.bloonModel.baseId)
                {
                    boss.OnLeak(__instance);
                }
            }
        }
    }

    //Continue
    [HarmonyPatch(typeof(InGame), nameof(InGame.Continue))]
    public class HandleContinue
    {
        [HarmonyPostfix]

        public static void Postfix(Bloon __instance)
        {
            if (diedTo != null)
            {
                InGame.instance.SpawnBloons(diedTo.BossToSpawn, 1, 0);
                diedTo = null;
            }
        }
    }

    //Handles Skull UI and HealthBar
    [HarmonyPatch(typeof(HealthPercentTrigger), nameof(HealthPercentTrigger.Trigger))]
    public class HandleSkull_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(HealthPercentTrigger __instance)
        {
            if (skullUIs.Count > 0 && __instance.bloon.bloonModel.IsModdedBoss() && __instance.modl.actionIds.Contains("ModdedSkull" + __instance.bloon.bloonModel.baseId) && __instance.bloon.bloonModel.GetPrio() == HighestPrio[0])
            {
                int lastIndex = skullUIs.Count - 1;
                MelonCoroutines.Start(BossUI.HandeSkull(skullUIs[lastIndex], __instance.bloon.GetInfo().SkullIcon));

                foreach (var boss in ModContent.GetContent<ModBoss>())
                {
                    if (boss.Id == __instance.bloon.bloonModel.baseId)
                    {
                        boss.OnSkull(__instance.bloon);
                    }
                }
            }

            if (BossUI.bossPanelInside != null && __instance.modl.actionIds.Contains("HealthBar" + __instance.bloon.bloonModel.GetBossID()) && __instance.bloon.bloonModel.GetPrio() == HighestPrio[0])
            {
                Bloon boss = __instance.bloon;

                foreach (var bossInfo in BossInfos)
                {
                    if (bossInfo.BossID == __instance.bloon.bloonModel.GetBossID())
                    {
                        if (string.IsNullOrEmpty(bossInfo.HealthBarIcon))
                        {
                            if (boss.health <= boss.bloonModel.maxHealth * 0.9f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("90");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.8f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("80");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.7f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("70");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.6f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("60");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.5f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("50");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.4f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("40");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.3f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("30");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.2f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("20");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.1f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>("10");

                        }
                        else
                        {
                            if (boss.health <= boss.bloonModel.maxHealth * 0.9f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "90");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.8f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "80");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.7f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "70");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.6f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "60");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.5f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "50");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.4f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "40");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.3f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "30");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.2f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "20");
                            if (boss.health <= boss.bloonModel.maxHealth * 0.1f)
                                BossUI.bossPanelInside.Image.sprite = ModContent.GetSprite<CodeBossMain>(bossInfo.HealthBarIcon + "10");
                        }

                        break;
                    }
                }
            }
        }
    }

    public static float[] CalculateHealthTriggerPercentages(int skullCount)
    {
        float[] percentageValues = new float[skullCount];

        for (int i = 0; i < skullCount; i++)
        {
            percentageValues[i] = 1f - ((i + 1f) / (skullCount + 1f));
        }

        return percentageValues;
    }


    public const string elaspedRoundId = "elaspedRound";

    [HarmonyPatch(typeof(Map), nameof(Map.GetSaveData))]
    static class Map_GetSaveData
    {
        [HarmonyPostfix]
        public static void Postfix(MapSaveDataModel mapData)
        {
            var json = JsonConvert.SerializeObject(elaspedRound);
            if (!mapData.metaData.TryAdd(elaspedRoundId, json))
            {
                mapData.metaData[elaspedRoundId] = elaspedRoundId;
            }
        }
    }

    [HarmonyPatch(typeof(Map), nameof(Map.SetSaveData))]
    static class Map_SetSaveData
    {
        [HarmonyPostfix]
        public static void Postfix(MapSaveDataModel mapData)
        {
            if (mapData.metaData.TryGetValue(elaspedRoundId, out var data))
            {
                elaspedRound = JsonConvert.DeserializeObject<int>(data);
            }
        }
    }
}

public static class Ext
{
    public static void BecomeModdedBoss(this BloonModel bloonModel, string ID)
    {
        bloonModel.AddTag("ModdedBoss" + ID);
    }

    public static bool IsModdedBoss(this BloonModel bloonModel)
    {
        string bossID = bloonModel.GetBossID();
        if (string.IsNullOrEmpty(bossID)) return false;

        return bloonModel.tags.Any(tag => tag.ContainsIgnoreCase("ModdedBoss") && tag.ContainsIgnoreCase(bossID));
    }


    public static string GetBossID(this BloonModel bloonModel)
    {
        foreach (var tag in bloonModel.tags)
        {
            if (tag.Contains("ModdedBoss"))
            {
                return tag;
            }
        }

        return null;
    }

    public static string GetSkullID(this BloonModel bloonModel)
    {
        if (bloonModel.IsModdedBoss())
        {
            return "ModdedSkull" + bloonModel.baseId;
        }

        return null;
    }

    public static int GetPrio(this BloonModel bloonModel)
    {
        if (!bloonModel.IsModdedBoss())
            return 0;

        string bossID = bloonModel.GetBossID();
        if (string.IsNullOrEmpty(bossID))
            return 0;

        var info = BossInfos.FirstOrDefault(i => i.BossID == bossID);
        if (info == null)
            return 0;

        return info.Prio;
    }

    public static bool AddInfo(this BloonModel bloon, bool hasSkull, int skullsCount, string customSkullIcon, int starsCount, string healthBarIcon, string healthBarBackground, string displayName, string bossIcon, string bossID, int round, string ToSpawn, string description, int prio, string previewIcon = null)
    {
        BossInfos.Add(new BossInfo
        {
            Boss = null,
            HasSkull = hasSkull,
            SkullsCount = skullsCount,
            SkullIcon = customSkullIcon,
            StarsCount = starsCount,
            HealthBarIcon = healthBarIcon,
            HealthBarBackground = healthBarBackground,
            DisplayName = displayName,
            BossIcon = bossIcon,
            BossID = bossID,
            SpawnRound = round,
            BossToSpawn = ToSpawn,
            Description = description,
            BossPreviewIcon = string.IsNullOrEmpty(previewIcon) ? bossIcon : previewIcon,
            Prio = Math.Max(prio, 1)
        });


        return true;
    }

    public static BossInfo GetInfo(this Bloon bloon)
    {
        string bossID = bloon.bloonModel.GetBossID();
        if (string.IsNullOrEmpty(bossID)) return null;

        return BossInfos.FirstOrDefault(info => info.BossID == bossID);
    }
}

[RegisterTypeInIl2Cpp(false)]
public class RoundBossUI : MonoBehaviour
{
    public static RoundBossUI? instance;
    public static ModHelperText roundText;
    public static ModHelperButton hintButton;

    public static ModHelperPanel descriptionPanel;
    public static ModHelperText descriptionText;

    public void Close()
    {
        if (gameObject)
        {
            gameObject.Destroy();
        }
    }

    public static void CreateRoundsUI(BossAPI.BossInfo bossInfo)
    {
        if (InGame.instance != null)
        {

            RectTransform rect = InGame.instance.uiRect;
            var panel = rect.gameObject.AddModHelperPanel(new("Panel_", 0, 1125, 0, 0), VanillaSprites.MainBGPanelBlue);

            var fakePanel = panel.AddPanel(new Info("PanelInside_", 0, 0, 1000, 200), "");
            fakePanel.Background.SetSprite(VanillaSprites.MainBGPanelBlue);

            var panelInside = panel.AddPanel(new Info("PanelInside_", 0, 0, 950, 150), "");
            panelInside.Background.SetSprite(VanillaSprites.BlueInsertPanel);

            roundText = panelInside.AddText(new Info("Text_", 100, 0, 800, 125), "Boss Appears In: " + bossInfo.SpawnRound + " Rounds");
            roundText.EnableAutoSizing();

            var leftBg = panel.AddImage(new Info("LeftBackground", -400, 0f, 300, 300), ModContent.GetTextureGUID<CodeBossMain>("IconHolder"));
            var icon = leftBg.AddImage(new Info("leftIcon", 0, 0f, 200, 200), ModContent.GetTextureGUID<CodeBossMain>(bossInfo.BossPreviewIcon));
            RoundsUntilNextBoss = bossInfo.SpawnRound;

            var desc1 = panel.AddPanel(new Info("DescriptionHolder", 0, -400, 1000, 500), "");
            desc1.Background.SetSprite(VanillaSprites.MainBGPanelBlue);
            var desc2 = panel.AddPanel(new Info("DescriptionInside", 0, -400, 950, 450), "");
            desc2.Background.SetSprite(VanillaSprites.BlueInsertPanel);
            var desc3 = panel.AddText(new Info("Description", 0, -400, 900, 400), bossInfo.Description, 60, TextAlignmentOptions.Center);
            desc3.EnableAutoSizing();

            desc1.Hide();
            desc2.Hide();
            desc3.Hide();

            panel.AddButton(new Info("DescriptionButton", 575, 0, 120), VanillaSprites.InfoBtn2, new System.Action(() =>
            {
                if (desc1.transform.localScale == Vector3.zero)
                {
                    desc1.Show();
                    desc2.Show();
                    desc3.Show();
                }
                else
                {
                    desc1.Hide();
                    desc2.Hide();
                    desc3.Hide();
                }
            }));

            instance = panel.AddComponent<RoundBossUI>();
        }
    }

    public static void UpdateRoundsUI()
    {
        if (roundText != null)
        {
            roundText.SetText("Boss Appears In: " + RoundsUntilNextBoss + " Rounds");
        }
    }
}

[RegisterTypeInIl2Cpp(false)]
public class BossUI : MonoBehaviour
{
    public static BossUI? instance;
    public static ModHelperPanel? bossPanel;
    public static ModHelperImage? bossPanelInside;
    public static ModHelperImage? bossLeftBackground;
    public static ModHelperImage? bossStars;
    public static ModHelperText? bossHealth;
    public static ModHelperImage? bossIcon;
    public static ModHelperText? bossName;
    public static ModHelperImage? bossHealthIcon;
    public void Close()
    {
        if (gameObject)
        {
            gameObject.Destroy();
        }
    }

    public static void CreateBossBar(BossAPI.BossInfo bossInfo)
    {
        if (InGame.instance != null)
        {
            RectTransform rect = InGame.instance.uiRect;
            if (bossInfo.HealthBarBackground == "")
            {
                bossInfo.HealthBarBackground = "HealthbarBG";
            }
            bossPanel = rect.gameObject.AddModHelperPanel(new("Panel_", 0, 1150, 1250, 100), ModContent.GetTextureGUID<CodeBossMain>(bossInfo.HealthBarBackground));
            instance = bossPanel.AddComponent<BossUI>();
            bossLeftBackground = bossPanel.AddImage(new Info("LeftBackground", -725, 0f, 250, 250), ModContent.GetTextureGUID<CodeBossMain>("IconHolder"));
            bossStars = bossPanel.AddImage(new Info("stars", -400, 100, 400, 80), ModContent.GetTextureGUID<CodeBossMain>($"Tier{bossInfo.StarsCount}Boss"));
            bossHealth = bossPanel.AddText(new Info("HealthText_", 450, 80, 500, 250), bossInfo.Boss.health + "/" + bossInfo.Boss.bloonModel.maxHealth, 50);
            bossIcon = bossLeftBackground.AddImage(new Info("leftIcon", 0, 0f, 250, 250), ModContent.GetTextureGUID<CodeBossMain>(bossInfo.BossIcon));
            bossName = bossPanel.AddText(new Info("NameText_", 0, 80, 750, 250), bossInfo.DisplayName, 50);

            string textureName = "100";
            if (!string.IsNullOrEmpty(bossInfo.HealthBarIcon))
            {
                textureName = bossInfo.HealthBarIcon + "100";
            }

            bossPanelInside = bossPanel.AddImage(new Info("PanelInside", 0, 0, 1250, 90), ModContent.GetTextureGUID<CodeBossMain>(textureName));

            HandleUI(bossInfo.Boss);

            if (bossInfo.HasSkull)
            {
                CreateSkulls(bossInfo, bossPanel);
            }

            var desc1 = bossPanel.AddPanel(new Info("DescriptionHolder", 0, -550, 1000, 500), "");
            desc1.Background.SetSprite(VanillaSprites.MainBGPanelBlue);
            var desc2 = bossPanel.AddPanel(new Info("DescriptionInside", 0, -550, 950, 450), "");
            desc2.Background.SetSprite(VanillaSprites.BlueInsertPanel);
            var desc3 = bossPanel.AddText(new Info("Description", 0, -550, 900, 400), bossInfo.Description, 60, TextAlignmentOptions.Center);
            desc3.EnableAutoSizing();

            desc1.Hide();
            desc2.Hide();
            desc3.Hide();

            bossPanel.AddButton(new Info("DescriptionButton", 700, 0, 120), VanillaSprites.InfoBtn2, new System.Action(() =>
            {
                if (desc1.transform.localScale == Vector3.zero)
                {
                    desc1.Show();
                    desc2.Show();
                    desc3.Show();
                }
                else
                {
                    desc1.Hide();
                    desc2.Hide();
                    desc3.Hide();
                }
            }));


            //VertexGradient bossGradient = new VertexGradient(UnityEngine.Color.red, UnityEngine.Color.yellow, UnityEngine.Color.green, UnityEngine.Color.blue);
            //BossUI.UpdateHealthColor(null, bossGradient);
        }
    }

    public static void CreateSkulls(BossInfo info, ModHelperPanel panel)
    {
        float panelWidth = panel.RectTransform.rect.width;

        var skullsCount = info.SkullsCount;
        float spacing = panelWidth / (skullsCount + 1);

        float[] percentageValues = Hooks.CalculateHealthTriggerPercentages(skullsCount);

        for (int i = 0; i < skullsCount; i++)
        {
            float xPosition = panelWidth * (1f - percentageValues[i]);

            ModHelperImage skull = panel.AddImage(new Info($"Skull_{i}", xPosition - panelWidth / 2, 0, 112, 112), ModContent.GetTextureGUID<CodeBossMain>($"{info.SkullIcon}Skull"));

            skull.RectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            skull.RectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            skull.RectTransform.anchoredPosition = new Vector2(xPosition - panelWidth / 2, -panel.RectTransform.rect.height / 2);

            skullUIs.Add(skull);
        }
    }

    public static void HandleUI(Bloon b)
    {
        if (instance == null) return;

        if (b == null || b.health <= 0f)
        {
            instance.Close();
        }

        if (bossHealth != null && bossPanelInside != null)
        {
            float currentHP = b.health;
            float maxHP = b.bloonModel.maxHealth;

            float healthPercent = currentHP / maxHP;

            bossPanelInside.transform.localScale = new Vector3(healthPercent, 1f, 1f);

            bossPanelInside.transform.localPosition = new Vector3(
                (1f - healthPercent) * -bossPanelInside.RectTransform.rect.width / 2f,
                bossPanelInside.transform.localPosition.y,
                bossPanelInside.transform.localPosition.z
            );

            if(b.bloonModel.baseId != ModContent.BloonID<CodeBoss>())
            {
                bossHealth.Text.text = $"{currentHP}/{maxHP}";
            }
        }

    }
    public static void UpdateHealthColor(UnityEngine.Color? color = null, VertexGradient? colorGradient = null)
    {
        if (bossHealth == null) return;

        var text = bossHealth.Text;

        if (color.HasValue)
        {
            text.enableVertexGradient = false;
            text.color = color.Value;
        }
        else if (colorGradient.HasValue)
        {
            text.enableVertexGradient = true;
            text.colorGradient = colorGradient.Value;

            text.ForceMeshUpdate();
        }
    }

    public static void UpdateNameColor(UnityEngine.Color? color = null, VertexGradient? colorGradient = null)
    {
        if (bossName == null) return;

        var text = bossName.Text;

        if (color.HasValue)
        {
            text.enableVertexGradient = false;
            text.color = color.Value;
        }
        else if (colorGradient.HasValue)
        {
            text.enableVertexGradient = true;
            text.colorGradient = colorGradient.Value;

            text.ForceMeshUpdate();
        }
    }
    public static IEnumerator HandeSkull(ModHelperImage skullUI, string customSkull)
    {
        if (skullUI != null)
        {
            skullUI.AddImage(new BTD_Mod_Helper.Api.Components.Info($"Skull_", 0, 0, 112, 112), ModContent.GetTextureGUID<CodeBossMain>($"{customSkull}ActivateSkull"));

            yield return new WaitForSeconds(1f);

            if (skullUI != null && skullUI.gameObject != null)
            {
                GameObject.Destroy(skullUI.gameObject);
                skullUIs.Remove(skullUI);
            }
        }
    }
}