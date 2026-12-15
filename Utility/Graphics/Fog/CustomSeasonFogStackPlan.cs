namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public sealed class CustomSeasonFogStackPlan
    {
        public bool UseDistanceFog { get; set; } = true;
        public bool UseGlobalFogSkybox { get; set; } = true;
        public bool UseTodSkyFogginess { get; set; } = true;
        public bool UseTodScattering { get; set; }
        public bool DisableTodScattering { get; set; }
        public float ScatteringDensityCap { get; set; } = 1f;
        public CustomSeasonGlobalFogHeightFogMode HeightFogMode { get; set; } = CustomSeasonGlobalFogHeightFogMode.KeepVanilla;
        public FogNearBodyMode NearBodyMode { get; set; } = FogNearBodyMode.None;
    }
}
