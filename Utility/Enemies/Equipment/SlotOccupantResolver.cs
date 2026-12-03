using System.Collections.Generic;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Equipment
{
    /// <summary>
    /// Reads the occupant of an <see cref="EquipmentSlot"/> without trusting a single source.
    /// SideLoader parents restored items to the slot transform without calling
    /// <see cref="Item.ForceUpdateParentChange"/>, so <see cref="EquipmentSlot.EquippedItem"/> can
    /// still be empty while a real item child already exists under the slot.
    /// </summary>
    public static class SlotOccupantResolver
    {
        public static global::Equipment GetSettled(EquipmentSlot slot)
        {
            try
            {
                return slot?.EquippedItem;
            }
            catch
            {
                return null;
            }
        }

        public static void CollectCandidates(EquipmentSlot slot, List<global::Equipment> results)
        {
            if (slot == null || results == null)
                return;

            AddUnique(results, GetSettled(slot));

            Transform slotTransform = null;
            try
            {
                slotTransform = slot.transform;
            }
            catch
            {
                slotTransform = null;
            }

            if (slotTransform == null)
                return;

            for (int i = 0; i < slotTransform.childCount; i++)
            {
                global::Equipment candidate = null;
                try
                {
                    candidate = slotTransform.GetChild(i).GetComponent<global::Equipment>();
                }
                catch
                {
                    candidate = null;
                }

                AddUnique(results, candidate);
            }
        }

        public static List<global::Equipment> GetCandidates(EquipmentSlot slot)
        {
            List<global::Equipment> candidates = new List<global::Equipment>();
            CollectCandidates(slot, candidates);
            return candidates;
        }

        public static global::Equipment FindMatching(
            EquipmentSlot slot,
            int itemId,
            bool includeSettled = true)
        {
            if (slot == null || itemId <= 0)
                return null;

            if (includeSettled)
            {
                global::Equipment settled = GetSettled(slot);
                if (settled != null && settled.ItemID == itemId)
                    return settled;
            }

            Transform slotTransform = null;
            try
            {
                slotTransform = slot.transform;
            }
            catch
            {
                slotTransform = null;
            }

            if (slotTransform == null)
                return null;

            for (int i = 0; i < slotTransform.childCount; i++)
            {
                global::Equipment candidate = null;
                try
                {
                    candidate = slotTransform.GetChild(i).GetComponent<global::Equipment>();
                }
                catch
                {
                    candidate = null;
                }

                if (candidate != null && candidate.ItemID == itemId)
                    return candidate;
            }

            return null;
        }

        private static void AddUnique(List<global::Equipment> results, global::Equipment candidate)
        {
            if (results == null || candidate == null)
                return;

            for (int i = 0; i < results.Count; i++)
            {
                if (ReferenceEquals(results[i], candidate))
                    return;
            }

            results.Add(candidate);
        }
    }
}
