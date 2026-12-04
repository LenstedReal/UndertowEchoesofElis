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
    /// Brightness calibration (first start and Settings): the classic three-mark test on black, a grey-step strip and
    /// the value in EV, all drawn as the game's darkest tones would appear at the chosen exposure. The left mark should be
    /// only just visible. Arrows / A-D / d-pad / stick change it (held: repeats), R / Y resets, Enter / A confirms, Esc / B goes back.
    /// The value is applied live (Game.Settings.Brightness, EV steps of 0.1 in -2..+2) and saved on close.
    /// </summary>
    public sealed class BrightnessScreen : UIScreen
    {
        readonly bool _first;
        readonly Action _done;
        Image[] _marks;
        Image[] _steps;
        Text _value;
        Text _hint;
        RectTransform _meterFill;
        RectTransform _meterKnob;
        bool _closed;
        bool _hintPad;
        int _held;
        float _repeatAt;
        int _builtFrame = -1;
        static readonly float[] Levels = { 0.006f, 0.018f, 0.05f };
        static readonly string[] MarkKeys = { "boot.bright.mark1", "boot.bright.mark2", "boot.bright.mark3" };
        const int StripSteps = 16;
        const float MinEv = -2f, MaxEv = 2f;
        const float MeterWidth = 460f;

        public BrightnessScreen(bool first, Action done = null)
        {
            _first = first;
            _done = done;
        }

        public override bool PausesGame => !_first;

        public override void Build(RectTransform root)
        {
            Root = root;
            // the key that opened this screen (Enter on the settings row) must not also confirm it
            _builtFrame = Time.frameCount;
            var bg = UIKit.Image(root, "Bg", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            var c = new Vector2(0.5f, 0.5f);
            // everything hangs off the middle of the 1920x1080 reference: on wider or taller screens the extra room stays black

            // ---- heading
            var title = UIKit.Label(root, "Title", Game.Loc["boot.bright.title"], 54, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Ink);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 36;
            title.resizeTextMaxSize = 54;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Anchor((RectTransform)title.transform, c, c, new Vector2(0f, 418f), new Vector2(1600f, 76f));
            UIKit.Anchor((RectTransform)UIKit.Image(root, "Rule", UIKit.Accent).transform, c, c, new Vector2(0f, 371f), new Vector2(96f, 2f));
            var body = UIKit.Label(root, "Body", Game.Loc["boot.bright.body"], 28, FontRole.Ui, TextAnchor.UpperCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)body.transform, c, new Vector2(0.5f, 1f), new Vector2(0f, 348f), new Vector2(1400f, 100f));

            // ---- the three marks on pure black, inside a corner-bracket frame
            Brackets(root, new Vector2(0f, 80f), new Vector2(1320f, 290f));
            _marks = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 420f;
                // a diamond: crisp edges are easier to judge than a soft dot
                _marks[i] = UIKit.Image(root, "Mark" + i, Color.black);
                var mr = (RectTransform)_marks[i].transform;
                UIKit.Anchor(mr, c, c, new Vector2(x, 132f), new Vector2(100f, 100f));
                mr.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var cap = UIKit.Label(root, "Caption" + i, Game.Loc[MarkKeys[i]], 22, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
                UIKit.Anchor((RectTransform)cap.transform, c, c, new Vector2(x, 2f), new Vector2(380f, 56f));
            }

            // ---- grey steps, darkest to brightest
            const float stepW = 70f, stepH = 40f;
            float stripW = StripSteps * stepW;
            UIKit.Anchor((RectTransform)UIKit.Image(root, "StripFrame", UIKit.Line).transform, c, c, new Vector2(0f, -125f), new Vector2(stripW + 4f, stepH + 4f));
            _steps = new Image[StripSteps];
            for (int i = 0; i < StripSteps; i++)
            {
                _steps[i] = UIKit.Image(root, "Step" + i, Color.black);
                UIKit.Anchor((RectTransform)_steps[i].transform, c, c, new Vector2(-stripW * 0.5f + stepW * (i + 0.5f), -125f), new Vector2(stepW, stepH));
            }

            // ---- value: arrows either side, a meter below with 0 marked
            // Confirm is created first: with a pad, the UI root selects the first button and A submits it.
            var confirm = UIKit.TextButton(root, "Confirm", Game.Loc["ui.confirm"], 30, Close, UIKit.AccentSoft);
            UIKit.Anchor(confirm, c, c, new Vector2(210f, -350f), new Vector2(380f, 70f));
            var confirmText = confirm.GetComponentInChildren<Text>();
            if (confirmText != null) confirmText.color = UIKit.Accent;
            // selected on show, so Enter / pad South submit it even before Tick sees the key
            FirstSelected = confirm.GetComponent<Button>();
            UIKit.Anchor(UIKit.TextButton(root, "Reset", Game.Loc["boot.bright.reset"], 30, () => { Unselect(); ResetValue(); }), c, c, new Vector2(-210f, -350f), new Vector2(380f, 70f));
            UIKit.Anchor(UIKit.TextButton(root, "Darker", "<", 42, () => { Unselect(); Step(-1); }), c, c, new Vector2(-240f, -215f), new Vector2(96f, 72f));
            UIKit.Anchor(UIKit.TextButton(root, "Brighter", ">", 42, () => { Unselect(); Step(1); }), c, c, new Vector2(240f, -215f), new Vector2(96f, 72f));
            _value = UIKit.Label(root, "Value", "", 46, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Anchor((RectTransform)_value.transform, c, c, new Vector2(0f, -215f), new Vector2(360f, 72f));
            var meter = UIKit.Image(root, "Meter", new Color(1f, 1f, 1f, 0.1f));
            var meterRt = (RectTransform)meter.transform;
            UIKit.Anchor(meterRt, c, c, new Vector2(0f, -282f), new Vector2(MeterWidth, 4f));
            var fill = UIKit.Image(meterRt, "Fill", UIKit.Accent);
            _meterFill = (RectTransform)fill.transform;
            UIKit.Anchor(_meterFill, c, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 4f));
            UIKit.Anchor((RectTransform)UIKit.Image(meterRt, "Zero", UIKit.Dim).transform, c, c, Vector2.zero, new Vector2(2f, 14f));
            var knob = UIKit.Image(meterRt, "Knob", UIKit.Accent, UIKit.Dot);
            _meterKnob = (RectTransform)knob.transform;
            UIKit.Anchor(_meterKnob, c, c, Vector2.zero, new Vector2(16f, 16f));

            // ---- controls
            _hint = UIKit.Label(root, "Hint", "", 22, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
            UIKit.Anchor((RectTransform)_hint.transform, c, c, new Vector2(0f, -462f), new Vector2(1760f, 44f));
            _hintPad = Game.Input != null && Game.Input.UsingGamepad;
            WriteHint();
            Refresh();
        }

        /// <summary>Four corner brackets around the test field: frames it without lighting the black around the marks.</summary>
        static void Brackets(RectTransform root, Vector2 center, Vector2 size)
        {
            const float len = 30f, w = 2f;
            var c = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sy = i < 2 ? 1f : -1f;
                var corner = new Vector2(center.x + sx * size.x * 0.5f, center.y + sy * size.y * 0.5f);
                UIKit.Anchor((RectTransform)UIKit.Image(root, "BracketH" + i, UIKit.Faint).transform, c, c, corner + new Vector2(-sx * len * 0.5f, -sy * w * 0.5f), new Vector2(len, w));
                UIKit.Anchor((RectTransform)UIKit.Image(root, "BracketV" + i, UIKit.Faint).transform, c, c, corner + new Vector2(-sx * w * 0.5f, -sy * len * 0.5f), new Vector2(w, len));
            }
        }

        void WriteHint()
        {
            if (_hint == null) return;
            string adjust = Game.Loc["boot.bright.adjust"], reset = Game.Loc["boot.bright.reset"], confirm = Game.Loc["ui.confirm"];
            string back = _first ? "" : "        " + (_hintPad ? "[B]" : "[Esc]") + "  " + Game.Loc["ui.back"];
            _hint.text = _hintPad
                ? "[<  >]  " + adjust + "        [Y]  " + reset + "        [A]  " + confirm + back
                : "[<  >]  " + adjust + "        [R]  " + reset + "        [Enter]  " + confirm + back;
        }

        /// <summary>A mouse click selects the button it hit; drop that so Enter afterwards confirms instead of clicking it again.</summary>
        static void Unselect()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && (Game.Input == null || !Game.Input.UsingGamepad)) es.SetSelectedGameObject(null);
        }

        void Step(int d)
        {
            var s = Game.Settings;
            float v = Mathf.Clamp(Mathf.Round((s.Brightness + d * 0.1f) * 10f) / 10f, MinEv, MaxEv);
            if (Mathf.Approximately(v, s.Brightness)) return;
            s.Brightness = v;
            s.NotifyChanged();
            UIKit.PlayMove();
            Refresh();
        }

        void ResetValue()
        {
            var s = Game.Settings;
            float v = new GameSettings().Brightness;
            if (Mathf.Approximately(v, s.Brightness)) return;
            s.Brightness = v;
            s.NotifyChanged();
            UIKit.PlayMove();
            Refresh();
        }

        static Color Tone(float linear, float k)
        {
            float g = Mathf.LinearToGammaSpace(Mathf.Clamp01(linear * k));
            return new Color(g, g, g, 1f);
        }

        void Refresh()
        {
            float ev = Game.Settings.Brightness;
            float k = Mathf.Pow(2f, ev);
            for (int i = 0; i < 3; i++) _marks[i].color = Tone(Levels[i], k);
            // steps from deep shadow (0.0025) up to mid-grey (about 0.6), evenly spaced in stops
            for (int i = 0; i < StripSteps; i++) _steps[i].color = Tone(0.0025f * Mathf.Pow(2f, i * (7.9f / (StripSteps - 1))), k);
            _value.text = (ev > 0.001f ? "+" : (ev < -0.001f ? "-" : "")) + Mathf.Abs(ev).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " EV";
            float x = Mathf.Clamp(ev / MaxEv, -1f, 1f) * MeterWidth * 0.5f;
            _meterFill.anchoredPosition = new Vector2(Mathf.Min(0f, x), 0f);
            _meterFill.sizeDelta = new Vector2(Mathf.Abs(x), 4f);
            _meterKnob.anchoredPosition = new Vector2(x, 0f);
        }

        public override void Tick()
        {
            if (Time.frameCount == _builtFrame) return;
            var k = Keyboard.current;
            var g = Gamepad.current;
            bool left = (k != null && (k.leftArrowKey.isPressed || k.aKey.isPressed)) || (g != null && (g.dpad.left.isPressed || g.leftStick.left.isPressed));
            bool right = (k != null && (k.rightArrowKey.isPressed || k.dKey.isPressed)) || (g != null && (g.dpad.right.isPressed || g.leftStick.right.isPressed));
            int d = left == right ? 0 : (left ? -1 : 1);
            // a press steps once; held, it repeats after a short pause
            if (d != _held)
            {
                _held = d;
                _repeatAt = Time.unscaledTime + 0.42f;
                if (d != 0) Step(d);
            }
            else if (d != 0 && Time.unscaledTime >= _repeatAt)
            {
                _repeatAt = Time.unscaledTime + 0.075f;
                Step(d);
            }
            if ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) ResetValue();
            if ((k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame)) Close();
            bool pad = Game.Input != null && Game.Input.UsingGamepad;
            if (pad != _hintPad)
            {
                _hintPad = pad;
                WriteHint();
            }
        }

        public override void OnBack() => Close();

        void Close()
        {
            if (_closed) return;
            _closed = true;
            Game.Settings.Calibrated = true;
            // a failing save must never keep the player on this screen (0.3.2 got stuck here)
            try { Game.Settings.Save(Game.Saves.SettingsPath); }
            catch (Exception e) { Debug.LogException(e); }
            UIKit.PlayConfirm();
            Game.UI.Pop(this);
            _done?.Invoke();
        }
    }
}
