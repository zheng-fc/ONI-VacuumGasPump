using System.Collections.Generic;
using Newtonsoft.Json;
using PeterHan.PLib.Options;
using UnityEngine;

namespace VacuumGasPump
{
    [JsonObject(MemberSerialization.OptIn)]
    [ConfigFile(IndentOutput: true, SharedConfigLocation: true)]
    [ModInfo("https://github.com/zheng-fc/ONI-VacuumGasPump")]
    public sealed class VacuumPumpOptions : SingletonOptions<VacuumPumpOptions>, IOptions
    {
        private static VacuumPumpOptions current;

        public static VacuumPumpOptions Current => current ?? Instance;

        [Option(
            "真空泵抽气半径 (格)",
            "真空泵从自身出发通过连通空间吸取气体的最大半径（格数，默认 8 格，覆盖 17×17 连通区域，受实心墙、关闭气闸与水门阻挡）。\n原版气泵仅 2 格。",
            "性能参数")]
        [Limit(3, 16)]
        [JsonProperty]
        public int SuctionRadius { get; set; } = 8;

        [Option(
            "最大输出速率 (g/s)",
            "真空泵的气体最大抽取与输出速率（默认 500 g/s，与原版气泵完全一致）。",
            "性能参数")]
        [Limit(100, 1000)]
        [JsonProperty]
        public int PumpRateGramsPerSec { get; set; } = 500;

        [Option(
            "工作耗电量 (W)",
            "真空泵运行时的耗电量（默认 480 W，即原版气泵 240 W 的 2 倍）。抽成完全真空后自动待机 0 W。",
            "性能参数")]
        [Limit(120, 2000)]
        [JsonProperty]
        public int PowerConsumptionWatts { get; set; } = 480;

        public int GetClampedRadius() => Mathf.Clamp(SuctionRadius, 3, 16);
        public float GetClampedRateKgPerSec() => Mathf.Clamp(PumpRateGramsPerSec, 100, 1000) / 1000f;
        public float GetClampedPowerWatts() => Mathf.Clamp(PowerConsumptionWatts, 120, 2000);

        public IEnumerable<IOptionsEntry> CreateOptions()
        {
            return null;
        }

        public void OnOptionsChanged()
        {
            current = this;
            VacuumGasPump.ApplyOptionsToAll();
        }
    }
}
