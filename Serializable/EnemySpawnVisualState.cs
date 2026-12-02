using System;
using OutwardGameSettings.Utility.Enemies.Visuals;
using SideLoader;

namespace OutwardGameSettings.Serializable
{
    /// <summary>
    /// Persisted model visuals for a spawned enemy. Stored at spawn and re-applied on restore so
    /// restoring never regenerates random visuals and never leaves CharacterVisualsData null.
    /// The troglodyte skin index (-999) is preserved because SideLoader uses it to select the
    /// troglodyte prefab.
    /// </summary>
    [Serializable]
    public sealed class EnemySpawnVisualState
    {
        public int Gender;
        public int HairStyleIndex;
        public int HairColorIndex;
        public int HeadVariationIndex;
        public int SkinIndex;

        public static EnemySpawnVisualState From(SL_Character.VisualData visualData)
        {
            if (visualData == null)
                return null;

            SL_Character.VisualData sanitized = VisualDataSanitizer.SanitizeOrCreateHuman(CloneVisualData(visualData));
            return new EnemySpawnVisualState
            {
                Gender = (int)sanitized.Gender,
                HairStyleIndex = sanitized.HairStyleIndex,
                HairColorIndex = sanitized.HairColorIndex,
                HeadVariationIndex = sanitized.HeadVariationIndex,
                SkinIndex = sanitized.SkinIndex
            };
        }

        public SL_Character.VisualData ToSideLoaderVisualData()
        {
            SL_Character.VisualData visualData = new SL_Character.VisualData
            {
                Gender = (Character.Gender)Gender,
                HairStyleIndex = HairStyleIndex,
                HairColorIndex = HairColorIndex,
                HeadVariationIndex = HeadVariationIndex,
                SkinIndex = SkinIndex
            };

            return VisualDataSanitizer.SanitizeOrCreateHuman(visualData);
        }

        public EnemySpawnVisualState Clone()
        {
            return new EnemySpawnVisualState
            {
                Gender = Gender,
                HairStyleIndex = HairStyleIndex,
                HairColorIndex = HairColorIndex,
                HeadVariationIndex = HeadVariationIndex,
                SkinIndex = SkinIndex
            };
        }

        private static SL_Character.VisualData CloneVisualData(SL_Character.VisualData visualData)
        {
            return new SL_Character.VisualData
            {
                Gender = visualData.Gender,
                HairStyleIndex = visualData.HairStyleIndex,
                HairColorIndex = visualData.HairColorIndex,
                HeadVariationIndex = visualData.HeadVariationIndex,
                SkinIndex = visualData.SkinIndex
            };
        }
    }
}
