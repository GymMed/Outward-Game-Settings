using OutwardGameSettings.Utility.Seasons;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public sealed class FogApplyContext
    {
        public Season ReportedSeason { get; set; }
        public Season EffectiveSeason { get; set; }
        public SeasonIdentityContext Identity { get; set; }
        public FogQualityProfile Profile { get; set; }
        public CustomSeasonFogTuning CustomTuning { get; set; }
        public CustomSeasonFogModel Model { get; set; }
        public CustomSeasonFogStackPlan Plan { get; set; }
        public float DynamicT { get; set; }
        public bool IsCustomSeason { get; set; }
        public bool IsInScope { get; set; }

        // Resolved visual state (computed once per context build).
        public bool HasResolvedVisualState { get; set; }
        public Color MistColor { get; set; } = new Color(0.86f, 0.88f, 0.90f, 0f);
        public float DistanceFogDensity { get; set; }
        public float DistanceFogStart { get; set; }
        public float DistanceFogEnd { get; set; }
        public bool UseLinearDistanceFog { get; set; }
        public float SkyboxFog { get; set; }
        public float SkyFogginess { get; set; }
        public float BlurIntensity { get; set; }
        public float BlurT { get; set; }
        public float BlurFocusDistance { get; set; } = 12f;
        public float CameraToCharacterDistance { get; set; }
        public bool HasCameraToCharacterDistance { get; set; }
        public bool DenseMistDisablesScattering { get; set; }

        // Near-body mist layer (Hybrid/Scattering). Independent from far distance/skybox occlusion.
        public float NearBodyScatteringDensity { get; set; }
        public bool NearBodyUsesHeightFog { get; set; }
        public bool NearBodyUsesScattering { get; set; }
        public float NearBodyHeightFogHeight { get; set; }
        public float NearBodyHeightFogDensity { get; set; }

        // Sky occlusion ownership.
        public bool SkyFogLocked { get; set; }
        public float SkyOcclusionFloor { get; set; }
    }
}
