using OutwardGameSettings.BepInEx.Configs;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace OutwardGameSettings.Utility.Graphics.Fog
{
            internal sealed class ItemHighlightFogState
        {
            public int Id;
            public WeakReference<Component> Ref;
            public readonly Dictionary<int, float> LightIntensity = new Dictionary<int, float>();
        public readonly Dictionary<int, float> LightRange = new Dictionary<int, float>();
            public readonly Dictionary<int, Color> ParticleColor = new Dictionary<int, Color>();
            public readonly HashSet<int> HiddenRenderersByFog = new HashSet<int>();
        public int PrimaryRendererId;
        public bool PrimaryRendererResolved;
        }
}
