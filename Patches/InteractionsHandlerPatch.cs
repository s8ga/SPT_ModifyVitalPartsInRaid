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

            // Depth-guarded weapon-ancestor traversal.
            // Without the guard, items NOT currently inside a weapon (e.g. a vital part
            // sitting in pockets that the player wants to re-insert back, or EFT's own
            // post-move holster-validation call) cause an infinite loop → game freeze.
            Item wAncestor = item;
            int ancestorDepth = 0;
            while (wAncestor != null && !(wAncestor is Weapon) && ancestorDepth++ < 30)
                wAncestor = wAncestor.Parent?.Container.ParentItem;

            // Apply the in-hands restriction only when the item is currently sitting
            // inside the held weapon (i.e. we found a Weapon ancestor).
            if (wAncestor is Weapon && !ConfigManager.AllowModdingWeaponInHands
                && mainPlayer.HandsController?.Item == wAncestor)
            {
                ModLogger.LogDebug("[Patch] smethod_3: Weapon in hands, AllowModdingWeaponInHands=false, skipping bypass.");
                return;
            }
            // If depth limit reached: item is not currently inside a weapon (re-insertion
            // from pockets, or EFT post-move validation). GClass1554/1556 are weapon-mod-
            // specific errors, so bypassing here is always safe.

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
