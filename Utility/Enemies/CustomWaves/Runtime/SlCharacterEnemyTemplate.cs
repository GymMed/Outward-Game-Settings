using System;
using OutwardGameSettings.Managers;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Runtime
{
    /// <summary>
    /// Generic template for user-provided SL_Character (including derived classes from other mods/SEP).
    /// Preserves source template behavior/AI as much as possible and adds OGS spawn/persistence hooks.
    /// </summary>
    public class SlCharacterEnemyTemplate : EnemyTemplate
    {
        public CustomWaveDefinition SourceWaveDefinition { get; set; }
        public CustomWaveCharacterDefinition SourceCharacterDefinition { get; set; }
        public string SourceTemplateUid { get; set; }

        public override void SpawnOrReset(string characterUid = null, bool isRestoreSpawn = false)
        {
            IsRestoreSpawn = isRestoreSpawn;

            if (Template == null)
            {
                OutwardGameSettings.LogMessage("SlCharacterEnemyTemplate@SpawnOrReset null template!");
                return;
            }

            try
            {
                Template.Unregister();

                // Unique IDs prevent collisions when the same source template is spawned multiple times.
                string spawnUid = characterUid ?? UID.Generate().Value;
                Template.UID = spawnUid;
                Name = Template.Name;
                SourceTemplateUid = SourceTemplateUid ?? string.Empty;

                Template.SceneToSpawn = string.Empty;
                Template.SaveType = CharSaveType.Scene;

                Template.LootableOnDeath = true;
                if (!Template.DropPouchContents && !Template.DropWeapons && (Template.DropTableUIDs == null || Template.DropTableUIDs.Length == 0))
                    Template.DropPouchContents = true;

                EnsureTemplateVisualsSafe();

                bool restoreSpawn = IsRestoreSpawn;
                Template.OnSpawn += (spawningCharacter, _) =>
                {
                    OnCharacterSpawned(spawningCharacter, restoreSpawn);
                };

                if (CharacterExists)
                {
                    CustomCharacters.DestroyCharacterRPC(Character);
                    Template.Unregister();
                }

                SL.Log("SlCharacterEnemyTemplate@SpawnOrReset Spawning custom clone, AI: " + (Template.AI?.ToString() ?? "null") + " sourceUid=" + SourceTemplateUid);

                Template.ApplyTemplate();
                Character = Template.Spawn(SpawnPosition, spawnUid);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "SlCharacterEnemyTemplate@SpawnOrReset");
            }
            finally
            {
                IsRestoreSpawn = false;
            }
        }

        protected override void ApplyDropTables()
        {
            // Preserve source template drop tables.
        }

        protected override void ApplyWeaponDropPolicy()
        {
            // Preserve source template weapon drop setting.
        }

        public override void ApplyCharacterVisuals()
        {
            EnsureTemplateVisualsSafe();
        }

        public override void ApplyRandomCharacterScale()
        {
            // Preserve source template scale.
        }

        public override void ApplyEquipment(int forPriceAmount = 0)
        {
            // Preserve source template equipment.
        }

        public override void ApplyStats()
        {
            // Preserve source template stats.
        }

        public override void AddTypeNeeds()
        {
            // Custom templates define their own equipment/needs.
        }

        public override System.Collections.IEnumerator AddSkills(bool isRestoreSpawn = false)
        {
            // Preserve source template / SEP AI wiring. Runtime learned skills are restored by persistence service.
            yield break;
        }

        protected override void OnCharacterSpawned(Character character, bool isRestoreSpawn)
        {
            // Persistence registration is handled by the wave after spawn.
        }

        private void EnsureTemplateVisualsSafe()
        {
            if (Template == null)
                return;

            if (Template.CharacterVisualsData != null)
            {
                VisualData = Template.CharacterVisualsData;
                return;
            }

            if (VisualData != null)
                Template.CharacterVisualsData = VisualData;
        }
    }
}
