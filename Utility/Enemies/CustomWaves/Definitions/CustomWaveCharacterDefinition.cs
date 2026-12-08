using System;
using System.Xml.Serialization;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions
{
    [Serializable]
    public class CustomWaveCharacterDefinition
    {
        [XmlAttribute]
        public string Id;

        [XmlAttribute]
        public bool Enabled = true;

        [XmlAttribute]
        public float Weight = 1f;

        [XmlAttribute]
        public CustomWaveCharacterSourceType SourceType = CustomWaveCharacterSourceType.RegisteredUid;

        /// <summary>SL_Character UID from an SL pack (OGS or another mod/SEP). Used when SourceType=RegisteredUid.</summary>
        public string SourceUid;

        /// <summary>SL_Character XML file path. Used when SourceType=File. Relative paths are resolved from this mod's SideLoader/Characters folder.</summary>
        public string SourceFile;

        /// <summary>Optional display name for logs/spawn naming.</summary>
        public string Name;
    }
}
