using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Defense.Interfaces
{
    /// <summary>
    /// Applies character visuals (model/skin/visuals) independently of equipment/Weapon_ID.
    /// Implementations must preserve <see cref="SL_Character.CharacterVisualsData"/>,
    /// <see cref="SL_Character.VisualData"/>, <see cref="SL_Character.Scale"/> and the template;
    /// they must never strip or destroy the original model.
    /// </summary>
    public interface IModelVisualsPolicy
    {
        void ApplyVisuals(SL_Character template, SL_Character.VisualData visualData);
    }
}
