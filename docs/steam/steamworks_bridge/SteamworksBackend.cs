// Steamworks.NET (https://github.com/rlabrecque/Steamworks.NET, MIT) behind the game's ISteamBackend.
// Copy this folder to Assets/_Project/Scripts/Runtime/Core/Steam/ after installing Steamworks.NET (docs/steam/README.md).
// This file is in its own assembly (Undertow.Steam.asmdef) that Unity only compiles when STEAMWORKS_NET is defined:
// the asmdef defines it itself as soon as the package "com.rlabrecque.steamworks.net" is installed (and Steamworks.NET's
// editor script also adds it to the project's scripting defines). Without the package the game builds and runs, Steam off.
#if STEAMWORKS_NET && !DISABLESTEAMWORKS
using System;
using UnityEngine;
using Steamworks;

namespace Undertow.SteamBridge
{
    public sealed class SteamworksBackend : ISteamBackend
    {
        // after SteamService resets its statics (SubsystemRegistration) and before Game boots (BeforeSceneLoad)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register() => SteamService.Register(new SteamworksBackend());

        // Steamworks.NET keeps a callback only while it is referenced
        Callback<GameOverlayActivated_t> _overlay;
        Callback<UserStatsReceived_t> _stats;

        public event Action<bool> OverlayActivated;
        public event Action StatsReceived;

        public bool RestartAppIfNecessary(uint appId)
        {
            try
            {
                return SteamAPI.RestartAppIfNecessary(new AppId_t(appId));
            }
            catch (DllNotFoundException e)
            {
                Debug.LogError("[Undertow] Steam: steam_api library not found next to the game: " + e.Message);
                return false;
            }
        }

        public bool Init(out string error)
        {
            error = null;
            try
            {
                if (!Packsize.Test())
                {
                    error = "Steamworks.NET was built for another platform (Packsize test failed)";
                    return false;
                }
                if (!DllCheck.Test())
                {
                    error = "steam_api library does not match Steamworks.NET (DllCheck failed)";
                    return false;
                }
                if (!SteamAPI.Init())
                {
                    error = "SteamAPI.Init() failed: Steam is not running, or the game was not started from Steam and there is no steam_appid.txt next to it";
                    return false;
                }
            }
            catch (DllNotFoundException e)
            {
                error = "steam_api library not found: " + e.Message;
                return false;
            }
            _overlay = Callback<GameOverlayActivated_t>.Create(OnOverlay);
            _stats = Callback<UserStatsReceived_t>.Create(OnStats);
            return true;
        }

        void OnOverlay(GameOverlayActivated_t e) => OverlayActivated?.Invoke(e.m_bActive != 0);

        void OnStats(UserStatsReceived_t e)
        {
            if (e.m_eResult == EResult.k_EResultOK) StatsReceived?.Invoke();
        }

        public void RunCallbacks() => SteamAPI.RunCallbacks();

        public void Shutdown()
        {
            _overlay = null;
            _stats = null;
            SteamAPI.Shutdown();
        }

        public bool GetAchievement(string apiName, out bool achieved) => SteamUserStats.GetAchievement(apiName, out achieved);
        public bool SetAchievement(string apiName) => SteamUserStats.SetAchievement(apiName);
        public bool ClearAchievement(string apiName) => SteamUserStats.ClearAchievement(apiName);
        public bool StoreStats() => SteamUserStats.StoreStats();
        public string GameLanguage() => SteamApps.GetCurrentGameLanguage();
        public bool OverlayEnabled() => SteamUtils.IsOverlayEnabled();
        public uint AppId() => SteamUtils.GetAppID().m_AppId;
    }
}
#endif
