using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The calls the game needs from Steamworks. The real implementation (docs/steam/steamworks_bridge/SteamworksBackend.cs, copied into Runtime/Core/Steam/ once Steamworks.NET is installed) lives in
    /// its own assembly that only compiles when Steamworks.NET is installed (STEAMWORKS_NET), so this project builds and
    /// runs without the package: then there is simply no backend and every Steam call is a no-op.
    /// </summary>
    public interface ISteamBackend
    {
        /// <summary>SteamAPI.RestartAppIfNecessary: true means Steam is relaunching the game and this process must quit.</summary>
        bool RestartAppIfNecessary(uint appId);
        bool Init(out string error);
        void RunCallbacks();
        void Shutdown();
        bool GetAchievement(string apiName, out bool achieved);
        bool SetAchievement(string apiName);
        bool ClearAchievement(string apiName);
        bool StoreStats();
        /// <summary>SteamApps.GetCurrentGameLanguage: Steam's language name ("english", "turkish", "schinese", ...).</summary>
        string GameLanguage();
        bool OverlayEnabled();
        uint AppId();
        event Action<bool> OverlayActivated;
        event Action StatsReceived;
    }

    /// <summary>
    /// Steam for the game: init at boot, callbacks every frame (<see cref="SteamRunner"/>), shutdown on quit, every local
    /// achievement mirrored to Steam (and Steam's taken over locally), the overlay pauses the game, and the first start
    /// may follow Steam's language. Without Steamworks.NET, or when Steam is not running, all of it quietly does nothing.
    ///
    /// App id: read only from a "steam_appid.txt" file, never written in code:
    /// - next to the game's .exe (or in the project folder in the editor): Steam's own development file, used by SteamAPI.Init;
    /// - Assets/_Project/Resources/Undertow/Steam/steam_appid.txt (optional, shipped): when present, a copy started outside
    ///   Steam asks Steam to relaunch it (SteamAPI.RestartAppIfNecessary). Use 480 (Valve's "Spacewar") only for testing.
    /// </summary>
    public static class SteamService
    {
        static ISteamBackend _backend;
        static readonly HashSet<string> _pending = new HashSet<string>(StringComparer.Ordinal);
        static bool _statsSignal;
        static float _probe, _waited;
        static bool _store;
        static float _retry;
        static bool _warned;
        public static void StoreFailed()
        {
            if (!Initialized) return;
            // Steam can reject a previously accepted StoreStats asynchronously.
            _retry = 15f;
            _probe = 15f;
            _statsSignal = false;
            StatsReady = false;
            _store = true;
        }

        public static bool BackendInstalled => _backend != null;
        public static bool Initialized { get; private set; }
        /// <summary>Steam has sent this user's achievements: set and get calls work from now on.</summary>
        public static bool StatsReady { get; private set; }
        /// <summary>App id from steam_appid.txt (0 = none found).</summary>
        public static uint ConfiguredAppId { get; private set; }
        /// <summary>One line for the F3 overlay and the log.</summary>
        public static string Status { get; private set; } = "off";
        /// <summary>The Steam overlay opened (true) or closed (false).</summary>
        public static event Action<bool> OverlayChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // runs before the backend registers itself (AfterAssembliesLoaded), also with domain reload off
            _backend = null;
            _pending.Clear();
            _statsSignal = false;
            _probe = 0f;
            _waited = 0f;
            _warned = false;
            _retry = 0f;
            _store = false;
            Initialized = false;
            StatsReady = false;
            ConfiguredAppId = 0;
            Status = "off";
            OverlayChanged = null;
        }

        /// <summary>Called by the Steamworks backend assembly when it loads.</summary>
        public static void Register(ISteamBackend backend)
        {
            if (backend != null) _backend = backend;
        }

        // ---------------------------------------------------------------- lifetime
        /// <summary>Starts Steam. Returns false (and the game goes on without Steam) when it is not available.</summary>
        public static bool Init()
        {
            if (Initialized) return true;
            ConfiguredAppId = ReadAppId(out string source);
            if (_backend == null)
            {
                Status = "Steamworks.NET not installed";
                return false;
            }
            try
            {
                uint shipped = ReadShippedAppId();
                if (!Application.isEditor && shipped > 0 && _backend.RestartAppIfNecessary(shipped))
                {
                    Status = "relaunching through Steam";
                    Game.Log("Steam: started outside Steam, relaunching through the Steam client");
                    Application.Quit();
                    return false;
                }
                if (!_backend.Init(out string error))
                {
                    Status = "not running: " + error;
                    Game.Warn("Steam: " + error);
                    return false;
                }
                uint actual = SafeAppId();
                if (actual == 0 || (shipped != 0 && actual != shipped))
                {
                    Status = "Steam App ID mismatch";
                    _backend.Shutdown();
                    return false;
                }
                _backend.OverlayActivated += OnOverlay;
                _backend.StatsReceived += OnStatsReceived;
                Initialized = true;
                uint running = SafeAppId();
                Status = "on, app " + running + (ConfiguredAppId > 0 ? " (steam_appid.txt: " + source + ")" : "");
                Game.Log("Steam: " + Status);
                SteamRunner.Ensure();
                return true;
            }
            catch (Exception e)
            {
                Status = "failed: " + e.Message;
                Game.Warn("Steam init failed: " + e);
                return false;
            }
        }

        /// <summary>Every frame (SteamRunner): Steam callbacks, then queued achievements.</summary>
        public static void Tick(float dt)
        {
            if (!Initialized) return;
            try
            {
                _backend.RunCallbacks();
                _retry -= dt;
                if (!StatsReady)
                {
                    _waited += dt;
                    _probe -= dt;
                    if (!_warned && _waited > 20f)
                    {
                        Game.Warn("Steam: still waiting for user stats. Local progress retained.");
                        _warned = true;
                    }
                    if (_retry > 0 || (!_statsSignal && _probe > 0)) return;
                    _probe = _warned ? 15f : 1f;
                    if (!_statsSignal && !ProbeStats()) return;
                    if (Game.Achievements == null) return;
                    _statsSignal = false;
                    SyncAll();
                    StatsReady = true;
                    return;
                }
                if (_retry > 0) return;
                Flush();
            }
            catch (Exception e)
            {
                Game.Warn("Steam tick: " + e.Message);
            }
        }

        public static void Shutdown()
        {
            if (!Initialized) return;
            try
            {
                if (StatsReady || _store) Flush();
                _backend.OverlayActivated -= OnOverlay;
                _backend.StatsReceived -= OnStatsReceived;
                _backend.Shutdown();
            }
            catch (Exception e)
            {
                Game.Warn("Steam shutdown: " + e.Message);
            }
            Initialized = false;
            StatsReady = false;
            _pending.Clear();
            _store = _statsSignal = _warned = false;
            _probe = _waited = _retry = 0;
            Status = "off";
        }

        // ---------------------------------------------------------------- achievements
        /// <summary>Queues an achievement for Steam (set and stored on the next frame once Steam is ready).</summary>
        public static void Unlock(string apiName)
        {
            if (!Initialized || string.IsNullOrEmpty(apiName)) return;
            _pending.Add(apiName);
        }

        /// <summary>Testing: takes an achievement back on Steam.</summary>
        public static void Clear(string apiName)
        {
            if (!Initialized || string.IsNullOrEmpty(apiName)) return;
            _pending.Remove(apiName);
            try
            {
                if (_backend.ClearAchievement(apiName)) _backend.StoreStats();
            }
            catch (Exception e)
            {
                Game.Warn("Steam clear: " + e.Message);
            }
        }

        static void OnStatsReceived() => _statsSignal = true;

        static bool ProbeStats()
        {
            foreach (var a in AchievementProfile.All)
                if (_backend.GetAchievement(a.Id, out _)) return true;
            return false;
        }

        /// <summary>
        /// Two-way sync once Steam's stats are in: achievements Steam has and the profile lacks are taken over (silently),
        /// and every local one (including those unlocked before Steam was installed or while offline) is set on Steam.
        /// </summary>
        static void SyncAll()
        {
            var ach = Game.Achievements;
            if (ach == null) return;
            var fromSteam = new List<string>();
            foreach (var a in AchievementProfile.All)
            {
                if (!_backend.GetAchievement(a.Id, out bool onSteam)) continue;
                if (onSteam && !ach.Profile.IsUnlocked(a.Id)) fromSteam.Add(a.Id);
                else if (!onSteam && ach.Profile.IsUnlocked(a.Id)) _pending.Add(a.Id);
            }
            int took = ach.MergeFromPlatform(fromSteam);
            // ids Steam could not answer for (not set up in Steamworks yet) are still tried once, so the log names them
            foreach (var id in ach.Profile.Unlocked)
                if (!_backend.GetAchievement(id, out _)) _pending.Add(id);
            Game.Log($"Steam: achievements synced ({took} taken from Steam, {_pending.Count} to send)");
            Flush();
        }

        static void Flush()
        {
            if (_pending.Count > 0)
            {
                foreach (var id in new List<string>(_pending))
                {
                    try
                    {
                        if (_backend.SetAchievement(id))
                        {
                            _pending.Remove(id);
                            _store = true;
                        }
                        else _retry = 15f;
                    }
                    catch (Exception e)
                    {
                        Game.Warn("Steam: achievement " + id + ": " + e.Message);
                        _retry = 15f;
                    }
                }
            }
            if (!_store) return;
            try
            {
                if (_backend.StoreStats()) _store = false;
                else _retry = 15f;
            }
            catch (Exception e)
            {
                _retry = 15f;
                Game.Warn("Steam: StoreStats: " + e.Message);
            }
        }

        // ---------------------------------------------------------------- overlay, language
        static void OnOverlay(bool active) => OverlayChanged?.Invoke(active);

        public static bool OverlayEnabled
        {
            get
            {
                try { return Initialized && _backend.OverlayEnabled(); }
                catch (Exception) { return false; }
            }
        }

        /// <summary>The game's language code for Steam's language setting (null when Steam is off or the language is not one of ours).</summary>
        public static string LanguageCode()
        {
            if (!Initialized) return null;
            string l;
            try { l = _backend.GameLanguage(); }
            catch (Exception) { return null; }
            switch ((l ?? "").Trim().ToLowerInvariant())
            {
                case "english": return "en";
                case "turkish": return "tr";
                case "german": return "de";
                case "french": return "fr";
                case "spanish":
                case "latam": return "es";
                case "brazilian":
                case "portuguese": return "pt-BR";
                case "russian": return "ru";
                case "schinese": return "zh-Hans";
                case "japanese": return "ja";
                case "koreana": return "ko";
                default: return null;
            }
        }

        static uint SafeAppId()
        {
            try { return _backend.AppId(); }
            catch (Exception) { return 0; }
        }

        // ---------------------------------------------------------------- app id
        /// <summary>The app id in the development steam_appid.txt (next to the .exe, or the project folder in the editor).</summary>
        static uint ReadAppId(out string source)
        {
            source = "";
            try
            {
                // Windows/Linux player: <Game>_Data/.. is the .exe folder; editor: Assets/.. is the project folder
                var dir = Path.GetDirectoryName(Application.dataPath);
                var p = dir != null ? Path.Combine(dir, "steam_appid.txt") : null;
                if (p != null && File.Exists(p))
                {
                    source = p;
                    return Parse(File.ReadAllText(p));
                }
            }
            catch (Exception e)
            {
                Game.Warn("steam_appid.txt unreadable: " + e.Message);
            }
            uint shipped = ReadShippedAppId();
            if (shipped > 0) source = "Resources/Undertow/Steam/steam_appid.txt";
            return shipped;
        }

        /// <summary>Optional shipped copy: Assets/_Project/Resources/Undertow/Steam/steam_appid.txt (a TextAsset).</summary>
        static uint ReadShippedAppId()
        {
            var t = Resources.Load<TextAsset>("Undertow/Steam/steam_appid");
            return t != null ? Parse(t.text) : 0u;
        }

        static uint Parse(string text)
        {
            var s = (text ?? "").Trim();
            return uint.TryParse(s, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) ? id : 0u;
        }
    }

    /// <summary>Local achievements go to Steam through this.</summary>
    public sealed class SteamAchievements : IPlatformAchievements
    {
        public bool Available => SteamService.Initialized;
        public void Unlock(string id) => SteamService.Unlock(id);
    }
}
