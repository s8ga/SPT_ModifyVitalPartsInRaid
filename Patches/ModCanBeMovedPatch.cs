using HarmonyLib;
using EFT;
using EFT.InventoryLogic;
using Comfort.Common;

namespace ModifyVitalPartsInRaid.Patches
{
    [HarmonyPatch(typeof(Mod), "CanBeMoved")]
    public static class ModCanBeMovedPatch
    {
        static void Postfix(Mod __instance, IContainer toContainer, ref GStruct156<bool> __result)
        {
            if (!__result.Failed) return;

            string errorType = __result.Error?.GetType().Name ?? "null";
            string errorMsg = __result.Error?.ToString() ?? "null";
            ModLogger.LogDebug($"[Patch] Mod.CanBeMoved blocked: errorType={errorType} msg={errorMsg} toContainer={toContainer}");

            bool isVitalPartError = __result.Error is GClass1556;
            bool isRaidModdableError = __result.Error is GClass1554;

            if (!isVitalPartError && !isRaidModdableError)
            {
                ModLogger.LogDebug($"[Patch] Mod.CanBeMoved: Not a vital/raidmoddable error, skipping. errorType={errorType}");
                return;
            }

            if (!ConfigManager.EnableVitalPartsBypass)
            {
                ModLogger.LogDebug("[Patch] Mod.CanBeMoved: Bypass disabled in config, skipping.");
                return;
            }

            var mainPlayer = Singleton<GameWorld>.Instance?.MainPlayer;
            if (mainPlayer == null)
            {
                ModLogger.LogDebug("[Patch] Mod.CanBeMoved: MainPlayer is null, skipping.");
                return;
            }

            bool hasMultitool = MultitoolChecker.HasMultitool(mainPlayer);
            ModLogger.LogDebug($"[Patch] Mod.CanBeMoved: hasMultitool={hasMultitool}");

            // ── Weapon-ancestor traversal ──────────────────────────────────────────────
            // Walk up from this Mod's current container to find the enclosing Weapon.
            // Each step: item.Parent (ItemAddress) → .Container (IContainer) → .ParentItem (Item).
            // See InteractionsHandlerPatch.cs for full explanation of WHY the depth guard
            // (ancestorDepth++ < 30) is required — in short: EFT post-move validation
            // callbacks can re-fire this patch when the mod is no longer inside a weapon,
            // and certain EFT root containers can form cycles without a null-terminator.
            // Real weapon-mod nesting depth ≤ 5; limit of 30 is a safety net.
            Item wAncestor = __instance.Parent?.Container.ParentItem;
            int ancestorDepth = 0;
            while (wAncestor != null && !(wAncestor is Weapon) && ancestorDepth++ < 30)
                wAncestor = wAncestor.Parent?.Container.ParentItem;

            bool isEquipped = wAncestor is Weapon && wAncestor.Parent?.Container?.ParentItem is InventoryEquipment;
            if (wAncestor is Weapon && !ConfigManager.AllowModdingEquippedWeapon && isEquipped)
            {
                ModLogger.LogDebug("[Patch] Mod.CanBeMoved: Weapon is equipped, AllowModdingEquippedWeapon=false, skipping bypass.");
                return;
            }

            if (hasMultitool)
            {
                ModLogger.LogInfo($"[Patch] Mod.CanBeMoved: Bypassing restriction: errorType={errorType} toContainer={toContainer}");
                __result = true;
            }
            else
            {
                ModLogger.LogDebug($"[Patch] Mod.CanBeMoved: Player has no multitool, restriction NOT bypassed.");
            }
        }
    }
}
