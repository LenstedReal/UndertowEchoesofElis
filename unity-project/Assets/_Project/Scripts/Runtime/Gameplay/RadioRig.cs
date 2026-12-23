using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: Elis's hand radio. R turns it on and off.
    /// - On: a soft hiss; now and then an old dance tune drifts in from nowhere.
    /// - Mum's voice comes through at story moments, a little older every act (the clue that time runs
    ///   differently in the fog). A call that arrives while the radio is off waits: the set clicks to tell
    ///   the player something is there, and the message plays as soon as it is switched on.
    /// - Hearing her steadies Elis (sanity up); the hiss is a sound in the dark, so leaving it on is a choice.
    /// Calls heard are stored in the save ("radio:" flags), so loading never repeats them.
    /// </summary>
    public sealed class RadioRig : MonoBehaviour
    {
        struct Call { public int Act; public float At; public string Key; public float Hold; }

        // act, seconds into the act, line key, seconds on screen
        static readonly Call[] Calls =
        {
            new Call { Act = 1, At = 25f,  Key = "radio.a1_1", Hold = 6f },
            new Call { Act = 1, At = 420f, Key = "radio.a1_2", Hold = 6f },
            new Call { Act = 1, At = 1200f, Key = "radio.a1_3", Hold = 7f },
            new Call { Act = 2, At = 40f,  Key = "radio.a2_1", Hold = 7f },
            new Call { Act = 2, At = 600f, Key = "radio.a2_2", Hold = 7f },
            new Call { Act = 2, At = 1500f, Key = "radio.a2_3", Hold = 7f },
            new Call { Act = 3, At = 40f,  Key = "radio.a3_1", Hold = 7f },
            new Call { Act = 3, At = 900f, Key = "radio.a3_2", Hold = 8f },
            new Call { Act = 4, At = 30f,  Key = "radio.a4_1", Hold = 8f },
            new Call { Act = 4, At = 700f, Key = "radio.a4_2", Hold = 8f },
        };

        public static IEnumerable<string> Heard(GameState state)
        {
            foreach (var call in Calls)
                if (state.Has("radio:" + call.Key)) yield return call.Key;
        }

        // This release has ten English performances. The selected language controls subtitles.
        public static string Recording(string key) => "vo_" + key.Replace('.', '_') + "_en";

        AudioClip _line;
        string _elapsedKey;
        const float HissVol = 0.22f;
        const float MusicVol = 0.32f;

        static RadioRig _inst;
        bool _on;
        ActRuntime _act;
        float _actTime;
        AudioSource _hiss, _music, _voice;
        float _musicIn;          // seconds until the next tune may drift in
        float _nudge;            // seconds until the next "someone is calling" click while off
        float _busy;             // seconds the current call still holds the radio

        public static bool On => _inst != null && _inst._on;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_inst != null) return;
            var go = new GameObject("RadioRig");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<RadioRig>();
        }

        void Update()
        {
            var act = Game.Act;
            // A pooled source may already be playing a footstep after the transmission ends.
            if (_voice != null && _voice.clip != _line) _voice = null;
            if (_music != null && Game.Audio != null && _music.clip != Game.Audio.Clip("mus_radio_dance")) _music = null;
            if (act != _act)
            {
                StopAll();
                // a call cut off by the end of the act, a reload or the menu stops with it
                if (_voice != null && Game.Audio != null) Game.Audio.Stop(_voice, 0.3f);
                _voice = null;
                _busy = 0f;
                _lastCall = null;
                _act = act;
                _elapsedKey = act == null ? null : "radioSeconds:" + act.State.Act;
                _actTime = act == null ? 0f : act.State.GetInt(_elapsedKey);
                _musicIn = Random.Range(90f, 160f);
                _nudge = 0f;
            }
            if (act == null || act.Player == null || Game.Input == null || Game.Audio == null) return;
            if (Game.Paused)
            {
                Mute(true);
                return;
            }
            Mute(false);

            float dt = Time.deltaTime;
            if (act.Act.Id == 1 && !act.State.Has("a1_radio"))
            {
                if (_on) { StopAll(); _on = false; }
                return;
            }
            _actTime += dt;
            int elapsed = Mathf.FloorToInt(_actTime);
            if (elapsed != act.State.GetInt(_elapsedKey)) act.State.SetInt(_elapsedKey,elapsed);
            if (_busy > 0f)
            {
                _busy -= dt;
                if (_busy <= 0f && _lastCall != null)
                {
                    act.State.Set("radio:" + _lastCall);
                    Game.Achievements.NoteRadioCall(_lastCall);
                    _lastCall = null;
                }
            }

            bool control = !act.Player.InputLocked && Game.UI.ScreenCount == 0 && !Game.UI.Cinematic && !act.Finishing;
            if (control && Game.Input.Radio != null && Game.Input.Radio.WasPressedThisFrame()) Toggle(act);
            // switched on in the last act (or before a reload): the hiss belongs to the new Elis
            if (_on && (_hiss == null || !_hiss.isPlaying || _hiss.clip == null)) _hiss = Game.Audio.Loop("sfx_radio_static", act.Player.transform, Bus.Effects, HissVol, 1f, 10f);

            if (!control || KeeperAI.Hunting || JumpScare.Running) return;
            var due = DueCall(act);
            if (_on)
            {
                if (due.Key != null && _busy <= 0f) Play(act, due);
                MusicTick(act, dt);
            }
            else if (due.Key != null)
            {
                _nudge -= dt;
                if (_nudge <= 0f)
                {
                    _nudge = 28f;
                    Game.Audio.PlayAt("sfx_radio_click", act.Player.transform.position + Vector3.up * 0.9f, Bus.Effects, 0.5f, 1f, 1f, 8f);
                    Game.Audio.PlayAt("sfx_radio_static", act.Player.transform.position + Vector3.up * 0.9f, Bus.Effects, 0.18f, 1f, 1f, 8f);
                }
            }
        }

        Call DueCall(ActRuntime act)
        {
            int id = act.Act != null ? act.Act.Id : 0;
            foreach (var c in Calls)
                if (c.Act == id && _actTime >= c.At && !act.State.Has("radio:" + c.Key) && (id != 1 || act.State.Has("a1_radio"))) return c;   // Act I: Mum calls once Elis has her radio
            return default;
        }

        void Toggle(ActRuntime act)
        {
            _on = !_on;
            var pos = act.Player.transform.position + Vector3.up * 0.9f;
            Game.Audio.PlayAt(_on ? "sfx_radio_tune" : "sfx_radio_click", pos, Bus.Effects, 0.6f, 1f, 1f, 10f);
            if (_on)
            {
                if (_hiss == null) _hiss = Game.Audio.Loop("sfx_radio_static", act.Player.transform, Bus.Effects, HissVol, 1f, 10f);
            }
            else
            {
                StopAll();
                // a call cut off half way is not lost: it plays again the next time the radio is on
                if (_busy > 0f && _lastCall != null)
                {
                    Game.Audio.Stop(_voice, 0.2f);
                    _lastCall = null;
                    _busy = 0f;
                }
                _voice = null;
            }
        }

        string _lastCall;

        void Play(ActRuntime act, Call c)
        {
            _lastCall = c.Key;

            if (_music != null) { Game.Audio.Stop(_music, 1f); _music = null; }
            var pos = act.Player.transform.position + Vector3.up * 0.9f;
            Game.Audio.PlayAt("sfx_radio_tune", pos, Bus.Effects, 0.5f, 1f, 1f, 10f);
            var clip = Recording(c.Key);
            _line = Game.Audio.Clip(clip);
            if (_line != null) c.Hold = Mathf.Max(c.Hold,_line.length);
            _busy = c.Hold + 1.5f;
            _voice = Game.Audio.PlayAt(clip, pos, Bus.Voice, 0.9f, 1f, 1f, 12f, true);
            if (Game.Loc != null) Game.UI.Subtitles.Say(VoiceKind.Ruth, Game.Loc[c.Key], c.Hold);
            // her voice steadies Elis
            var s = act.Session.Sanity;
            if (act.State.Set("radioCalm:" + c.Key)) s.Set(Mathf.Min(Balance.SanityMax, s.Value + 4f));
        }

        void MusicTick(ActRuntime act, float dt)
        {
            if (_busy > 0f || _music != null && _music.isPlaying) return;
            _music = null;
            _musicIn -= dt;
            if (_musicIn > 0f) return;
            _musicIn = Random.Range(150f, 260f);
            _music = Game.Audio.Loop("mus_radio_dance", act.Player.transform, Bus.Music, MusicVol, 1f, 10f);
            if (_music != null) _music.loop = false;
        }

        void Mute(bool m)
        {
            if (_hiss != null) _hiss.mute = m;
            if (_music != null) _music.mute = m;
            if (_voice != null) _voice.mute = m;
        }

        void StopAll()
        {
            if (Game.Audio != null)
            {
                if (_hiss != null) Game.Audio.Stop(_hiss, 0.3f);
                if (_music != null) Game.Audio.Stop(_music, 0.6f);
            }
            _hiss = null;
            _music = null;
        }
    }
}
