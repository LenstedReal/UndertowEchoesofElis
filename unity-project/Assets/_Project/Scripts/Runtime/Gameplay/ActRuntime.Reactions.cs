using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Short reactions to what happens around Adrian, in three voices, subtitled in the chosen language:
    /// Adrian himself (a close lightning strike, the dark, the lantern running dry, the presence closing in, his mind slipping),
    /// Nessa's echo (when the flame dies, when he steadies himself again) and the Mimic, the false Vanessa
    /// (when his mind is breaking, when he lingers in the dark). Adrian's lines are spoken when the language has a
    /// recorded clip (vo_react_&lt;event&gt;_&lt;n&gt;_&lt;language&gt;); otherwise the speaker's hum carries them.
    /// Rate-limited so they never talk over each other, over the chapter's own lines or over a scripted moment.
    /// </summary>
    public sealed partial class ActRuntime
    {
        float _reactQuietUntil;
        float _reactStartedAt = -1f;
        readonly Dictionary<string, float> _reactAgain = new Dictionary<string, float>();
        static readonly Dictionary<string, bool> _voiceKnown = new Dictionary<string, bool>();
        bool _reactWasDark, _reactOilSaid, _reactWasLit = true;
        float _reactPresenceLast, _reactDarkFor;
        SanityTier _reactTier = SanityTier.Stable;

        public bool React(string evt, float again = 90f, VoiceKind who = VoiceKind.Adrian)
        {
            float now = Time.time;
            if (_reactStartedAt < 0f) _reactStartedAt = now;
            if (now - _reactStartedAt < 8f) return false;                 // the chapter's opening line speaks first
            if (now < _reactQuietUntil) return false;
            if (_reactAgain.TryGetValue(evt, out float t) && now < t) return false;
            if (Finishing || Game.UI == null || Game.UI.Top != null || Game.UI.Cinematic) return false;   // not over a note, a menu or a scene
            if (Game.UI.Subtitles != null && Game.UI.Subtitles.Speaking) return false;                   // never over another voice
            if (who != VoiceKind.Adrian && !Introduced(who)) return false;                               // no spoiling their first appearance
            int count = 0;
            while (count < 9 && Game.Loc.Has("voice.react_" + evt + "_" + (count + 1))) count++;
            if (count == 0) return false;
            int n = Random.Range(1, count + 1);
            string text = Game.Loc["voice.react_" + evt + "_" + n];
            float seconds = Mathf.Clamp(2.2f + text.Split(' ').Length * 0.38f, 3.5f, 6.5f);
            string clip = VoiceClipId("vo_react_" + evt + "_" + n);
            var c = clip != null ? Game.Audio.Clip(clip) : null;
            if (c != null) seconds = Mathf.Max(seconds, c.length + 0.8f);
            else clip = "vo_hum_" + who.ToString().ToLowerInvariant();
            if (who == VoiceKind.Adrian || Player == null)
            {
                Game.Audio.Play2D(clip, Bus.Voice, c != null ? 1f : 0.6f);
                Game.UI.Subtitles.Say(who, text, seconds);
            }
            else
            {
                // a whisper from just behind the shoulder: Nessa on the left, the Mimic on the right
                var back = -Player.Forward; back.y = 0f;
                if (back.sqrMagnitude < 0.01f) back = Vector3.back;
                back.Normalize();
                var side = Vector3.Cross(Vector3.up, back) * (who == VoiceKind.Echo ? 1f : -1f);
                var from = Player.EyePos + (back + side * 0.6f).normalized * 2.6f + Vector3.down * 0.3f;
                Game.Audio.PlayAt(clip, from, Bus.Voice, c != null ? 1f : 0.7f, 1f, 1.5f, 30f, true);
                Game.UI.Subtitles.Say(who, text, seconds, from);
                if (who == VoiceKind.Mimic && World != null && World.Atmos != null) Flash(0.05f);
            }
            _reactQuietUntil = now + 22f;
            _reactAgain[evt] = now + again;
            return true;
        }

        /// <summary>Echo and the Mimic speak on their own only after the story has let Adrian hear them.</summary>
        bool Introduced(VoiceKind who)
        {
            if (Act == null || Act.Id > 1) return true;
            if (who == VoiceKind.Echo) return State.Has("voice:a1_echo_first");
            if (who == VoiceKind.Mimic) return State.Has("voice:a1_mimic_first");
            return true;
        }

        /// <summary>
        /// The recording of a spoken line in the chosen language ("vo_a1_echo_first_tr"), else a language-free one
        /// ("vo_a1_echo_first"), else null (the caller falls back to the speaker's hum). Each name is looked up once, quietly.
        /// </summary>
        public static string VoiceClipId(string baseId)
        {
            if (string.IsNullOrEmpty(baseId)) return null;
            string lang = Game.Loc != null && Game.Loc.Language != null ? Game.Loc.Language.Code : "en";
            string id = baseId + "_" + lang;
            if (HasVoiceClip(id)) return id;
            if (HasVoiceClip(baseId)) return baseId;
            // 2.0: the cast speaks English (the story is set in Cornwall); other languages read their own subtitles
            return lang != "en" && HasVoiceClip(baseId + "_en") ? baseId + "_en" : null;
        }

        static bool HasVoiceClip(string id)
        {
            if (_voiceKnown.TryGetValue(id, out bool has)) return has;
            has = Resources.Load<AudioClip>("Undertow/Audio/" + id) != null;
            _voiceKnown[id] = has;
            return has;
        }

        void ReactionsTick()
        {
            if (_reactStartedAt < 0f) _reactStartedAt = Time.time;

            // the flame dies with no oil left: Nessa speaks first; otherwise Adrian notices the dark
            bool lit = Session.Lantern.Lit;
            bool died = !lit && _reactWasLit && Session.Lantern.Oil <= 0.01f;
            _reactWasLit = lit;
            bool spoke = died && React("nessa_dark", 150f, VoiceKind.Echo);
            if (InDark && !_reactWasDark && !spoke) React("dark", 120f); // on entering the dark, not while it lasts
            _reactWasDark = InDark;

            // Adrian
            bool low = Session.Lantern.Low;
            if (low && !_reactOilSaid) _reactOilSaid = React("oil", 150f);
            if (!low) _reactOilSaid = false;
            if (_presence > 0.6f && _reactPresenceLast <= 0.6f) React("presence", 100f);
            _reactPresenceLast = _presence;

            // his mind: the Mimic answers a breaking mind, Nessa a steadier one
            var tier = Session.Sanity.Tier;
            if (tier > _reactTier)
            {
                bool mimic = tier >= SanityTier.Disturbed && Random.value < 0.5f && React("mimic_sanity", 150f, VoiceKind.Mimic);
                if (!mimic) React("sanity", 120f);                        // only when it gets worse
            }
            else if (tier < _reactTier && _reactTier >= SanityTier.Disturbed) React("nessa_calm", 150f, VoiceKind.Echo);
            _reactTier = tier;

            // lingering in the dark: the Mimic
            _reactDarkFor = InDark ? _reactDarkFor + Time.deltaTime : 0f;
            if (_reactDarkFor > 25f && React("mimic_dark", 180f, VoiceKind.Mimic)) _reactDarkFor = 0f;
        }
    }
}
