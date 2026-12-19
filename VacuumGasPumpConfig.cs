using TUNING;
using UnityEngine;

namespace VacuumGasPump
{
    public sealed class VacuumGasPumpConfig : IBuildingConfig
    {
        public const string ID = "VacuumGasPump";

        public override BuildingDef CreateBuildingDef()
        {
            string animName = Assets.TryGetAnim(VacuumPumpAnimFactory.CustomAnimName, out _)
                ? VacuumPumpAnimFactory.CustomAnimName
                : VacuumPumpAnimFactory.SourceAnimName;

            BuildingDef def = BuildingTemplates.CreateBuildingDef(
                id: ID,
                width: 2,
                height: 2,
                anim: animName,
                hitpoints: 30,
                construction_time: 30f,
                construction_mass: BUILDINGS.CONSTRUCTION_MASS_KG.TIER2, // 100 kg
                construction_materials: MATERIALS.ALL_METALS,
                melting_point: 1600f,
                build_location_rule: BuildLocationRule.Anywhere,
                decor: BUILDINGS.DECOR.PENALTY.TIER1,
                noise: NOISE_POLLUTION.NOISY.TIER2);

            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = VacuumGasPump.GetConfiguredPowerWatts(); // 默认 480 W（原版 240 W 的 2 倍）
            def.ExhaustKilowattsWhenActive = 0f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.OutputConduitType = ConduitType.Gas;
            def.Floodable = true;
            def.ViewMode = OverlayModes.GasConduits.ID;
            def.AudioCategory = "Metal";
            def.PowerInputOffset = new CellOffset(0, 1);
            def.UtilityOutputOffset = new CellOffset(1, 1);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 1));

            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.GasVentIDs, ID);
            return def;
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            base.DoPostConfigurePreview(def, go);
            ConfigureRangeVisualizer(go, VacuumGasPump.GetConfiguredRadius());
        }

        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            base.DoPostConfigureUnderConstruction(go);
            ConfigureRangeVisualizer(go, VacuumGasPump.GetConfiguredRadius());
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.IndustrialMachinery);
            go.AddOrGet<LoopingSounds>();
            go.AddOrGet<EnergyConsumer>();
            go.AddOrGet<VacuumGasPump>();

            Storage storage = go.AddOrGet<Storage>();
            storage.capacityKg = 1f;

            ConduitDispenser dispenser = go.AddOrGet<ConduitDispenser>();
            dispenser.conduitType = ConduitType.Gas;
            dispenser.alwaysDispense = true;
            dispenser.elementFilter = null;

            go.AddOrGetDef<OperationalController.Def>();
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayBehindConduits);

            ConfigureRangeVisualizer(go, VacuumGasPump.GetConfiguredRadius());
        }

        internal static void ConfigureRangeVisualizer(GameObject go, int radius)
        {
            if (go == null)
            {
                return;
            }

            RangeVisualizer rv = go.AddOrGet<RangeVisualizer>();
            ApplyRangeVisualizerValues(rv, radius);

            KPrefabID kpid = go.GetComponent<KPrefabID>();
            if (kpid != null)
            {
                kpid.instantiateFn -= OnRangeVisualizerInstantiated;
                kpid.instantiateFn += OnRangeVisualizerInstantiated;
            }
        }

        private static void OnRangeVisualizerInstantiated(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            RangeVisualizer rv = go.GetComponent<RangeVisualizer>();
            if (rv != null)
            {
                ApplyRangeVisualizerValues(rv, VacuumGasPump.GetConfiguredRadius());
            }
        }

        internal static void ApplyRangeVisualizerValues(RangeVisualizer rv, int radius)
        {
            if (rv == null)
            {
                return;
            }

            rv.OriginOffset = new Vector2I(0, 0);
            rv.RangeMin = new Vector2I(-radius, -radius);
            rv.RangeMax = new Vector2I(radius, radius);
            rv.TestLineOfSight = true;
            rv.BlockingTileVisible = false;
            rv.BlockingCb = VacuumGasPump.IsCellBlockingGas;
        }
    }
}
