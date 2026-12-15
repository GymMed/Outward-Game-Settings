using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public static class TodScatteringBaselineStore
    {
        private static readonly Dictionary<int, TodScatteringBaseline> Baselines = new Dictionary<int, TodScatteringBaseline>();

        public static TodScatteringBaseline GetOrCapture(TOD_Scattering scattering)
        {
            if (scattering == null)
                return null;

            int id = scattering.GetInstanceID();
            TodScatteringBaseline baseline;
            if (Baselines.TryGetValue(id, out baseline))
                return baseline;

            baseline = new TodScatteringBaseline
            {
                GlobalDensity = scattering.GlobalDensity,
                HeightFalloff = scattering.HeightFalloff,
                StartDistance = scattering.StartDistance,
                ZeroLevel = scattering.ZeroLevel,
                Resolution = scattering.Resolution,
                BlurIterations = scattering.BlurIterations,
                BlurRadius = scattering.BlurRadius,
                MaxRadius = scattering.MaxRadius,
                Enabled = scattering.enabled
            };

            Baselines[id] = baseline;
            return baseline;
        }
    }
}
