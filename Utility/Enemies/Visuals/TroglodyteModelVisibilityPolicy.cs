using OutwardGameSettings.Utility.Enums;
using OutwardGameSettings.Utility.Logging;

namespace OutwardGameSettings.Utility.Enemies.Visuals
{
    /// <summary>
    /// Applies troglodyte base model visibility rules. Simple troglodytes must keep their base model enabled.
    /// Non-simple troglodytes use runtime model state; this policy avoids forcing Simple model off.
    /// </summary>
    public static class TroglodyteModelVisibilityPolicy
    {
        public static void Apply(Character character, TroglodyteTypes type)
        {
            try
            {
                if (character == null)
                    return;

                // Simple trog should keep the base trog model enabled.
                if (type == TroglodyteTypes.Simple)
                {
                    TroglodyteModelVisualHelper.TrySetModelEnabled(character, true);
                    return;
                }

                bool shouldHideBaseModel = TroglodyteModelVisualHelper.HasEquippedTroglodyteArmor(character);
                TroglodyteModelVisualHelper.TrySetModelEnabled(character, !shouldHideBaseModel);
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "TroglodyteModelVisibilityPolicy@Apply");
            }
        }
    }
}