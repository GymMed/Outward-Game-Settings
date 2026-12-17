using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    internal sealed class MistBlurCameraState
    {
        public WeakReference<Camera> CameraRef;
        public DepthOfFieldMistBlurBaseline Baseline;
        public float CurrentIntensity;
        public float LastUpdateTime;
        public bool HasActiveOverride;
        public bool RestorePending;
    }
}
