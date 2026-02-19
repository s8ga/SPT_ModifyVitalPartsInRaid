using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System.Linq;

namespace ModifyVitalPartsInRaid
{
    [BepInPlugin("com.s8.modifyvitalpartsinraid", "s8_ModifyVitalPartsInRaid", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource LogSource;

        private void Awake()
        {
            LogSource = Logger;
            ModLogger.Initialize(Logger);
            ConfigManager.Initialize(Config);

            var harmony = new Harmony("com.s8.modifyvitalpartsinraid");
            harmony.PatchAll(typeof(Plugin).Assembly);

            var patched = harmony.GetPatchedMethods().ToList();
            Logger.LogInfo($"[ModifyVitalPartsInRaid] Patches applied: {patched.Count}");
            foreach (var m in patched)
                Logger.LogInfo($"  → {m.DeclaringType?.Name}.{m.Name}");

            Logger.LogInfo("ModifyVitalPartsInRaid loaded successfully.");
        }
    }
}
