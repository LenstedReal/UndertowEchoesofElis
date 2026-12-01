using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Undertow
{
    /// <summary>
    /// Turns the graphics options into what HDRP actually renders: per-camera frame settings (what is drawn at
    /// all), the render scale (how many pixels), and the light budgets. Everything here is switched per camera
    /// at runtime, so one build runs from an old office PC to a new gaming PC.
    /// </summary>
    public static class Gfx
    {
        /// <summary>Render scale in percent of the screen resolution that HDRP is asked for right now.</summary>
        public static float Scale { get; private set; } = 100f;

        /// <summary>Smoothed frames per second (unscaled time).</summary>
        public static float Fps { get; private set; } = 60f;

        static float _smoothed = 1f / 60f;
        static float _since;
        static float _holdUp;          // seconds until the automatic scale may try a higher step again
        static float _probeWait = 6f;  // grows when a step up turned out too expensive
        static float _lastUp = -100f;
        static bool _scalerSet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Scale = 100f;
            Fps = 60f;
            _smoothed = 1f / 60f;
            _since = 0f;
            _holdUp = 0f;
            _probeWait = 6f;
            _lastUp = -100f;
            _scalerSet = false;
        }

        // ------------------------------------------------------------------ budgets
        /// <summary>Shadow map size for a light; 0 = this light casts no shadow at the current setting.</summary>
        public static int ShadowRes(bool important)
        {
            int s = Game.Settings != null ? Game.Settings.Shadows : 2;
            if (!important) return s >= 3 ? 512 : (s >= 2 ? 256 : 0);
            switch (s)
            {
                case 0: return 0;
                case 1: return 512;
                case 2: return 1024;
                default: return 2048;
            }
        }

        /// <summary>The moon and other directional lights cast shadows from "low" upwards.</summary>
        public static bool DirectionalShadows => Game.Settings == null || Game.Settings.Shadows >= 1;

        /// <summary>Distance from the camera at which a point or spot light has faded out completely.</summary>
        public static float LightFadeDistance
        {
            get
            {
                switch (Game.Settings != null ? Game.Settings.Quality : 3)
                {
                    case 0: return 24f;
                    case 1: return 30f;
                    case 2: return 40f;
                    case 3: return 55f;
                    default: return 80f;
                }
            }
        }

        /// <summary>Distance at which its shadow has faded out (shadow maps are the expensive part of a light).</summary>
        public static float ShadowFadeDistance => LightFadeDistance * 0.55f;

        /// <summary>Lowest render scale the automatic mode goes down to.</summary>
        static float AutoFloor => Game.Settings != null && Game.Settings.Quality == 0 ? 50f : 60f;

        /// <summary>Frame rate the automatic render scale tries to hold.</summary>
        static float AutoTarget
        {
            get
            {
                float cap = Game.Settings != null && !Game.Settings.VSync && Game.Settings.FrameCap > 0 ? Game.Settings.FrameCap : 60f;
                double hz = Screen.currentResolution.refreshRateRatio.value;
                if (Game.Settings != null && Game.Settings.VSync && hz > 20.0 && hz < cap) cap = (float)hz;
                return Mathf.Clamp(cap, 30f, 60f) * 0.9f;
            }
        }

        /// <summary>True when the HDRP asset allows a render scale (set by the editor setup; off in a default asset).</summary>
        public static bool ScaleSupported
        {
            get
            {
                var asset = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
                return asset != null && asset.currentPlatformRenderPipelineSettings.dynamicResolutionSettings.enabled;
            }
        }

        // ------------------------------------------------------------------ cameras
        /// <summary>Applies the current options to a camera. Call when it is created and whenever settings change.</summary>
        public static void ApplyCamera(Camera cam, HDAdditionalCameraData hd)
        {
            if (cam == null || hd == null || Game.Settings == null) return;
            var s = Game.Settings;
            switch (s.AntiAliasing)
            {
                case 0: hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None; break;
                case 1: hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing; break;
                case 3: hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; break;
                default:
                    hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    hd.SMAAQuality = s.Quality >= 3 ? HDAdditionalCameraData.SMAAQualityLevel.High : (s.Quality >= 2 ? HDAdditionalCameraData.SMAAQualityLevel.Medium : HDAdditionalCameraData.SMAAQualityLevel.Low);
                    break;
            }
            cam.allowDynamicResolution = true;
            hd.allowDynamicResolution = true;

            bool motion = s.MotionBlur || s.AntiAliasing == 3;
            hd.customRenderingSettings = true;
            var mask = hd.renderingPathCustomFrameSettingsOverrideMask;
            ref var fs = ref hd.renderingPathCustomFrameSettings;
            Set(ref fs, ref mask, FrameSettingsField.ShadowMaps, s.Shadows > 0);
            Set(ref fs, ref mask, FrameSettingsField.ContactShadows, s.Shadows >= 2 && s.Quality >= 3);
            Set(ref fs, ref mask, FrameSettingsField.ScreenSpaceShadows, false);
            Set(ref fs, ref mask, FrameSettingsField.Shadowmask, false);
            Set(ref fs, ref mask, FrameSettingsField.SSAO, s.AmbientOcclusion);
            Set(ref fs, ref mask, FrameSettingsField.SSR, false);
            Set(ref fs, ref mask, FrameSettingsField.TransparentSSR, false);
            Set(ref fs, ref mask, FrameSettingsField.SSGI, false);
            Set(ref fs, ref mask, FrameSettingsField.Volumetrics, s.Fog >= 1);
            Set(ref fs, ref mask, FrameSettingsField.ReprojectionForVolumetrics, s.Fog >= 2);
            Set(ref fs, ref mask, FrameSettingsField.SubsurfaceScattering, false);
            Set(ref fs, ref mask, FrameSettingsField.Transmission, false);
            Set(ref fs, ref mask, FrameSettingsField.Decals, false);
            Set(ref fs, ref mask, FrameSettingsField.Distortion, false);
            Set(ref fs, ref mask, FrameSettingsField.Refraction, false);
            Set(ref fs, ref mask, FrameSettingsField.TransparentPrepass, false);
            Set(ref fs, ref mask, FrameSettingsField.TransparentPostpass, false);
            Set(ref fs, ref mask, FrameSettingsField.LowResTransparent, false);
            Set(ref fs, ref mask, FrameSettingsField.MotionVectors, motion);
            Set(ref fs, ref mask, FrameSettingsField.ObjectMotionVectors, motion);
            Set(ref fs, ref mask, FrameSettingsField.MotionBlur, s.MotionBlur);
            Set(ref fs, ref mask, FrameSettingsField.DepthOfField, s.DepthOfField);
            Set(ref fs, ref mask, FrameSettingsField.Bloom, s.Bloom);
            Set(ref fs, ref mask, FrameSettingsField.FilmGrain, s.FilmGrain);
            Set(ref fs, ref mask, FrameSettingsField.ChromaticAberration, s.ChromaticAberration);
            hd.renderingPathCustomFrameSettingsOverrideMask = mask;
        }

        static void Set(ref FrameSettings fs, ref FrameSettingsOverrideMask mask, FrameSettingsField field, bool on)
        {
            mask.mask[(uint)field] = true;
            fs.SetEnabled(field, on);
        }

        // ------------------------------------------------------------------ render scale
        static float ScalePercent() => Scale;

        /// <summary>Every frame (unscaled time): frame rate, and the render scale when it is automatic.</summary>
        public static void Tick(float dt)
        {
            if (!_scalerSet)
            {
                _scalerSet = true;
                DynamicResolutionHandler.SetDynamicResScaler(ScalePercent, DynamicResScalePolicyType.ReturnsPercentage);
            }
            if (dt > 0f && dt < 1f)
            {
                _smoothed = Mathf.Lerp(_smoothed, dt, 0.06f);
                Fps = 1f / Mathf.Max(_smoothed, 0.0005f);
            }
            var s = Game.Settings;
            if (s == null) return;
            int chosen = s.RenderScale;
            if (chosen > 0)
            {
                Scale = chosen;
                return;
            }
            // automatic: only judge frames the player is actually playing (not menus, loading or a paused world)
            bool judge = Game.UI != null && Game.UI.InGame && !Game.UI.Loading && !Game.Paused && Game.Flow != null && !Game.Flow.Busy && dt < 0.5f;
            if (Scale > 100f || Scale < AutoFloor) Scale = Mathf.Clamp(Scale, AutoFloor, 100f);
            if (!judge) { _since = 0f; return; }
            _since += dt;
            _holdUp -= dt;
            if (_since < 1.5f) return;
            float target = AutoTarget;
            if (Fps < target * 0.88f && Scale > AutoFloor)
            {
                // too slow: step down at once; if this follows a step up, wait longer before trying again
                if (Time.unscaledTime - _lastUp < 5f) _probeWait = Mathf.Min(_probeWait * 2f, 120f);
                Scale = Mathf.Max(AutoFloor, Scale - (Fps < target * 0.7f ? 10f : 5f));
                _since = 0.5f;
                _holdUp = _probeWait;
            }
            else if (Fps >= target * 0.985f && Scale < 100f && _holdUp <= 0f)
            {
                Scale = Mathf.Min(100f, Scale + 5f);
                _lastUp = Time.unscaledTime;
                _since = 0f;
                _holdUp = 3f;
            }
        }

        /// <summary>Where the automatic scale starts for a preset (it then follows the frame rate).</summary>
        public static void ResetAutoScale()
        {
            var s = Game.Settings;
            if (s == null) return;
            if (s.RenderScale > 0) { Scale = s.RenderScale; return; }
            Scale = s.Quality == 0 ? 60f : (s.Quality == 1 ? 75f : (s.Quality == 2 ? 90f : 100f));
            _since = 0f;
            _holdUp = 4f;
            _probeWait = 6f;
        }
    }
}
