using OutwardGameSettings.Utility.Enemies.Defense.Interfaces;
using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Defense.Application
{
    /// <summary>
    /// Default <see cref="IModelVisualsPolicy"/>. Assigns <see cref="SL_Character.VisualData"/>
    /// to <see cref="SL_Character.CharacterVisualsData"/> without touching equipment or model
    /// hierarchy. Does not strip or destroy the original model.
    /// </summary>
    public sealed class ModelVisualsPolicy : IModelVisualsPolicy
    {
        public static readonly IModelVisualsPolicy Instance = new ModelVisualsPolicy();

        public void ApplyVisuals(SL_Character template, SL_Character.VisualData visualData)
        {
            if (template == null)
                return;

            if (visualData != null)
                template.CharacterVisualsData = visualData;
        }
    }
}
