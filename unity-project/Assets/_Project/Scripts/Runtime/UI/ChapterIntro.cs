using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Chapter intros, played by <see cref="SceneFlow"/> between the loading card and the first picture of an act.
    /// A new game gets Adrian's narration on black and then the Act I title card; Acts II-IV get a shorter card
    /// (number, name, one line) the first time a save reaches them. Loading a save never plays one.
    /// The act is begun by SceneFlow only after this returns, so nothing runs behind it; SceneFlow also holds
    /// the UI in cinematic mode meanwhile (no gameplay input, no pause menu). Any key skips after half a second.
    /// </summary>
    public static class ChapterIntro
    {
        const float SkipAfter = 0.5f;
        static readonly string[] NarrationKeys = { "ui.intro.line1", "ui.intro.line2", "ui.intro.line3" };
        static readonly string[] CjkNumbers = { "一", "二", "三", "四" };
        static RectTransform _active;

        /// <summary>
        /// Takes down whatever is left of an intro. SceneFlow calls it after every intro: if a step ever threw, the
        /// black layer (drawn above the fade) must not stay over the chapter.
        /// </summary>
        public static void Abort()
        {
            if (_active != null) Object.Destroy(_active.gameObject);
            _active = null;
        }

        /// <summary>The intro for act <paramref name="actId"/>; <paramref name="full"/> adds the narration before the card.</summary>
        public static IEnumerator Play(int actId, bool full)
        {
            var ui = Game.UI;
            var def = ContentDb.Act(actId);
            if (ui == null || def == null) yield break;
            var run = new Run();
            Abort();
            run.Layer = UIKit.Stretch(UIKit.Rect(ui.OverlayLayer, "ChapterIntro"));
            _active = run.Layer;
            try
            {
                var bg = UIKit.Image(run.Layer, "Bg", Color.black);
                UIKit.Stretch((RectTransform)bg.transform);
                // the fade overlay sits above the world: draw the intro above the fade (nothing here takes clicks)
                run.Layer.SetAsLastSibling();
                var skip = UIKit.Label(run.Layer, "Skip", Game.Loc["boot.press_any"], 20, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
                UIKit.Anchor((RectTransform)skip.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(1400f, 40f));
                run.Hint = skip.gameObject.AddComponent<CanvasGroup>();
                run.Hint.alpha = 0f;

                if (full)
                {
                    // a moment of plain black first, then the storm far off and Adrian's voice in the dark
                    yield return run.Wait(0.9f);
                    if (!run.Skipped) Game.Audio?.Play2D("sfx_thunder_1", Bus.Effects, 0.32f);
                    for (int i = 0; i < NarrationKeys.Length && !run.Skipped; i++)
                    {
                        var card = UIKit.Stretch(UIKit.Rect(run.Layer, "Line" + i));
                        var group = card.gameObject.AddComponent<CanvasGroup>();
                        group.alpha = 0f;
                        var t = UIKit.Label(card, "Text", Game.Loc[NarrationKeys[i]], 40, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Ink);
                        t.fontStyle = FontStyle.Italic;
                        t.lineSpacing = 1.2f;
                        UIKit.Anchor((RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1440f, 260f));
                        if (i == 2) Game.Audio?.Play2D("sfx_hull_creak_2", Bus.Effects, 0.28f);
                        yield return run.Show(group, 1.4f, 3.4f, 1.1f);
                        Object.Destroy(card.gameObject);
                        if (!run.Skipped) yield return run.Wait(0.35f);
                    }
                }
                if (!run.Skipped) yield return TitleCard(run, def, actId, full);
            }
            finally
            {
                if (run.Layer != null) Object.Destroy(run.Layer.gameObject);
                if (_active == run.Layer) _active = null;
            }
        }

        static IEnumerator TitleCard(Run run, ActDef def, int actId, bool full)
        {
            var card = UIKit.Stretch(UIKit.Rect(run.Layer, "Title"));
            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            int n = Mathf.Clamp(actId, 1, 4);
            string number = Game.Loc.F("ui.intro.act", Numeral(n));
            var num = UIKit.Label(card, "Number", number, 34, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Accent);
            UIKit.Anchor((RectTransform)num.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 132f), new Vector2(1200f, 56f));
            var name = UIKit.Label(card, "Name", Game.Loc[def.NameKey], 92, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Ink);
            // long names shrink to one line instead of running into the rule below
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 48;
            name.resizeTextMaxSize = 92;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Anchor((RectTransform)name.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(1700f, 124f));
            var rule = UIKit.Image(card, "Rule", UIKit.Accent);
            var ruleRt = (RectTransform)rule.transform;
            UIKit.Anchor(ruleRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(0f, 2f));
            var line = UIKit.Label(card, "Line", Game.Loc[def.LineKey], 32, FontRole.Document, TextAnchor.UpperCenter, UIKit.Dim);
            line.fontStyle = FontStyle.Italic;
            UIKit.Anchor((RectTransform)line.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(1500f, 100f));
            Game.Audio?.Play2D(CueFor(n), Bus.Effects, full ? 0.55f : 0.45f);
            float hold = full ? 4.6f : 3.8f;
            yield return run.Show(group, 1.5f, hold, 1.3f, ruleRt);
            Object.Destroy(card.gameObject);
        }

        /// <summary>"I".."IV"; Chinese and Japanese write 第一幕, Korean 제1막.</summary>
        static string Numeral(int n)
        {
            var lang = Game.Loc.Language;
            if (lang != null && lang.Code == "ko") return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (lang != null && lang.Cjk) return CjkNumbers[n - 1];
            return ChapterSelect.RomanAct(n);
        }

        /// <summary>One sound per chapter: the ship's bell, the wrecks groaning, the port's clock, the deep.</summary>
        static string CueFor(int act)
        {
            switch (act)
            {
                case 2: return "sfx_hull_groan_big";
                case 3: return "sfx_clock_chime";
                case 4: return "sfx_whale_far";
                default: return "sfx_ship_bell";
            }
        }

        /// <summary>Timing and skip state shared by the steps of one intro.</summary>
        sealed class Run
        {
            public RectTransform Layer;
            public CanvasGroup Hint;
            public bool Skipped;
            float _elapsed;

            /// <summary>Advances the clock one frame; true when the player skipped.</summary>
            bool Step()
            {
                _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                // the hint comes up gently once skipping is allowed
                if (Hint != null) Hint.alpha = Mathf.Clamp01((_elapsed - SkipAfter) / 0.8f) * 0.85f;
                if (!Skipped && _elapsed > SkipAfter && BootSequence.AnyPressed()) Skipped = true;
                return Skipped;
            }

            public IEnumerator Wait(float seconds)
            {
                for (float e = 0f; e < seconds; e += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
                {
                    if (Step()) yield break;
                    yield return null;
                }
            }

            /// <summary>Fades a group in, holds it, fades it out. A rule, if given, draws itself outwards from the middle.</summary>
            public IEnumerator Show(CanvasGroup group, float fadeIn, float hold, float fadeOut, RectTransform rule = null)
            {
                float total = fadeIn + hold + fadeOut;
                for (float e = 0f; e < total; e += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
                {
                    float a = e < fadeIn ? e / fadeIn : (e > total - fadeOut ? (total - e) / fadeOut : 1f);
                    if (group != null) group.alpha = Mathf.Clamp01(a);
                    if (rule != null) rule.sizeDelta = new Vector2(Mathf.SmoothStep(0f, 560f, Mathf.Clamp01((e - 0.5f) / 2.2f)), 2f);
                    if (Step()) yield break;
                    yield return null;
                }
                if (group != null) group.alpha = 0f;
            }
        }
    }
}
