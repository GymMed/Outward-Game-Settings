using System;
using System.Collections.Generic;

namespace OutwardGameSettings.Serializable
{
    [Serializable]
    public class EnemySpawnRecord
    {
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
        public float BurntHealth;
        public List<EnemySpawnEquipmentEntry> EquippedItems = new List<EnemySpawnEquipmentEntry>();
        public List<int> LearnedSkillItemIds = new List<int>();
    }
}
