using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class TodSkyFogBaseline
    {
        public float Fogginess;
    }

    internal static class TodSkyFogBaselineStore
    {
        private static readonly Dictionary<int, TodSkyFogBaseline> Baselines = new Dictionary<int, TodSkyFogBaseline>();

        public static TodSkyFogBaseline GetOrCapture(TOD_Sky sky)
        {
            if (sky == null || sky.Atmosphere == null)
                return null;

            int id = sky.GetInstanceID();
            TodSkyFogBaseline baseline;
            if (Baselines.TryGetValue(id, out baseline))
                return baseline;

            baseline = new TodSkyFogBaseline
            {
                Fogginess = sky.Atmosphere.Fogginess
            };
            Baselines[id] = baseline;
            return baseline;
        }

        public static void Restore(TOD_Sky sky)
        {
            if (sky == null || sky.Atmosphere == null)
                return;
            TodSkyFogBaseline baseline;
            if (!Baselines.TryGetValue(sky.GetInstanceID(), out baseline))
                return;
            sky.Atmosphere.Fogginess = baseline.Fogginess;
        }
    }
}
