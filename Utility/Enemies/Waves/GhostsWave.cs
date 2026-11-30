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
    public class GhostsWave : EnemiesWave
    {
        public GhostsWave() : base()
        {
            AmbushSounds = GetAmbushSoundsList();
            NotificationMessage = "Ghosts are ambushing!";
            EnemyNamePrefix = "Ambush Ghost";
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 location, out int unusedMoney, int equipmentPrice = 0, string characterUid = null)
        {
            unusedMoney = equipmentPrice;
            return AddEnemy(name, location, characterUid);
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 location, string characterUid = null)
        {
            var dummy = GetGhostTemplate(name, location, characterUid);

            dummy.SpawGhost(characterUid);

            return dummy;
        }

        public override EnemyTemplate RespawnFromRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return null;

            var dummy = GetGhostTemplate(record.SpawnName, new Vector3(record.PosX, record.PosY, record.PosZ), record.SpawnedCharacterUID);
            dummy.SpawnRestored(record);
            return dummy;
        }

        public GhostTemplate GetGhostTemplate(string name, Vector3 location, string characterUid = null)
        {
            return new GhostTemplate 
            {
                Name = name,
                AddCombatAI = true,
                CanDodge = true,
                CanBlock = true,
                SpawnPosition = location,
                Template = new SL_Character()
                {
                    Name = name,
                    UID = characterUid ?? UID.Generate().Value,
                    Faction = Character.Factions.CorruptionSpirit,
                }
            };
        }

        public List<GlobalAudioManager.Sounds> GetAmbushSoundsList()
        {
            List<GlobalAudioManager.Sounds> sounds = new List<GlobalAudioManager.Sounds>();
            sounds.Add(GlobalAudioManager.Sounds.CS_Kruger_Roar);
            sounds.Add(GlobalAudioManager.Sounds.CS_Kruger_RoarLong);
            sounds.Add(GlobalAudioManager.Sounds.CS_Kruger_Death);

            return sounds;
        }
    }
}
