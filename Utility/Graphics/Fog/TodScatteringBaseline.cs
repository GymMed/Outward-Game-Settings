namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public sealed class TodScatteringBaseline
    {
        public float GlobalDensity { get; set; }
        public float HeightFalloff { get; set; }
        public float StartDistance { get; set; }
        public float ZeroLevel { get; set; }
        public TOD_ImageEffect.ResolutionType Resolution { get; set; }
        public int BlurIterations { get; set; }
        public float BlurRadius { get; set; }
        public float MaxRadius { get; set; }
        public bool Enabled { get; set; }
    }
}
