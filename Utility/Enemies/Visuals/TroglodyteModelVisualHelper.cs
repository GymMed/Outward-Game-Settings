using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Logging;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Visuals
{
    /// <summary>
    /// Runtime helper for the troglodyte base model (mdl_cha_troglodyte) on TrogPlayerPrefab characters.
    /// Used to detect/apply model visibility without special-casing prefab skin logic.
    /// </summary>
    public static class TroglodyteModelVisualHelper
    {
        public const string ModelObjectName = "mdl_cha_troglodyte";

        public static bool TryGetModelObject(Character character, out GameObject modelObject)
        {
            modelObject = null;
            try
            {
                if (character == null)
                    return false;

                Transform modelTransform = FindChildRecursive(character.transform, ModelObjectName);
                if (modelTransform == null)
                    return false;

                modelObject = modelTransform.gameObject;
                return modelObject != null;
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "TroglodyteModelVisualHelper@TryGetModelObject");
                return false;
            }
        }

        public static bool IsModelEnabled(Character character)
        {
            try
            {
                if (!TryGetModelObject(character, out GameObject modelObject))
                    return false;

                if (!modelObject.activeSelf)
                    return false;

                Renderer renderer = modelObject.GetComponent<Renderer>();
                return renderer == null || renderer.enabled;
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "TroglodyteModelVisualHelper@IsModelEnabled");
                return false;
            }
        }

        public static bool TrySetModelEnabled(Character character, bool enabled)
        {
            try
            {
                if (!TryGetModelObject(character, out GameObject modelObject))
                    return false;

                if (modelObject.activeSelf != enabled)
                    modelObject.SetActive(enabled);

                Renderer renderer = modelObject.GetComponent<Renderer>();
                if (renderer != null && renderer.enabled != enabled)
                    renderer.enabled = enabled;

                return true;
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "TroglodyteModelVisualHelper@TrySetModelEnabled");
                return false;
            }
        }

        public static bool HasEquippedTroglodyteArmor(Character character)
        {
            try
            {
                CharacterEquipment equipment = character?.Inventory?.Equipment;
                if (equipment == null)
                    return false;

                EquipmentSlot.EquipmentSlotIDs[] slots = new[]
                {
                    EquipmentSlot.EquipmentSlotIDs.Helmet,
                    EquipmentSlot.EquipmentSlotIDs.Chest,
                    EquipmentSlot.EquipmentSlotIDs.Foot
                };

                for (int i = 0; i < slots.Length; i++)
                {
                    EquipmentSlot slot = equipment.GetMatchingSlot(slots[i]);
                    if (slot == null || !slot.HasItemEquipped)
                        continue;

                    int itemId = slot.EquippedItemID;
                    if (itemId > 0 && TroglodyteArmorCatalog.IsReservedArmor(itemId))
                        return true;
                }
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "TroglodyteModelVisualHelper@HasEquippedTroglodyteArmor");
            }

            return false;
        }

        private static Transform FindChildRecursive(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name))
                return null;

            try
            {
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform child = root.GetChild(i);
                    if (child == null)
                        continue;

                    if (string.Equals(child.name, name, System.StringComparison.OrdinalIgnoreCase))
                        return child;

                    Transform found = FindChildRecursive(child, name);
                    if (found != null)
                        return found;
                }
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "TroglodyteModelVisualHelper@FindChildRecursive");
            }

            return null;
        }
    }
}