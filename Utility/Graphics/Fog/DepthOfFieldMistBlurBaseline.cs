namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class DepthOfFieldMistBlurBaseline
    {
        public bool Captured;
        public bool Enabled;
        public bool EnabledOverride;
        public float FocusDistance;
        public bool FocusDistanceOverride;
        public float Aperture;
        public bool ApertureOverride;
        public float FocalLength;
        public bool FocalLengthOverride;
        public int KernelSize; // enum int value
        public bool KernelSizeOverride;
        public bool Active;
    }
}
