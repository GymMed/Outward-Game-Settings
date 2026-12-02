using OutwardGameSettings.Utility.Enums;
using SideLoader;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Visuals
{
    /// <summary>
    /// Single reusable source for SideLoader <see cref="SL_Character.VisualData"/>.
    /// Every spawned character must have explicit visual data: SideLoader skips SetVisuals when
    /// CharacterVisualsData is null, which leaves the model default or invisible. Troglodytes are
    /// identified by the dedicated -999 skin index, which makes SideLoader pick TrogPlayerPrefab.
    /// </summary>
    public static class HumanVisualsFactory
    {
        public const int TroglodyteSkinIndex = -999;

        public static SL_Character.VisualData CreateRandomHuman()
        {
            var visualData = new SL_Character.VisualData();

            int raceCount = RacesHelper.races.Count;
            if (raceCount <= 0)
                return visualData;

            int randomRace = Random.Range(0, raceCount);
            visualData.SkinIndex = randomRace;

            int randomGender = Random.Range(0, 2);
            Character.Gender gender = (Character.Gender)randomGender;

            if (!RacesHelper.races.TryGetValue((Races)randomRace, out RaceData race))
                return visualData;

            GenderData raceGenderData = race.GetGender(gender);

            visualData.Gender = gender;
            visualData.HairStyleIndex = Random.Range(0, Mathf.Max(1, raceGenderData.TotalHairStyles));
            visualData.HairColorIndex = Random.Range(0, Mathf.Max(1, raceGenderData.TotalHairColors));
            visualData.HeadVariationIndex = Random.Range(0, Mathf.Max(1, raceGenderData.TotalHeadVariations));

            return visualData;
        }

        public static SL_Character.VisualData CreateBasicHuman()
        {
            // Default SideLoader visual data: minimal/basic appearance.
            return new SL_Character.VisualData();
        }

        public static SL_Character.VisualData CreateTroglodyte()
        {
            return new SL_Character.VisualData
            {
                SkinIndex = TroglodyteSkinIndex
            };
        }
    }
}
