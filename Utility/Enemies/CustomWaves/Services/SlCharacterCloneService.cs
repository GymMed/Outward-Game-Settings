using System;
using System.IO;
using System.Xml.Serialization;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.CustomWaves.Services
{
    public static class SlCharacterCloneService
    {
        /// <summary>
        /// Deep-clones an SL_Character (including derived SL_Character classes) by XML round-trip.
        /// This preserves derived data without compile-time dependency on expansion packs.
        /// </summary>
        public static SL_Character Clone(SL_Character source)
        {
            if (source == null)
                return null;

            Type type = source.GetType();
            XmlSerializer serializer = Serializer.GetXmlSerializer(type);

            using (MemoryStream memoryStream = new MemoryStream())
            {
                serializer.Serialize(memoryStream, source);
                memoryStream.Position = 0;
                object clone = serializer.Deserialize(memoryStream);
                return clone as SL_Character;
            }
        }
    }
}
