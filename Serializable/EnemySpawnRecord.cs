using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    [Serializable]
    public class EnemySpawnRecord
    {
        public const int CurrentSaveVersion = 1;

        public int SaveVersion = CurrentSaveVersion;
        public string SpawnedCharacterUID;
        public string SceneName;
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

        // Runtime character state for persistence across scene reloads.
        public float CurrentHealth = -1f;
        public float MaxHealth = -1f;
        public List<EnemySpawnEquipmentEntry> EquippedItems = new List<EnemySpawnEquipmentEntry>();
        public List<int> LearnedSkillItemIds = new List<int>();

        // Restore metadata. Missing in old saves -> defaults.
        public string AIType;
        public float ScaleX = 1f;
        public float ScaleY = 1f;
        public float ScaleZ = 1f;
    }
}
