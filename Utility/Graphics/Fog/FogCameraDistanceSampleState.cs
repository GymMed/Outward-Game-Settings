namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class FogCameraDistanceSampleState
    {
        public float Smoothed;
        public float LastRaw;
        public float LastTime;
        public bool HasValue;
    }
}
