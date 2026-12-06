using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The opening. First start: language and brightness, then the typed warning and photosensitivity notice,
    /// "LenstedReal Studio presents", the developer's note, a long silence, the abyss, the title and the main menu.
    /// Every later start: a short reminder card, the studio, the abyss, the title, the menu.
    /// </summary>
    public static class BootSequence
    {
        public static bool Done { get; private set; }

        public static IEnumerator Run()
        {
            var s = Game.Settings;
            Game.UI.SetFade(1f);
            PointerArt.Apply();
            // A black curtain behind the first-run screens: the menu backdrop (ship, fog, music box)
            // must not flash between language and brightness, and only appears with the menu.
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
            if (!s.Calibrated)
            {
                bool done = false;
                Game.UI.Push(new BrightnessScreen(true, () => done = true));
                yield return Game.UI.Fade(0f, 0.8f);
                while (!done) yield return null;
                yield return Game.UI.Fade(1f, 0.5f);
            }
            SaveSettings();

            // Nothing is on the screen stack from here to the menu, and UIRoot shows the pointer over an empty stack
            // outside the game: a silent hold screen keeps it hidden over the typed pages and the pictures.
            // MainMenu (Replace) takes it off again.
            Game.UI.Push(new OpeningHold());

            // the warning: typed in full the first time, a short card ever after
            bool firstWarning = !s.WarningSeen;
            yield return Notice(firstWarning);
            if (firstWarning)
            {
                s.WarningSeen = true;
                SaveSettings();
            }

            // LenstedReal Studio presents. Esc / Space / click skips the pictures (never the first-time pages).
            _skip = false;
            yield return Studio();

            bool firstLetter = !s.LetterSeen;
            if (firstLetter)
            {
                yield return Letter();
                s.LetterSeen = true;
                SaveSettings();
                // the typewriter has stopped: black and completely silent before the sea is heard
                _skip = false;
                yield return Hush(5f);
            }
            else if (!_skip) yield return Hush(0.9f);

            AudioSource hum = null;
            if (!_skip)
            {
                // a hull creaks far away, and the deep begins to hum
                Game.Audio.Play2D("sfx_hull_creak_1", Bus.Effects, 0.16f, 0.6f);
                hum = Game.Audio.Play2D("sfx_boot_rumble", Bus.Effects, 0.6f);
                yield return Hush(1.3f);
            }
            if (!_skip) yield return Abyss();
            if (!_skip) yield return Title();
            if (_skip && hum != null && hum.isPlaying) hum.Stop();
            yield return new WaitForSecondsRealtime(0.2f);   // the skip press never reaches the menu
            Done = true;
            if (curtain != null) UnityEngine.Object.Destroy(curtain.gameObject);
            Game.UI.Replace(new MainMenu());
            if (!Game.Audio.MusicPlaying) Game.Audio.PlayMusic("mus_menu", 3f, 0.8f);
            yield return Game.UI.Fade(0f, 1.8f);
        }

        /// <summary>A failing save must never stop the opening.</summary>
        static void SaveSettings()
        {
            try { Game.Settings.Save(Game.Saves.SettingsPath); }
            catch (Exception e) { Debug.LogException(e); }
        }

        static bool _skip;

        /// <summary>Esc, Space or a click (or the pad's A / Start) skips the opening.</summary>
        static bool SkipPressed()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            bool p = (k != null && (k.escapeKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                  || (m != null && m.leftButton.wasPressedThisFrame)
                  || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame));
            if (p) _skip = true;
            return p;
        }

        /// <summary>A full-screen layer above everything (also above the fade), black underneath.</summary>
        static RectTransform Layer(string name, out CanvasGroup group)
        {
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.OverlayLayer, name));
            var bg = UIKit.Image(layer, "Black", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            var content = UIKit.Stretch(UIKit.Rect(layer, "Content"));
            group = content.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            layer.SetAsLastSibling();
            return layer;
        }

        /// <summary>Fade in, hold, fade out on unscaled time; stops early on skip. tick gets the time and the 0..1 visibility.</summary>
        static IEnumerator Play(CanvasGroup g, float fadeIn, float hold, float fadeOut, System.Action<float> tick = null)
        {
            float total = fadeIn + hold + fadeOut;
            for (float e = 0f; e < total; e += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float a = e < fadeIn ? e / fadeIn : (e > total - fadeOut ? (total - e) / fadeOut : 1f);
                g.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a));
                tick?.Invoke(e);
                if (e > 0.25f && SkipPressed()) break;
                yield return null;
            }
            g.alpha = 0f;
        }

        /// <summary>Black, nothing to hear. A press ends it (and skips the pictures after it).</summary>
        static IEnumerator Hush(float seconds)
        {
            for (float e = 0f; e < seconds; e += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                if (e > 0.25f && SkipPressed()) yield break;
                yield return null;
            }
        }

        /// <summary>Dust in the dark behind the typed pages, so the black is not dead.</summary>
        static RectTransform PageLayer(string name, out CanvasGroup g, out RectTransform layer)
        {
            layer = Layer(name, out g);
            var content = (RectTransform)g.transform;
            UiDrift.Add(content, 22, 0, new Color(0.82f, 0.78f, 0.7f));
            return content;
        }

        /// <summary>
        /// The warning. First start: two typed pages (what the game contains; flashing light and headphones).
        /// Later starts: one quiet card with the photosensitivity line and the headphones line.
        /// </summary>
        static IEnumerator Notice(bool full)
        {
            var content = PageLayer("Notice", out var g, out var layer);
            var L = Game.Loc;
            if (full)
            {
                string hint = L["boot.press_any"];
                yield return BootPages.Show(content, g, new List<BootPages.Block>
                {
                    BootPages.Heading(L["boot.warn.title"]),
                    BootPages.Para(L["boot.warn.1"], 30f),
                    BootPages.Para(L["boot.warn.2"]),
                    BootPages.Para(L["boot.warn.3"]),
                }, 2.6f, true, hint);
                yield return BootPages.Show(content, g, new List<BootPages.Block>
                {
                    BootPages.Heading(L["boot.photo.title"]),
                    BootPages.Para(L["boot.photo.1"], 30f),
                    BootPages.Para(L["boot.photo.2"]),
                    BootPages.Note(L["boot.headphones"], 46f),
                }, 3f, true, hint);
            }
            else
            {
                yield return BootPages.Show(content, g, new List<BootPages.Block>
                {
                    BootPages.Heading(L["boot.photo.title"]),
                    BootPages.Para(L["boot.photo.short"], 30f),
                    BootPages.Note(L["boot.headphones"], 40f),
                }, 2.4f, false);
            }
            UnityEngine.Object.Destroy(layer.gameObject);
        }

        /// <summary>
        /// The developer's note, typed once on the very first start: a first game, a girl called Elis who went missing,
        /// and nothing more than that. The last lines are typed slowly, then the typewriter stops.
        /// </summary>
        static IEnumerator Letter()
        {
            var content = PageLayer("Letter", out var g, out var layer);
            var L = Game.Loc;
            string hint = L["boot.press_any"];
            yield return BootPages.Show(content, g, new List<BootPages.Block>
            {
                BootPages.Heading(L["boot.letter.title"]),
                BootPages.Para(L["boot.letter.1"], 34f, 22f, 0.9f),
                BootPages.Para(L["boot.letter.2"], 28f, 22f, 0.9f),
                BootPages.Para(L["boot.letter.3"], 28f, 22f, 1.1f),
                BootPages.Para(L["boot.letter.4"], 28f, 20f, 1.2f),
            }, 2.6f, true, hint);
            yield return BootPages.Show(content, g, new List<BootPages.Block>
            {
                BootPages.Para(L["boot.letter.5"], 0f, 22f, 0.9f),
                BootPages.Para(L["boot.letter.6"], 28f, 22f, 1.2f),
                BootPages.Para(L["boot.letter.7"], 28f, 12f, 0.7f),
                BootPages.Note(L["boot.letter.sign"], 44f),
            }, 3.2f, true, hint);
            UnityEngine.Object.Destroy(layer.gameObject);
        }

        /// <summary>Letter-spaced, as the studio card sets its own lettering.</summary>
        static string Spaced(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new System.Text.StringBuilder(s.Length * 3);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i + 1 < s.Length && !char.IsLowSurrogate(s[i + 1])) sb.Append(s[i] == ' ' ? "  " : " ");
            }
            return sb.ToString();
        }

        /// <summary>Scene 01: LenstedReal Studio presents, about 3.4 s. The emblem glows warm for a moment; a ship's bell, far off.</summary>
        static IEnumerator Studio()
        {
            var tex = BootCinema.Load("boot_studio");
            if (tex == null) yield break;
            var layer = Layer("StudioSplash", out var g);
            var content = (RectTransform)g.transform;
            var pic = BootCinema.Cover(content, "Studio", tex);
            var glow = UiFlicker.Add(BootCinema.AreaPx(pic.rectTransform, "EmblemGlow", tex.width, tex.height, 680, 110, 995, 440), new Vector2(0.5f, 0.5f), 420f, 0.0f);
            UiDrift.Add(content, 26, 10, new Color(0.7f, 0.85f, 0.9f));
            // "presents" in the player's language, in the gap between the studio's name and the engine line of the artwork
            // (the artwork itself, "Made with Unity" included, is never touched)
            var presentsBox = BootCinema.AreaPx(pic.rectTransform, "Presents", tex.width, tex.height, 360, 602, 1322, 648);
            var presents = UIKit.Label(presentsBox, "Text", Spaced(Game.Loc["boot.presents"]), 21, FontRole.Ui, TextAnchor.MiddleCenter, new Color(0.86f, 0.83f, 0.78f, 0f));
            UIKit.Stretch((RectTransform)presents.transform);
            presents.horizontalOverflow = HorizontalWrapMode.Overflow;
            Game.Audio.Play2D("sfx_ship_bell", Bus.Effects, 0.2f, 0.7f);
            var glowImg = glow.GetComponent<Image>();
            yield return Play(g, 0.7f, 2.0f, 0.7f, e =>
            {
                // the emblem's orange edge breathes once
                if (glowImg != null) glowImg.color = new Color(1f, 0.45f, 0.1f, 0.22f * Mathf.Sin(Mathf.Clamp01(e / 2.4f) * Mathf.PI));
                presents.color = new Color(0.86f, 0.83f, 0.78f, 0.82f * Mathf.SmoothStep(0f, 1f, (e - 0.9f) / 0.8f));
            });
            UnityEngine.Object.Destroy(layer.gameObject);
        }

        /// <summary>
        /// Scene 02: the abyss, about 5 s. Shot one drifts from the drowned woman's silhouette to the galleon under
        /// the light rays; shot two finds the diver on the seabed, his lantern flickering. Rumble and creaks, no scares.
        /// </summary>
        static IEnumerator Abyss()
        {
            var tex = BootCinema.Load("boot_cinematic_clean") ?? BootCinema.Load("boot_cinematic");
            if (tex == null) yield break;
            var layer = Layer("Abyss", out var g);
            var content = (RectTransform)g.transform;
            // shot one: the top of the key art (everything above the baked title)
            var pic = BootCinema.Cover(content, "Shot1", tex);
            var kb = pic.gameObject.AddComponent<KenBurns>();
            // the whole scene, then a slow push towards the galleon (no hard crop)
            kb.From = new Rect(0f, 0f, 1f, 1f);
            kb.To = new Rect(0.14f, 0.12f, 0.8f, 0.8f);
            kb.Seconds = 3.3f;
            kb.Shake = 0.15f;
            LightRays.Add(content, 4, 0.2f, 0.75f, 0.12f);
            UiDrift.Add(content, 34, 14, new Color(0.65f, 0.82f, 0.85f));
            Game.Audio.Play2D("sfx_hull_groan_big", Bus.Effects, 0.45f, 0.65f);
            Game.Audio.Play2D("sfx_wood_groan_1", Bus.Effects, 0.3f, 0.8f);
            yield return Play(g, 0.8f, 1.9f, 0.5f);
            if (_skip) { UnityEngine.Object.Destroy(layer.gameObject); yield break; }
            // shot two: the diver and his lantern
            kb.From = new Rect(0f, 0.04f, 0.62f, 0.62f);
            kb.To = new Rect(0.02f, 0.09f, 0.5f, 0.5f);
            kb.Seconds = 2.6f;
            kb.Shake = 0.08f;
            kb.Restart();
            UiFlicker.Add(content, new Vector2(0.38f, 0.33f), 220f, 0.4f);   // the diver's lantern
            Game.Audio.Play2D("sfx_wood_groan_2", Bus.Effects, 0.25f, 0.6f);
            yield return Play(g, 0.4f, 1.6f, 0.6f);
            UnityEngine.Object.Destroy(layer.gameObject);
        }

        /// <summary>
        /// Scene 03: the title, about 6 s. Out of the dark the trident first, then UNDERTOW under a cold metallic
        /// sheen, then ECHOES OF ELIS, and last the line "The ocean never forgets."; a deep impact under the water.
        /// The logo is the original artwork, never redrawn.
        /// </summary>
        static IEnumerator Title()
        {
            var bgTex = BootCinema.Load("boot_logo_bg");
            var parts = new[] { BootCinema.Load("logo_trident"), BootCinema.Load("logo_title"), BootCinema.Load("logo_sub") };
            if (bgTex == null || parts[0] == null || parts[1] == null || parts[2] == null) yield break;
            var layer = Layer("TitleReveal", out var g);
            var content = (RectTransform)g.transform;
            var pic = BootCinema.Cover(content, "Bg", bgTex);
            // the logo sits exactly where it is in the 1672 x 941 artwork (box 286,122 .. 1399,724)
            var box = BootCinema.AreaPx(pic.rectTransform, "Logo", 1672f, 941f, 286f, 122f, 1399f, 724f);
            var layers = new RawImage[3];
            for (int i = 0; i < 3; i++)
            {
                var rt = UIKit.Stretch(UIKit.Rect(box, "Part" + i));
                var ri = rt.gameObject.AddComponent<RawImage>();
                ri.texture = parts[i];
                ri.raycastTarget = false;
                ri.color = new Color(1f, 1f, 1f, 0f);
                layers[i] = ri;
            }
            // a narrow band of cold light that slides across the lettering once
            var sheen = UIKit.Image(box, "Sheen", new Color(0.85f, 0.9f, 0.95f, 0f));
            var shRt = (RectTransform)sheen.transform;
            shRt.anchorMin = new Vector2(0f, 0.32f);
            shRt.anchorMax = new Vector2(0f, 0.66f);
            shRt.sizeDelta = new Vector2(90f, 0f);
            shRt.localRotation = Quaternion.Euler(0, 0, -18f);
            var dotTex = BootCinema.Load("dot");
            if (dotTex != null) sheen.sprite = Sprite.Create(dotTex, new Rect(0, 0, dotTex.width, dotTex.height), new Vector2(0.5f, 0.5f));
            UiDrift.Add(content, 30, 8, new Color(0.7f, 0.8f, 0.85f));
            // the line under the logo arrives last
            var tagBox = BootCinema.AreaPx(pic.rectTransform, "Tagline", 1672f, 941f, 286f, 748f, 1399f, 820f);
            var tag = UIKit.Label(tagBox, "Text", Spaced(Game.Loc["boot.tagline"]), 27, FontRole.Title, TextAnchor.MiddleCenter, new Color(0.86f, 0.83f, 0.78f, 0f));
            UIKit.Stretch((RectTransform)tag.transform);
            tag.horizontalOverflow = HorizontalWrapMode.Overflow;
            bool hit = false;
            yield return Play(g, 0.5f, 4.6f, 0.9f, e =>
            {
                tag.color = new Color(0.86f, 0.83f, 0.78f, 0.88f * Mathf.SmoothStep(0f, 1f, (e - 2.7f) / 1.0f));
                layers[0].color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (e - 0.3f) / 0.7f));
                layers[1].color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (e - 0.9f) / 0.8f));
                layers[2].color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (e - 1.7f) / 0.7f));
                float k = Mathf.Clamp01((e - 1.0f) / 1.3f);
                shRt.anchorMin = new Vector2(k, 0.32f);
                shRt.anchorMax = new Vector2(k, 0.66f);
                sheen.color = new Color(0.85f, 0.9f, 0.95f, 0.18f * Mathf.Sin(k * Mathf.PI));
                if (!hit && e > 1.75f)
                {
                    hit = true;
                    Game.Audio.Play2D("sfx_crate_thud", Bus.Effects, 0.55f, 0.45f);
                    Game.Audio.Play2D("sfx_whale_far", Bus.Effects, 0.35f, 0.9f);
                }
            });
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

    /// <summary>
    /// Nothing to see and nothing to press. It sits on the screen stack while the opening plays so that UIRoot
    /// hides the pointer (as the old warning screen did); Back does nothing, the main menu replaces it.
    /// </summary>
    public sealed class OpeningHold : UIScreen
    {
        public override bool PausesGame => false;
        public override bool ShowCursor => false;
        public override bool DimBackground => false;
        public override void Build(RectTransform root) { Root = root; }
        public override void OnBack() { }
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
                // 2.0: each language with its country's flag
                var flag = BootCinema.Load("flag_" + l.Code);
                if (flag != null)
                {
                    var fr = UIKit.Rect(b.transform, "Flag");
                    fr.anchorMin = fr.anchorMax = new Vector2(0f, 0.5f);
                    fr.pivot = new Vector2(0f, 0.5f);
                    fr.anchoredPosition = new Vector2(34f, 0f);
                    fr.sizeDelta = new Vector2(44f, 33f);
                    var fi = fr.gameObject.AddComponent<RawImage>();
                    fi.texture = flag;
                    fi.raycastTarget = false;
                    var lrt = (RectTransform)b.Label.transform;
                    lrt.offsetMin = new Vector2(34f + 60f, lrt.offsetMin.y);
                }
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
