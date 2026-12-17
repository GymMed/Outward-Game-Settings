using OutwardGameSettings.BepInEx.Configs;
using OutwardGameSettings.Utility.Helpers;
using OutwardGameSettings.Utility.Seasons;
using OutwardGameSettings.Utility.Seasons.Fog;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{

    /// <summary>
    /// Resolves area-specific Foggy Spirits mist palettes. Palettes are optional and transition smoothly.
    /// </summary>
    public static class FogAreaColorResolver
    {
        private static readonly FogColorPalette DefaultPalette = new FogColorPalette("Default", 0.72f, 0.74f, 0.76f);

        public static bool IsEnabled()
        {
            return FogQualityConfigs.EnableFoggySpiritsAreaFogColors != null && FogQualityConfigs.EnableFoggySpiritsAreaFogColors.Value;
        }

        public static Color ResolveCurrentMistColor(SeasonFogCycleState state, Color fallback)
        {
            if (!IsEnabled() || state == null)
                return fallback;

            List<FogColorPalette> palettes = GetPalettesForCurrentArea();
            if (palettes == null || palettes.Count == 0)
                return fallback;

            int targetIndex = ClampIndex(state.FogColorPaletteIndex, palettes.Count);
            if (targetIndex < 0) targetIndex = 0;

            float t = Mathf.SmoothStep(0f, 1f, GetTransitionProgress01());
            Color to = palettes[targetIndex].Color;
            Color from = to;
            if (state.HasFogColorFrom)
            {
                from = state.FogColorFrom;
            }
            else
            {
                int prevIndex = ClampIndex(state.PreviousFogColorPaletteIndex, palettes.Count);
                if (prevIndex < 0) prevIndex = targetIndex;
                from = palettes[prevIndex].Color;
            }

            Color c = Color.Lerp(from, to, t);
            c.a = fallback.a;
            return c;
        }

        public static void PickNextPalette(SeasonFogCycleState state, System.Random random = null)
        {
            if (state == null)
                return;

            List<FogColorPalette> palettes = GetPalettesForCurrentArea();
            if (palettes == null || palettes.Count == 0)
            {
                state.PreviousFogColorPaletteIndex = -1;
                state.FogColorPaletteIndex = -1;
                state.HasFogColorFrom = false;
                return;
            }

            int current = ClampIndex(state.FogColorPaletteIndex, palettes.Count);
            if (current < 0) current = 0;

            // Capture the actual currently displayed color (mid-transition safe) so switching
            // targets never snaps to the previous target index.
            Color currentDisplayed = palettes[current].Color;
            if (state.HasFogColorFrom)
            {
                float t = Mathf.SmoothStep(0f, 1f, GetTransitionProgress01());
                currentDisplayed = Color.Lerp(state.FogColorFrom, palettes[current].Color, t);
            }
            else
            {
                int prevIndex = ClampIndex(state.PreviousFogColorPaletteIndex, palettes.Count);
                if (prevIndex >= 0)
                {
                    float t = Mathf.SmoothStep(0f, 1f, GetTransitionProgress01());
                    currentDisplayed = Color.Lerp(palettes[prevIndex].Color, palettes[current].Color, t);
                }
            }

            state.FogColorFrom = currentDisplayed;
            state.HasFogColorFrom = true;
            state.PreviousFogColorPaletteIndex = current;
            state.FogColorPaletteIndex = PickIndex(palettes.Count, current, random);
            state.FogColorBlendFrom = 0f;
        }

        public static void EnsurePaletteInitialized(SeasonFogCycleState state)
        {
            if (state == null || !IsEnabled())
                return;

            List<FogColorPalette> palettes = GetPalettesForCurrentArea();
            if (palettes == null || palettes.Count == 0)
                return;

            if (state.FogColorPaletteIndex < 0 || state.FogColorPaletteIndex >= palettes.Count)
            {
                state.FogColorPaletteIndex = 0; // default
                state.PreviousFogColorPaletteIndex = 0;
                state.FogColorFrom = palettes[0].Color;
                state.HasFogColorFrom = true;
            }
            if (state.PreviousFogColorPaletteIndex < 0 || state.PreviousFogColorPaletteIndex >= palettes.Count)
                state.PreviousFogColorPaletteIndex = state.FogColorPaletteIndex;
            if (!state.HasFogColorFrom)
            {
                int idx = ClampIndex(state.FogColorPaletteIndex, palettes.Count);
                if (idx < 0) idx = 0;
                state.FogColorFrom = palettes[idx].Color;
                state.HasFogColorFrom = true;
            }
        }

        public static List<FogColorPalette> GetPalettesForCurrentArea()
        {
            AreaManager.AreaEnum area = GetCurrentArea();
            return GetPalettesForArea(area);
        }

        public static List<FogColorPalette> GetPalettesForArea(AreaManager.AreaEnum area)
        {
            var list = new List<FogColorPalette> { DefaultPalette };

            switch (area)
            {
                case AreaManager.AreaEnum.HallowedMarsh:
                case AreaManager.AreaEnum.Monsoon:
                    list.Add(new FogColorPalette("MarshGreen", 0.18f, 0.82f, 0.28f));
                    break;

                case AreaManager.AreaEnum.CierzoVillage:
                case AreaManager.AreaEnum.CierzoOutside:
                case AreaManager.AreaEnum.Harmattan:
                case AreaManager.AreaEnum.AntiqueField:
                    list.Add(new FogColorPalette("PurpleBlue", 0.58f, 0.32f, 0.98f));
                    list.Add(new FogColorPalette("DarkRed", 0.88f, 0.28f, 0.28f));
                    break;

                case AreaManager.AreaEnum.Levant:
                case AreaManager.AreaEnum.Abrassar:
                case AreaManager.AreaEnum.AbrassarDungeon1:
                case AreaManager.AreaEnum.AbrassarDungeon2:
                case AreaManager.AreaEnum.AbrassarDungeon3:
                case AreaManager.AreaEnum.AbrassarDungeon4:
                case AreaManager.AreaEnum.AbrassarDungeon5:
                case AreaManager.AreaEnum.AbrassarDungeon6:
                case AreaManager.AreaEnum.AbrassarDungeon7:
                case AreaManager.AreaEnum.AbrassarDungeon8:
                case AreaManager.AreaEnum.AbrassarDungeonsSmall:
                case AreaManager.AreaEnum.AbrassarDungeonsBosses:
                    list.Add(new FogColorPalette("SandOrange", 0.96f, 0.58f, 0.18f));
                    list.Add(new FogColorPalette("SandYellow", 0.98f, 0.86f, 0.28f));
                    break;

                case AreaManager.AreaEnum.Caldera:
                case AreaManager.AreaEnum.NewSirocco:
                    list.Add(new FogColorPalette("CalderaRed", 0.92f, 0.34f, 0.22f));
                    list.Add(new FogColorPalette("AshBlack", 0.04f, 0.04f, 0.05f));
                    break;

                case AreaManager.AreaEnum.Berg:
                case AreaManager.AreaEnum.Emercar:
                    // Enmerkar Forest / Berg: cool sky tint mixed with soft spirit pink.
                    list.Add(new FogColorPalette("CyanSky", 0.35f, 0.78f, 0.98f));
                    list.Add(new FogColorPalette("Pink", 0.96f, 0.55f, 0.78f));
                    break;

                default:
                    break;
            }

            return list;
        }

        private static int PickIndex(int count, int current, System.Random random)
        {
            if (count <= 1)
                return 0;

            // Prefer a different palette when possible, but allow default naturally.
            int roll = random != null ? random.Next(0, count) : UnityEngine.Random.Range(0, count);
            if (roll == current)
                roll = (roll + 1) % count;
            return Mathf.Clamp(roll, 0, count - 1);
        }

        private static int ClampIndex(int index, int count)
        {
            if (count <= 0) return -1;
            if (index < 0 || index >= count) return -1;
            return index;
        }

        private static float GetTransitionProgress01()
        {
            var snap = SeasonWeatherTransitionService.GetFogTransitionSnapshot();
            if (snap == null)
                return 1f;
            if (!snap.IsActive)
                return 1f;
            if (snap.DurationSeconds <= 0.01f)
                return 1f;
            return Mathf.Clamp01(snap.ElapsedSeconds / snap.DurationSeconds);
        }

        private static AreaManager.AreaEnum GetCurrentArea()
        {
            try
            {
                if (AreaManager.Instance == null || AreaManager.Instance.CurrentArea == null)
                    return (AreaManager.AreaEnum)(-1);
                return AreasHelper.GetAreaEnumFromArea(AreaManager.Instance.CurrentArea);
            }
            catch
            {
                return (AreaManager.AreaEnum)(-1);
            }
        }
    }
}
