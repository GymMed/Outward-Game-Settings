using System;
using System.Collections.Generic;
using OutwardGameSettings.Utility.Enemies.Defense.Stats;

namespace OutwardGameSettings.Serializable
{
    /// <summary>
    /// A single persisted spawned enemy. Document-level schema version lives on
    /// <see cref="EnemySpawnSaveData.SaveVersion"/>; scene name is not stored here — it is
    /// the name of the containing scene directory/file and is passed around at runtime.
    /// </summary>
    [Serializable]
    public class EnemySpawnRecord
    {
        public string SpawnedCharacterUID;
        public string WaveType;
        public string SpawnName;
        public float PosX;
        public float PosY;
        public float PosZ;
        public int EquipmentPrice;
        public bool ScaleByPartyWealth;
        public float RotX;
        public float RotY;
        public float RotZ;
        public float RotW = 1f;
        public bool IsDead;
        public long DeadRecordedAtUnix;

        // Runtime character state for persistence across scene reloads.
        public float CurrentHealth = -1f;
        public float MaxHealth = -1f;
        public List<EnemySpawnEquipmentEntry> EquippedItems = new List<EnemySpawnEquipmentEntry>();
        public List<int> LearnedSkillItemIds = new List<int>();
        public List<EnemySpawnPouchItem> PouchItems = new List<EnemySpawnPouchItem>();

        // Restore metadata. Missing in old saves -> defaults.
        public string AIType;

        // Custom SL_Character wave metadata (optional).
        public string CustomWaveId;
        public string CustomDefId;
        public string SourceTemplateUid;

        /// <summary>Defensive stats assigned to this enemy; restored via shared applier.</summary>
        public EnemyDefensiveStats DefensiveStats = new EnemyDefensiveStats();

        /// <summary>Model visuals assigned at spawn. Null for legacy records; restore falls back to template visuals.</summary>
        public EnemySpawnVisualState Visuals;

        public float ScaleX = 1f;
        public float ScaleY = 1f;
        public float ScaleZ = 1f;
    }
}
