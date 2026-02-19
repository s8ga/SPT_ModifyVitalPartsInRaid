using EFT;
using EFT.InventoryLogic;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModifyVitalPartsInRaid
{
    public static class MultitoolChecker
    {
        private static Player _cachedPlayer;
        private static DateTime _cacheTime = DateTime.MinValue;
        private static bool _cachedResult;

        public static bool HasMultitool(Player player)
        {
            if (player == null)
            {
                ModLogger.LogDebug("MultitoolChecker.HasMultitool: player is null");
                return false;
            }

            if (player == _cachedPlayer &&
                (DateTime.Now - _cacheTime).TotalSeconds < ConfigManager.CacheDurationSeconds)
            {
                ModLogger.LogDebug($"MultitoolChecker.HasMultitool: returning cached result={_cachedResult}");
                return _cachedResult;
            }

            bool result = CheckInventory(player);
            _cachedPlayer = player;
            _cachedResult = result;
            _cacheTime = DateTime.Now;

            ModLogger.LogDebug($"MultitoolChecker.HasMultitool: fresh check result={result}");
            return result;
        }

        private static bool CheckInventory(Player player)
        {
            try
            {
                if (player.Profile == null)
                {
                    ModLogger.LogDebug("MultitoolChecker.CheckInventory: player.Profile is null");
                    return false;
                }

                var inventory = player.Profile.Inventory;
                if (inventory == null)
                {
                    ModLogger.LogDebug("MultitoolChecker.CheckInventory: inventory is null");
                    return false;
                }

                // Use game's own detection pattern (from GetActionsClass.cs line 155-156):
                // playerItems.OfType<MultitoolsItemClass>().FirstOrDefault() != null
                var items = inventory.GetPlayerItems(EPlayerItems.All);
                if (items == null)
                {
                    ModLogger.LogDebug("MultitoolChecker.CheckInventory: GetPlayerItems returned null");
                    return false;
                }

                var idSet = ConfigManager.MultitoolItemIdSet;
                bool found = items.Any(i => idSet.Contains(i.StringTemplateId));
                ModLogger.LogDebug($"MultitoolChecker.CheckInventory: scanned inventory, HasMultitool={found} (checked {idSet.Count} configured IDs)");
                return found;
            }
            catch (Exception ex)
            {
                ModLogger.LogError("MultitoolChecker.CheckInventory exception: " + ex);
                return false;
            }
        }

        /// <summary>
        /// Invalidate the cache immediately (call this if player inventory changes are detected).
        /// </summary>
        public static void InvalidateCache()
        {
            _cachedPlayer = null;
            _cacheTime = DateTime.MinValue;
            ModLogger.LogDebug("MultitoolChecker: cache invalidated");
        }
    }
}
