using System.Collections.Generic;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Samples and smooths camera-to-character distance for fog/blur stability during zoom/angle changes.
    /// </summary>
    public static class FogCameraDistanceSampler
    {
        private static readonly Dictionary<int, FogCameraDistanceSampleState> _states = new Dictionary<int, FogCameraDistanceSampleState>();

        public static float GetSmoothedDistance(Character character, Camera camera, out float rawDistance)
        {
            rawDistance = 0f;
            if (character == null || camera == null)
                return 0f;

            rawDistance = ComputeRawDistance(character, camera);
            if (rawDistance <= 0.01f)
                return 0f;

            int key = camera.GetInstanceID();
            if (!_states.TryGetValue(key, out FogCameraDistanceSampleState state) || state == null)
            {
                state = new FogCameraDistanceSampleState();
                _states[key] = state;
            }

            float now = Time.realtimeSinceStartup;
            if (!state.HasValue)
            {
                state.Smoothed = rawDistance;
                state.LastRaw = rawDistance;
                state.LastTime = now;
                state.HasValue = true;
                return state.Smoothed;
            }

            float dt = state.LastTime > 0f ? Mathf.Clamp(now - state.LastTime, 0f, 0.5f) : 0f;
            state.LastTime = now;
            state.LastRaw = rawDistance;

            // Keep deviation small for angle jitter, but follow real zoom quickly.
            float delta = rawDistance - state.Smoothed;
            float maxSpeed = Mathf.Lerp(2.5f, 18f, Mathf.Clamp01(Mathf.Abs(delta) / 2f)); // m/s
            float maxStep = maxSpeed * dt;
            if (Mathf.Abs(delta) <= maxStep)
                state.Smoothed = rawDistance;
            else
                state.Smoothed += Mathf.Sign(delta) * maxStep;

            // Mild smoothing to remove tiny angle jitter.
            float t = 1f - Mathf.Exp(-10f * dt);
            state.Smoothed = Mathf.Lerp(state.Smoothed, rawDistance, Mathf.Clamp01(t * 0.35f));

            return state.Smoothed;
        }

        private static float ComputeRawDistance(Character character, Camera camera)
        {
            try
            {
                Transform camT = camera.transform;
                Vector3 camPos = camT.position;

                // Prefer camera rig pivot distance (stable boom distance) when available.
                CharacterCamera charCam = character.CharacterCamera;
                if (charCam != null)
                {
                    // Distance from actual camera to camera rig pivot gives the boom length (zoom distance).
                    float boom = Vector3.Distance(camPos, charCam.transform.position);
                    if (boom > 0.01f)
                        return boom;
                }

                // Fallback: distance to character center.
                return Vector3.Distance(camPos, character.CenterPosition);
            }
            catch
            {
                return 0f;
            }
        }
    }
}
