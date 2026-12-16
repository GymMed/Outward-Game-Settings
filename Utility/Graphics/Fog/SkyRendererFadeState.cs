using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class SkyRendererFadeState
    {
        public float Clouds = 1f;
        public float Clear = 1f;
        public float Space = 1f;
        public float Stars = 1f;
        public float Sun = 1f;
        public float Moon = 1f;
        public float LastUpdateTime = -1f;

        public float Step(float current, float target, float dt)
        {
            // Hide quickly, reveal slowly/smoothly.
            float speed = target < current ? 2.5f : 0.8f;
            return Mathf.MoveTowards(current, target, speed * Mathf.Max(0f, dt));
        }

        public void Update(float cloudTarget, float clearTarget, float spaceTarget, float starTarget, float sunTarget, float moonTarget, float dt)
        {
            Clouds = Step(Clouds, Mathf.Clamp01(cloudTarget), dt);
            Clear = Step(Clear, Mathf.Clamp01(clearTarget), dt);
            Space = Step(Space, Mathf.Clamp01(spaceTarget), dt);
            Stars = Step(Stars, Mathf.Clamp01(starTarget), dt);
            Sun = Step(Sun, Mathf.Clamp01(sunTarget), dt);
            Moon = Step(Moon, Mathf.Clamp01(moonTarget), dt);
        }
    }
}
