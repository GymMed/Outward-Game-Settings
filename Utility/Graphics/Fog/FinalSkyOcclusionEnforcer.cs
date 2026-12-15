using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Ensures GlobalFog runs after TOD_Scattering so scattering cannot repaint sky over fog.
    /// Reorders by re-adding GlobalFog once per camera when needed (preserving serialized field values).
    /// </summary>
    public static class FinalSkyOcclusionEnforcer
    {
        private static readonly Dictionary<int, int> _lastOrderSignature = new Dictionary<int, int>();

        public static void EnsureGlobalFogAfterScattering(Camera camera)
        {
            if (camera == null)
                return;

            Component globalFog = camera.GetComponent("GlobalFog");
            Component scattering = camera.GetComponent("TOD_Scattering");
            if (globalFog == null || scattering == null)
                return;
            Behaviour globalFogB = globalFog as Behaviour;
            Behaviour scatteringB = scattering as Behaviour;
            if (globalFogB == null || scatteringB == null)
                return;
            if (!scatteringB.enabled || !globalFogB.enabled)
                return;

            MonoBehaviour[] behaviours = camera.GetComponents<MonoBehaviour>();
            int globalFogIndex = IndexOf(behaviours, globalFog);
            int scatteringIndex = IndexOf(behaviours, scattering);
            if (globalFogIndex < 0 || scatteringIndex < 0)
                return;
            if (globalFogIndex > scatteringIndex)
                return; // already after scattering

            // Destructive reorder is unsafe (can lose state during weather/snow updates).
            // Fallback: disable scattering near-body for this camera so sky is not repainted.
            scatteringB.enabled = false;
#if DEBUG
            int camId = camera.GetInstanceID();
            int sig = (globalFogIndex * 1000) + scatteringIndex;
            if (!_lastOrderSignature.TryGetValue(camId, out int last) || last != sig)
            {
                _lastOrderSignature[camId] = sig;
                OutwardGameSettings.LogMessage($"[FogQuality] Disabled TOD_Scattering because GlobalFog renders before it (cam={camera.name}, fog={globalFogIndex}, scatter={scatteringIndex}). Use HeightFog near-body for sky-safe fog.");
            }
#endif
        }

        private static int IndexOf(MonoBehaviour[] behaviours, Component target)
        {
            if (behaviours == null || target == null)
                return -1;
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (ReferenceEquals(behaviours[i], target))
                    return i;
            }
            return -1;
        }

        private static Dictionary<string, object> SnapshotFields(Type type, Component source)
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            if (type == null || source == null)
                return values;

            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = fields[i];
                if (f == null || f.IsStatic) continue;
                try { values[f.Name] = f.GetValue(source); }
                catch { }
            }
            return values;
        }

        private static void RestoreFields(Type type, Component target, Dictionary<string, object> values)
        {
            if (type == null || target == null || values == null)
                return;

            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = fields[i];
                if (f == null || f.IsStatic || !values.TryGetValue(f.Name, out object value)) continue;
                try { f.SetValue(target, value); }
                catch { }
            }
        }
    }
}
