using OutwardGameSettings.BepInEx.Configs;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Softens ItemHighlight visuals in dense fog (dynamic loot highlights included).
    /// Registration is done via Harmony patch (no scanning).
    /// </summary>
    public static class ItemHighlightFogTuner
    {

        private static readonly Dictionary<int, ItemHighlightFogState> _states = new Dictionary<int, ItemHighlightFogState>();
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
            _states[id] = new ItemHighlightFogState { Id = id, Ref = new WeakReference<Component>(highlight) };
        }

        public static void Unregister(Component highlight)
        {
            if (highlight == null) return;
            RestoreHighlightById(highlight.GetInstanceID());
            _states.Remove(highlight.GetInstanceID());
        }

        /// <summary>
        /// Re-applies dimming after vanilla InteractionHighlight.Update re-enables the main renderer.
        /// </summary>
        public static void ReapplyIfRegistered(Component highlight)
        {
            if (highlight == null) return;
            if (FogQualityConfigs.SoftenItemHighlightsInFog == null || !FogQualityConfigs.SoftenItemHighlightsInFog.Value)
                return;
            if (!_states.TryGetValue(highlight.GetInstanceID(), out ItemHighlightFogState state) || state == null)
            {
                // Dynamic loot highlight may not have been caught by ItemHighlight-specific patches.
                Register(highlight);
                if (!_states.TryGetValue(highlight.GetInstanceID(), out state) || state == null)
                    return;
            }

            FogApplyContext context = FogQualityService.GetContextForCurrentFrame();
            if (context == null || !context.IsCustomSeason || !context.IsInScope)
                return;

            float fogT = ResolveFogFactor(context);
            float minMul = Mathf.Clamp01(FogQualityConfigs.ItemHighlightFogIntensityMultiplier?.Value ?? 0.15f);
            float mul = Mathf.Lerp(1f, minMul, Smooth01(fogT));
            bool hideUnmatched = FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog == null || FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog.Value;
            // Hide square renderers early in fog to prevent bright quads. (Still config-gated.)
            bool denseEnoughToHide = fogT >= 0.10f;
            int matched = 0, unmatched = 0, hidden = 0;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            ApplyToHighlight(highlight, state, mul, hideUnmatched, denseEnoughToHide, ref matched, ref unmatched, ref hidden);
        }

        private static float ResolveFogFactor(FogApplyContext context)
        {
            if (context == null) return 0f;
            float t = Mathf.Clamp01(context.DynamicT);
            if (context.HasResolvedVisualState)
            {
                float densityRef = 0.08f;
                if (context.CustomTuning != null && context.CustomTuning.DistanceFogDensityAtMax > 0.0001f)
                    densityRef = Mathf.Max(0.01f, context.CustomTuning.DistanceFogDensityAtMax);
                float density = Mathf.Clamp01(context.DistanceFogDensity / densityRef);
                float sky = Mathf.Clamp01(context.SkyFogginess);
                float blur = Mathf.Clamp01(context.BlurIntensity);
                float visual = Mathf.Max(density, Mathf.Max(sky * 0.5f, blur));
                t = Mathf.Max(t, visual);
            }
            return Mathf.Clamp01(t);
        }

        private static void RestoreHighlightById(int id)
        {
            if (!_states.TryGetValue(id, out ItemHighlightFogState s) || s == null)
                return;
            if (s.Ref == null || !s.Ref.TryGetTarget(out Component c) || c == null)
                return;
            try
            {
                Light[] lights = c.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lights.Length; i++)
                {
                    Light l = lights[i];
                    if (l == null) continue;
                    int lid = l.GetInstanceID();
                    if (s.LightIntensity.TryGetValue(lid, out float baseI)) l.intensity = baseI;
                    if (s.LightRange.TryGetValue(lid, out float baseR)) l.range = baseR;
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
                    if (s.HiddenRenderersByFog.Contains(r.GetInstanceID()))
                        r.enabled = true;
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    _mpb.Clear();
                    r.SetPropertyBlock(_mpb);
                }
                s.HiddenRenderersByFog.Clear();
            }
            catch { }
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
#if DEBUG
                if (Time.realtimeSinceStartup - _lastDebugLog > 5f)
                {
                    _lastDebugLog = Time.realtimeSinceStartup;
                    OutwardGameSettings.LogMessage($"[FogQuality][Highlight] skip outOfScope custom={context?.IsCustomSeason} inScope={context?.IsInScope} season='{context?.Identity?.EffectiveCustomSeasonName}'");
                }
#endif
                RestoreRegistered();
                return;
            }

            float fogT = ResolveFogFactor(context);
            float minMul = Mathf.Clamp01(FogQualityConfigs.ItemHighlightFogIntensityMultiplier?.Value ?? 0.15f);
            // Dimmer as fog gets denser. Use stronger curve so squares actually disappear in fog.
            float mul = Mathf.Lerp(1f, minMul, Smooth01(fogT));
            bool hideUnmatched = FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog == null || FogQualityConfigs.ItemHighlightHideUnmatchedInDenseFog.Value;
            // Hide square renderers early in fog to prevent bright quads. (Still config-gated.)
            bool denseEnoughToHide = fogT >= 0.10f;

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
                ItemHighlightFogState s = kv.Value;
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
                OutwardGameSettings.LogMessage($"[FogQuality][Highlight] registered={_states.Count} live={live} mul={mul:0.00} fogFactor={fogT:0.00} dynamicT={(context != null ? context.DynamicT : -1f):0.00} denseHide={denseEnoughToHide} hideCfg={hideUnmatched} matchedR={matchedRenderers} unmatchedR={unmatchedRenderers} hiddenR={hiddenRenderers} season='{context.Identity?.EffectiveCustomSeasonName}'");
            }
#endif
        }

        private static void ApplyToHighlight(Component highlight, ItemHighlightFogState state, float mul, bool hideUnmatched, bool denseEnoughToHide, ref int matchedRenderers, ref int unmatchedRenderers, ref int hiddenRenderers)
        {
            try
            {
                ResolvePrimaryRenderer(highlight, state);
                float distanceMul = GetDistanceVisibilityMultiplier(highlight);
                float finalMul = Mathf.Clamp01(mul * distanceMul);

                // Lights: dim intensity and range so the glow softens with fog/distance (no hard square aura).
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
                    if (!state.LightRange.TryGetValue(id, out float baseRange))
                    {
                        baseRange = l.range;
                        state.LightRange[id] = baseRange;
                    }
                    l.intensity = baseI * finalMul;
                    l.range = Mathf.Max(0.1f, baseRange * Mathf.Lerp(0.4f, 1f, finalMul));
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
                    c.a = baseC.a * finalMul;
                    c.r *= finalMul;
                    c.g *= finalMul;
                    c.b *= finalMul;
                    main.startColor = new ParticleSystem.MinMaxGradient(c);
                }

                // Renderers (billboard quads/squares) - use MPB, no material instantiation.
                Renderer[] renderers = highlight.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    int rid = r.GetInstanceID();
                    bool isPrimary = state.PrimaryRendererResolved && rid == state.PrimaryRendererId;

                    Material shared = r.sharedMaterial;
                    bool changed = false;
                    if (shared != null)
                    {
                        _mpb.Clear();
                        r.GetPropertyBlock(_mpb);
                        changed |= TryScaleColorProp(shared, _mpb, ColorId, finalMul);
                        changed |= TryScaleColorProp(shared, _mpb, TintColorId, finalMul);
                        changed |= TryScaleColorProp(shared, _mpb, EmissionColorId, finalMul);
                        changed |= TryScaleColorProp(shared, _mpb, TintId, finalMul);
                        changed |= TryScaleColorProp(shared, _mpb, MainColorId, finalMul);
                        changed |= TryScaleColorProp(shared, _mpb, BaseColorId, finalMul);
                        if (changed)
                            r.SetPropertyBlock(_mpb);
                    }

                    // Keep highlight visible (user-facing). Soften/dim only; do not hide primary.
                    // Hide fallback only for non-primary renderers that cannot be dimmed at all.
                    bool isParticleRenderer = r is ParticleSystemRenderer;
                    bool shouldHideFallback = (!isPrimary && hideUnmatched && denseEnoughToHide && !changed);

                    if (isPrimary)
                    {
                        // Never take ownership of vanilla visibility for the main highlight.
                        if (state.HiddenRenderersByFog.Contains(rid))
                        {
                            if (!r.enabled) r.enabled = true;
                            state.HiddenRenderersByFog.Remove(rid);
                        }
                        if (changed) matchedRenderers++;
                        else unmatchedRenderers++;
                        continue;
                    }

                    if (shouldHideFallback)
                    {
                        if (r.enabled) r.enabled = false;
                        state.HiddenRenderersByFog.Add(rid);
                        hiddenRenderers++;
                    }
                    else
                    {
                        if (state.HiddenRenderersByFog.Contains(rid))
                        {
                            if (!r.enabled) r.enabled = true;
                            state.HiddenRenderersByFog.Remove(rid);
                        }
                        if (changed) matchedRenderers++;
                        else unmatchedRenderers++;
                    }
                }
#if DEBUG
                int hid = highlight.GetInstanceID();
                if (_logged.Add(hid))
                {
                    LogHighlightDetails(highlight, renderers, pss, lights, state);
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
                ItemHighlightFogState s = kv.Value;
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
                        int lid = l.GetInstanceID();
                        if (s.LightIntensity.TryGetValue(lid, out float baseI)) l.intensity = baseI;
                        if (s.LightRange.TryGetValue(lid, out float baseR)) l.range = baseR;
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
                        if (s.HiddenRenderersByFog.Contains(r.GetInstanceID()))
                            r.enabled = true;
                        _mpb.Clear();
                        r.SetPropertyBlock(_mpb); // clear override
                    }
                    s.HiddenRenderersByFog.Clear();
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
                ItemHighlightFogState s = kv.Value;
                if (s == null || s.Ref == null || !s.Ref.TryGetTarget(out Component c) || c == null)
                {
                    if (dead == null) dead = new List<int>();
                    dead.Add(kv.Key);
                }
            }
            if (dead == null) return;
            for (int i = 0; i < dead.Count; i++) _states.Remove(dead[i]);
        }

        private static readonly Dictionary<Type, FieldInfo> _primaryRendererFieldCache = new Dictionary<Type, FieldInfo>();

        private static void ResolvePrimaryRenderer(Component highlight, ItemHighlightFogState state)
        {
            if (state == null || state.PrimaryRendererResolved || highlight == null)
                return;
            try
            {
                Type t = highlight.GetType();
                if (!_primaryRendererFieldCache.TryGetValue(t, out FieldInfo field))
                {
                    field = t.GetField("m_renderer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    _primaryRendererFieldCache[t] = field;
                }
                if (field != null)
                {
                    object value = field.GetValue(highlight);
                    Renderer r = value as Renderer;
                    if (r != null)
                        state.PrimaryRendererId = r.GetInstanceID();
                }
            }
            catch { }
            finally
            {
                state.PrimaryRendererResolved = true;
            }
        }

        private static float GetDistanceVisibilityMultiplier(Component highlight)
        {
            try
            {
                if (highlight == null) return 1f;
                Camera cam = null;
                Character local = CharacterManager.Instance != null ? CharacterManager.Instance.GetFirstLocalCharacter() : null;
                if (local != null && local.CharacterCamera != null)
                    cam = local.CharacterCamera.CameraScript;
                if (cam == null) cam = Camera.main;
                if (cam == null) return 1f;

                float dist = Vector3.Distance(cam.transform.position, highlight.transform.position);
                // Keep near highlights readable, soften with distance. Combined with fog multiplier this removes hard squares.
                // 0-10m: full, 10-40m: fade to 0.45, beyond 40m: down to 0.2.
                if (dist <= 10f) return 1f;
                if (dist <= 40f) return Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(10f, 40f, dist));
                return Mathf.Lerp(0.45f, 0.2f, Mathf.InverseLerp(40f, 90f, dist));
            }
            catch { return 1f; }
        }

#if DEBUG
        private static void LogHighlightDetails(Component highlight, Renderer[] renderers, ParticleSystem[] pss, Light[] lights, ItemHighlightFogState state)
        {
            try
            {
                int rendererCount = renderers != null ? renderers.Length : 0;
                int psCount = pss != null ? pss.Length : 0;
                int lightCount = lights != null ? lights.Length : 0;
                OutwardGameSettings.LogMessage($"[FogQuality][Highlight] registered name='{highlight.name}' path='{GetPath(highlight.transform)}' renderers={rendererCount} particles={psCount} lights={lightCount} primaryId={(state != null ? state.PrimaryRendererId : 0)}");
                if (renderers == null) return;
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    Material m = r.sharedMaterial;
                    string shader = (m != null && m.shader != null) ? m.shader.name : "(no-shader)";
                    string props = m != null ? GetColorProps(m) : "(no-mat)";
                    bool isPrimary = state != null && state.PrimaryRendererResolved && r.GetInstanceID() == state.PrimaryRendererId;
                    bool hiddenByFog = state != null && state.HiddenRenderersByFog.Contains(r.GetInstanceID());
                    OutwardGameSettings.LogMessage($"[FogQuality][Highlight]  renderer='{r.name}' type={r.GetType().Name} enabled={r.enabled} primary={isPrimary} hiddenByFog={hiddenByFog} shader='{shader}' colorProps={props}");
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
