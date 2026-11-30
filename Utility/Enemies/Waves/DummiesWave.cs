using OutwardGameSettings.Serializable;
using SideLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Waves
{
    internal class DummiesWave : EnemiesWave
    {
        public DummiesWave() : base()
        {
            AmbushSounds = GetAmbushSoundsList();
            NotificationMessage = "Dummies are ambushing!";
            EnemyNamePrefix = "Ambush Dummy";
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 location, out int unusedMoney, int equipmentPrice = 0, string characterUid = null)
        {
            unusedMoney = equipmentPrice;
            return AddEnemy(name, location, characterUid);
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 location, string characterUid = null)
        {
            var dummy = GetDummyTemplate(name, location, characterUid);

            dummy.SpawnOrReset(characterUid);

            return dummy;
        }

        public override EnemyTemplate RespawnFromRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return null;

            var dummy = GetDummyTemplate(record.SpawnName, new Vector3(record.PosX, record.PosY, record.PosZ), record.SpawnedCharacterUID);
            dummy.SpawnRestored(record);
            return dummy;
        }

        public EnemyTemplate GetDummyTemplate(string name, Vector3 location, string characterUid = null)
        {

            return new EnemyTemplate
            {
                Name = name,
                AddCombatAI = true,
                SpawnPosition = location,
                Template = new SL_Character()
                {
                    Name = name,
                    UID = characterUid ?? UID.Generate().Value,
                    Faction = Character.Factions.Bandits,
                    Weapon_ID = 2000010,
                }
            };
        }

        public List<GlobalAudioManager.Sounds> GetAmbushSoundsList()
        {
            List<GlobalAudioManager.Sounds> sounds = new List<GlobalAudioManager.Sounds>();
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling1);
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling2);
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling3);
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling4);
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling5);
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling6);
            sounds.Add(GlobalAudioManager.Sounds.CS_Human_Yelling7);

            return sounds;
        }
    }
}
