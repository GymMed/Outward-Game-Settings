using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.Utility.Enemies.AI.Effects
{
    public class AIESpawnRandomQuiver : AIEffect
    {
        public override void PerformEffect(CharacterAI _owner, object[] _params)
        {
            base.PerformEffect(_owner, _params);
            if (!PhotonNetwork.isMasterClient)
                return;

            Character character = _owner?.Character;
            CharacterInventory inventory = character?.Inventory;
            if (inventory == null)
                return;

            // Quiver slot 8: if arrows are already equipped with remaining amount, nothing to do.
            EquipmentSlot quiverSlot = inventory.Equipment?.GetMatchingSlot(EquipmentSlot.EquipmentSlotIDs.Quiver);
            Item equippedQuiver = quiverSlot?.EquippedItem;
            if (equippedQuiver is Weapon equippedArrow && equippedArrow.Type == Weapon.WeaponType.Arrow && equippedQuiver.RemainingAmount > 0)
                return;

            // Reuse any owned arrow stack before generating.
            Equipment ownedArrow = FindOwnedArrow(inventory);
            if (ownedArrow != null)
            {
                inventory.EquipItem(ownedArrow, true);
                return;
            }

            if (!EnemyEquipmentManager.Instance.GetRandomWeaponOfType(Weapon.WeaponType.Arrow, out WeaponData randomArrow))
            {
                OutwardGameSettings.LogMessage($"AIESpawnRandomQuiver@PerformEffect failed to retrieve Arrow uid='{character?.UID}'");
                return;
            }

            Item item = (Item)ResourcesPrefabManager.Instance.GenerateItem(randomArrow.ItemId.ToString());
            if (item != null)
                inventory.GenerateItem(item, 5, true);
        }

        private static Equipment FindOwnedArrow(CharacterInventory inventory)
        {
            try
            {
                if (inventory?.Pouch == null)
                    return null;

                List<Item> pouchItems = inventory.Pouch.GetContainedItems();
                if (pouchItems != null)
                {
                    for (int i = 0; i < pouchItems.Count; i++)
                    {
                        Item inventoryItem = pouchItems[i];
                        if (inventoryItem is Weapon weapon && weapon.Type == Weapon.WeaponType.Arrow && inventoryItem.RemainingAmount > 0)
                            return weapon;
                    }
                }
            }
            catch
            {
                // ignore - generation fallback below
            }

            return null;
        }
    }
}
