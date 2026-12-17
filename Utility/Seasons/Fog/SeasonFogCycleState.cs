using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons.Fog
{
    /// <summary>
    /// Runtime-only state for a fog buildup cycle. Progress accumulates in one direction until a full
    /// clear/dense swing is reached, then direction flips.
    /// </summary>
    public sealed class SeasonFogCycleState
    {
        // 1 = building toward dense fog, -1 = building toward clear fog.
        public int Direction { get; set; } = 1;
        public int StepsInDirection { get; set; }
        public int StepsRequired { get; set; } = 3;

        /// <summary>Current/last transition target (season fog density space).</summary>
        public float LastTarget { get; set; } = -1f;

        /// <summary>Simulated random-walk density. Advanced during catch-up; never written directly to Season.FogDensity.</summary>
        public float SimulatedDensity { get; set; } = -1f;

        /// <summary>Last density actually applied to the live season by the transition service.</summary>
        public float DisplayedDensity { get; set; } = -1f;

        /// <summary>Active transition target (mirrors LastTarget while transitioning).</summary>
        public float ActiveTarget { get; set; } = -1f;

        public float TransitionDurationSeconds { get; set; }
        public float TransitionElapsedSeconds { get; set; }
        public bool HasActiveTransition { get; set; }

        // Area fog color palette (smoothly transitioned with fog pulse transitions).
        public int FogColorPaletteIndex { get; set; } = -1;
        public int PreviousFogColorPaletteIndex { get; set; } = -1;
        public float FogColorBlendFrom { get; set; } = 1f;
        public UnityEngine.Color FogColorFrom { get; set; } = new UnityEngine.Color(0.72f, 0.74f, 0.76f, 0f);
        public bool HasFogColorFrom { get; set; }

        // Sky visibility hysteresis (smooth fog, quick sky hide/reveal near clear extreme).
        public bool SkyVisibleLatched { get; set; }
        public float SkyVisibility01 { get; set; } = 0f;
        public float LastSkyPolicyUpdateTime { get; set; } = -1f;

        public void Reset(int direction = 1, int stepsRequired = 3)
        {
            Direction = direction == 0 ? 1 : direction;
            StepsInDirection = 0;
            StepsRequired = stepsRequired < 1 ? 1 : stepsRequired;
            LastTarget = -1f;
            SimulatedDensity = -1f;
            DisplayedDensity = -1f;
            ActiveTarget = -1f;
            TransitionDurationSeconds = 0f;
            TransitionElapsedSeconds = 0f;
            HasActiveTransition = false;
            FogColorPaletteIndex = -1;
            PreviousFogColorPaletteIndex = -1;
            FogColorBlendFrom = 1f;
            FogColorFrom = new UnityEngine.Color(0.72f, 0.74f, 0.76f, 0f);
            HasFogColorFrom = false;
            SkyVisibleLatched = false;
            SkyVisibility01 = 0f;
            LastSkyPolicyUpdateTime = -1f;
        }
    }
}
