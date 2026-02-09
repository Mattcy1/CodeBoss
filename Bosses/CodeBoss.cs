using BTD_Mod_Helper;
using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.Bloons;
using BTD_Mod_Helper.Api.Components;
using BTD_Mod_Helper.Api.Display;
using BTD_Mod_Helper.Api.Enums;
using BTD_Mod_Helper.Extensions;
using CodeBoss;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Models.Bloons;
using Il2CppAssets.Scripts.Models.Bloons.Behaviors;
using Il2CppAssets.Scripts.Models.Store.Loot;
using Il2CppAssets.Scripts.Simulation.Bloons;
using Il2CppAssets.Scripts.Simulation.Bloons.Behaviors;
using Il2CppAssets.Scripts.Simulation.SMath;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Unity;
using Il2CppAssets.Scripts.Unity.Display;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppTMPro;
using MelonLoader;
using MelonLoader.ICSharpCode.SharpZipLib.Zip;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Bosses.BossAPI.BloonFactory;
using static Bosses.BossAPI.CodeTimer;
using BloonType = BTD_Mod_Helper.Api.Enums.BloonType;
using Color = UnityEngine.Color;
using Random = System.Random;

namespace Bosses.BossAPI
{
    internal class CodeBoss : ModBoss
    {
        public class CodeBossDisplay : ModBloonCustomDisplay<CodeBoss>
        {
            public override string AssetBundleName => "codeboss";
            public override string PrefabName => "CodeBoss";

            public override void ModifyDisplayNode(UnityDisplayNode node)
            {
                foreach (var renderer in node.GetMeshRenderers())
                {
                    if (renderer.name.StartsWith("Cog"))
                    {
                        renderer.gameObject.AddComponent<SimpleRotation>();
                    }

                    if (renderer.name.StartsWith("Prop"))
                    {
                        renderer.gameObject.AddComponent<SimpleRotation>();
                    }

                    if (!renderer.name.StartsWith("Body"))
                    {
                        renderer.ApplyOutlineShader();
                    }
                    else
                    {
                        var outlineMat = new Material("NinjaKiwi/MoabOutline");
                        outlineMat.SetColor("_OutlineColor", new Color(0, 0.15f, 0));
                        var stencilMat = new Material("NinjaKiwi/MoabOutlineStencil");
                        renderer.materials = renderer.materials.AddTo([outlineMat, stencilMat]);
                    }
                }
            }
        }

        public static bool Alive = false;
        public override string BossName => "Code Boss";
        public override int SkullCount => 5;
        public override string HealthBar => "";
        public override int Stars => 6;
        public override string CustomSkullIcon => ""; 
        public override string Icon =>  "CodeBloon-Icon";
        public override string PreviewIcon => "CodeBloon-Preview";
        public override string HealthBarBackground => "";
        public override string Description => "01010100 01101000 01101001 01110011 00100000 01100010 01101111 01110011 01110011 00100000 01100011 01101111 01101110 01110100 01110010 01101111 01101100 01110011 00100000 01110100 01101000 01100101 00100000 01100011 01101111 01100100 01100101 00101100 00100000 01101000 01100101 00100000 01100011 01100001 01101110 00100000 01100100 01101111 00100000 01100001 01101110 01111001 01110100 01101000 01101001 01101110 01100111 00100000 01101000 01101001 01110011 00100000 01110011 01101111 00100000 01110000 01101111 01110111 01100101 01110010 01100110 01110101 01101100 00100000 01110100 01101000 01100001 01110100 00100000 01101000 01100101 00100000 01100011 01101111 01110101 01101100 01100100 00100000 01110011 01101110 01100001 01110000 00100000 01110100 01101000 01100101 00100000 01101101 01100001 01110000 00100000 01101001 01101110 00100000 01101000 01100001 01101100 01100110";
        public override int SpawnsRound => 100;
        public override string BaseBloon => BloonType.Bad;

        public override IEnumerable<string> DamageStates => [];

        public override void ModifyBaseBloonModel(BloonModel bloonModel)
        {
            bloonModel.maxHealth = 8500000;
            bloonModel.RemoveAllChildren();

            bloonModel.speed = 1f;

            bloonModel.icon = GetSpriteReference("CodeBloon-Icon");
        }

        public override void OnSpawn(Bloon bloon)
        {
            CodeBossHandler.boss = bloon;
            Alive = true;
            BloonFactory.bloonFacs.Clear();

            Events.Clear();
            Events.Add("Bloon Speed");
            Events.Add("Factory Mayhem");
            Events.Add("Cash Mismatch");
            Events.Add("Moabs Invasion");

            TimerUI.CreatePanel();
            MelonCoroutines.Start(CodeTimer.TimerHandler());
            CodeTimer.timer = CodeTimer.defaultTimer;
            Hooks.StartMonobehavior<CodeBossHandler>();
        }

        public override void OnSkull(Bloon bloon)
        {
            InGame.instance.SpawnBloons(ModContent.BloonID<BloonFactory>(), 1, 0);
        }

        public override void OnPop(Bloon bloon)
        {
            if (TimerUI.instance != null)
            {
                TimerUI.instance.Close();
            }

            Alive = false;
        }
    }

    internal class CodeTimer
    {
        public static int timer = 10;
        public static int defaultTimer = 10;
        public static bool running = false;
        public static List<string> Events = new List<string>();
        public static int eventIndex = 0;

        public static int CashBeforeEvent = 0;
        public static IEnumerator TimerHandler()
        {
            if (running)
                yield break;

            running = true;

            while (CodeBoss.Alive)
            {
                if (TimerUI.instance == null)
                {
                    TimerUI.CreatePanel();
                }

                if (timer <= 0)
                {
                    CashBeforeEvent = (int)InGame.instance.GetCash();
                    timer = defaultTimer;
                    PickEvent();
                }
                else
                    timer--;

                TimerUI.UpdateTimer();
                TimerUI.UpdateEvent();

                HandleEvent();

                if(BossUI.instance != null)
                {
                    BossUI.bossHealth.Text.SetText(System.Random.Shared.Next(0, 36000) + " /" + System.Random.Shared.Next(0, 36000));
                }

                yield return new WaitForSeconds(1);
            }

            running = false;
        }
        public static string PickEvent()
        {
            eventIndex = (eventIndex + 1) % Events.Count;
            return Events[eventIndex];
        }

        public static void HandleEvent()
        {
            if (InGame.instance == null)
                return;

            switch (Events[eventIndex])
            {
                case "Factory Mayhem":
                    InGame.instance.SpawnBloons(ModContent.BloonID<BloonFactory>(), 1, 0);
                    break;
                case "Cash Mismatch":
                    InGame.instance.SetCash(BloonFactory.random.Next(CashBeforeEvent - 100000, CashBeforeEvent + 100000));

                    if(InGame.instance.GetCash() <= 0)
                    {
                        InGame.instance.SetCash(10000);
                    }
                    break;
                case "Moabs Invasion":
                    var allowed = Game.instance.model.bloons.Where(b => b.isMoab && !b.isBoss).ToList();

                    if (allowed.Count == 0)
                        return;

                    var bloon = allowed[BloonFactory.random.Next(allowed.Count)];

                    if (!bloon.id.Contains("Mini") && !bloon.id.Contains("Test") && !bloon.id.Contains("Bad"))
                        InGame.instance.SpawnBloons(bloon.id, 1, 10);
                    break;
            }
        }

        [RegisterTypeInIl2Cpp(false)]
        public class TimerUI : MonoBehaviour
        {
            public static TimerUI? instance;
            public static ModHelperText? timerText;
            public static ModHelperText? EventText;

            public void Close()
            {
                if (gameObject)
                {
                    gameObject.Destroy();
                }
            }

            public static void CreatePanel()
            {
                if (InGame.instance != null)
                {

                    RectTransform rect = InGame.instance.uiRect;
                    var panel = rect.gameObject.AddModHelperPanel(new("Panel_", 0, 1000, 0, 0), VanillaSprites.MainBGPanelBlue);

                    timerText = panel.AddText(new Info("Text_", 0, 0, 1000, 200), "Time until next event: " + timer, 60);
                    timerText.Text.enableWordWrapping = false;

                    EventText = panel.AddText(new Info("Text_", 0, -100, 1000, 200), "Current Event: " + Events[eventIndex], 60);
                    EventText.Text.enableWordWrapping = false;

                    instance = panel.AddComponent<TimerUI>();
                }
            }

            public static void UpdateTimer()
            {
                if (timerText != null)
                {
                    timerText.SetText("Time until next event: " + timer);
                }
            }

            public static void UpdateEvent()
            {
                if (EventText != null)
                {
                    EventText.SetText("Current Event: " + Events[eventIndex]);
                }
            }
        }
    }

    internal class BloonFactory : ModBloon
    {
        [RegisterTypeInIl2Cpp]
        public class SimpleRotation : MonoBehaviour //Credit To LerpMcGerk
        {
            public UnityEngine.Vector3 axis = new(0, 0, 1); // Multiplier for x, y, z

            public float rotationSpeed = 5; // Degrees/Update

            private void FixedUpdate() // 20 fps
            {
                transform.Rotate(axis, 5);
            }
        }
        public class FactoryDisplay : ModBloonCustomDisplay<BloonFactory>
        {
            public override string AssetBundleName => "codeboss";
            public override string PrefabName => "BloonFactoryTextured";

            public override void ModifyDisplayNode(UnityDisplayNode node)
            {
                foreach (var renderer in node.GetMeshRenderers())
                {
                    renderer.ApplyOutlineShader();

                    if(renderer.name.StartsWith("Cog"))
                    {
                        renderer.gameObject.AddComponent<SimpleRotation>();
                    }
                }
            }
        }

        public static Dictionary<Bloon, float> bloonFacs = new();
        public static Random random = new Random();
        public override string BaseBloon => BloonType.Rainbow;
        public override IEnumerable<string> DamageStates => [];
        public override void ModifyBaseBloonModel(BloonModel bloonModel)
        {
            bloonModel.maxHealth = 5000;
            bloonModel.danger = int.MaxValue;
            bloonModel.disallowCosmetics = true;
            bloonModel.leakDamage = 0;
            bloonModel.icon = GetSpriteReference("BloonFactory-Icon");
            bloonModel.AddBehavior(new TimeTriggerModel("FactorySpawn", 7, false, new[] { "FactorySpawn" }));
        }

        [HarmonyPatch(typeof(Bloon), nameof(Bloon.OnSpawn))]
        public class Bloon_OnSpawn
        {
            [HarmonyPostfix]
            public static void Postfix(Bloon __instance)
            {
                if (__instance.bloonModel.baseId == ModContent.BloonID<BloonFactory>())
                {
                    float perc = (float)random.NextDouble();
                    perc = Mathf.Clamp(perc, 0.1f, 0.9f);

                    bloonFacs[__instance] = perc;
                }

                if(CodeBoss.Alive && CodeBossHandler.half)
                {
                    var root = __instance.bloonModel.Duplicate();

                    root.maxHealth *= (int)2f;

                    __instance.UpdateRootModel(root);
                    __instance.health = __instance.bloonModel.maxHealth;
                    MelonLogger.Msg(__instance.health);
                }

                if(Events.Count > 0)
                {
                    if (Events[eventIndex] == "Bloon Speed")
                    {
                        BuffBloonSpeedModel buff = Game.instance.model.GetBloon("Vortex1").GetBehavior<BuffBloonSpeedModel>();
                        buff.speedBoost = 1.5f;

                        __instance.AddMutator(buff.Mutator, 9999);
                    }
                }
            }
        }

        [HarmonyPatch(typeof(TimeTrigger), nameof(TimeTrigger.Trigger))]
        public class TimeTrigger_Trigger
        {
            [HarmonyPostfix]
            public static void Postfix(TimeTrigger __instance)
            {
                if (__instance.bloon == null)
                    return;

                if (__instance.bloon.bloonModel.baseId != ModContent.BloonID<BloonFactory>())
                    return;

                var allowed = Game.instance.model.bloons
                    .Where(b => b.isMoab && !b.isBoss).ToList();

                var bloon = allowed[random.Next(allowed.Count)];
                int count = random.Next(1, 3);

                if (!bloon.id.Contains("Mini") && !bloon.id.Contains("Test") && !bloon.id.Contains("Bad"))
                    InGame.instance.SpawnBloons(bloon.id, count, 10);
            }
        }
    }

    [RegisterTypeInIl2Cpp]
    public class CodeBossHandler : MonoBehaviour
    {
        public static Bloon boss;
        public static bool half = false;
        public static bool nextHalf = false;

        public void Start()
        {
            half = false;
            nextHalf = false;
        }
        public void Update()
        {
            if (boss == null || boss.IsDestroyed)
            {
                this.Destroy();
                return;
            }

            foreach (var pair in BloonFactory.bloonFacs.ToArray())
            {
                Bloon bloon = pair.Key;
                float target = pair.Value;

                if (bloon == null || bloon.IsDestroyed)
                {
                    BloonFactory.bloonFacs.Remove(bloon);
                    continue;
                }

                if (bloon.bloonModel.baseId != ModContent.BloonID<BloonFactory>())
                {
                    BloonFactory.bloonFacs.Remove(bloon);
                    continue;
                }

                bloon.trackSpeedMultiplier =
                    bloon.PercThroughMap() >= target ? 0 : 50;
            }

            if (boss.health <= boss.bloonModel.maxHealth * 0.5f && !half)
            {
                boss.trackSpeedMultiplier = 1.5f;
                boss.baseScale *= 1.5f;
                half = true;
            }

            if (boss.health <= boss.bloonModel.maxHealth * 0.25f && !nextHalf)
            {
                foreach (var tower in InGame.instance.GetTowers())
                {
                    CalculateNewSpot(tower, 114, 145, false);
                }

                nextHalf = true;
            }
        }

        public static int RandomInt(int min, int max)
        {
            System.Random rand = new();
            return rand.Next(min, max);
        }
        public static void CalculateNewSpot(Tower tower, int maxDistance, int minDistance, bool limitDistance)
        {
            Il2CppAssets.Scripts.Simulation.SMath.Vector2 oldPos = tower.Position.ToVector2();

            Il2CppAssets.Scripts.Simulation.SMath.Vector2 newPos = new(RandomInt(-145, 145), RandomInt(-114 + 5, 114));

            if (limitDistance)
            {
                float travelledDistance = newPos.Distance(oldPos);

                while (travelledDistance > maxDistance || travelledDistance < minDistance)
                {
                    newPos = new(RandomInt(-145, 145), RandomInt(-114 + 5, 114));
                    travelledDistance = newPos.Distance(oldPos);
                }
            }

            tower.PositionTower(newPos);
            tower.Position.Z = 100;
        }
    }
}
