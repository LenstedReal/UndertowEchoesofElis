// Steamworks.NET (https://github.com/rlabrecque/Steamworks.NET, MIT) behind the game's ISteamBackend.
// The assembly is bound to the pinned Steamworks.NET package in Packages/manifest.json.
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
        Callback<UserStatsStored_t> _stored;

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
            _stored = Callback<UserStatsStored_t>.Create(result =>
            {
                if (result.m_nGameID == AppId() && result.m_eResult != EResult.k_EResultOK)
                    SteamService.StoreFailed();
            });
            return true;
        }

        void OnOverlay(GameOverlayActivated_t e) => OverlayActivated?.Invoke(e.m_bActive != 0);

        void OnStats(UserStatsReceived_t e)
        {
            if (e.m_nGameID == AppId() && e.m_steamIDUser == SteamUser.GetSteamID() && e.m_eResult == EResult.k_EResultOK) StatsReceived?.Invoke();
        }

        public void RunCallbacks() => SteamAPI.RunCallbacks();

        public void Shutdown()
        {
            _overlay?.Dispose();
            _stats?.Dispose();
            _stored?.Dispose();
            _stored = null;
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
