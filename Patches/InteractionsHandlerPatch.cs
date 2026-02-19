using HarmonyLib;
using EFT;
using EFT.InventoryLogic;
using Comfort.Common;

namespace ModifyVitalPartsInRaid.Patches
{
    [HarmonyPatch(typeof(InteractionsHandlerClass), "smethod_3")]
    public static class InteractionsHandlerPatch
    {
        static void Postfix(Item item, ItemAddress to, ref GStruct156<GClass1616> __result)
        {
            if (!__result.Failed) return;

            string errorType = __result.Error?.GetType().Name ?? "null";
            string errorMsg = __result.Error?.ToString() ?? "null";
            ModLogger.LogDebug($"[Patch] smethod_3 failed: errorType={errorType} msg={errorMsg} item={item} to={to}");

            bool isVitalPartError = __result.Error is GClass1556;
            bool isRaidModdableError = __result.Error is GClass1554;

            if (!isVitalPartError && !isRaidModdableError)
            {
                ModLogger.LogDebug($"[Patch] Not a vital/raidmoddable error, skipping. errorType={errorType}");
                return;
            }

            if (!ConfigManager.EnableVitalPartsBypass)
            {
                ModLogger.LogDebug("[Patch] Bypass disabled in config, skipping.");
                return;
            }

            var mainPlayer = Singleton<GameWorld>.Instance?.MainPlayer;
            if (mainPlayer == null)
            {
                ModLogger.LogDebug("[Patch] MainPlayer is null, skipping.");
                return;
            }

            bool hasMultitool = MultitoolChecker.HasMultitool(mainPlayer);
            ModLogger.LogDebug($"[Patch] Player hasMultitool={hasMultitool}");

            if (hasMultitool)
            {
                if (isVitalPartError)
                {
                    var slot = ((GClass1556)__result.Error).Slot;
                    ModLogger.LogInfo($"[Patch] Bypassing vital part restriction: slot={slot} item={item}");
                }
                else
                {
                    var blockedItem = ((GClass1554)__result.Error).Item;
                    ModLogger.LogInfo($"[Patch] Bypassing RaidModdable restriction: blockedItem={blockedItem} item={item}");
                }
                __result = GClass1616._;
            }
            else
            {
                ModLogger.LogDebug($"[Patch] Player has no multitool, restriction NOT bypassed. error={errorMsg}");
            }
        }
    }
}
