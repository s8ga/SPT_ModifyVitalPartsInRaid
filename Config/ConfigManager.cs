using System.Collections.Generic;
using BepInEx.Configuration;

namespace ModifyVitalPartsInRaid
{
    public static class ConfigManager
    {
        private static ConfigEntry<bool> _enableVitalPartsBypass;
        private static ConfigEntry<bool> _debugMode;
        private static ConfigEntry<float> _cacheDurationSeconds;
        private static ConfigEntry<bool> _allowModdingEquippedWeapon;
        private static ConfigEntry<string> _multitoolItemIds;

        // Live-reading properties - picks up changes from BepInEx ConfigurationManager at runtime
        public static bool EnableVitalPartsBypass => _enableVitalPartsBypass.Value;
        public static bool DebugMode => _debugMode.Value;
        public static float CacheDurationSeconds => _cacheDurationSeconds.Value;
        public static bool AllowModdingEquippedWeapon => _allowModdingEquippedWeapon.Value;

        public static HashSet<string> MultitoolItemIdSet
        {
            get
            {
                var raw = _multitoolItemIds?.Value ?? string.Empty;
                var set = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                foreach (var id in raw.Split(','))
                {
                    var trimmed = id.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                        set.Add(trimmed);
                }
                return set;
            }
        }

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

            _allowModdingEquippedWeapon = cfg.Bind(
                "General",
                "AllowModdingEquippedWeapon",
                false,
                "If true, allows disassembling vital parts even when the weapon is currently equipped in the player's equipment slots (primary, secondary, holster). " +
                "Default false (requires moving weapon to backpack/pockets first). " +
                "WARNING: Modding a weapon while it is held in-hand can cause bizarre/broken weapon animation poses and may prevent you from firing. Enable at your own risk — no bug reports accepted for issues caused by this option."
            );

            _multitoolItemIds = cfg.Bind(
                "General",
                "MultitoolItemIds",
                "544fb5454bdc2df8738b456a",
                "Comma-separated list of item template IDs (MongoDB ObjectIds) that count as a multitool. " +
                "Default is the vanilla Multitool (544fb5454bdc2df8738b456a). " +
                "Add custom modded item IDs here to allow them to bypass vital part restrictions."
            );
        }
    }
}
