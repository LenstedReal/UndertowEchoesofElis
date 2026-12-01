using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Undertow
{
    /// <summary>A full-screen menu or panel on the screen stack.</summary>
    public abstract class UIScreen
    {
        public RectTransform Root;
        public virtual bool PausesGame => true;
        public virtual bool ShowCursor => true;
        public virtual bool DimBackground => true;
        protected Selectable FirstSelected;

        public abstract void Build(RectTransform root);
        public virtual void OnShow() => Select(FirstSelected);
        public virtual void OnHide() { }
        public virtual void Tick() { }

        /// <summary>Back / Escape / B. Default: close this screen.</summary>
        public virtual void OnBack()
        {
            UIKit.PlayBack();
            Game.UI.Pop(this);
        }

        /// <summary>Set when the language changed while this screen was covered: it rebuilds when shown again.</summary>
        public bool LanguageDirty;
        public virtual void OnLanguageChanged() => LanguageDirty = true;

        /// <summary>Rebuilds the screen in place (new language, new layout).</summary>
        public void Rebuild()
        {
            LanguageDirty = false;
            foreach (Transform c in Root) UnityEngine.Object.Destroy(c.gameObject);
            Build(Root);
            OnShow();
        }

        protected static void Select(Selectable s)
        {
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(s.gameObject);
        }
    }

    /// <summary>
    /// The single persistent canvas: HUD, screen stack, subtitles, toasts, fades and loading.
    /// Decides cursor lock and whether gameplay input is active.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform HudLayer { get; private set; }
        public RectTransform ScreenLayer { get; private set; }
        public RectTransform OverlayLayer { get; private set; }
        public Hud Hud { get; private set; }
        public Subtitles Subtitles { get; private set; }
        public Toasts Toasts { get; private set; }

        readonly List<UIScreen> _stack = new List<UIScreen>();
        Image _fade;
        Image _dim;
        RectTransform _loading;
        Text _loadTitle, _loadLine, _loadTip;
        Image _spinner;
        Image _loadBarBack, _loadBar;
        Text _version;
        RectTransform _diagPanel;
        Image _diagBg;
        Text _diag;
        int _diagFrames;
        float _diagTime;
        EventSystem _events;
        bool _hudHidden;
        float _fadeAlpha;

        public bool InGame { get; set; }
        public bool Cinematic { get; set; }
        public int ScreenCount => _stack.Count;
        public UIScreen Top => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
        public bool CanPauseNow => InGame && !Cinematic && _stack.Count == 0 && !Loading;
        public bool Loading { get; private set; }

        public static UIRoot Create(Transform parent)
        {
            var go = new GameObject("UI");
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<UIRoot>();
            ui.Build();
            return ui;
        }

        void Build()
        {
            Canvas = gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Expand: the canvas is never smaller than 1920x1080 in either direction, so nothing laid
            // out for 16:9 is cut off on 4:3, 5:4, 16:10 or 21:9 screens (extra room is left empty).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();

            var esGo = new GameObject("EventSystem");
            esGo.transform.SetParent(transform.parent, false);
            _events = esGo.AddComponent<EventSystem>();
            var module = esGo.AddComponent<InputSystemUIInputModule>();
            module.deselectOnBackgroundClick = false;

            var root = (RectTransform)transform;
            HudLayer = UIKit.Stretch(UIKit.Rect(root, "Hud"));
            _dim = UIKit.Image(root, "Dim", new Color(0, 0, 0, 0.55f));
            UIKit.Stretch((RectTransform)_dim.transform);
            _dim.enabled = false;
            ScreenLayer = UIKit.Stretch(UIKit.Rect(root, "Screens"));
            OverlayLayer = UIKit.Stretch(UIKit.Rect(root, "Overlay"));

            Hud = new Hud(HudLayer);
            Subtitles = new Subtitles(OverlayLayer);
            Toasts = new Toasts(OverlayLayer);

            _version = UIKit.Label(OverlayLayer, "Version", Game.VersionLabel, 16, FontRole.Ui, TextAnchor.LowerRight, new Color(1, 1, 1, 0.28f));
            UIKit.Anchor((RectTransform)_version.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 8), new Vector2(400, 24));

            // F3: hidden diagnostics (frame rate, graphics card, screen, place, last error) for testing on other PCs
            var diagBg = UIKit.Image(OverlayLayer, "Diagnostics", new Color(0f, 0f, 0f, 0.72f));
            diagBg.raycastTarget = false;
            _diagBg = diagBg;
            _diagPanel = (RectTransform)diagBg.transform;
            UIKit.Anchor(_diagPanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(1240, 236));
            _diag = UIKit.Label(_diagPanel, "Text", "", 19, FontRole.Ui, TextAnchor.UpperLeft, new Color(1f, 0.97f, 0.86f, 1f));
            UIKit.Stretch((RectTransform)_diag.transform, 14, 10, 14, 10);
            _diag.raycastTarget = false;
            _diag.horizontalOverflow = HorizontalWrapMode.Wrap;
            _diag.verticalOverflow = VerticalWrapMode.Truncate;
            _diagPanel.gameObject.SetActive(false);

            BuildLoading();
            _fade = UIKit.Image(OverlayLayer, "Fade", Color.black);
            UIKit.Stretch((RectTransform)_fade.transform);
            _fade.raycastTarget = false;
            SetFade(1f);

            Game.Loc.Changed += OnLanguage;
            Game.Achievements.Unlocked += a => Toasts.Achievement(a);
            Game.Settings.Changed += ApplySettings;
            ApplySettings();
        }

        void BuildLoading()
        {
            _loading = UIKit.Stretch(UIKit.Rect(OverlayLayer, "Loading"));
            var bg = _loading.gameObject.AddComponent<Image>();
            bg.color = Color.black;
            bg.raycastTarget = true;
            _loadTitle = UIKit.Label(_loading, "Title", "", 76, FontRole.Title, TextAnchor.MiddleCenter);
            UIKit.Anchor((RectTransform)_loadTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1600, 110));
            _loadLine = UIKit.Label(_loading, "Line", "", 30, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)_loadLine.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1400, 60));
            _loadLine.fontStyle = FontStyle.Italic;
            _loadTip = UIKit.Label(_loading, "Tip", "", 24, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
            UIKit.Anchor((RectTransform)_loadTip.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1400, 60));
            _loadBarBack = UIKit.Image(_loading, "BarBack", new Color(1f, 1f, 1f, 0.07f));
            UIKit.Anchor((RectTransform)_loadBarBack.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -92f), new Vector2(520f, 3f));
            _loadBar = UIKit.Image(_loadBarBack.transform, "Bar", UIKit.Accent);
            var bar = (RectTransform)_loadBar.transform;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = Vector2.zero;
            _spinner = UIKit.Image(_loading, "Spinner", UIKit.Accent, UIKit.Ring);
            UIKit.Anchor((RectTransform)_spinner.transform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-70, 70), new Vector2(46, 46));
            _loading.gameObject.SetActive(false);
        }

        void ApplySettings()
        {
            _version.enabled = Game.Settings.ShowVersion;
            Subtitles.ApplySettings();
            Hud.ApplySettings();
        }

        void OnLanguage()
        {
            var screens = _stack.ToArray();
            foreach (var s in screens) s.OnLanguageChanged();
            var top = Top;
            if (top != null && top.LanguageDirty) top.Rebuild();
            Hud.OnLanguageChanged();
        }

        // ------------------------------------------------------------------ screen stack
        public T Push<T>(T screen) where T : UIScreen
        {
            screen.Root = UIKit.Stretch(UIKit.Rect(ScreenLayer, screen.GetType().Name));
            screen.Build(screen.Root);
            foreach (var s in _stack) s.Root.gameObject.SetActive(false);
            _stack.Add(screen);
            screen.OnShow();
            RefreshMode();
            return screen;
        }

        public void Pop(UIScreen screen)
        {
            int i = _stack.IndexOf(screen);
            if (i < 0) return;
            _stack.RemoveAt(i);
            screen.OnHide();
            Destroy(screen.Root.gameObject);
            var top = Top;
            if (top != null)
            {
                top.Root.gameObject.SetActive(true);
                if (top.LanguageDirty) top.Rebuild();
                else top.OnShow();
            }
            RefreshMode();
        }

        public void PopAll()
        {
            while (_stack.Count > 0) Pop(_stack[_stack.Count - 1]);
        }

        public void Replace(UIScreen screen)
        {
            PopAll();
            Push(screen);
        }

        public void RefreshMode()
        {
            var top = Top;
            bool menu = top != null;
            bool pauses = menu && top.PausesGame && InGame;
            Game.Paused = pauses;
            Time.timeScale = pauses ? 0f : 1f;
            AudioListener.pause = pauses;
            _dim.enabled = menu && top.DimBackground && InGame;
            bool cursor = menu ? top.ShowCursor : !InGame;
            Cursor.visible = cursor && !Game.Input.UsingGamepad;
            Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
            Game.Input.SetGameplay(InGame && !menu && !Cinematic && !Loading);
            HudLayer.gameObject.SetActive(InGame && !menu && !_hudHidden && Game.Settings.HudVisible);
            if (pauses) Game.Input.StopRumble();
        }

        public void OpenPause()
        {
            if (!CanPauseNow) return;
            Push(new PauseMenu());
        }

        public void OpenJournal(int tab = 0)
        {
            if (!CanPauseNow) return;
            Push(new JournalScreen(tab));
        }

        public void Tick()
        {
            FadeTick();
            // back / cancel for the top screen (gameplay map may be disabled, read devices directly)
            var top = Top;
            bool photo = top is PhotoMode;
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame && !Game.Input.RebindBusy)
                _diagPanel.gameObject.SetActive(!_diagPanel.gameObject.activeSelf);
            if (_diagPanel.gameObject.activeSelf) DiagTick();
            // nothing of ours in a photo
            _version.enabled = Game.Settings.ShowVersion && !photo;
            _diag.enabled = !photo;
            _diagBg.enabled = !photo;
            if (top != null && !Game.Input.RebindBusy)
            {
                bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                            (Gamepad.current != null && (Gamepad.current.buttonEast.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame && top is PauseMenu));
                // the journal also closes with the key that opened it (it opened on an earlier frame: no screen was up then)
                if (!back && top is JournalScreen && Game.Input.Journal.WasPressedThisFrame()) back = true;
                if (back) top.OnBack();
                else top.Tick();
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && Game.Input.UsingGamepad)
                {
                    var sel = top.Root.GetComponentInChildren<Selectable>();
                    if (sel != null) EventSystem.current.SetSelectedGameObject(sel.gameObject);
                }
            }
            else if (CanPauseNow)
            {
                if (Game.Input.Pause.WasPressedThisFrame()) OpenPause();
                else if (Game.Input.Journal.WasPressedThisFrame()) OpenJournal();
                else if (Game.Input.Photo.WasPressedThisFrame() && Game.Act != null) Push(new PhotoMode());
                else if (Game.Input.HideHud.WasPressedThisFrame())
                {
                    _hudHidden = !_hudHidden;
                    RefreshMode();
                }
            }
            bool cursor = top != null ? top.ShowCursor : !InGame;
            Cursor.visible = cursor && !Game.Input.UsingGamepad;
            if (_loading.gameObject.activeSelf) _spinner.rectTransform.Rotate(0, 0, -240f * Time.unscaledDeltaTime);
            Hud.Tick();
            Subtitles.Tick();
            Toasts.Tick();
        }

        void DiagTick()
        {
            _diagFrames++;
            _diagTime += Time.unscaledDeltaTime;
            if (_diagTime < 0.5f && _diag.text.Length > 0) return;
            float fps = _diagTime > 0f ? _diagFrames / _diagTime : 0f;
            _diagFrames = 0;
            _diagTime = 0f;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new System.Text.StringBuilder(512);
            sb.Append("Undertow ").Append(Game.VersionLabel).Append("    ").Append(fps.ToString("0", inv)).Append(" fps  (")
              .Append((1000f / Mathf.Max(fps, 0.01f)).ToString("0.0", inv)).Append(" ms)\n");
            sb.Append("GPU  ").Append(SystemInfo.graphicsDeviceName).Append("  ·  ").Append(SystemInfo.graphicsMemorySize).Append(" MB  ·  ")
              .Append(SystemInfo.graphicsDeviceVersion).Append('\n');
            sb.Append("CPU  ").Append(SystemInfo.processorType).Append("  ·  RAM ").Append(SystemInfo.systemMemorySize).Append(" MB  ·  ")
              .Append(SystemInfo.operatingSystem).Append('\n');
            sb.Append("Screen  ").Append(Screen.width).Append('x').Append(Screen.height).Append("  ·  ").Append(Screen.fullScreenMode)
              .Append("  ·  quality ").Append(Game.Settings.Quality).Append(Game.Settings.QualityIsCustom ? "*" : "").Append("  ·  vsync ").Append(Game.Settings.VSync ? "on" : "off").Append('\n');
            sb.Append("Render  ").Append(Gfx.Scale.ToString("0", inv)).Append("%").Append(Game.Settings.RenderScale == 0 ? " auto" : "").Append(Gfx.ScaleSupported ? "" : " (not active)")
              .Append("  ·  shadows ").Append(Game.Settings.Shadows).Append("  ·  fog ").Append(Game.Settings.Fog).Append("  ·  ao ").Append(Game.Settings.AmbientOcclusion ? "on" : "off")
              .Append("  ·  ").Append(SystemInfo.graphicsDeviceType).Append('\n');
            sb.Append("Scene  ").Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            var act = Game.Act;
            if (act != null)
            {
                sb.Append("  ·  room ").Append(act.Room != null ? act.Room.Id : "-");
                if (act.Player != null)
                {
                    var p = act.Player.Feet;
                    sb.Append("  ·  ").Append(p.x.ToString("0.0", inv)).Append(", ").Append(p.y.ToString("0.0", inv)).Append(", ").Append(p.z.ToString("0.0", inv));
                }
            }
            sb.Append('\n').Append("Errors  ").Append(Game.ErrorCount);
            var last = Game.LastError;
            if (!string.IsNullOrEmpty(last)) sb.Append("  ·  ").Append(last.Length > 240 ? last.Substring(0, 240) + "…" : last);
            _diag.text = sb.ToString();
        }

        // ------------------------------------------------------------------ fades & loading
        float _fadeFrom, _fadeTo, _fadeTime, _fadeDuration;
        bool _fading;
        int _fadeGen;

        /// <summary>Sets the black overlay at once. Ends a running fade (whoever waits on it moves on).</summary>
        public void SetFade(float a)
        {
            _fading = false;
            ApplyFade(a);
        }

        void ApplyFade(float a)
        {
            _fadeAlpha = a;
            _fade.color = new Color(0, 0, 0, a);
            _fade.enabled = a > 0.001f;
            _fade.raycastTarget = a > 0.5f;
        }

        public float FadeAlpha => _fadeAlpha;

        /// <summary>
        /// Fades the black overlay to 'to' over 'seconds' (unscaled time). Yield on the result to wait for it.
        /// The wait ends when this fade is done OR when a newer Fade / SetFade replaced it, so two systems
        /// fading at the same time (a scene change and an ending, a rescue and a story moment) can never
        /// leave each other suspended. (Yielding on a Coroutine that gets stopped would hang forever.)
        /// </summary>
        public CustomYieldInstruction Fade(float to, float seconds)
        {
            int gen = ++_fadeGen;
            _fadeFrom = _fadeAlpha;
            _fadeTo = to;
            _fadeTime = 0f;
            _fadeDuration = Mathf.Max(0f, seconds);
            _fading = _fadeDuration > 0f;
            if (!_fading) ApplyFade(to);
            return new WaitWhile(() => _fading && _fadeGen == gen);
        }

        void FadeTick()
        {
            if (!_fading) return;
            // capped step: a long frame (a world being built) must not swallow the whole fade
            _fadeTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_fadeTime >= _fadeDuration)
            {
                _fading = false;
                ApplyFade(_fadeTo);
                return;
            }
            ApplyFade(Mathf.Lerp(_fadeFrom, _fadeTo, Mathf.SmoothStep(0f, 1f, _fadeTime / _fadeDuration)));
        }

        public void ShowLoading(string title, string line, string tip)
        {
            Loading = true;
            _loadTitle.text = title ?? "";
            _loadLine.text = line ?? "";
            _loadTip.text = tip ?? "";
            _loadTitle.font = UIKit.F(FontRole.Title);
            _loadLine.font = UIKit.F(FontRole.Document);
            _loadTip.font = UIKit.F(FontRole.Ui);
            SetLoadingProgress(0f);
            _loading.gameObject.SetActive(true);
            RefreshMode();
        }

        /// <summary>0..1: how far the chapter behind the loading card has been assembled.</summary>
        public void SetLoadingProgress(float p)
        {
            LoadingProgress = Mathf.Clamp01(p);
            if (_loadBar == null) return;
            float w = ((RectTransform)_loadBarBack.transform).sizeDelta.x;
            ((RectTransform)_loadBar.transform).sizeDelta = new Vector2(w * LoadingProgress, 0f);
            _loadBarBack.enabled = LoadingProgress > 0f;
            _loadBar.enabled = LoadingProgress > 0f;
        }

        public float LoadingProgress { get; private set; }

        public void HideLoading()
        {
            Loading = false;
            _loading.gameObject.SetActive(false);
            RefreshMode();
        }
    }
}
