namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public sealed class FogQualityProfile
    {
        public float DistanceFogDensityMultiplier { get; set; }
        public float VanillaBaseScatteringDensity { get; set; }
        public float ScatteringDensityMultiplier { get; set; }
        public float CustomSeasonScatteringDensityMultiplier { get; set; }
        public float ScatteringHeightFalloff { get; set; }
        public float ScatteringStartDistance { get; set; }
        public float ScatteringZeroLevel { get; set; }
        public TOD_ImageEffect.ResolutionType ScatteringResolution { get; set; }
        public int ScatteringBlurIterations { get; set; }
        public float ScatteringBlurRadius { get; set; }
        public float ScatteringMaxRadius { get; set; }
    }
}
