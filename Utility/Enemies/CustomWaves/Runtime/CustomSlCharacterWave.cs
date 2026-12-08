using System;
using System.Collections.Generic;
using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Serializable;
using OutwardGameSettings.Utility.Enemies;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions;
using OutwardGameSettings.Utility.Enemies.CustomWaves.Services;
using OutwardGameSettings.Utility.Enemies.Waves;
using OutwardGameSettings.Utility.Logging;
using SideLoader;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Runtime
{
    public class CustomSlCharacterWave : EnemiesWave
    {
        private readonly CustomWaveDefinition _definition;
        private readonly CustomWaveCatalog _catalog;

        public CustomSlCharacterWave(CustomWaveDefinition definition, CustomWaveCatalog catalog)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

            NotificationMessage = _definition.NotificationMessage;
            EnemyNamePrefix = _definition.EnemyNamePrefix;
            MinEnemies = _definition.MinEnemies;
            MaxEnemies = _definition.MaxEnemies;
            MinRadiusSpawn = _definition.MinRadiusSpawn;
            MaxRadiusSpawn = _definition.MaxRadiusSpawn;
            AmbushSounds = new List<GlobalAudioManager.Sounds>
            {
                GlobalAudioManager.Sounds.CS_Human_Yelling1,
                GlobalAudioManager.Sounds.CS_Human_Yelling2,
                GlobalAudioManager.Sounds.CS_Human_Yelling3,
                GlobalAudioManager.Sounds.CS_Human_Yelling4
            };
        }

        public CustomWaveDefinition Definition => _definition;
        public override string WaveId => CustomWaveCatalog.BuildWaveId(_definition.Id);

        public override float SelectionWeight => _definition?.Weight ?? 0f;

        public override bool CanSpawnRandomly
        {
            get
            {
                if (!(CustomWaveCharactersConfigs.EnableCustomSlCharacterWave?.Value ?? true))
                    return false;

                return _definition != null && _definition.Enabled && _definition.HasEnabledCharacters();
            }
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 position, out int unusedMoney, int equipmentPrice = 0, string characterUid = null)
        {
            unusedMoney = equipmentPrice;
            return SpawnCustomEnemy(name, position, characterUid, null);
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 position, string characterUid = null)
        {
            return SpawnCustomEnemy(name, position, characterUid, null);
        }

        public override EnemyTemplate RespawnFromRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return null;

            Vector3 position = new Vector3(record.PosX, record.PosY, record.PosZ);
            EnemyTemplate template = SpawnCustomEnemy(record.SpawnName, position, record.SpawnedCharacterUID, record.CustomDefId);
            if (template == null)
                return null;

            template.SpawnRestored(record);
            return template;
        }

        protected override EnemyTemplate CreateTemplate(string name, Vector3 position, string characterUid)
        {
            return CreateTemplateInternal(name, position, characterUid, null);
        }

        private EnemyTemplate SpawnCustomEnemy(string name, Vector3 position, string characterUid, string forcedCharacterDefinitionId)
        {
            EnemyTemplate template = CreateTemplateInternal(name, position, characterUid, forcedCharacterDefinitionId);
            if (template == null)
                return null;

            template.SpawnOrReset(characterUid);
            if (template.Character == null)
                return null;

            return template;
        }

        private EnemyTemplate CreateTemplateInternal(string name, Vector3 position, string characterUid, string forcedCharacterDefinitionId)
        {
            try
            {
                CustomWaveCharacterDefinition characterDefinition = ResolveCharacterDefinition(forcedCharacterDefinitionId);
                if (characterDefinition == null)
                {
                    LogService.LogWarning($"CustomSlCharacterWave@CreateTemplateInternal no character definition available for wave '{_definition?.Id}'.");
                    return null;
                }

                if (!_catalog.PrototypeResolver.TryResolve(characterDefinition, out SL_Character prototype, out string error) || prototype == null)
                {
                    LogService.LogWarning($"CustomSlCharacterWave@CreateTemplateInternal could not resolve wave='{_definition?.Id}' character='{characterDefinition.Id}': {error}");
                    return null;
                }

                string sourceTemplateUid = !string.IsNullOrWhiteSpace(characterDefinition.SourceUid)
                    ? characterDefinition.SourceUid.Trim()
                    : (prototype.UID ?? string.Empty);

                string resolvedName = !string.IsNullOrWhiteSpace(name)
                    ? name
                    : (!string.IsNullOrWhiteSpace(prototype.Name) ? prototype.Name : characterDefinition.Name ?? _definition.EnemyNamePrefix ?? "Custom Enemy");

                string spawnUid = characterUid ?? UID.Generate().Value;
                prototype.UID = spawnUid;
                prototype.Name = resolvedName;

                SlCharacterEnemyTemplate enemy = new SlCharacterEnemyTemplate
                {
                    Name = resolvedName,
                    SpawnPosition = position,
                    Template = prototype,
                    AddCombatAI = false, // preserve template/derived AI
                    CanBlock = true,
                    CanDodge = true,
                    SourceWaveDefinition = _definition,
                    SourceCharacterDefinition = characterDefinition,
                    SourceTemplateUid = sourceTemplateUid
                };

                return enemy;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "CustomSlCharacterWave@CreateTemplateInternal");
                return null;
            }
        }

        private CustomWaveCharacterDefinition ResolveCharacterDefinition(string forcedCharacterDefinitionId)
        {
            if (_definition?.Characters == null || _definition.Characters.Count == 0)
                return null;

            if (!string.IsNullOrWhiteSpace(forcedCharacterDefinitionId))
            {
                for (int i = 0; i < _definition.Characters.Count; i++)
                {
                    CustomWaveCharacterDefinition characterDefinition = _definition.Characters[i];
                    if (characterDefinition != null && string.Equals(characterDefinition.Id, forcedCharacterDefinitionId, StringComparison.OrdinalIgnoreCase))
                        return characterDefinition;
                }
            }

            return PickWeightedCharacter();
        }

        private CustomWaveCharacterDefinition PickWeightedCharacter()
        {
            List<CustomWaveCharacterDefinition> candidates = new List<CustomWaveCharacterDefinition>();
            float totalWeight = 0f;

            for (int i = 0; i < _definition.Characters.Count; i++)
            {
                CustomWaveCharacterDefinition characterDefinition = _definition.Characters[i];
                if (characterDefinition == null || !characterDefinition.Enabled || characterDefinition.Weight <= 0f)
                    continue;

                candidates.Add(characterDefinition);
                totalWeight += characterDefinition.Weight;
            }

            if (candidates.Count == 0)
                return null;

            if (totalWeight <= 0f)
                return candidates[UnityEngine.Random.Range(0, candidates.Count)];

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                CustomWaveCharacterDefinition candidate = candidates[i];
                cumulative += Mathf.Max(0f, candidate.Weight);
                if (roll <= cumulative)
                    return candidate;
            }

            return candidates[candidates.Count - 1];
        }
    }
}
