using BepInEx.Logging;

namespace ModifyVitalPartsInRaid
{
    public static class ModLogger
    {
        private static ManualLogSource _source;

        public static void Initialize(ManualLogSource source)
        {
            _source = source;
        }

        public static void LogInfo(string message) => _source?.LogInfo(message);
        public static void LogDebug(string message)
        {
            if (ConfigManager.DebugMode)
                _source?.LogInfo("[DEBUG] " + message);
        }
        public static void LogWarning(string message) => _source?.LogWarning(message);
        public static void LogError(string message) => _source?.LogError(message);
    }
}
