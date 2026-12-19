using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace VacuumGasPump
{
    public static class STRINGS
    {
        private static bool keysRegistered;

        public static class BUILDINGS
        {
            public static class PREFABS
            {
                public static class VACUUMGASPUMP
                {
                    public static LocString NAME = "<link=\"VACUUMGASPUMP\">Vacuum Gas Pump</link>";
                    public static LocString DESC = "A high-power, long-range vacuum extraction pump. Generates a strong negative-pressure vortex that pulls trace gases directly from the corners of a large connected space, eliminating the slow wait for thin gases to diffuse.";
                    public static LocString EFFECT = "Draws <link=\"ELEMENTS_GAS\">Gas</link> from a wide connected area into a <link=\"GASCONDUIT\">Gas Pipe</link> at the same rate as a standard Gas Pump (500 g/s), while consuming twice the power (480 W).\n\nSuction passes cleanly through Airflow Tiles, Mesh Tiles, and Pneumatic Doors, while remaining blocked by solid tiles, closed airlocks, and liquid locks; automatically enters standby (0 W) once the area reaches full vacuum.";
                }
            }
        }

        public static class VACUUMGASPUMP
        {
            public static class DESCRIPTORS
            {
                public static class SUCTION_RANGE
                {
                    public static LocString NAME = "Wide-Area Suction: {0}-tile radius (max {1:F0} g/s)";
                    public static LocString TOOLTIP = "Directly extracts gases across a connected area within a {0}-tile radius (passes through Airflow Tiles, Mesh Tiles, and Pneumatic Doors; blocked by solid tiles, closed airlocks, and liquid locks), greatly accelerating vacuum creation.";
                }
            }

            public static class OPTIONS
            {
                public static LocString CATEGORY_PERFORMANCE = "Performance";

                public static class SUCTION_RADIUS
                {
                    public static LocString TITLE = "Suction Radius (tiles)";
                    public static LocString TOOLTIP = "Maximum radius (in tiles) through connected space from which the Vacuum Gas Pump can draw gas (default 8 tiles, covering a 17×17 connected area; passes through Airflow Tiles, Mesh Tiles, and Pneumatic Doors, while blocked by solid tiles, closed airlocks, and liquid locks).\nThe standard Gas Pump only reaches 2 tiles.";
                }

                public static class PUMP_RATE
                {
                    public static LocString TITLE = "Max Pump Rate (g/s)";
                    public static LocString TOOLTIP = "Maximum gas extraction and output rate of the Vacuum Gas Pump (default 500 g/s, matching the standard Gas Pump).";
                }

                public static class POWER_CONSUMPTION
                {
                    public static LocString TITLE = "Power Consumption (W)";
                    public static LocString TOOLTIP = "Power consumed while the Vacuum Gas Pump is actively running (default 480 W, twice the standard Gas Pump's 240 W). Automatically drops to 0 W on standby once full vacuum is reached.";
                }
            }
        }

        public static string Get(LocString loc)
        {
            if (loc == null)
            {
                return string.Empty;
            }

            return Strings.TryGet(loc.key, out StringEntry entry)
                ? entry.String
                : (loc.text ?? string.Empty);
        }

        public static void RegisterAndLoadTranslations(string modDir)
        {
            if (!keysRegistered)
            {
                keysRegistered = true;
                Localization.RegisterForTranslation(typeof(STRINGS));
                SyncGlobalBuildingStrings();
            }

            if (string.IsNullOrEmpty(modDir))
            {
                return;
            }

            Localization.Locale locale = Localization.GetLocale();
            if (locale == null)
            {
                return;
            }

            string translationsDir = Path.Combine(modDir, "translations");
            string poPath = null;

            if (!string.IsNullOrEmpty(locale.Code))
            {
                string exactPath = Path.Combine(translationsDir, locale.Code + ".po");
                if (File.Exists(exactPath))
                {
                    poPath = exactPath;
                }
            }

            if (poPath == null &&
                (locale.Lang == Localization.Language.Chinese ||
                 (!string.IsNullOrEmpty(locale.Code) && locale.Code.StartsWith("zh", StringComparison.OrdinalIgnoreCase))))
            {
                string zhPath = Path.Combine(translationsDir, "zh.po");
                if (File.Exists(zhPath))
                {
                    poPath = zhPath;
                }
            }

            if (poPath != null)
            {
                Dictionary<string, string> loadedStrings = Localization.LoadStringsFile(poPath, false);
                if (loadedStrings != null && loadedStrings.Count > 0)
                {
                    Localization.OverloadStrings(loadedStrings);
                    RewriteStrings(typeof(STRINGS));
                    SyncGlobalBuildingStrings();
                    Debug.Log($"[VacuumGasPump] Loaded {loadedStrings.Count} translations from {poPath}");
                }
            }
        }

        private static void RewriteStrings(Type type)
        {
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType == typeof(LocString) && field.GetValue(null) is LocString loc)
                {
                    if (!string.IsNullOrEmpty(loc.key.String) && loc.text != null)
                    {
                        Strings.Add(loc.key.String, loc.text);
                    }
                }
            }

            foreach (Type nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            {
                RewriteStrings(nested);
            }
        }

        private static void SyncGlobalBuildingStrings()
        {
            Strings.Add("STRINGS.BUILDINGS.PREFABS.VACUUMGASPUMP.NAME", BUILDINGS.PREFABS.VACUUMGASPUMP.NAME.text);
            Strings.Add("STRINGS.BUILDINGS.PREFABS.VACUUMGASPUMP.DESC", BUILDINGS.PREFABS.VACUUMGASPUMP.DESC.text);
            Strings.Add("STRINGS.BUILDINGS.PREFABS.VACUUMGASPUMP.EFFECT", BUILDINGS.PREFABS.VACUUMGASPUMP.EFFECT.text);
        }
    }
}
