using OutwardGameSettings.Utility.Enums;
using SideLoader;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Visuals
{
    /// <summary>
    /// Normalizes and validates <see cref="SL_Character.VisualData"/> so SideLoader/Unity visual
    /// generation never receives out-of-range indices. Invalid or missing visuals fall back to a
    /// generated human visual instead of leaving the character model broken.
    /// </summary>
    public static class VisualDataSanitizer
    {
        public static bool IsTroglodyte(SL_Character.VisualData visualData)
            => visualData != null && visualData.SkinIndex == HumanVisualsFactory.TroglodyteSkinIndex;

        public static SL_Character.VisualData SanitizeOrCreateHuman(SL_Character.VisualData visualData)
        {
            if (visualData == null)
                return HumanVisualsFactory.CreateRandomHuman();

            if (IsTroglodyte(visualData))
                return HumanVisualsFactory.CreateTroglodyte();

            return SanitizeHuman(visualData);
        }

        public static SL_Character.VisualData SanitizeHuman(SL_Character.VisualData visualData)
        {
            if (visualData == null)
                return HumanVisualsFactory.CreateRandomHuman();

            if (!TryResolveRace((Races)visualData.SkinIndex, out Races race, out RaceData raceData))
            {
                if (!TryResolveRace(Races.Auraian, out race, out raceData))
                    return HumanVisualsFactory.CreateRandomHuman();
                visualData.SkinIndex = (int)race;
            }
            else
            {
                visualData.SkinIndex = (int)race;
            }

            Character.Gender gender = visualData.Gender == Character.Gender.Female
                ? Character.Gender.Female
                : Character.Gender.Male;
            visualData.Gender = gender;

            GenderData genderData = raceData.GetGender(gender);
            visualData.HairStyleIndex = ClampIndex(visualData.HairStyleIndex, genderData.TotalHairStyles);
            visualData.HairColorIndex = ClampIndex(visualData.HairColorIndex, genderData.TotalHairColors);
            visualData.HeadVariationIndex = ClampIndex(visualData.HeadVariationIndex, genderData.TotalHeadVariations);

            return visualData;
        }

        private static bool TryResolveRace(Races requestedRace, out Races race, out RaceData raceData)
        {
            if (RacesHelper.races.TryGetValue(requestedRace, out raceData))
            {
                race = requestedRace;
                return true;
            }

            foreach (var pair in RacesHelper.races)
            {
                race = pair.Key;
                raceData = pair.Value;
                return true;
            }

            race = Races.Auraian;
            raceData = default;
            return false;
        }

        private static int ClampIndex(int value, int total)
        {
            if (total <= 0)
                return 0;

            if (value < 0)
                return 0;

            int max = total - 1;
            if (value > max)
                return max;

            return value;
        }
    }
}
