using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using TUNING;

namespace VacuumGasPump
{
    public sealed class Mod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            PUtil.InitLibrary(false);
            new POptions().RegisterOptions(this, typeof(VacuumPumpOptions));

            RegisterStrings();
        }

        internal static void RegisterStrings()
        {
            string upper = VacuumGasPumpConfig.ID.ToUpperInvariant();
            string gasLink = global::STRINGS.UI.FormatAsLink("气体", "ELEMENTS_GAS");
            string pipeLink = global::STRINGS.UI.FormatAsLink("气体管道", "GASCONDUIT");

            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upper}.NAME",
                global::STRINGS.UI.FormatAsLink("真空泵", VacuumGasPumpConfig.ID));

            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upper}.DESC",
                "高功耗大吸程抽真空设备。通过强负压涡流直接从大范围连通空间的角落吸走残余微量气体，告别等待稀薄气体缓慢扩散的漫长过程。");

            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upper}.EFFECT",
                $"以与原版气泵一致的速率（500 克/秒）将大范围连通空间内的{gasLink}抽入{pipeLink}，耗电量为原版气泵的 2 倍（480 瓦）。\n\n吸气范围受实心墙、关闭的气闸门与水门阻挡；区域完全抽成真空后自动待机（0 瓦）。");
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
            Mod.RegisterStrings();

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
