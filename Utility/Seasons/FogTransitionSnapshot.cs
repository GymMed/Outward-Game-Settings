using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
            public sealed class FogTransitionSnapshot
        {
            public float StartValue;
            public float TargetValue;
            public float LastAppliedValue;
            public float DurationSeconds;
            public float ElapsedSeconds;
            public bool IsActive;
            public bool WasInterrupted;

            public float RemainingSeconds => Mathf.Max(0f, DurationSeconds - ElapsedSeconds);
        }
}
