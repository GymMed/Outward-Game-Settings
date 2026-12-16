using System.Collections.Generic;


namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class GlobalFogBaseline
    {
        public bool DistanceFog;
        public bool UseRadialDistance;
        public bool HeightFog;
        public float Height;
        public float HeightDensity;
        public float StartDistance;
        public bool ExcludeFarPixels;
        public float FogSkybox;
        public bool HasFogSkybox;
    }
}
