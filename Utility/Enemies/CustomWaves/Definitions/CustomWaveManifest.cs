using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Definitions
{
    [Serializable]
    [XmlRoot("CustomWaveManifest")]
    public class CustomWaveManifest
    {
        public List<CustomWaveDefinition> Waves = new List<CustomWaveDefinition>();
    }
}
