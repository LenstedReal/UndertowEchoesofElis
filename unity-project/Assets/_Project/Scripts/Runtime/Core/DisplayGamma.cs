using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Undertow
{
    /// <summary>
    /// The Gamma setting: one global HDRP volume that lives for the whole session (every scene, menu included) and only
    /// holds Lift/Gamma/Gain, which nothing else in the game overrides. Positive values lift the midtones, negative
    /// values deepen them; black and white points stay where the brightness setting put them.
    /// </summary>
    public static class DisplayGamma
    {
        static Volume _volume;
        static VolumeProfile _profile;
        static LiftGammaGain _lgg;

        public static void Apply(float gamma)
        {
            gamma = Mathf.Clamp(gamma, -0.5f, 0.5f);
            if (_volume == null)
            {
                if (Mathf.Abs(gamma) < 0.001f) return;   // nothing to do until the player moves the slider
                var go = new GameObject("[DisplayGamma]");
                Object.DontDestroyOnLoad(go);
                _profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _profile.name = "DisplayGamma";
                _lgg = _profile.Add<LiftGammaGain>(false);
                _volume = go.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 100f;
                _volume.sharedProfile = _profile;
            }
            _lgg.gamma.Override(new Vector4(1f, 1f, 1f, gamma));
            _volume.weight = Mathf.Abs(gamma) < 0.001f ? 0f : 1f;
        }
    }
}
