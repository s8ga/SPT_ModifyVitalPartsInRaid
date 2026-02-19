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

            // ── Weapon-ancestor traversal ──────────────────────────────────────────────
            // Walk up the item-parent chain looking for the nearest Weapon ancestor.
            //
            // Chain structure (EFT source):
            //   item.Parent            → ItemAddress (abstract; holds readonly IContainer Container)
            //                            [EFT\InventoryLogic\ItemAddress.cs line ~102]
            //   .Container             → IContainer (interface; exposes Item ParentItem {get;})
            //                            [EFT\InventoryLogic\IContainer.cs line ~19]
            //   .ParentItem            → the Item that owns that container (Slot or Grid)
            //
            // Normal weapon-mod chain (depth ≤ 5):
            //   vital_part → mod_slot(Slot) → sub-receiver → mod_slot → Weapon → null
            //
            // WHY THE DEPTH GUARD (ancestorDepth++ < 30) IS REQUIRED:
            //
            // 1. EFT's own traversal (Item.GetPathOfContainers, Item.cs line ~1003) and
            //    InteractionsHandlerClass.smethod_4/smethod_5 walk the SAME chain with
            //    while(!(container is IItemOwner)) — NO depth limit.  EFT can do this
            //    safely because it constructs those containers and guarantees the root
            //    IItemOwner (InventoryEquipment / Stash) always terminates the walk.
            //    Our patch does NOT control container construction.
            //
            // 2. When a vital-part move SUCCEEDS, EFT fires ChildrenChanged events on all
            //    ancestor items (ItemAddress.RaiseAddEvent/RaiseRemoveEvent). These can
            //    re-trigger smethod_3 / Mod.CanBeMoved on the SAME item — but this time
            //    the item's CurrentAddress already points to the NEW location (e.g. pockets).
            //    Item.CurrentAddress is set to null when an item is removed from a slot
            //    [Slot.RemoveItemInternal, Item.cs line ~519 / Slot.cs line ~503].
            //
            // 3. In the NEW location chain the root is NOT a Weapon.  The walk becomes:
            //      vital_part → pockets_grid → Pockets → InventoryEquipment → ???
            //    InventoryEquipment is itself a CompoundItem whose CurrentAddress points
            //    to the root inventory container.  Depending on EFT version / game state,
            //    certain root containers (e.g. a virtual stash in hideout preview) can have
            //    a ParentItem that chains back to another container instead of null,
            //    producing a cycle that never terminates naturally.
            //
            // 4. Slot.ParentItem is annotated [NotNull] but IS null for detached Slot
            //    objects created via the default constructor [Slot.cs line ~190].  A null
            //    ParentItem would return null from Container.ParentItem, which terminates
            //    the loop naturally — but only if the JIT/runtime doesn't throw first on
            //    a NullReferenceException inside Container.ParentItem's getter.
            //
            // The limit of 30 is a conservative safety net.  Real weapon-mod nesting
            // depth is at most ~5 levels.  Hitting the limit means the item is NOT
            // inside a weapon right now, which is handled below.
            Item wAncestor = item;
            int ancestorDepth = 0;
            while (wAncestor != null && !(wAncestor is Weapon) && ancestorDepth++ < 30)
                wAncestor = wAncestor.Parent?.Container.ParentItem;

            // If depth limit reached (ancestorDepth == 30) the item is currently
            // outside any weapon (e.g. re-insertion from pockets, or EFT post-move
            // validation callback). GClass1554/1556 are weapon-mod-specific errors
            // so bypassing them is always safe regardless of item location.
            bool isEquipped = wAncestor is Weapon && wAncestor.Parent?.Container?.ParentItem is InventoryEquipment;
            if (wAncestor is Weapon && !ConfigManager.AllowModdingEquippedWeapon && isEquipped)
            {
                ModLogger.LogDebug("[Patch] smethod_3: Weapon is equipped, AllowModdingEquippedWeapon=false, skipping bypass.");
                return;
            }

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
