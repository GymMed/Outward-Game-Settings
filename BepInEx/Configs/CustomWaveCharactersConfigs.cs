using BepInEx;
using BepInEx.Configuration;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class CustomWaveCharactersConfigs
    {
        public static ConfigEntry<bool> EnableCustomSlCharacterWave;
        public static ConfigEntry<bool> AutoImportFromOgsSideLoaderCharacters;
        public static ConfigEntry<string> ManifestFileName;

        public static void Init(BaseUnityPlugin plugin)
        {
            EnableCustomSlCharacterWave = plugin.Config.Bind(
                "CustomWaveCharacters",
                "EnableCustomSlCharacterWave",
                true,
                "Enable the Custom SL Characters wave. When enabled, OGS can spawn custom SL_Character templates you added."
            );

            AutoImportFromOgsSideLoaderCharacters = plugin.Config.Bind(
                "CustomWaveCharacters",
                "AutoImportFromOgsSideLoaderCharacters",
                true,
                "Automatically use SL_Character XML files placed in this mod's SideLoader/Characters folder for the custom wave."
            );

            ManifestFileName = plugin.Config.Bind(
                "CustomWaveCharacters",
                "ManifestFileName",
                "CustomWaveCharacters.xml",
                "File name of the custom wave character manifest in BepInEx/config/OutwardGameSettings/. Use this file to add SL pack character UIDs and custom settings."
            );
        }
    }
}
