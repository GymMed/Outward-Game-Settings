using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace OutwardGameSettings.Managers
{
    public static class XmlFileStore
    {
        public static bool Save<T>(string filePath, T data) where T : class
        {
            if (string.IsNullOrEmpty(filePath) || data == null)
                return false;

            try
            {
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var serializer = new XmlSerializer(typeof(T));
                var settings = new XmlWriterSettings
                {
                    Indent = true,
                    NewLineOnAttributes = false
                };

                using (var writer = XmlWriter.Create(filePath, settings))
                {
                    serializer.Serialize(writer, data);
                }

                return true;
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"XmlFileStore@Save failed saving '{filePath}': {ex.Message}");
                return false;
            }
        }

        public static T Load<T>(string filePath) where T : class
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return null;

            try
            {
                var serializer = new XmlSerializer(typeof(T));
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    return serializer.Deserialize(fs) as T;
                }
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"XmlFileStore@Load failed loading '{filePath}': {ex.Message}");
                return null;
            }
        }
    }
}
