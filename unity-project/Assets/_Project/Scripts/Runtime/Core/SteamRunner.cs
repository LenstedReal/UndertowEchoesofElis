using UnityEngine;

namespace Undertow
{
    /// <summary>
    /// Keeps Steam alive across scenes: runs Steam's callbacks every frame (also while paused: unscaled time)
    /// and shuts Steam down when the game quits. Created by <see cref="SteamService.Init"/> only when Steam started.
    /// </summary>
    public sealed class SteamRunner : MonoBehaviour
    {
        static SteamRunner _inst;

        public static void Ensure()
        {
            if (_inst != null) return;
            var go = new GameObject("[Steam]");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<SteamRunner>();
        }

        void Update() => SteamService.Tick(Time.unscaledDeltaTime);

        void OnApplicationQuit() => SteamService.Shutdown();

        void OnDestroy()
        {
            if (_inst == this) _inst = null;
        }
    }
}
