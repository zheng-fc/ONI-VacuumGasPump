using System;
using System.Collections.Generic;
using UnityEngine;

namespace VacuumGasPump
{
    /// <summary>
    /// 真空泵核心组件：
    /// - 气体输出速率与原版气泵一致（默认 500 g/s），耗电量为 2 倍（默认 480 W）；
    /// - 通过防穿墙/防水门 BFS 扫描连通空间内半径 R（默认 8 格）的所有非实心格；
    /// - 每次 200ms 模拟步可在连通范围内并行清理多格残余微量气体（总量严格不超过 500 g/s 上限），
    ///   通过 SimMessages.ConsumeMass 精确守恒质量、温度与病菌并经 ConduitDispenser 排入气管；
    /// - 当整个连通区域完全抽成真空后自动待机（0 W 耗电）并提示无气体可抽。
    /// </summary>
    public sealed class VacuumGasPump : KMonoBehaviour, ISim200ms, IGameObjectEffectDescriptor
    {
        private const int MaxConsumeCallsPerTick = 32;
        private const float BfsRefreshIntervalSeconds = 1.0f;

        private static readonly Operational.Flag PumpableFlag =
            new Operational.Flag("vacuum_gas_pumpable", Operational.Flag.Type.Functional);

        private static readonly HashSet<VacuumGasPump> ActiveInstances = new HashSet<VacuumGasPump>();

        private static readonly int[] NeighborDx = { 1, -1, 0, 0 };
        private static readonly int[] NeighborDy = { 0, 0, 1, -1 };

        private sealed class ConsumeContext
        {
            public readonly VacuumGasPump Pump;
            public readonly float RequestedMass;

            public ConsumeContext(VacuumGasPump pump, float requestedMass)
            {
                Pump = pump;
                RequestedMass = requestedMass;
            }
        }

        [MyCmpReq]
        private Operational operational = null;

        [MyCmpReq]
        private Storage storage = null;

        [MyCmpReq]
        private Building building = null;

        [MyCmpGet]
        private KSelectable selectable = null;

        [MyCmpGet]
        private EnergyConsumer energyConsumer = null;

        [MyCmpGet]
        private KBatchedAnimController animController = null;

        [MyCmpGet]
        private RangeVisualizer rangeVisualizer = null;

        private readonly List<int> reachableCells = new List<int>(256);
        private readonly Queue<int> bfsQueue = new Queue<int>(256);
        private readonly HashSet<int> bfsVisited = new HashSet<int>();

        private float bfsTimer = BfsRefreshIntervalSeconds;
        private float pendingMassKg;
        private int sweepCursor;
        private Guid noGasStatusGuid;
        private bool isCleanedUp;

        public static bool IsCellBlockingGas(int cell)
        {
            if (!Grid.IsValidCell(cell))
            {
                return true;
            }

            if ((Grid.Properties[cell] & (byte)Sim.Cell.Properties.GasImpermeable) != 0)
            {
                return true;
            }

            Element elem = Grid.Element[cell];
            if (elem == null || elem.IsSolid || elem.IsLiquid)
            {
                return true;
            }

            return false;
        }

        public static int GetConfiguredRadius()
        {
            return VacuumPumpOptions.Current != null
                ? VacuumPumpOptions.Current.GetClampedRadius()
                : 8;
        }

        public static float GetConfiguredRateKgPerSec()
        {
            return VacuumPumpOptions.Current != null
                ? VacuumPumpOptions.Current.GetClampedRateKgPerSec()
                : 0.5f;
        }

        public static float GetConfiguredPowerWatts()
        {
            return VacuumPumpOptions.Current != null
                ? VacuumPumpOptions.Current.GetClampedPowerWatts()
                : 480f;
        }

        public static void ApplyOptionsToAll()
        {
            float watts = GetConfiguredPowerWatts();
            int radius = GetConfiguredRadius();

            if (Assets.BuildingDefs != null)
            {
                BuildingDef def = Assets.GetBuildingDef(VacuumGasPumpConfig.ID);
                if (def != null)
                {
                    def.EnergyConsumptionWhenActive = watts;
                    if (def.BuildingComplete != null)
                    {
                        VacuumGasPumpConfig.ConfigureRangeVisualizer(def.BuildingComplete, radius);
                    }
                    if (def.BuildingPreview != null)
                    {
                        VacuumGasPumpConfig.ConfigureRangeVisualizer(def.BuildingPreview, radius);
                    }
                    if (def.BuildingUnderConstruction != null)
                    {
                        VacuumGasPumpConfig.ConfigureRangeVisualizer(def.BuildingUnderConstruction, radius);
                    }
                }
            }

            foreach (VacuumGasPump pump in ActiveInstances)
            {
                if (pump != null && pump.gameObject != null)
                {
                    pump.ApplyOptions();
                }
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            isCleanedUp = false;
            ActiveInstances.Add(this);

            if (animController != null)
            {
                // 柔和深蓝紫金属色调，方便与原版气泵一眼区分
                animController.TintColour = new Color32(155, 195, 255, 255);
            }

            ApplyOptions();
            RebuildReachableCells();
        }

        protected override void OnCleanUp()
        {
            isCleanedUp = true;
            ActiveInstances.Remove(this);
            base.OnCleanUp();
        }

        public void ApplyOptions()
        {
            float watts = GetConfiguredPowerWatts();
            int radius = GetConfiguredRadius();

            if (building != null && building.Def != null)
            {
                building.Def.EnergyConsumptionWhenActive = watts;
            }

            if (energyConsumer == null)
            {
                energyConsumer = GetComponent<EnergyConsumer>();
            }
            if (energyConsumer != null)
            {
                energyConsumer.BaseWattageRating = watts;
            }

            if (rangeVisualizer == null)
            {
                rangeVisualizer = GetComponent<RangeVisualizer>();
            }
            if (rangeVisualizer != null)
            {
                VacuumGasPumpConfig.ApplyRangeVisualizerValues(rangeVisualizer, radius);
            }

            bfsTimer = BfsRefreshIntervalSeconds;
        }

        public void Sim200ms(float dt)
        {
            if (isCleanedUp || operational == null || storage == null)
            {
                return;
            }

            bfsTimer += dt;
            if (bfsTimer >= BfsRefreshIntervalSeconds)
            {
                bfsTimer = 0f;
                RebuildReachableCells();
            }

            bool hasGasInRange = HasAnyGasInReachableCells();
            if (selectable != null)
            {
                noGasStatusGuid = selectable.ToggleStatusItem(
                    Db.Get().BuildingStatusItems.NoGasElementToPump,
                    noGasStatusGuid,
                    !hasGasInRange);
            }

            bool storageHasRoom = !storage.IsFull();
            operational.SetFlag(PumpableFlag, hasGasInRange && storageHasRoom);

            if (!hasGasInRange || !storageHasRoom || !operational.IsOperational)
            {
                operational.SetActive(false);
                return;
            }

            float freeSpace = Mathf.Max(0f, storage.capacityKg - storage.MassStored() - pendingMassKg);
            if (freeSpace <= 0.00001f)
            {
                operational.SetActive(false);
                return;
            }

            float rateKgPerSec = GetConfiguredRateKgPerSec();
            float budget = Mathf.Min(rateKgPerSec * dt, freeSpace);
            if (budget <= 0.00001f)
            {
                operational.SetActive(false);
                return;
            }

            int count = reachableCells.Count;
            if (count == 0)
            {
                operational.SetActive(false);
                return;
            }

            if (sweepCursor >= count)
            {
                sweepCursor = 0;
            }

            int callsIssued = 0;
            int inspected = 0;
            bool consumedAnything = false;

            while (inspected < count && callsIssued < MaxConsumeCallsPerTick && budget > 0.00001f)
            {
                int cell = reachableCells[sweepCursor];
                sweepCursor++;
                if (sweepCursor >= count)
                {
                    sweepCursor = 0;
                }
                inspected++;

                if (IsCellBlockingGas(cell))
                {
                    continue;
                }

                Element elem = Grid.Element[cell];
                if (elem == null || !elem.IsGas)
                {
                    continue;
                }

                float cellMass = Grid.Mass[cell];
                if (cellMass <= 0f)
                {
                    continue;
                }

                float pullMass = Mathf.Min(cellMass, budget);
                if (pullMass <= 0f)
                {
                    continue;
                }

                int cbIdx = Game.Instance.massConsumedCallbackManager.Add(
                    OnSimConsumeCallbackStatic,
                    new ConsumeContext(this, pullMass),
                    "VacuumGasPump").index;

                SimMessages.ConsumeMass(cell, elem.id, pullMass, 1, cbIdx);

                pendingMassKg += pullMass;
                budget -= pullMass;
                callsIssued++;
                consumedAnything = true;
            }

            operational.SetActive(consumedAnything);
        }

        private static void OnSimConsumeCallbackStatic(Sim.MassConsumedCallback massInfo, object data)
        {
            if (!(data is ConsumeContext ctx) || ctx.Pump == null)
            {
                return;
            }

            VacuumGasPump pump = ctx.Pump;
            pump.pendingMassKg = Mathf.Max(0f, pump.pendingMassKg - ctx.RequestedMass);

            if (pump.isCleanedUp || pump.gameObject == null || pump.storage == null || massInfo.mass <= 0f)
            {
                return;
            }

            if (massInfo.elemIdx >= ElementLoader.elements.Count)
            {
                return;
            }

            Element elem = ElementLoader.elements[massInfo.elemIdx];
            if (elem != null && elem.IsGas)
            {
                pump.storage.AddGasChunk(
                    elem.id,
                    massInfo.mass,
                    massInfo.temperature,
                    massInfo.diseaseIdx,
                    massInfo.diseaseCount,
                    keep_zero_mass: false);
            }
        }

        private bool HasAnyGasInReachableCells()
        {
            for (int i = 0; i < reachableCells.Count; i++)
            {
                int cell = reachableCells[i];
                if (!IsCellBlockingGas(cell))
                {
                    Element elem = Grid.Element[cell];
                    if (elem != null && elem.IsGas && Grid.Mass[cell] > 0f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// 从真空泵自身占格出发执行广度优先搜索（BFS），收集半径范围内的全部气体连通格。
        /// 遇实心砖、关闭气闸门、水门或星体边界自动截断，绝不穿墙抽气。
        /// </summary>
        private void RebuildReachableCells()
        {
            reachableCells.Clear();
            bfsQueue.Clear();
            bfsVisited.Clear();

            int originCell = Grid.PosToCell(this);
            if (!Grid.IsValidCell(originCell))
            {
                return;
            }

            int myWorldId = this.GetMyWorldId();
            int radius = GetConfiguredRadius();
            Grid.CellToXY(originCell, out int ox, out int oy);
            int minX = ox - radius;
            int maxX = ox + radius;
            int minY = oy - radius;
            int maxY = oy + radius;

            // 从 2×2 建筑占用的全部非阻挡格同时起搜，避免单角靠墙或浸水阻断整机
            if (building != null && building.PlacementCells != null && building.PlacementCells.Length > 0)
            {
                for (int i = 0; i < building.PlacementCells.Length; i++)
                {
                    TryEnqueueSeed(building.PlacementCells[i], myWorldId);
                }
            }
            else
            {
                TryEnqueueSeed(originCell, myWorldId);
            }

            while (bfsQueue.Count > 0)
            {
                int cur = bfsQueue.Dequeue();
                reachableCells.Add(cur);

                Grid.CellToXY(cur, out int cx, out int cy);
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + NeighborDx[d];
                    int ny = cy + NeighborDy[d];
                    if (nx < minX || nx > maxX || ny < minY || ny > maxY)
                    {
                        continue;
                    }

                    int nextCell = Grid.XYToCell(nx, ny);
                    if (!Grid.IsValidCell(nextCell) || Grid.WorldIdx[nextCell] != myWorldId)
                    {
                        continue;
                    }

                    if (bfsVisited.Contains(nextCell) || IsCellBlockingGas(nextCell))
                    {
                        continue;
                    }

                    bfsVisited.Add(nextCell);
                    bfsQueue.Enqueue(nextCell);
                }
            }
        }

        private void TryEnqueueSeed(int cell, int myWorldId)
        {
            if (Grid.IsValidCell(cell) &&
                Grid.WorldIdx[cell] == myWorldId &&
                !IsCellBlockingGas(cell) &&
                bfsVisited.Add(cell))
            {
                bfsQueue.Enqueue(cell);
            }
        }

        public List<Descriptor> GetDescriptors(GameObject go)
        {
            int radius = GetConfiguredRadius();
            float rateGrams = GetConfiguredRateKgPerSec() * 1000f;

            return new List<Descriptor>
            {
                new Descriptor(
                    string.Format(STRINGS.Get(STRINGS.VACUUMGASPUMP.DESCRIPTORS.SUCTION_RANGE.NAME), radius, rateGrams),
                    string.Format(STRINGS.Get(STRINGS.VACUUMGASPUMP.DESCRIPTORS.SUCTION_RANGE.TOOLTIP), radius),
                    Descriptor.DescriptorType.Effect)
            };
        }

        public void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
        {
            if (descriptors != null)
            {
                descriptors.AddRange(GetDescriptors(go));
            }
        }
    }
}
