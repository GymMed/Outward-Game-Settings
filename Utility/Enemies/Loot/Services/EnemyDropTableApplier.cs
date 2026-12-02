using System;
using System.Collections.Generic;
using System.Linq;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;
using OutwardGameSettings.Utility.Logging;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Loot.Services
{
    public sealed class EnemyDropTableApplier : IEnemyDropTableApplier
    {
        private readonly ISideLoaderDropTableBuilder _builder;

        public EnemyDropTableApplier(ISideLoaderDropTableBuilder builder)
        {
            _builder = builder ?? throw new ArgumentNullException(nameof(builder));
        }

        public void Apply(SL_Character template, IEnemyDropTableDefinition definition, IEnumerable<IDropTableFilter> filters = null)
        {
            try
            {
                if (template == null || definition == null || string.IsNullOrWhiteSpace(definition.UID))
                    return;

                if (!(EnemyLootConfigs.IncludeEnemyDropTables?.Value ?? true))
                    return;

                SL_DropTable table = _builder.Build(definition, filters);
                if (table == null)
                    return;

                RegisterTable(table);
                AssignDropTableUid(template, table.UID);

                template.LootableOnDeath = true;
                template.DropPouchContents = true;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "EnemyDropTableApplier@Apply");
            }
        }

        private static void RegisterTable(SL_DropTable table)
        {
            if (table == null || string.IsNullOrWhiteSpace(table.UID))
                return;

            if (SL_DropTable.s_registeredTables.ContainsKey(table.UID))
                return;

            // SideLoader registers through ApplyTemplate/Internal_ApplyTemplate.
            table.ApplyTemplate();
            if (!SL_DropTable.s_registeredTables.ContainsKey(table.UID))
                SL_DropTable.s_registeredTables[table.UID] = table;
        }

        private static void AssignDropTableUid(SL_Character template, string uid)
        {
            if (template == null || string.IsNullOrWhiteSpace(uid))
                return;

            List<string> uids = template.DropTableUIDs?.Where(u => !string.IsNullOrWhiteSpace(u)).ToList()
                ?? new List<string>();

            if (!uids.Contains(uid, StringComparer.OrdinalIgnoreCase))
                uids.Add(uid);

            template.DropTableUIDs = uids.ToArray();
        }
    }
}
