using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Logging;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Loot.Policies
{
    public sealed class WeaponDropPolicy : IWeaponDropPolicy
    {
        public static readonly WeaponDropPolicy Instance = new WeaponDropPolicy();

        public bool ShouldDropWeapon(WeaponDropContext context)
        {
            try
            {
                if (context == null || context.WeaponItemId <= 0)
                    return false;

                // Ghosts should never drop their originally hardcoded template weapons.
                if (context.Faction == Character.Factions.CorruptionSpirit && IsGhostHardcodedWeapon(context.WeaponItemId))
                    return false;

                // Troglodytes: if a random non-default weapon was assigned, do not drop it.
                if (context.IsRandomizedWeapon && context.DefaultWeaponItemId.HasValue
                    && context.WeaponItemId != context.DefaultWeaponItemId.Value)
                {
                    return false;
                }

                Item itemPrefab = ResourcesPrefabManager.Instance?.GetItemPrefab(context.WeaponItemId);
                if (itemPrefab == null)
                    return false;

                if (IsLegacyDisallowed(itemPrefab, context.Faction))
                    return false;

                if (!PassesValueGate(itemPrefab, context.PartyGoldWorth))
                    return false;

                return true;
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "WeaponDropPolicy@ShouldDropWeapon");
                return false;
            }
        }

        private static bool IsLegacyDisallowed(Item itemPrefab, Character.Factions faction)
        {
            if (itemPrefab == null)
                return false;

            // Legacy item = old pre-DE item whose ID is referenced by a DE replacement's LegacyItemID.
            if (!ItemLegacyHelper.IsLegacyItem(itemPrefab.ItemID))
                return false;

            bool allowLegacy = false;
            switch (faction)
            {
                case Character.Factions.Bandits:
                    allowLegacy = EnemyLootConfigs.AllowLegacyWeaponDropsBandits?.Value ?? false;
                    break;
                case Character.Factions.Tuanosaurs:
                    allowLegacy = EnemyLootConfigs.AllowLegacyWeaponDropsTroglodytes?.Value ?? false;
                    break;
                case Character.Factions.Mercs:
                    allowLegacy = EnemyLootConfigs.AllowLegacyWeaponDropsSkeletons?.Value ?? false;
                    break;
                case Character.Factions.CorruptionSpirit:
                    allowLegacy = EnemyLootConfigs.AllowLegacyWeaponDropsGhosts?.Value ?? false;
                    break;
                default:
                    allowLegacy = false;
                    break;
            }

            return !allowLegacy;
        }

        private static bool PassesValueGate(Item itemPrefab, int partyGoldWorth)
        {
            float divisor = EnemyLootConfigs.WeaponDropMaxValueDivisor?.Value ?? 3f;
            if (divisor <= 0f)
                return true;

            int worth = partyGoldWorth;
            if (worth <= 0)
                worth = CharacterHelpers.GetLobbiesSilverWorth();

            if (worth <= 0)
                return false;

            int weaponValue = Mathf.Max(0, itemPrefab.RawCurrentValue);
            float maxAllowed = worth / divisor;
            return weaponValue <= maxAllowed;
        }

        private static bool IsGhostHardcodedWeapon(int weaponItemId)
        {
            // GhostTemplate hardcoded default weapons.
            return weaponItemId == 2000042 || weaponItemId == 2010002;
        }
    }
}
