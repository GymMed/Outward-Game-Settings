using System;
using System.Collections.Generic;
using System.Linq;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Enemies.Loot.Models;
using SideLoader;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Loot.Services
{
    public sealed class SideLoaderDropTableBuilder : ISideLoaderDropTableBuilder
    {
        private const int ChanceScale = 100;

        public SL_DropTable Build(IEnemyDropTableDefinition definition, IEnumerable<IDropTableFilter> filters = null)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.UID))
                return null;

            IEnumerable<IEnemyDropGroup> groups = definition.Groups ?? Enumerable.Empty<IEnemyDropGroup>();
            if (filters != null)
            {
                foreach (IDropTableFilter filter in filters)
                {
                    if (filter != null)
                        groups = filter.Apply(groups);
                }
            }

            List<IEnemyDropGroup> filteredGroups = groups.Where(g => g != null && g.Items != null && g.Items.Count > 0).ToList();
            if (filteredGroups.Count == 0)
                return null;

            SL_DropTable table = new SL_DropTable
            {
                UID = definition.UID,
                GuaranteedDrops = new List<SL_ItemDrop>(),
                RandomTables = new List<SL_RandomDropGenerator>()
            };

            foreach (IEnemyDropGroup group in filteredGroups)
            {
                switch (group.Mode)
                {
                    case EnemyDropGroupMode.GuaranteedAll:
                        AddGuaranteedAll(table, group);
                        break;
                    case EnemyDropGroupMode.PickOneGuaranteed:
                        AddPickOne(table, group);
                        break;
                    case EnemyDropGroupMode.RandomChance:
                        AddRandomChance(table, group);
                        break;
                }
            }

            if ((table.GuaranteedDrops == null || table.GuaranteedDrops.Count == 0)
                && (table.RandomTables == null || table.RandomTables.Count == 0))
            {
                return null;
            }

            return table;
        }

        private static void AddGuaranteedAll(SL_DropTable table, IEnemyDropGroup group)
        {
            foreach (IEnemyDropItem item in group.Items)
            {
                if (!IsValidItem(item))
                    continue;

                table.GuaranteedDrops.Add(CreateDrop(item));
            }
        }

        private static void AddPickOne(SL_DropTable table, IEnemyDropGroup group)
        {
            List<IEnemyDropItem> validItems = group.Items.Where(IsValidItem).ToList();
            if (validItems.Count == 0)
                return;

            var generator = new SL_RandomDropGenerator
            {
                MinNumberOfDrops = 1,
                MaxNumberOfDrops = 1,
                NoDrop_DiceValue = ScaleWeight(group.NoDropWeight),
                Drops = new List<SL_ItemDropChance>()
            };

            bool hasExplicitWeights = validItems.Any(i => i.Chance > 0f);
            foreach (IEnemyDropItem item in validItems)
            {
                float weight = hasExplicitWeights ? (item.Chance > 0f ? item.Chance : 0f) : 1f;
                int dice = ScaleWeight(weight);
                if (dice <= 0)
                    continue;

                generator.Drops.Add(CreateDropChance(item, dice));
            }

            if (generator.Drops.Count > 0)
                table.RandomTables.Add(generator);
        }

        private static void AddRandomChance(SL_DropTable table, IEnemyDropGroup group)
        {
            List<IEnemyDropItem> validItems = group.Items.Where(IsValidItem).ToList();
            if (validItems.Count == 0)
                return;

            var generator = new SL_RandomDropGenerator
            {
                MinNumberOfDrops = Mathf.Max(0, group.MinRolls),
                MaxNumberOfDrops = Mathf.Max(group.MinRolls, group.MaxRolls),
                NoDrop_DiceValue = ScaleWeight(group.NoDropWeight),
                Drops = new List<SL_ItemDropChance>()
            };

            foreach (IEnemyDropItem item in validItems)
            {
                float weight = item.Chance > 0f ? item.Chance : 0f;
                int dice = ScaleWeight(weight);
                if (dice <= 0)
                    continue;

                generator.Drops.Add(CreateDropChance(item, dice));
            }

            if (generator.Drops.Count > 0)
                table.RandomTables.Add(generator);
        }

        private static SL_ItemDrop CreateDrop(IEnemyDropItem item)
        {
            return new SL_ItemDrop
            {
                DroppedItemID = item.ItemId,
                MinQty = item.MinQty,
                MaxQty = item.MaxQty
            };
        }

        private static SL_ItemDropChance CreateDropChance(IEnemyDropItem item, int diceValue)
        {
            return new SL_ItemDropChance
            {
                DroppedItemID = item.ItemId,
                MinQty = item.MinQty,
                MaxQty = item.MaxQty,
                DiceValue = Mathf.Max(1, diceValue)
            };
        }

        private static bool IsValidItem(IEnemyDropItem item)
        {
            return item != null && item.ItemId > 0 && item.MaxQty > 0;
        }

        private static int ScaleWeight(float weight)
        {
            if (weight <= 0f)
                return 0;

            int scaled = Mathf.RoundToInt(weight * ChanceScale);
            return scaled > 0 ? scaled : 1;
        }
    }
}
