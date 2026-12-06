using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Entry point. Everything is created in code before the first scene loads, so every scene
    /// (even an empty one opened directly in the editor) boots into a working game.
    /// </summary>
    public static class Game
    {
        public static GameRoot Root { get; private set; }
        public static GameSettings Settings { get; private set; }
        public static Loc Loc { get; private set; }
        public static InputHub Input { get; private set; }
        public static AudioHub Audio { get; private set; }
        public static SaveService Saves { get; private set; }
        public static AchievementService Achievements { get; private set; }
        public static SceneFlow Flow { get; private set; }
        public static UIRoot UI { get; private set; }
        public static ActRuntime Act { get; internal set; }

        public static bool Booted { get; private set; }
        /// <summary>The last session did not end cleanly (crash, power cut, blue screen): this start uses the lightest settings.</summary>
        public static bool SafeStart { get; private set; }
        public static bool Paused { get; internal set; }

        /// <summary>Unscaled time the game has run (for UI animation even while paused).</summary>
        public static float RealTime => Time.unscaledTime;

        public static string VersionLabel => "v" + Application.version + (Debug.isDebugBuild ? " dev" : "");

        /// <summary>The last error or exception Unity logged (shown by the F3 overlay and the error screen).</summary>
        public static string LastError { get; private set; }
        public static int ErrorCount { get; private set; }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            ErrorCount++;
            string where = "";
            if (!string.IsNullOrEmpty(stackTrace))
            {
                int nl = stackTrace.IndexOf('\n');
                where = (nl > 0 ? stackTrace.Substring(0, nl) : stackTrace).Trim();
            }
            LastError = condition + (where.Length > 0 ? "  @ " + where : "");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Root = null;
            Settings = null;
            Loc = null;
            Input = null;
            Audio = null;
            Saves = null;
            Achievements = null;
            Flow = null;
            UI = null;
            Act = null;
            Booted = false;
            SafeStart = false;
            Paused = false;
            LastError = null;
            ErrorCount = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Booted) return;
            Booted = true;
            Application.runInBackground = false;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;

            var go = new GameObject("[Undertow]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            Root = go.AddComponent<GameRoot>();

            Saves = new SaveService();
            Settings = GameSettings.Load(Saves.SettingsPath);
            SafeStart = CheckSafeStart();
            // Steam before the language: on the very first start the game follows Steam's language setting
            SteamService.Init();
            Loc = new Loc();
            Loc.Load(!string.IsNullOrEmpty(Settings.Language) ? Settings.Language : (SteamService.LanguageCode() ?? Loc.SystemLanguageCode()));
            Input = new InputHub(Saves.BindingsPath);
            Audio = go.AddComponent<AudioHub>();
            Audio.Init();
            Achievements = new AchievementService(Saves);
            Achievements.Platform = new SteamAchievements();   // local unlocks are mirrored to Steam (no-op without it)
            SteamService.OverlayChanged += OnSteamOverlay;
            UI = UIRoot.Create(go.transform);
            Flow = go.AddComponent<SceneFlow>();
            Settings.Apply();
            Gfx.ResetAutoScale();
            if (SafeStart) UI.Toasts.Show(Loc["toast.safe_title"], Loc["toast.safe_body"], true, 10f);
            SceneManager.sceneLoaded += Flow.OnSceneLoaded;
        }

        /// <summary>Shift+Tab (the Steam overlay) pauses the game like losing focus does.</summary>
        static void OnSteamOverlay(bool active)
        {
            if (active && Act != null && !Paused && UI != null && UI.CanPauseNow) UI.OpenPause();
        }

        static string LockPath => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Saves.SettingsPath), "session.lock");

        /// <summary>
        /// A lock file lives for as long as the game runs and is removed on a normal quit. Finding it at start means
        /// the last session ended badly, so this one starts with the lightest settings (the player can raise them).
        /// </summary>
        static bool CheckSafeStart()
        {
            bool crashed = false;
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LockPath));
                crashed = System.IO.File.Exists(LockPath);
                System.IO.File.WriteAllText(LockPath, DateTime.UtcNow.ToString("o"));
            }
            catch (Exception e) { Warn("session lock: " + e.Message); }
            if (crashed)
            {
                Settings.ApplyPreset(0);
                Settings.Save(Saves.SettingsPath);
                Warn("the last session did not end cleanly: starting with the lightest settings");
            }
            return crashed;
        }

        internal static void EndSession()
        {
            try { if (Saves != null && System.IO.File.Exists(LockPath)) System.IO.File.Delete(LockPath); }
            catch (Exception e) { Warn("session lock: " + e.Message); }
        }

        public static void Log(string msg) => Debug.Log("[Undertow] " + msg);
        public static void Warn(string msg) => Debug.LogWarning("[Undertow] " + msg);
    }

    /// <summary>The persistent root object: ticks services that need Update and catches global input.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        void Update()
        {
            Game.Input?.Tick();
            Gfx.Tick(Time.unscaledDeltaTime);
            Game.UI?.Tick();
            Game.Achievements?.Tick(Time.unscaledDeltaTime);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && Game.Act != null && !Game.Paused && Game.UI != null && Game.UI.CanPauseNow) Game.UI.OpenPause();
        }

        void OnApplicationQuit()
        {
            Game.Act?.SaveCheckpointNow("quit");
            Game.Settings?.Save(Game.Saves.SettingsPath);
            Game.Achievements?.Save();
            SteamService.Shutdown();   // after the last achievement is out (SteamRunner does the same if it quits first)
            Game.EndSession();
        }
    }
}
