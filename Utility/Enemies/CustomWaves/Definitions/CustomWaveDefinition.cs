using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions
{
    [Serializable]
    public class CustomWaveDefinition
    {
        [XmlAttribute]
        public string Id;

        [XmlAttribute]
        public bool Enabled = true;

        [XmlAttribute]
        public float Weight = 12.5f;

        [XmlAttribute]
        public int MinEnemies = 1;

        [XmlAttribute]
        public int MaxEnemies = 5;

        [XmlAttribute]
        public int MinRadiusSpawn = 20;

        [XmlAttribute]
        public int MaxRadiusSpawn = 40;

        [XmlAttribute]
        public string NotificationMessage = "Custom enemies are ambushing!";

        [XmlAttribute]
        public string EnemyNamePrefix = "Custom Enemy";

        public List<CustomWaveCharacterDefinition> Characters = new List<CustomWaveCharacterDefinition>();

        public bool HasEnabledCharacters()
        {
            if (Characters == null)
                return false;

            for (int i = 0; i < Characters.Count; i++)
            {
                CustomWaveCharacterDefinition character = Characters[i];
                if (character != null && character.Enabled && character.Weight > 0f)
                    return true;
            }

            return false;
        }
    }
}
