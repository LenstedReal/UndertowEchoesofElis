using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Adrian speaks: short first-person reactions to what happens around him (a close lightning strike, the dark,
    /// the lantern running dry, the presence closing in, his mind slipping), subtitled in the chosen language.
    /// Rate-limited so they never talk over each other or over the chapter's own lines.
    /// </summary>
    public sealed partial class ActRuntime
    {
        float _reactQuietUntil;
        float _reactStartedAt = -1f;
        readonly Dictionary<string, float> _reactAgain = new Dictionary<string, float>();
        bool _reactWasDark, _reactOilSaid;
        float _reactPresenceLast;
        SanityTier _reactTier = SanityTier.Stable;

        public bool React(string evt, float again = 90f)
        {
            float now = Time.time;
            if (_reactStartedAt < 0f) _reactStartedAt = now;
            if (now - _reactStartedAt < 8f) return false;                 // the chapter's opening line speaks first
            if (now < _reactQuietUntil) return false;
            if (_reactAgain.TryGetValue(evt, out float t) && now < t) return false;
            if (Game.UI == null || Game.UI.Top != null) return false;     // not over a note, the journal or a menu
            int count = 0;
            while (count < 9 && Game.Loc.Has("voice.react_" + evt + "_" + (count + 1))) count++;
            if (count == 0) return false;
            string key = "voice.react_" + evt + "_" + Random.Range(1, count + 1);
            Game.UI.Subtitles.Say(VoiceKind.Adrian, Game.Loc[key], 4f);
            _reactQuietUntil = now + 22f;
            _reactAgain[evt] = now + again;
            return true;
        }

        void ReactionsTick()
        {
            if (_reactStartedAt < 0f) _reactStartedAt = Time.time;
            if (InDark && !_reactWasDark) React("dark", 120f);           // on entering the dark, not while it lasts
            _reactWasDark = InDark;
            bool low = Session.Lantern.Low;
            if (low && !_reactOilSaid) _reactOilSaid = React("oil", 150f);
            if (!low) _reactOilSaid = false;
            if (_presence > 0.6f && _reactPresenceLast <= 0.6f) React("presence", 100f);
            _reactPresenceLast = _presence;
            var tier = Session.Sanity.Tier;
            if (tier > _reactTier) React("sanity", 120f);                 // only when it gets worse
            _reactTier = tier;
        }
    }
}
