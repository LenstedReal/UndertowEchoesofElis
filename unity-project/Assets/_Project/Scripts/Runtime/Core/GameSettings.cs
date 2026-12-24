using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>Every option in the settings menu. Saved as JSON next to the save slots.</summary>
    public sealed class GameSettings
    {
        /// <summary>
        /// Layout of the settings file. 2 (1.0.0): quality has five steps, "very low" is new at index 0.
        /// 3 (2.0.0): gamma, camera rain drops, reduce flashes (older files simply get their defaults).
        /// </summary>
        public const int CurrentVersion = 3;
        public const int QualityCount = 5;
        public static readonly string[] QualityKeys = { "ui.quality.verylow", "ui.quality.low", "ui.quality.medium", "ui.quality.high", "ui.quality.ultra" };
        public static readonly int[] FrameCaps = { 0, 30, 60, 120, 144 };
        /// <summary>Render scale choices in percent of the screen resolution; 0 = automatic (follows the frame rate).</summary>
        public static readonly int[] RenderScales = { 0, 50, 60, 70, 80, 90, 100 };

        // first run
        public string Language = "";
        public bool LanguageChosen;
        public bool Calibrated;
        public bool WarningSeen;
        public bool LetterSeen;      // the developer's note in the opening has been shown once

        // gameplay & accessibility
        public bool Subtitles = true;
        public int SubtitleSize = 1;            // 0 small, 1 medium, 2 large, 3 huge
        public float SubtitleBackground = 0.55f;
        public bool SpeakerNames = true;
        public bool SoundCaptions = true;
        public bool DirectionArrows = true;
        public bool ObjectiveHints = true;
        public bool Crosshair = true;
        public bool HudVisible = true;
        public bool ShowVersion = true;
        public bool CaptureActPhotos;
        public float Fov = 90f;                 // horizontal field of view, degrees
        public float LanternHeight = 0.75f;
        public float HeadBob = 0.6f;
        public float CameraShake = 0.7f;
        public bool MotionBlur;
        public bool InvertY;
        public float MouseSensitivity = 1f;
        public float PadSensitivity = 1f;
        public bool ToggleSprint;
        public bool ToggleCrouch = true;
        public bool ToggleListen;
        public float SanityEffects = 1f;        // strength of distortion post effects (accessibility)
        public bool Rumble = true;
        /// <summary>Photosensitivity: lightning, muzzle-bright flashes and strobing light are softened and slowed (read by the weather and light code).</summary>
        public bool ReduceFlashes;

        // graphics
        public int DisplayMode;                 // 0 borderless, 1 exclusive fullscreen, 2 windowed
        public int ResolutionWidth;
        public int ResolutionHeight;
        public bool VSync = true;
        public int FrameCapIndex;
        public int Quality = 3;                 // 0 very low, 1 low, 2 medium, 3 high, 4 ultra: a preset for the five options below
        public int RenderScaleIndex = 6;        // index into RenderScales (0 = automatic)
        public int Shadows = 2;                 // 0 off, 1 low, 2 medium, 3 high
        public int Fog = 2;                     // 0 simple (no volumetric light), 1 low, 2 medium, 3 high
        public bool AmbientOcclusion = true;
        public bool Bloom = true;
        public int TextureQuality = 1;          // 0 half resolution, 1 full
        public float Brightness;                // exposure compensation, EV
        public int AntiAliasing = 2;            // 0 off, 1 FXAA, 2 SMAA, 3 TAA
        public bool FilmGrain = true;
        public bool ChromaticAberration = true;
        public bool DepthOfField = true;
        /// <summary>Midtone gamma offset, -0.5..+0.5 (shown as 0.50..1.50); applied by <see cref="DisplayGamma"/> on top of Brightness.</summary>
        public float Gamma;
        /// <summary>Rain drops that run down the camera when Elis is outdoors in the rain (read by the rain code).</summary>
        public bool CameraRainDrops = true;

        // audio
        public float Master = 0.9f;
        public float Music = 0.8f;
        public float Effects = 0.9f;
        public float Voice = 1f;
        public float Ambience = 0.85f;
        public bool Limiter = true;             // dynamic range control: nothing ever spikes
        public bool Mono;
        public bool StreamerMode;

        public event Action Changed;

        public void NotifyChanged()
        {
            Apply();
            Changed?.Invoke();
        }

        public int FrameCap => FrameCaps[MathX.Clamp(FrameCapIndex, 0, FrameCaps.Length - 1)];

        /// <summary>Chosen render scale in percent; 0 means automatic.</summary>
        public int RenderScale => RenderScales[MathX.Clamp(RenderScaleIndex, 0, RenderScales.Length - 1)];

        // ------------------------------------------------------------------ quality presets
        /// <summary>What a preset sets: shadows, fog, ambient occlusion, textures, render scale index, depth of field, anti-aliasing.</summary>
        static readonly int[][] Presets =
        {
            //        shadows fog ao tex scale dof aa
            new[] {   1,      0,  0, 0,  0,    0,  1 },   // very low: automatic render scale, FXAA; the key lights keep a small
                                                          // shadow, without any shadow every object looked as if it floated
            new[] {   1,      0,  0, 1,  0,    0,  1 },   // low: automatic render scale
            new[] {   2,      1,  1, 1,  6,    1,  2 },   // medium
            new[] {   2,      2,  1, 1,  6,    1,  2 },   // high
            new[] {   3,      3,  1, 1,  6,    1,  2 },   // ultra
        };

        /// <summary>Sets the detailed graphics options to what the preset stands for.</summary>
        public void ApplyPreset(int quality)
        {
            Quality = MathX.Clamp(quality, 0, QualityCount - 1);
            var p = Presets[Quality];
            Shadows = p[0]; Fog = p[1]; AmbientOcclusion = p[2] != 0; TextureQuality = p[3]; RenderScaleIndex = p[4]; DepthOfField = p[5] != 0; AntiAliasing = p[6];
        }

        /// <summary>True when the detailed options no longer match the preset (shown as "custom").</summary>
        public bool QualityIsCustom
        {
            get
            {
                var p = Presets[MathX.Clamp(Quality, 0, QualityCount - 1)];
                return Shadows != p[0] || Fog != p[1] || AmbientOcclusion != (p[2] != 0) || TextureQuality != p[3] || RenderScaleIndex != p[4] || DepthOfField != (p[5] != 0) || AntiAliasing != p[6];
            }
        }

        // ------------------------------------------------------------------ persistence
        /// <summary>Reads the settings file (or, if it is damaged, its finished temp copy or its backup); a first start gets this machine's preset.</summary>
        public static GameSettings Load(string path)
        {
            var s = new GameSettings();
            foreach (var p in new[] { path, path + ".tmp", path + ".bak" })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    if (MiniJson.TryParse(File.ReadAllText(p), out var root) && root is Dictionary<string, object> d)
                    {
                        s.Read(d);
                        return s;
                    }
                    Game.Warn("settings unreadable, trying the next copy: " + p);
                }
                catch (Exception e)
                {
                    Game.Warn("settings unreadable: " + e.Message);
                }
            }
            s.ApplyPreset(QualityCount - 1); // New profiles start on Ultra. Stored choices take precedence.
            return s;
        }

        /// <summary>
        /// First start only: older or smaller graphics cards begin on a lighter preset (the player can
        /// raise it in Settings). 0 = very low … 4 = ultra. Integrated graphics and machines with little
        /// memory start on very low: there the render scale follows the frame rate.
        /// </summary>
        public static int FirstRunQuality(int vramMB, int ramMB, string gpuName = null, int cpuThreads = 0)
        {
            string g = (gpuName ?? "").ToLowerInvariant();
            bool integrated = (g.Contains("intel") && !g.Contains("arc")) || g.Contains("microsoft basic") || g.Contains("llvmpipe") ||
                              (g.Contains("radeon") && (g.Contains("vega") || g.Contains("r7 graphics") || g.Contains("r5 graphics") || g.Contains("hd 8") || g.Contains("hd 7")));
            if (integrated) return 0;
            if (vramMB > 0 && vramMB < 1300) return 0;
            if (ramMB > 0 && ramMB < 5000) return 0;
            if (cpuThreads > 0 && cpuThreads <= 2) return 0;
            if (vramMB > 0 && vramMB < 2300) return 1;
            if (ramMB > 0 && ramMB < 7000) return 1;
            if (vramMB > 0 && vramMB < 4500) return 2;
            if (vramMB >= 10000 && ramMB >= 15000) return 4;
            return 3;
        }

        /// <summary>Atomic write (temp file, swap, backup) like the save slots.</summary>
        public void Save(string path)
        {
            string json;
            try
            {
                json = MiniJson.Serialize(Write(), true);
            }
            catch (Exception e)
            {
                Game.Warn("settings not saved: " + e.Message);
                return;
            }
            if (!SaveService.WriteAtomic(path, json, t => MiniJson.TryParse(t, out var r) && r is Dictionary<string, object>))
                Game.Warn("settings not saved: " + path);
        }

        Dictionary<string, object> Write() => new Dictionary<string, object>
        {
            ["version"] = CurrentVersion,
            ["language"] = Language, ["languageChosen"] = LanguageChosen, ["calibrated"] = Calibrated, ["warningSeen"] = WarningSeen, ["letterSeen"] = LetterSeen,
            ["subtitles"] = Subtitles, ["subtitleSize"] = SubtitleSize, ["subtitleBackground"] = (double)SubtitleBackground,
            ["speakerNames"] = SpeakerNames, ["soundCaptions"] = SoundCaptions, ["directionArrows"] = DirectionArrows,
            ["objectiveHints"] = ObjectiveHints, ["crosshair"] = Crosshair, ["hud"] = HudVisible, ["showVersion"] = ShowVersion, ["actPhotos"] = CaptureActPhotos,
            ["fov"] = (double)Fov, ["lanternHeight"] = (double)LanternHeight, ["headBob"] = (double)HeadBob, ["cameraShake"] = (double)CameraShake, ["motionBlur"] = MotionBlur,
            ["invertY"] = InvertY, ["mouseSensitivity"] = (double)MouseSensitivity, ["padSensitivity"] = (double)PadSensitivity,
            ["toggleSprint"] = ToggleSprint, ["toggleCrouch"] = ToggleCrouch, ["toggleListen"] = ToggleListen, ["sanityEffects"] = (double)SanityEffects, ["rumble"] = Rumble,
            ["reduceFlashes"] = ReduceFlashes, ["gamma"] = (double)Gamma, ["cameraRainDrops"] = CameraRainDrops,
            ["displayMode"] = DisplayMode, ["resW"] = ResolutionWidth, ["resH"] = ResolutionHeight, ["vsync"] = VSync,
            ["frameCap"] = FrameCapIndex, ["quality"] = Quality, ["brightness"] = (double)Brightness, ["aa"] = AntiAliasing,
            ["filmGrain"] = FilmGrain, ["chromatic"] = ChromaticAberration, ["dof"] = DepthOfField,
            ["renderScale"] = RenderScaleIndex, ["shadows"] = Shadows, ["fog"] = Fog, ["ao"] = AmbientOcclusion, ["bloom"] = Bloom, ["textures"] = TextureQuality,
            ["master"] = (double)Master, ["music"] = (double)Music, ["effects"] = (double)Effects, ["voice"] = (double)Voice,
            ["ambience"] = (double)Ambience, ["limiter"] = Limiter, ["mono"] = Mono, ["streamer"] = StreamerMode,
        };

        void Read(Dictionary<string, object> d)
        {
            Language = MiniJson.Str(d, "language", Language);
            LanguageChosen = MiniJson.Bool(d, "languageChosen", LanguageChosen);
            Calibrated = MiniJson.Bool(d, "calibrated", Calibrated);
            WarningSeen = MiniJson.Bool(d, "warningSeen", WarningSeen);
            LetterSeen = MiniJson.Bool(d, "letterSeen", LetterSeen);
            Subtitles = MiniJson.Bool(d, "subtitles", Subtitles);
            SubtitleSize = MathX.Clamp(MiniJson.Int(d, "subtitleSize", SubtitleSize), 0, 3);
            SubtitleBackground = MathX.Clamp01(MiniJson.Float(d, "subtitleBackground", SubtitleBackground));
            SpeakerNames = MiniJson.Bool(d, "speakerNames", SpeakerNames);
            SoundCaptions = MiniJson.Bool(d, "soundCaptions", SoundCaptions);
            DirectionArrows = MiniJson.Bool(d, "directionArrows", DirectionArrows);
            ObjectiveHints = MiniJson.Bool(d, "objectiveHints", ObjectiveHints);
            Crosshair = MiniJson.Bool(d, "crosshair", Crosshair);
            HudVisible = MiniJson.Bool(d, "hud", HudVisible);
            ShowVersion = MiniJson.Bool(d, "showVersion", ShowVersion);
            CaptureActPhotos = MiniJson.Bool(d, "actPhotos", false);
            Fov = MathX.Clamp(MiniJson.Float(d, "fov", Fov), 70f, 120f);
            LanternHeight = MathX.Clamp01(MiniJson.Float(d, "lanternHeight", LanternHeight));
            HeadBob = MathX.Clamp01(MiniJson.Float(d, "headBob", HeadBob));
            CameraShake = MathX.Clamp01(MiniJson.Float(d, "cameraShake", CameraShake));
            MotionBlur = MiniJson.Bool(d, "motionBlur", MotionBlur);
            InvertY = MiniJson.Bool(d, "invertY", InvertY);
            MouseSensitivity = MathX.Clamp(MiniJson.Float(d, "mouseSensitivity", MouseSensitivity), 0.1f, 4f);
            PadSensitivity = MathX.Clamp(MiniJson.Float(d, "padSensitivity", PadSensitivity), 0.1f, 4f);
            ToggleSprint = MiniJson.Bool(d, "toggleSprint", ToggleSprint);
            ToggleCrouch = MiniJson.Bool(d, "toggleCrouch", ToggleCrouch);
            ToggleListen = MiniJson.Bool(d, "toggleListen", ToggleListen);
            SanityEffects = MathX.Clamp01(MiniJson.Float(d, "sanityEffects", SanityEffects));
            Rumble = MiniJson.Bool(d, "rumble", Rumble);
            ReduceFlashes = MiniJson.Bool(d, "reduceFlashes", ReduceFlashes);
            Gamma = MathX.Clamp(MiniJson.Float(d, "gamma", Gamma), -0.5f, 0.5f);
            CameraRainDrops = MiniJson.Bool(d, "cameraRainDrops", CameraRainDrops);
            DisplayMode = MathX.Clamp(MiniJson.Int(d, "displayMode", DisplayMode), 0, 2);
            ResolutionWidth = MiniJson.Int(d, "resW", 0);
            ResolutionHeight = MiniJson.Int(d, "resH", 0);
            if (ResolutionWidth < 320 || ResolutionWidth > 32768 || ResolutionHeight < 200 || ResolutionHeight > 32768)
                ResolutionWidth = ResolutionHeight = 0;
            VSync = MiniJson.Bool(d, "vsync", VSync);
            FrameCapIndex = MathX.Clamp(MiniJson.Int(d, "frameCap", FrameCapIndex), 0, FrameCaps.Length - 1);
            int version = MiniJson.Int(d, "version", 1);
            int q = MiniJson.Int(d, "quality", Quality);
            if (version < 2) q += 1;            // 0.3.x: 0 low … 3 ultra
            ApplyPreset(q);                     // files from before 1.0.0 have no detailed options: take the preset's
            RenderScaleIndex = MathX.Clamp(MiniJson.Int(d, "renderScale", RenderScaleIndex), 0, RenderScales.Length - 1);
            Shadows = MathX.Clamp(MiniJson.Int(d, "shadows", Shadows), 0, 3);
            Fog = MathX.Clamp(MiniJson.Int(d, "fog", Fog), 0, 3);
            AmbientOcclusion = MiniJson.Bool(d, "ao", AmbientOcclusion);
            Bloom = MiniJson.Bool(d, "bloom", Bloom);
            TextureQuality = MathX.Clamp(MiniJson.Int(d, "textures", TextureQuality), 0, 1);
            Brightness = MathX.Clamp(MiniJson.Float(d, "brightness", Brightness), -2f, 2f);
            AntiAliasing = MathX.Clamp(MiniJson.Int(d, "aa", AntiAliasing), 0, 3);
            FilmGrain = MiniJson.Bool(d, "filmGrain", FilmGrain);
            ChromaticAberration = MiniJson.Bool(d, "chromatic", ChromaticAberration);
            DepthOfField = MiniJson.Bool(d, "dof", DepthOfField);
            Master = MathX.Clamp01(MiniJson.Float(d, "master", Master));
            Music = MathX.Clamp01(MiniJson.Float(d, "music", Music));
            Effects = MathX.Clamp01(MiniJson.Float(d, "effects", Effects));
            Voice = MathX.Clamp01(MiniJson.Float(d, "voice", Voice));
            Ambience = MathX.Clamp01(MiniJson.Float(d, "ambience", Ambience));
            Limiter = MiniJson.Bool(d, "limiter", Limiter);
            Mono = MiniJson.Bool(d, "mono", Mono);
            StreamerMode = MiniJson.Bool(d, "streamer", StreamerMode);
        }

        // ------------------------------------------------------------------ apply to the engine
        int _appliedW, _appliedH, _appliedMode = -1;

        /// <summary>Less than 3.5 GB of system memory: textures stay at half size or smaller, whatever the setting says.</summary>
        public static bool LowMemory => SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500;
        /// <summary>Less than 2.6 GB (a 2 GB machine): quarter-size textures.</summary>
        public static bool VeryLowMemory => SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 2600;

        public void Apply()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : (FrameCap > 0 ? FrameCap : -1);
            QualitySettings.anisotropicFiltering = Quality >= 3 ? AnisotropicFiltering.ForceEnable : (Quality >= 1 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable);
            int mip = TextureQuality == 0 ? 1 : 0;
            if (LowMemory) mip = Mathf.Max(mip, VeryLowMemory ? 2 : 1);   // memory guard for 2-3 GB machines
            QualitySettings.globalTextureMipmapLimit = mip;
            QualitySettings.lodBias = Quality <= 1 ? 0.8f : (Quality == 2 ? 1f : (Quality == 3 ? 1.5f : 2f));
            DisplayGamma.Apply(Gamma);

            if (!Application.isEditor)
            {
                var mode = DisplayMode == 1 ? FullScreenMode.ExclusiveFullScreen : (DisplayMode == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
                int w = ResolutionWidth > 0 ? ResolutionWidth : Screen.currentResolution.width;
                int h = ResolutionHeight > 0 ? ResolutionHeight : Screen.currentResolution.height;
                if (w != _appliedW || h != _appliedH || (int)mode != _appliedMode)
                {
                    Screen.SetResolution(w, h, mode);
                    _appliedW = w;
                    _appliedH = h;
                    _appliedMode = (int)mode;
                }
            }
        }

        public void ResetSection(string section)
        {
            var d = new GameSettings();
            switch (section)
            {
                case "gameplay":
                    Subtitles = d.Subtitles; SubtitleSize = d.SubtitleSize; SubtitleBackground = d.SubtitleBackground; SpeakerNames = d.SpeakerNames;
                    SoundCaptions = d.SoundCaptions; DirectionArrows = d.DirectionArrows; ObjectiveHints = d.ObjectiveHints; Crosshair = d.Crosshair;
                    HudVisible = d.HudVisible; Fov = d.Fov; LanternHeight = d.LanternHeight; HeadBob = d.HeadBob; CameraShake = d.CameraShake; InvertY = d.InvertY;
                    MouseSensitivity = d.MouseSensitivity; PadSensitivity = d.PadSensitivity; ToggleSprint = d.ToggleSprint; ToggleCrouch = d.ToggleCrouch;
                    ToggleListen = d.ToggleListen; SanityEffects = d.SanityEffects; ShowVersion = d.ShowVersion; CaptureActPhotos = false; Rumble = d.Rumble;
                    ReduceFlashes = d.ReduceFlashes; Mono = d.Mono; StreamerMode = d.StreamerMode;
                    break;
                case "graphics":
                    VSync = d.VSync; FrameCapIndex = d.FrameCapIndex; Brightness = d.Brightness; Gamma = d.Gamma; CameraRainDrops = d.CameraRainDrops;
                    FilmGrain = d.FilmGrain; ChromaticAberration = d.ChromaticAberration; Bloom = d.Bloom; MotionBlur = d.MotionBlur;
                    DisplayMode = d.DisplayMode;
                    ResolutionWidth = ResolutionHeight = 0;
                    ApplyPreset(QualityCount - 1);
                    break;
                case "audio":
                    Master = d.Master; Music = d.Music; Effects = d.Effects; Voice = d.Voice; Ambience = d.Ambience; Limiter = d.Limiter; Mono = d.Mono; StreamerMode = d.StreamerMode;
                    break;
            }
            NotifyChanged();
        }
    }
}
