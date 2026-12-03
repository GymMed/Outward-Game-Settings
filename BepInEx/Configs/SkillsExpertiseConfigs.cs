using BepInEx;
using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.BepInEx.Configs
{
    public static class SkillsExpertiseConfigs
    {
        public static ConfigEntry<bool> CanLearnSkillsOnKill;
        public static ConfigEntry<float> ChanceToLearnSkillOnKill;
        public static ConfigEntry<bool> IfAllWeaponSkillsKnownLearnRandom;

        public static void Init(BaseUnityPlugin plugin)
        {
            CanLearnSkillsOnKill = plugin.Config.Bind(
                "Character Skills",
                "CanLearnSkillsOnKill",
                true,
                "Can character learn random weapon skills after killing enemy?"
            );

            var skillLearnDescription = new ConfigDescription(
                "Success chance (%) of learning a new weapon skill on enemy kill. Supports decimals, for example 0.5 for 0.5%.",
                new AcceptableValueRange<float>(0f, 100f)
            );

            ChanceToLearnSkillOnKill = plugin.Config.Bind(
                "Character Skills",
                "LearnSkillOnKillChance",
                2f,
                skillLearnDescription
            );

            IfAllWeaponSkillsKnownLearnRandom = plugin.Config.Bind(
                "Character Skills",
                "IfAllWeaponSkillsKnownLearnRandom",
                true,
                "If all specific weapon skills learned next should learn skills of random weapon type instead?"
            );
        }
    }
}
