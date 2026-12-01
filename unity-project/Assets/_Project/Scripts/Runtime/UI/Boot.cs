using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>First start: language, content warning, brightness, the studio card, then the main menu.</summary>
    public static class BootSequence
    {
        public static bool Done { get; private set; }

        public static IEnumerator Run()
        {
            var s = Game.Settings;
            Game.UI.SetFade(1f);
            PointerArt.Apply();
            // A black curtain behind the first-run screens: the menu backdrop (ship, fog, music box)
            // must not flash between language, warning and brightness, and only appears with the menu.
            var curtain = UIKit.Image(Game.UI.ScreenLayer, "BootCurtain", Color.black);
            UIKit.Stretch((RectTransform)curtain.transform);
            curtain.raycastTarget = false;
            curtain.transform.SetAsFirstSibling();
            yield return null;
            if (!s.LanguageChosen)
            {
                bool done = false;
                Game.UI.Push(new LanguageScreen(() => done = true));
                yield return Game.UI.Fade(0f, 0.8f);
                while (!done) yield return null;
                yield return Game.UI.Fade(1f, 0.4f);
            }
            if (!s.WarningSeen)
            {
                bool done = false;
                Game.UI.Push(new WarningScreen(() => done = true));
                yield return Game.UI.Fade(0f, 0.8f);
                while (!done) yield return null;
                yield return Game.UI.Fade(1f, 0.5f);
            }
            if (!s.Calibrated)
            {
                bool done = false;
                Game.UI.Push(new BrightnessScreen(true, () => done = true));
                yield return Game.UI.Fade(0f, 0.8f);
                while (!done) yield return null;
                yield return Game.UI.Fade(1f, 0.5f);
            }
            s.Save(Game.Saves.SettingsPath);
            yield return Splash();
            yield return Opening();
            Done = true;
            if (curtain != null) UnityEngine.Object.Destroy(curtain.gameObject);
            Game.UI.Replace(new MainMenu());
            if (!Game.Audio.MusicPlaying) Game.Audio.PlayMusic("mus_menu", 3f, 0.8f);
            yield return Game.UI.Fade(0f, 1.8f);
        }

        static IEnumerator Splash()
        {
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.OverlayLayer, "Splash"));
            var bg = UIKit.Image(layer, "Bg", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            var logoTex = Resources.Load<Texture2D>("Undertow/UI/lenstedreal_logo");
            if (logoTex != null && logoTex.width > 32)
            {
                var logo = UIKit.Rect(layer, "Logo");
                UIKit.Anchor(logo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(240, 240));
                logo.gameObject.AddComponent<RawImage>().texture = logoTex;
            }
            var t = UIKit.Label(layer, "Text", Game.Loc["boot.presents"], 30, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1000, 60));
            t.fontStyle = FontStyle.Italic;
            // the fade overlay sits above; draw the splash on top of it
            layer.SetAsLastSibling();
            float total = 4.2f;
            for (float e = 0f; e < total; e += Time.unscaledDeltaTime)
            {
                float a = e < 1f ? e : (e > total - 1f ? total - e : 1f);
                group.alpha = Mathf.Clamp01(a);
                if (e > 0.6f && AnyPressed()) break;
                yield return null;
            }
            UnityEngine.Object.Destroy(layer.gameObject);
        }

        /// <summary>
        /// The opening, each time the game starts: two lines on black, then the title while the ship's bell
        /// strikes once and the theme comes in. Any key skips straight to the menu.
        /// </summary>
        static IEnumerator Opening()
        {
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.OverlayLayer, "Opening"));
            var bg = UIKit.Image(layer, "Bg", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            // the fade overlay sits above; draw the opening on top of it
            layer.SetAsLastSibling();
            // nobody should have to sit through it twice
            var skip = UIKit.Label(layer, "Skip", Game.Loc["boot.press_any"], 20, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
            UIKit.Anchor((RectTransform)skip.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1200, 40));
            bool skipped = false;
            string[] lines = { Game.Loc["boot.opening.1"], Game.Loc["boot.opening.2"] };
            for (int i = 0; i < lines.Length && !skipped; i++)
            {
                var card = UIKit.Stretch(UIKit.Rect(layer, "Line" + i));
                var group = card.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                var t = UIKit.Label(card, "Text", lines[i], 40, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Ink);
                UIKit.Anchor((RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 140));
                if (i == 1) Game.Audio.Play2D("sfx_hull_creak_2", Bus.Effects, 0.3f);
                const float total = 4.4f;
                for (float e = 0f; e < total; e += Time.unscaledDeltaTime)
                {
                    float a = e < 1.3f ? e / 1.3f : (e > total - 1.1f ? (total - e) / 1.1f : 1f);
                    group.alpha = Mathf.Clamp01(a);
                    if (e > 0.5f && AnyPressed()) { skipped = true; break; }
                    yield return null;
                }
                UnityEngine.Object.Destroy(card.gameObject);
            }
            if (!skipped)
            {
                var card = UIKit.Stretch(UIKit.Rect(layer, "Title"));
                var group = card.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                var name = UIKit.Label(card, "Name", "UNDERTOW", 120, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Ink);
                UIKit.Anchor((RectTransform)name.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 44), new Vector2(1600, 180));
                var rule = UIKit.Image(card, "Rule", UIKit.Accent);
                var ruleRt = (RectTransform)rule.transform;
                UIKit.Anchor(ruleRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -56), new Vector2(0, 2));
                var sub = UIKit.Label(card, "Sub", Game.Loc["ui.subtitle"], 38, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Accent);
                UIKit.Anchor((RectTransform)sub.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -104), new Vector2(1400, 70));
                Game.Audio.Play2D("sfx_ship_bell", Bus.Effects, 0.5f);
                if (!Game.Audio.MusicPlaying) Game.Audio.PlayMusic("mus_menu", 3f, 0.8f);
                const float hold = 5.2f;
                for (float e = 0f; e < hold; e += Time.unscaledDeltaTime)
                {
                    float a = e < 1.6f ? e / 1.6f : (e > hold - 1.2f ? (hold - e) / 1.2f : 1f);
                    group.alpha = Mathf.Clamp01(a);
                    // the line under the title draws itself outwards from the middle
                    ruleRt.sizeDelta = new Vector2(Mathf.SmoothStep(0f, 520f, Mathf.Clamp01((e - 0.6f) / 2.2f)), 2f);
                    if (e > 0.5f && AnyPressed()) break;
                    yield return null;
                }
            }
            UnityEngine.Object.Destroy(layer.gameObject);
        }

        public static bool AnyPressed()
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            var m = Mouse.current;
            return (k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame) ||
                   (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame));
        }
    }

    public sealed class LanguageScreen : MenuScreen
    {
        readonly Action _done;
        public LanguageScreen(Action done) { _done = done; }
        public override bool PausesGame => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            var bg = UIKit.Image(root, "Bg", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            bg.transform.SetAsFirstSibling();
            Frame("Language  ·  Dil", "Sprache · Langue · Idioma · Язык · 语言 · 言語 · 언어", 170f);
            if (SubText != null) SubText.font = Game.Loc.NamesFont();
            if (SubText != null) SubText.fontStyle = FontStyle.Normal;
            string current = Game.Loc.Language.Code;
            Selectable pick = null;
            foreach (var l in LocTable.Languages)
            {
                var lang = l;
                var b = ButtonText(l.NativeName, () => Choose(lang.Code), false, 32);
                // Chinese, Japanese and Korean names need a font that has the characters
                if (l.Cjk) b.Label.font = Game.Loc.NamesFont();
                if (l.Code == current) pick = b;
            }
            Finish();
            if (pick != null) FirstSelected = pick;
        }

        void Choose(string code)
        {
            var s = Game.Settings;
            s.Language = code;
            s.LanguageChosen = true;
            s.Save(Game.Saves.SettingsPath);
            Game.Loc.Load(code);
            Game.UI.Pop(this);
            _done?.Invoke();
        }

        public override void OnBack() => Choose(Game.Loc.Language.Code);
    }

    public sealed class WarningScreen : UIScreen
    {
        readonly Action _done;
        float _t;
        public WarningScreen(Action done) { _done = done; }
        public override bool PausesGame => false;
        public override bool ShowCursor => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            var bg = UIKit.Image(root, "Bg", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            var title = UIKit.Label(root, "Title", Game.Loc["boot.warning.title"], 52, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Accent);
            UIKit.Anchor((RectTransform)title.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 80));
            var body = UIKit.Label(root, "Body", Game.Loc["boot.warning.body"], 30, FontRole.Document, TextAnchor.UpperCenter, UIKit.Ink);
            UIKit.Anchor((RectTransform)body.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1300, 480));
            var any = UIKit.Label(root, "Any", Game.Loc["boot.press_any"], 24, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
            UIKit.Anchor((RectTransform)any.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1000, 40));
        }

        public override void Tick()
        {
            _t += Time.unscaledDeltaTime;
            if (_t > 1.5f && BootSequence.AnyPressed()) Close();
        }

        public override void OnBack() { if (_t > 1.5f) Close(); }

        void Close()
        {
            Game.Settings.WarningSeen = true;
            Game.UI.Pop(this);
            _done?.Invoke();
        }
    }

    /// <summary>
    /// Brightness: three marks drawn as the game's darkest tones would appear at the chosen exposure.
    /// The left one should be barely visible.
    /// </summary>
    public sealed class BrightnessScreen : UIScreen
    {
        readonly bool _first;
        readonly Action _done;
        Image[] _marks;
        Text _value;
        bool _closed;
        static readonly float[] Levels = { 0.006f, 0.018f, 0.05f };

        public BrightnessScreen(bool first, Action done = null)
        {
            _first = first;
            _done = done;
        }

        public override bool PausesGame => !_first;

        public override void Build(RectTransform root)
        {
            Root = root;
            var bg = UIKit.Image(root, "Bg", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            var title = UIKit.Label(root, "Title", Game.Loc["boot.bright.title"], 50, FontRole.Title, TextAnchor.MiddleCenter);
            UIKit.Anchor((RectTransform)title.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(1400, 80));
            var body = UIKit.Label(root, "Body", Game.Loc["boot.bright.body"], 28, FontRole.Ui, TextAnchor.UpperCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)body.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(1300, 120));
            _marks = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                _marks[i] = UIKit.Image(root, "Mark" + i, Color.black, UIKit.Dot);
                UIKit.Anchor((RectTransform)_marks[i].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 320f, 0), new Vector2(200, 200));
            }
            _value = UIKit.Label(root, "Value", "", 36, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Anchor((RectTransform)_value.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(600, 60));
            var hint = UIKit.Label(root, "Hint", "<  >   " + Game.Loc["boot.bright.adjust"] + "      " + (Game.Input.UsingGamepad ? "[A]" : "[Enter]") + "  " + Game.Loc["ui.confirm"], 24, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
            UIKit.Anchor((RectTransform)hint.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1200, 40));
            // mouse and touch: a confirm button above the hint, arrows beside the value.
            // Confirm comes first: with a pad, the UI root selects the first button and A submits it.
            UIKit.Anchor(UIKit.TextButton(root, "Confirm", Game.Loc["ui.confirm"], 32, Close), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(360, 72));
            UIKit.Anchor(UIKit.TextButton(root, "Darker", "<", 44, () => Step(-1)), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240, -230), new Vector2(100, 84));
            UIKit.Anchor(UIKit.TextButton(root, "Brighter", ">", 44, () => Step(1)), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(240, -230), new Vector2(100, 84));
            Refresh();
        }

        void Step(int d)
        {
            var s = Game.Settings;
            s.Brightness = Mathf.Clamp(Mathf.Round((s.Brightness + d * 0.1f) * 10f) / 10f, -2f, 2f);
            s.NotifyChanged();
            UIKit.PlayMove();
            Refresh();
        }

        void Refresh()
        {
            float ev = Game.Settings.Brightness;
            float k = Mathf.Pow(2f, ev);
            for (int i = 0; i < 3; i++)
            {
                float lin = Mathf.Clamp01(Levels[i] * k);
                float g = Mathf.LinearToGammaSpace(lin);
                _marks[i].color = new Color(g, g, g, 1f);
            }
            _value.text = (ev >= 0 ? "+" : "") + ev.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " EV";
        }

        public override void Tick()
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            int d = 0;
            if ((k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (g != null && (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame))) d = -1;
            if ((k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (g != null && (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame))) d = 1;
            if (d != 0) Step(d);
            if ((k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame)) Close();
        }

        public override void OnBack() => Close();

        void Close()
        {
            if (_closed) return;
            _closed = true;
            Game.Settings.Calibrated = true;
            Game.Settings.Save(Game.Saves.SettingsPath);
            UIKit.PlayConfirm();
            Game.UI.Pop(this);
            _done?.Invoke();
        }
    }
}
