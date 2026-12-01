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

            int randomRace = Random.Range(0, RacesHelper.races.Count);
            visualData.SkinIndex = randomRace;

            int randomGender = Random.Range(0, 2);
            Character.Gender gender = (Character.Gender)randomGender;

            RacesHelper.races.TryGetValue((Races)randomRace, out RaceData race);
            GenderData raceGenderData = race.GetGender(gender);

            visualData.Gender = gender;
            visualData.HairStyleIndex = Random.Range(0, raceGenderData.TotalHairStyles);
            visualData.HairColorIndex = Random.Range(0, raceGenderData.TotalHairColors);
            visualData.HeadVariationIndex = Random.Range(0, raceGenderData.TotalHeadVariations);

            return visualData;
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
