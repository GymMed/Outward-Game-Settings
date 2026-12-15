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

    internal static class GlobalFogBaselineStore
    {
        private static readonly Dictionary<int, GlobalFogBaseline> Baselines = new Dictionary<int, GlobalFogBaseline>();

        public static GlobalFogBaseline GetOrCapture(UnityEngine.Component globalFog)
        {
            if (globalFog == null)
                return null;

            int id = globalFog.GetInstanceID();
            GlobalFogBaseline baseline;
            if (Baselines.TryGetValue(id, out baseline))
                return baseline;

            baseline = new GlobalFogBaseline();
            ReflectionMemberAccessor.TryGetBool(globalFog, "distanceFog", out baseline.DistanceFog);
            ReflectionMemberAccessor.TryGetBool(globalFog, "useRadialDistance", out baseline.UseRadialDistance);
            ReflectionMemberAccessor.TryGetBool(globalFog, "heightFog", out baseline.HeightFog);
            ReflectionMemberAccessor.TryGetFloat(globalFog, "height", out baseline.Height);
            ReflectionMemberAccessor.TryGetFloat(globalFog, "heightDensity", out baseline.HeightDensity);
            ReflectionMemberAccessor.TryGetFloat(globalFog, "startDistance", out baseline.StartDistance);
            ReflectionMemberAccessor.TryGetBool(globalFog, "excludeFarPixels", out baseline.ExcludeFarPixels);
            baseline.HasFogSkybox = ReflectionMemberAccessor.TryGetFloat(globalFog, "fogSkybox", out baseline.FogSkybox);

            Baselines[id] = baseline;
            return baseline;
        }

        public static void Restore(UnityEngine.Component globalFog)
        {
            if (globalFog == null)
                return;
            GlobalFogBaseline baseline;
            if (!Baselines.TryGetValue(globalFog.GetInstanceID(), out baseline))
                return;

            ReflectionMemberAccessor.TrySetBool(globalFog, "distanceFog", baseline.DistanceFog);
            ReflectionMemberAccessor.TrySetBool(globalFog, "useRadialDistance", baseline.UseRadialDistance);
            ReflectionMemberAccessor.TrySetBool(globalFog, "heightFog", baseline.HeightFog);
            ReflectionMemberAccessor.TrySetFloat(globalFog, "height", baseline.Height);
            ReflectionMemberAccessor.TrySetFloat(globalFog, "heightDensity", baseline.HeightDensity);
            ReflectionMemberAccessor.TrySetFloat(globalFog, "startDistance", baseline.StartDistance);
            ReflectionMemberAccessor.TrySetBool(globalFog, "excludeFarPixels", baseline.ExcludeFarPixels);
            if (baseline.HasFogSkybox)
                ReflectionMemberAccessor.TrySetFloat(globalFog, "fogSkybox", baseline.FogSkybox);
        }
    }
}
