using OutwardGameSettings.BepInEx.Configs;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Softens ItemHighlight visuals in dense fog (dynamic loot highlights included).
    /// Registration is done via Harmony patch (no scanning).
    /// </summary>
    public static class ItemHighlightFogTuner
    {
        private sealed class State
        {
            public int Id;
            public WeakReference<Component> Ref;
            public readonly Dictionary<int, float> LightIntensity = new Dictionary<int, float>();
            public readonly Dictionary<int, Color> ParticleColor = new Dictionary<int, Color>();
            public readonly Dictionary<int, bool> RendererEnabled = new Dictionary<int, bool>();
        }

        private static readonly Dictionary<int, State> _states = new Dictionary<int, State>();
        private static readonly HashSet<int> _logged = new HashSet<int>();
        private static float _lastCleanup;
#if DEBUG
        private static float _lastDebugLog;
#endif
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int MainColorId = Shader.PropertyToID("_MainColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static MaterialPropertyBlock _mpb;

        public static void Register(Component highlight)
        {
            if (highlight == null) return;
            int id = highlight.GetInstanceID();
            if (_states.ContainsKey(id)) return;
            _states[id] = new State { Id = id, Ref = new WeakReference<Component>(highlight) };
        }

        public static void Unregister(Component highlight)
        {
            if (highlight == null) return;
            _states.Remove(highlight.GetInstanceID());
        }

        public static void Apply(FogApplyContext context)
        {
            if (FogQualityConfigs.SoftenItemHighlightsInFog == null || !FogQualityConfigs.SoftenItemHighlightsInFog.Value)
            {
                RestoreRegistered();
                return;
            }

            if (context == null || !context.IsCustomSeason || !context.IsInScope)
            {
                RestoreRegistered();
                return;
            }

            float fogT = Mathf.Clamp01(context.DynamicT);
            float minMul = Mathf.Clamp01(FogQualityConfigs.ItemHighlightFogIntensityMultiplier?.Value ?? 0.15f);
            // Dimmer as fog gets denser. Use stronger curve so squares actually disappear in fog.
            float mul = Mathf.Lerp(1f, minMul, Smooth01(fogT));
            bool hideUnmatched = FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog == null || FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog.Value;
            bool denseEnoughToHide = fogT >= 0.35f;

            if (Time.realtimeSinceStartup - _lastCleanup > 10f)
            {
                _lastCleanup = Time.realtimeSinceStartup;
                Cleanup();
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            int live = 0;
            int matchedRenderers = 0;
            int unmatchedRenderers = 0;
            int hiddenRenderers = 0;
            foreach (var kv in _states)
            {
                State s = kv.Value;
                if (s == null || s.Ref == null) continue;
                if (!s.Ref.TryGetTarget(out Component c) || c == null)
                    continue;
                ApplyToHighlight(c, s, mul, hideUnmatched, denseEnoughToHide, ref matchedRenderers, ref unmatchedRenderers, ref hiddenRenderers);
                live++;
            }
#if DEBUG
            if (Time.realtimeSinceStartup - _lastDebugLog > 5f)
            {
                _lastDebugLog = Time.realtimeSinceStartup;
                OutwardGameSettings.LogMessage($"[FogQuality][Highlight] registered={_states.Count} live={live} mul={mul:0.00} t={fogT:0.00} matchedR={matchedRenderers} unmatchedR={unmatchedRenderers} hiddenR={hiddenRenderers}");
            }
#endif
        }

        private static void ApplyToHighlight(Component highlight, State state, float mul, bool hideUnmatched, bool denseEnoughToHide, ref int matchedRenderers, ref int unmatchedRenderers, ref int hiddenRenderers)
        {
            try
            {
                // Lights
                Light[] lights = highlight.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lights.Length; i++)
                {
                    Light l = lights[i];
                    if (l == null) continue;
                    int id = l.GetInstanceID();
                    if (!state.LightIntensity.TryGetValue(id, out float baseI))
                    {
                        baseI = l.intensity;
                        state.LightIntensity[id] = baseI;
                    }
                    l.intensity = baseI * mul;
                    // also dim range a bit so "square/light aura" shrinks in fog
                    l.range = Mathf.Max(0.1f, l.range); // no-op safety; keep original range
                }

                // Particle systems
                ParticleSystem[] pss = highlight.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < pss.Length; i++)
                {
                    ParticleSystem ps = pss[i];
                    if (ps == null) continue;
                    int id = ps.GetInstanceID();
                    var main = ps.main;
                    if (!state.ParticleColor.TryGetValue(id, out Color baseC))
                    {
                        baseC = main.startColor.color;
                        state.ParticleColor[id] = baseC;
                    }
                    Color c = baseC;
                    c.a = baseC.a * mul;
                    c.r *= mul;
                    c.g *= mul;
                    c.b *= mul;
                    main.startColor = new ParticleSystem.MinMaxGradient(c);
                }

                // Renderers (billboard quads/squares) - use MPB, no material instantiation.
                Renderer[] renderers = highlight.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    int rid = r.GetInstanceID();
                    if (!state.RendererEnabled.TryGetValue(rid, out bool baseEnabled))
                    {
                        baseEnabled = r.enabled;
                        state.RendererEnabled[rid] = baseEnabled;
                    }

                    Material shared = r.sharedMaterial;
                    if (shared == null)
                    {
                        if (hideUnmatched && denseEnoughToHide)
                        {
                            if (r.enabled) r.enabled = false;
                            hiddenRenderers++;
                        }
                        else
                        {
                            if (r.enabled != baseEnabled) r.enabled = baseEnabled;
                            unmatchedRenderers++;
                        }
                        continue;
                    }

                    _mpb.Clear();
                    r.GetPropertyBlock(_mpb);

                    bool changed = false;
                    changed |= TryScaleColorProp(shared, _mpb, ColorId, mul);
                    changed |= TryScaleColorProp(shared, _mpb, TintColorId, mul);
                    changed |= TryScaleColorProp(shared, _mpb, EmissionColorId, mul);
                    changed |= TryScaleColorProp(shared, _mpb, TintId, mul);
                    changed |= TryScaleColorProp(shared, _mpb, MainColorId, mul);
                    changed |= TryScaleColorProp(shared, _mpb, BaseColorId, mul);

                    if (changed)
                    {
                        r.SetPropertyBlock(_mpb);
                        if (!r.enabled && baseEnabled) r.enabled = true;
                        matchedRenderers++;
                    }
                    else if (hideUnmatched && denseEnoughToHide)
                    {
                        if (r.enabled) r.enabled = false;
                        hiddenRenderers++;
                    }
                    else
                    {
                        if (r.enabled != baseEnabled) r.enabled = baseEnabled;
                        unmatchedRenderers++;
                    }
                }
#if DEBUG
                int hid = highlight.GetInstanceID();
                if (_logged.Add(hid))
                {
                    LogHighlightDetails(highlight, renderers, pss, lights);
                }
#endif
            }
            catch { }
        }

        private static bool TryScaleColorProp(Material shared, MaterialPropertyBlock mpb, int propId, float mul)
        {
            try
            {
                if (shared == null || !shared.HasProperty(propId))
                    return false;

                Color c = shared.GetColor(propId);
                c.a *= mul;
                c.r *= mul;
                c.g *= mul;
                c.b *= mul;
                mpb.SetColor(propId, c);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static void RestoreRegistered()
        {
            if (_states.Count == 0) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            List<int> dead = null;
            foreach (var kv in _states)
            {
                State s = kv.Value;
                if (s == null || s.Ref == null || !s.Ref.TryGetTarget(out Component c) || c == null)
                {
                    if (dead == null) dead = new List<int>();
                    dead.Add(kv.Key);
                    continue;
                }

                try
                {
                    Light[] lights = c.GetComponentsInChildren<Light>(true);
                    for (int i = 0; i < lights.Length; i++)
                    {
                        Light l = lights[i];
                        if (l == null) continue;
                        if (s.LightIntensity.TryGetValue(l.GetInstanceID(), out float baseI))
                            l.intensity = baseI;
                    }

                    ParticleSystem[] pss = c.GetComponentsInChildren<ParticleSystem>(true);
                    for (int i = 0; i < pss.Length; i++)
                    {
                        ParticleSystem ps = pss[i];
                        if (ps == null) continue;
                        if (s.ParticleColor.TryGetValue(ps.GetInstanceID(), out Color baseC))
                        {
                            var main = ps.main;
                            main.startColor = new ParticleSystem.MinMaxGradient(baseC);
                        }
                    }

                    Renderer[] renderers = c.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        Renderer r = renderers[i];
                        if (r == null) continue;
                        if (s.RendererEnabled.TryGetValue(r.GetInstanceID(), out bool baseEnabled))
                            r.enabled = baseEnabled;
                        _mpb.Clear();
                        r.SetPropertyBlock(_mpb); // clear override
                    }
                }
                catch { }
            }

            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++) _states.Remove(dead[i]);
            }
        }

        private static void Cleanup()
        {
            List<int> dead = null;
            foreach (var kv in _states)
            {
                State s = kv.Value;
                if (s == null || s.Ref == null || !s.Ref.TryGetTarget(out Component c) || c == null)
                {
                    if (dead == null) dead = new List<int>();
                    dead.Add(kv.Key);
                }
            }
            if (dead == null) return;
            for (int i = 0; i < dead.Count; i++) _states.Remove(dead[i]);
        }

#if DEBUG
        private static void LogHighlightDetails(Component highlight, Renderer[] renderers, ParticleSystem[] pss, Light[] lights)
        {
            try
            {
                int rendererCount = renderers != null ? renderers.Length : 0;
                int psCount = pss != null ? pss.Length : 0;
                int lightCount = lights != null ? lights.Length : 0;
                OutwardGameSettings.LogMessage($"[FogQuality][Highlight] registered name='{highlight.name}' path='{GetPath(highlight.transform)}' renderers={rendererCount} particles={psCount} lights={lightCount}");
                if (renderers == null) return;
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    Material m = r.sharedMaterial;
                    string shader = (m != null && m.shader != null) ? m.shader.name : "(no-shader)";
                    string props = m != null ? GetColorProps(m) : "(no-mat)";
                    OutwardGameSettings.LogMessage($"[FogQuality][Highlight]  renderer='{r.name}' type={r.GetType().Name} enabled={r.enabled} shader='{shader}' colorProps={props}");
                }
            }
            catch { }
        }

        private static string GetColorProps(Material m)
        {
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                int[] ids = new int[] { ColorId, TintColorId, EmissionColorId, TintId, MainColorId, BaseColorId };
                string[] names = new string[] { "_Color", "_TintColor", "_EmissionColor", "_Tint", "_MainColor", "_BaseColor" };
                for (int i = 0; i < ids.Length; i++)
                {
                    if (m.HasProperty(ids[i]))
                    {
                        if (sb.Length > 0) sb.Append(',');
                        sb.Append(names[i]);
                    }
                }
                return sb.Length > 0 ? sb.ToString() : "(none)";
            }
            catch { return "(err)"; }
        }

        private static string GetPath(Transform t)
        {
            try
            {
                if (t == null) return "(null)";
                string s = t.name;
                int depth = 0;
                while (t.parent != null && depth < 6)
                {
                    t = t.parent;
                    s = t.name + "/" + s;
                    depth++;
                }
                return s;
            }
            catch { return "(err)"; }
        }
#endif
    }
}
