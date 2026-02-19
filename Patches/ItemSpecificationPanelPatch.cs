using HarmonyLib;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using Comfort.Common;
using System.Collections.Generic;

namespace ModifyVitalPartsInRaid.Patches
{
    [HarmonyPatch(typeof(ItemSpecificationPanel), "method_21")]
    public static class ItemSpecificationPanelPatch
    {
        static void Postfix(Slot slot, ref KeyValuePair<EModLockedState, ModSlotView.GStruct448> __result)
        {
            // Only intercept RaidLock results
            if (__result.Key != EModLockedState.RaidLock) return;

            // Don't bypass genuine slot locks (trade locks, etc.)
            if (slot.Locked) return;

            // Don't bypass equipped armor plate restriction
            if (slot.ContainedItem is ArmorPlateItemClass) return;

            // ── Weapon-ancestor traversal ──────────────────────────────────────────────
            // Walk up from the slot's owning item to find the enclosing Weapon.
            // Slot.ParentItem [Slot.cs line ~28, annotated [NotNull]] is the direct
            // owner of this mod slot; from there we follow the same
            //   item.Parent (ItemAddress) → .Container (IContainer) → .ParentItem (Item)
            // chain described in full in InteractionsHandlerPatch.cs.
            // The depth guard (ancestorDepth++ < 30) prevents a freeze if EFT re-fires
            // method_21 after a move (item no longer inside a weapon) or if the inventory
            // root chain doesn't terminate with null.  Real depth ≤ 5.
            Item wAncestor = slot.ParentItem;
            int ancestorDepth = 0;
            while (wAncestor != null && !(wAncestor is Weapon) && ancestorDepth++ < 30)
                wAncestor = wAncestor.Parent?.Container.ParentItem;
            if (!(wAncestor is Weapon))
            {
                ModLogger.LogDebug($"[Patch] ItemSpecificationPanel.method_21: slot {slot.ID} is not part of a Weapon (depth={ancestorDepth}), skipping bypass.");
                return;
            }

            string modName = slot.ContainedItem?.Name ?? string.Empty;
            ModLogger.LogDebug($"[Patch] ItemSpecificationPanel.method_21 RaidLock intercepted: slot={slot.ID} item={modName}");

            if (!ConfigManager.EnableVitalPartsBypass)
            {
                ModLogger.LogDebug("[Patch] ItemSpecificationPanel.method_21: Bypass disabled in config, skipping.");
                return;
            }

            var mainPlayer = Singleton<GameWorld>.Instance?.MainPlayer;
            if (mainPlayer == null)
            {
                ModLogger.LogDebug("[Patch] ItemSpecificationPanel.method_21: MainPlayer is null, skipping.");
                return;
            }

            bool hasMultitool = MultitoolChecker.HasMultitool(mainPlayer);
            ModLogger.LogDebug($"[Patch] ItemSpecificationPanel.method_21: hasMultitool={hasMultitool}");

            // Block bypass if weapon is equipped and config disallows it
            bool isEquipped = wAncestor.Parent?.Container?.ParentItem is InventoryEquipment;
            if (!ConfigManager.AllowModdingEquippedWeapon && isEquipped)
            {
                ModLogger.LogDebug($"[Patch] ItemSpecificationPanel.method_21: Weapon is equipped, AllowModdingEquippedWeapon=false, skipping bypass.");
                return;
            }

            if (hasMultitool)
            {
                ModLogger.LogInfo($"[Patch] ItemSpecificationPanel.method_21: Unlocking slot {slot.ID} for multitool user");
                __result = new KeyValuePair<EModLockedState, ModSlotView.GStruct448>(
                    EModLockedState.Unlocked,
                    new ModSlotView.GStruct448 { ItemName = modName, Error = string.Empty }
                );
            }
            else
            {
                ModLogger.LogDebug($"[Patch] ItemSpecificationPanel.method_21: No multitool, slot stays locked.");
            }
        }
    }
}
