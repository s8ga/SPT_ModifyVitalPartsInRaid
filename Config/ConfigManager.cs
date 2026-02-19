using BepInEx.Configuration;

namespace ModifyVitalPartsInRaid
{
    public static class ConfigManager
    {
        private static ConfigEntry<bool> _enableVitalPartsBypass;
        private static ConfigEntry<bool> _debugMode;
        private static ConfigEntry<float> _cacheDurationSeconds;
        private static ConfigEntry<bool> _allowModdingWeaponInHands;

        // Live-reading properties - picks up changes from BepInEx ConfigurationManager at runtime
        public static bool EnableVitalPartsBypass => _enableVitalPartsBypass.Value;
        public static bool DebugMode => _debugMode.Value;
        public static float CacheDurationSeconds => _cacheDurationSeconds.Value;
        public static bool AllowModdingWeaponInHands => _allowModdingWeaponInHands.Value;

        public static void Initialize(ConfigFile cfg)
        {
            _enableVitalPartsBypass = cfg.Bind(
                "General",
                "EnableVitalPartsBypass",
                true,
                "Allow disassembling vital parts during raids when player has a multitool"
            );

            _debugMode = cfg.Bind(
                "Debug",
                "EnableDebugLogging",
                false,
                "Enable detailed debug logging"
            );

            _cacheDurationSeconds = cfg.Bind(
                "Performance",
                "CacheDurationSeconds",
                2.0f,
                new ConfigDescription(
                    "How long (in seconds) to cache multitool check result per player",
                    new AcceptableValueRange<float>(0.1f, 10f)
                )
            );

            _allowModdingWeaponInHands = cfg.Bind(
                "General",
                "AllowModdingWeaponInHands",
                false,
                "If true, allows disassembling vital parts even when the weapon is currently held in the player's hands. Default false (requires putting weapon away first)."
            );
        }
    }
}
