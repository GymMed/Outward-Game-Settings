using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
            internal sealed class FogRuntimeState
        {
            public Func<Season> SeasonProvider;
            public FogTransitionSettings Settings;
            public float StartValue;
            public float TargetValue;
            public float LastAppliedValue;
            public float DurationSeconds;
            public float ElapsedSeconds;
            public bool IsActive;
            public bool WasInterrupted;
            public Action<float> OnApplied;
            public Action<FogTransitionSnapshot> OnCompleted;
        }
}
