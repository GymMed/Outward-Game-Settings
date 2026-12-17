namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class SeasonVisualTransitionState
    {
        public string FromSeasonKey;
        public string ToSeasonKey;
        public double StartGameTimeHours;
        public double DurationGameHours;
        public bool IsActive;

        public float FromBlurIntensity;
        public float FromSkyFogginess;
        public float FromSkyboxFog;
        public float FromDistanceFogDensity;
        public float FromDistanceFogStart;
        public float FromDistanceFogEnd;
    }
}
