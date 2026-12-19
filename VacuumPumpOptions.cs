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
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.SUCTION_RADIUS.TITLE",
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.SUCTION_RADIUS.TOOLTIP",
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.CATEGORY_PERFORMANCE")]
        [Limit(3, 16)]
        [JsonProperty]
        public int SuctionRadius { get; set; } = 8;

        [Option(
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.PUMP_RATE.TITLE",
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.PUMP_RATE.TOOLTIP",
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.CATEGORY_PERFORMANCE")]
        [Limit(100, 1000)]
        [JsonProperty]
        public int PumpRateGramsPerSec { get; set; } = 500;

        [Option(
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.POWER_CONSUMPTION.TITLE",
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.POWER_CONSUMPTION.TOOLTIP",
            "VacuumGasPump.STRINGS.VACUUMGASPUMP.OPTIONS.CATEGORY_PERFORMANCE")]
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
