namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public sealed class CustomSeasonFogTuning
    {
        // Absolute RenderSettings.fogDensity targets (Exponential/Exp2 density space).
        public float DistanceFogDensityAtMin { get; set; } = 0.005f;
        public float DistanceFogDensityAtMax { get; set; } = 0.10f;

        // Linear fog end distance (meters from camera). Used when custom fog mode is Linear.
        public float DistanceFogEndAtMin { get; set; } = 220f;
        public float DistanceFogEndAtMax { get; set; } = 85f;

        // GlobalFog.fogSkybox target (0..1).
        public float SkyboxFogAtMin { get; set; } = 0.30f;
        public float SkyboxFogAtMax { get; set; } = 1.0f;

        // Optional dynamic mapping: makes distance fog respond to Season.FogDensity changes.
        public bool DynamicDistanceFogEnabled { get; set; }
        public float DynamicFogMinDensity { get; set; }
        public float DynamicFogMaxDensity { get; set; } = 1f;

        // TOD sky fog (fills upper screen / sky dome). Driven by same dynamic t when enabled.
        public float SkyFogginessAtMin { get; set; } = -1f;
        public float SkyFogginessAtMax { get; set; } = -1f;

        // Mist color blend (RGB). Helps fog read as mist instead of grey tint.
        public float MistColorR { get; set; } = 0.86f;
        public float MistColorG { get; set; } = 0.88f;
        public float MistColorB { get; set; } = 0.90f;
        public float MistColorBlendAtMin { get; set; } = 0.10f;
        public float MistColorBlendAtMax { get; set; } = 0.75f;
        public float MistMinLuminance { get; set; } = 0.45f;

        // Near-body scattering (Hybrid/Scattering model layer).
        public float NearBodyScatteringDensityAtMin { get; set; } = 0f;
        public float NearBodyScatteringDensityAtMax { get; set; } = 0.12f;

        // Near-body height fog (Hybrid HeightFog mode).
        public float NearBodyHeightFogHeight { get; set; } = 0f;
        public float NearBodyHeightFogDensityAtMin { get; set; } = 0f;
        public float NearBodyHeightFogDensityAtMax { get; set; } = 0.02f;

        // Feature flags (season-specific).
        public bool EnableMistBlur { get; set; }
        public bool EnableSkyFogLock { get; set; }
    }
}
