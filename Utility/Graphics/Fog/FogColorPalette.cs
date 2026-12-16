using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Seasons;
using OutwardGameSettings.Utility.Seasons.Fog;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace OutwardGameSettings.Utility.Graphics.Fog
{
    public struct FogColorPalette
    {
        public string Name;
        public Color Color;
        public FogColorPalette(string name, float r, float g, float b)
        {
            Name = name;
            Color = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
        }
    }
}
