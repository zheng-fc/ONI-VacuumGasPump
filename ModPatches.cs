using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using TUNING;

namespace VacuumGasPump
{
    public sealed class Mod : UserMod2
    {
        internal static string ModDir { get; private set; }

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            ModDir = !string.IsNullOrEmpty(path)
                ? path
                : Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            PUtil.InitLibrary(false);
            STRINGS.RegisterAndLoadTranslations(ModDir);
            new POptions().RegisterOptions(this, typeof(VacuumPumpOptions));
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class Patch_Localization_Initialize
    {
        private static void Postfix()
        {
            STRINGS.RegisterAndLoadTranslations(Mod.ModDir);
        }
    }

    /// <summary>
    /// 将真空泵注册到「通风」建造菜单（紧随原版气泵之后）。
    /// </summary>
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class Patch_GeneratedBuildings_LoadGeneratedBuildings
    {
        private static void Prefix()
        {
            STRINGS.RegisterAndLoadTranslations(Mod.ModDir);

            string subcat = FindSubcategory("HVAC", GasPumpConfig.ID, "pumps");
            ModUtil.AddBuildingToPlanScreen(
                "HVAC",
                VacuumGasPumpConfig.ID,
                subcat,
                GasPumpConfig.ID,
                ModUtil.BuildingOrdering.After);
        }

        private static string FindSubcategory(HashedString category, string referenceBuildingId, string fallback)
        {
            foreach (PlanScreen.PlanInfo info in BUILDINGS.PLANORDER)
            {
                if (info.category == category && info.buildingAndSubcategoryData != null)
                {
                    foreach (KeyValuePair<string, string> entry in info.buildingAndSubcategoryData)
                    {
                        if (entry.Key == referenceBuildingId && !string.IsNullOrEmpty(entry.Value))
                        {
                            return entry.Value;
                        }
                    }
                }
            }
            return fallback;
        }
    }

    /// <summary>
    /// 在 Assets.LoadAnims 加载模组动画阶段克隆 pumpgas_kanim 并注册暗夜黑金重绘版 vacuum_pumpgas_kanim。
    /// </summary>
    [HarmonyPatch(typeof(KMod.Manager), nameof(KMod.Manager.Load))]
    internal static class Patch_KModManager_Load
    {
        private static void Postfix(Content content)
        {
            if (content == Content.Animation)
            {
                VacuumPumpAnimFactory.RegisterCustomKAnim();
            }
        }
    }

    /// <summary>
    /// 将真空泵加入「改良气体管道」（ImprovedGasPiping）科技节点。
    /// </summary>
    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class Patch_Db_Initialize
    {
        private static void Postfix()
        {
            Tech tech = Db.Get().Techs.TryGet("ImprovedGasPiping");
            if (tech != null && tech.unlockedItemIDs != null && !tech.unlockedItemIDs.Contains(VacuumGasPumpConfig.ID))
            {
                tech.unlockedItemIDs.Add(VacuumGasPumpConfig.ID);
            }
        }
    }
}
