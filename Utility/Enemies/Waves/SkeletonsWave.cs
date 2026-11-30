using OutwardGameSettings.Managers;
using OutwardGameSettings.Serializable;
using ParadoxNotion.Internal;
using SideLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Waves
{
    public class SkeletonsWave : AnyWeaponWave
    {
        public SkeletonsWave() : base()
        {
            AmbushSounds = GetAmbushSoundsList();
            NotificationMessage = "Skeletons are ambushing!";
            EnemyNamePrefix = "Ambush Skeleton";
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 location, string characterUid = null)
        {
            if(WeaponTypes != null && WeaponTypes.Count > 0)
                return AddEnemy(name, location, WeaponTypes, characterUid);

            var dummy = GetSkeletonTemplate(name, location, characterUid);

            dummy.SpawnRandomSkeleton(characterUid);

            return dummy;
        }

        public override EnemyTemplate AddEnemy(string name, Vector3 position, out int unusedMoney, int equipmentPrice = 0, string characterUid = null)
        {
            unusedMoney = equipmentPrice;

            if(WeaponTypes != null && WeaponTypes.Count > 0)
                return AddEnemy(name, position, WeaponTypes, out unusedMoney, equipmentPrice, characterUid);

            var dummy = GetSkeletonTemplate(name, position, characterUid);

            unusedMoney = dummy.SpawnRandomSkeletonForPrice(equipmentPrice, characterUid);

            return dummy;
        }

        public SkeletonTemplate AddEnemy(string name, Vector3 location, List<Weapon.WeaponType> weaponTypes, out int unusedMoney, int equipmentPrice = 0, string characterUid = null)
        {
            var dummy = GetSkeletonTemplate(name, location, characterUid);

            unusedMoney = dummy.SpawnRandomSkeletonForPrice(weaponTypes, equipmentPrice, characterUid);

            return dummy;
        }

        public EnemyTemplate AddEnemy(string name, Vector3 location, List<Weapon.WeaponType> weaponTypes, string characterUid = null)
        {
            var dummy = GetSkeletonTemplate(name, location, characterUid);

            dummy.SpawnRandomSkeleton(weaponTypes, characterUid);

            return dummy;
        }

        public override EnemyTemplate RespawnFromRecord(EnemySpawnRecord record)
        {
            if (record == null)
                return null;

            var dummy = GetSkeletonTemplate(record.SpawnName, new Vector3(record.PosX, record.PosY, record.PosZ), record.SpawnedCharacterUID);
            dummy.SpawnRestored(record);
            return dummy;
        }

        public SkeletonTemplate GetSkeletonTemplate(string name, Vector3 location, string characterUid = null)
        {
            return new SkeletonTemplate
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
                    Faction = Character.Factions.Mercs,
                }
            };
        }

        public List<GlobalAudioManager.Sounds> GetAmbushSoundsList()
        {
            List<GlobalAudioManager.Sounds> sounds = new List<GlobalAudioManager.Sounds>();
            sounds.Add(GlobalAudioManager.Sounds.CS_AncientDweller_Mermaid_Sing_01);
            sounds.Add(GlobalAudioManager.Sounds.CS_AncientDweller_Mermaid_Sing_02);
            sounds.Add(GlobalAudioManager.Sounds.CS_AncientDweller_Mermaid_Sing_03);
            sounds.Add(GlobalAudioManager.Sounds.CS_AncientDweller_Mermaid_Sing_04);

            return sounds;
        }
    }
}
