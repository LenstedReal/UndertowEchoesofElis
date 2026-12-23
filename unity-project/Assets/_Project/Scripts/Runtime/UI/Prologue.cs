using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Undertow
{
    /// <summary>
    /// 2.0 prologue "Signal" (14 October 2026), about 70 seconds, played by <see cref="SceneFlow"/> once for a new game,
    /// after Act I is built and before its intro (never on Continue, Load or the chapter menu). The player sees through an
    /// unnamed diver's helmet camera (he is Callum; the game does not say so until Act IV): green night vision, REC and
    /// the time code, a depth reading that falls, his breathing and his bubbles, the surface's voice ("Bring her home"),
    /// sonar pings, a wall of fog under the sea, the shape of a sunken galleon, and at last, in the fog, a small girl in a
    /// yellow raincoat with a lantern, her back to him. As the time code reaches 03:17:00 she turns her head and runs; the camera burns out white, then black,
    /// "SIGNAL LOST", "Twenty-nine years earlier". Drawn in the UI over the studio's key art (BootCinema), on unscaled
    /// time, above the fade. Esc, Space, Enter, a click or the pad's A / Start skips it.
    /// </summary>
    public static class Prologue
    {
        /// <summary>Save flag set by a new game that plays the prologue (a later load or the chapter menu never plays it).</summary>
        public const string SeenFlag = "prologue_seen";

        const float SkipAfter = 0.6f;
        const float TurnAt = 58f;                     // the girl turns her head as the time code reaches 03:17:00
        const int ClockAtTurn = 3 * 3600 + 17 * 60;
        static readonly Color Osd = new Color(0.72f, 1f, 0.72f, 0.92f);
        static readonly Color OsdDim = new Color(0.6f, 0.9f, 0.6f, 0.6f);

        static RectTransform _active;
        static SignalDive _dive;
        static readonly List<AudioSource> Loops = new List<AudioSource>();
        static Texture2D _scanTex;

        /// <summary>Takes down whatever is left (SceneFlow calls it after the prologue, also after an exception).</summary>
        public static void Abort()
        {
            if (_dive != null) Object.Destroy(_dive.gameObject);
            _dive = null;
            StopLoops(0f);
            if (_active != null) Object.Destroy(_active.gameObject);
            _active = null;
            if (_scanTex != null) Object.Destroy(_scanTex);
            _scanTex = null;
        }

        sealed class Run
        {
            public bool Skipped;
            public float T;
            public bool Step()
            {
                T += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (!Skipped && T > SkipAfter && SkipPressed()) Skipped = true;
                return Skipped;
            }
        }

        /// <summary>Esc, Space, Enter or a click (or the pad's A / Start), as the opening (BootSequence) uses them.</summary>
        static bool SkipPressed()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                || (m != null && m.leftButton.wasPressedThisFrame)
                || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame));
        }

        public static IEnumerator Play()
        {
            var ui = Game.UI;
            if (ui == null) yield break;
            Abort();
            var run = new Run();
            var layer = UIKit.Stretch(UIKit.Rect(ui.OverlayLayer, "Prologue"));
            _active = layer;
            layer.SetAsLastSibling();   // above the fade, which stays closed underneath
            var bg = UIKit.Image(layer, "Black", Color.black);
            UIKit.Stretch((RectTransform)bg.transform);
            string ambience = Game.Act != null && Game.Act.Act != null ? Game.Act.Act.Ambience : null;
            try
            {
                // ------------------------------------------------------------ build the picture
                var scene = UIKit.Stretch(UIKit.Rect(layer, "Scene"));
                var sceneGroup = scene.gameObject.AddComponent<CanvasGroup>();
                sceneGroup.alpha = 0f;
                RawImage sea = null;
                var tex = BootCinema.Load("boot_cinematic_clean") ?? BootCinema.Load("boot_cinematic");
                if (tex != null)
                {
                    sea = BootCinema.Cover(scene, "Sea", tex);
                    sea.color = new Color(0.42f, 1f, 0.5f);           // night vision: the red is gone, the teal turns green
                }
                _dive = SignalDive.Create(scene);
                var raysHolder = UIKit.Stretch(UIKit.Rect(scene, "Rays"));
                var raysGroup = raysHolder.gameObject.AddComponent<CanvasGroup>();
                LightRays.Add(raysHolder, 5, 0.22f, 0.8f, 0.16f);
                var dark = UIKit.Image(scene, "Depth", new Color(0f, 0.02f, 0f, 0f));
                UIKit.Stretch((RectTransform)dark.transform);
                UiDrift.Add(scene, 46, 14, new Color(0.7f, 1f, 0.75f));
                // the fog under the sea: a milky wall, and slow banks drifting through it
                var fog = UIKit.Image(scene, "FogWall", new Color(0.62f, 0.78f, 0.66f, 0f));
                UIKit.Stretch((RectTransform)fog.transform);
                var banks = new List<(RectTransform rt, Image img, float speed, float phase)>();
                for (int i = 0; i < 5; i++)
                {
                    var b = UIKit.Image(scene, "Bank" + i, new Color(0.7f, 0.85f, 0.72f, 0f), UIKit.Soft);
                    var brt = (RectTransform)b.transform;
                    brt.anchorMin = brt.anchorMax = new Vector2(Random.Range(0.05f, 0.95f), Random.Range(0.2f, 0.8f));
                    brt.sizeDelta = new Vector2(Random.Range(900f, 1500f), Random.Range(500f, 800f));
                    banks.Add((brt, b, Random.Range(-0.012f, 0.012f), Random.Range(0f, 6.3f)));
                }
                // the girl: far off in the fog, a little low in the frame, her lantern in her right hand
                var girlRt = UIKit.Rect(scene, "Girl");
                girlRt.anchorMin = girlRt.anchorMax = new Vector2(0.53f, 0.24f);
                girlRt.pivot = new Vector2(0.5f, 0f);
                girlRt.sizeDelta = new Vector2(150f, 300f);
                var girl = girlRt.gameObject.AddComponent<RawImage>();
                girl.raycastTarget = false;
                var girlBack = BootCinema.Load("prologue_girl_back");
                var girlTurn = BootCinema.Load("prologue_girl_turn");
                girl.texture = girlBack;
                girl.color = new Color(1f, 1f, 1f, 0f);
                var glow = UIKit.Image(scene, "Lantern", new Color(1f, 0.85f, 0.45f, 0f), UIKit.Soft);
                var glowRt = (RectTransform)glow.transform;
                glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.53f, 0.24f);
                glowRt.sizeDelta = new Vector2(120f, 120f);
                glowRt.anchoredPosition = new Vector2(46f, 96f);

                // ------------------------------------------------------------ the helmet camera on top
                var cam = UIKit.Stretch(UIKit.Rect(layer, "Camera"));
                var camGroup = cam.gameObject.AddComponent<CanvasGroup>();
                camGroup.alpha = 0f;
                var tint = UIKit.Image(cam, "Green", new Color(0.1f, 0.9f, 0.25f, 0.22f));
                UIKit.Stretch((RectTransform)tint.transform);
                var vig = UIKit.Image(cam, "Vignette", new Color(0f, 0.04f, 0f, 0.9f), UIKit.Vignette);
                UIKit.Stretch((RectTransform)vig.transform, -140, -140, -140, -140);
                _scanTex = new Texture2D(1, 4, TextureFormat.RGBA32, false);
                _scanTex.wrapMode = TextureWrapMode.Repeat;
                _scanTex.filterMode = FilterMode.Point;
                _scanTex.SetPixels32(new[] { new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 20, 0, 70), new Color32(0, 20, 0, 70) });
                _scanTex.Apply(false, false);
                var scanRt = UIKit.Stretch(UIKit.Rect(cam, "Scanlines"));
                var scan = scanRt.gameObject.AddComponent<RawImage>();
                scan.texture = _scanTex;
                scan.uvRect = new Rect(0f, 0f, 1f, 1080f / 4f);
                scan.raycastTarget = false;
                var noise = UIKit.Image(cam, "Noise", new Color(0.7f, 1f, 0.7f, 0.04f));
                UIKit.Stretch((RectTransform)noise.transform);
                var tear = UIKit.Image(cam, "Tear", new Color(0.85f, 1f, 0.85f, 0f));
                var tearRt = (RectTransform)tear.transform;
                tearRt.anchorMin = new Vector2(0f, 0.5f);
                tearRt.anchorMax = new Vector2(1f, 0.5f);
                tearRt.sizeDelta = new Vector2(0f, 14f);
                Corners(cam);
                // the camera dies in a white burn-out (plan: "the screen goes white"), softer with Reduce flashes
                var white = UIKit.Image(layer, "Burn", new Color(0.92f, 1f, 0.92f, 0f));
                UIKit.Stretch((RectTransform)white.transform);
                var rec = UIKit.Label(cam, "Rec", "", 30, FontRole.Ui, TextAnchor.UpperLeft, Osd);
                UIKit.Anchor((RectTransform)rec.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -56), new Vector2(900, 44));
                var bat = UIKit.Label(cam, "Battery", "BATT  41%", 28, FontRole.Ui, TextAnchor.UpperRight, Osd);
                UIKit.Anchor((RectTransform)bat.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -56), new Vector2(500, 44));
                var link = UIKit.Label(cam, "Link", "CH 3  ·  SURFACE LINK", 22, FontRole.Ui, TextAnchor.UpperRight, OsdDim);
                UIKit.Anchor((RectTransform)link.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -100), new Vector2(600, 34));
                var depth = UIKit.Label(cam, "Depth", "", 30, FontRole.Ui, TextAnchor.LowerLeft, Osd);
                UIKit.Anchor((RectTransform)depth.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(80, 60), new Vector2(600, 44));
                var heading = UIKit.Label(cam, "Heading", "", 22, FontRole.Ui, TextAnchor.LowerLeft, OsdDim);
                UIKit.Anchor((RectTransform)heading.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(80, 104), new Vector2(600, 34));
                // sonar: a small round screen bottom right, a ring for every ping, a blip once something answers
                var sonar = UIKit.Rect(cam, "Sonar");
                UIKit.Anchor(sonar, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-80, 60), new Vector2(170, 170));
                var sonarBg = UIKit.Image(sonar, "Disc", new Color(0f, 0.2f, 0f, 0.35f), UIKit.Dot);
                UIKit.Stretch((RectTransform)sonarBg.transform);
                var sonarEdge = UIKit.Image(sonar, "Edge", new Color(0.6f, 1f, 0.6f, 0.45f), UIKit.Ring);
                UIKit.Stretch((RectTransform)sonarEdge.transform);
                var ring = UIKit.Image(sonar, "Ping", new Color(0.7f, 1f, 0.7f, 0f), UIKit.Ring);
                var ringRt = (RectTransform)ring.transform;
                ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.5f);
                ringRt.sizeDelta = new Vector2(170f, 170f);
                var blip = UIKit.Image(sonar, "Blip", new Color(0.8f, 1f, 0.8f, 0f), UIKit.Dot);
                var blipRt = (RectTransform)blip.transform;
                blipRt.anchorMin = blipRt.anchorMax = new Vector2(0.62f, 0.78f);
                blipRt.sizeDelta = new Vector2(16f, 16f);
                var sonarText = UIKit.Label(cam, "SonarText", "", 20, FontRole.Ui, TextAnchor.LowerRight, OsdDim);
                UIKit.Anchor((RectTransform)sonarText.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-80, 236), new Vector2(500, 30));

                // ------------------------------------------------------------ words: place card, subtitles, captions, skip hint
                var place = UIKit.Label(layer, "Place", Game.Loc["ui.prologue.place"], 34, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Ink);
                place.fontStyle = FontStyle.Italic;
                UIKit.Anchor((RectTransform)place.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 120f));
                var placeGroup = place.gameObject.AddComponent<CanvasGroup>();
                placeGroup.alpha = 0f;
                var sub = UIKit.Label(layer, "Subtitle", "", 34, FontRole.Ui, TextAnchor.LowerCenter, UIKit.Ink);
                UIKit.Anchor((RectTransform)sub.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 120f));
                var shadow = sub.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
                shadow.effectDistance = new Vector2(2f, -2f);
                var subs = new Subs(sub);
                var hint = UIKit.Label(layer, "Skip", Game.Loc["ui.prologue.skip"], 20, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Faint);
                UIKit.Anchor((RectTransform)hint.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(1400f, 36f));
                var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
                hintGroup.alpha = 0f;

                // ------------------------------------------------------------ the timeline
                Game.Audio.SetAmbience("amb_prologue_deep", 3f);
                Game.Audio.Play2D("sfx_radio_static", Bus.Effects, 0.25f, 0.9f);
                Game.Audio.Play2D("amb_rain", Bus.Effects, 0.35f);
                bool splash = false, surfaceLine = false, downLine = false, contactLine = false, shipLine = false;
                bool groan = false, box = false, turned = false, cut = false, breathFast = false;
                float nextExhale = 8.8f, nextPing = 13.5f;
                AudioSource breath = null;
                // the picture's path over the key art (uv rects): the light near the surface, down into the dark,
                // through the fog to the galleon, then along its hull to the black under its stern
                var path = new[]
                {
                    (t: 3.5f, r: new Rect(0.36f, 0.62f, 0.34f, 0.34f)),
                    (t: 22f, r: new Rect(0.42f, 0.36f, 0.36f, 0.36f)),
                    (t: 34f, r: new Rect(0.3f, 0.26f, 0.62f, 0.62f)),
                    (t: 48f, r: new Rect(0.38f, 0.2f, 0.42f, 0.42f)),
                    (t: 62f, r: new Rect(0.4f, 0.22f, 0.36f, 0.36f)),
                };
                float glitch = 0f;
                const float End = TurnAt + 3.6f;     // a short black after the burn-out, then the cards
                float cutAt = 0f;
                while (run.T < End)
                {
                    float t = run.T;
                    if (_dive != null) _dive.Tick(t, TurnAt);
                    if (run.Step()) break;
                    hintGroup.alpha = Mathf.Clamp01((t - SkipAfter) / 0.8f) * 0.8f * (cut ? 0f : 1f);

                    // place card on black, then the camera comes on with the plunge
                    placeGroup.alpha = Mathf.Clamp01(t / 0.9f) * Mathf.Clamp01((3.3f - t) / 0.6f);
                    if (!cut)
                    {
                        sceneGroup.alpha = _dive != null ? Mathf.Clamp01((t-.6f)/1.3f) : Mathf.Clamp01((t-3.4f)/.35f);
                        camGroup.alpha = Mathf.Clamp01((t-3.4f)/.35f);
                    }
                    if (!splash && t > 3.4f)
                    {
                        splash = true;
                        Game.Audio.Play2D("sfx_sea_enter", Bus.Effects, 0.9f);
                        Game.Audio.Play2D("sfx_prologue_bubbles", Bus.Effects, 0.8f, 0.9f);
                        breath = StartLoop("sfx_diver_breath", layer, 0.75f);
                        subs.Caption(Game.Loc["caption.prologue_breath"], 3.5f);
                        glitch = 0.5f;
                    }
                    if (!surfaceLine && t > 4.6f)
                    {
                        surfaceLine = true;
                        Game.Audio.Play2D("vo_prologue_surface_en", Bus.Voice, 1f);
                        subs.Say(Game.Loc["ui.prologue.surface"], Game.Loc["ui.prologue.line_surface"], 2.6f);
                    }
                    if (!downLine && t > 8.4f)
                    {
                        downLine = true;
                        Game.Audio.Play2D("vo_prologue_diver_1_en", Bus.Voice, 0.95f);
                        subs.Say(Game.Loc["ui.prologue.diver"], Game.Loc["ui.prologue.line_down"], 2.4f);
                    }
                    // picture
                    if (sea != null)
                    {
                        var r = path[0].r;
                        for (int i = 0; i < path.Length - 1; i++)
                        {
                            if (t < path[i].t) break;
                            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - path[i].t) / (path[i + 1].t - path[i].t)));
                            r = Lerp(path[i].r, path[i + 1].r, k);
                        }
                        // the diver's own movement: a slow sway, a little shake when he breathes out
                        r.x += Mathf.Sin(t * 0.37f) * 0.006f + (Mathf.PerlinNoise(t * 1.3f, 0.2f) - 0.5f) * 0.008f;
                        r.y += Mathf.Sin(t * 0.29f + 1f) * 0.005f + (Mathf.PerlinNoise(0.4f, t * 1.1f) - 0.5f) * 0.008f;
                        sea.uvRect = r;
                    }
                    raysGroup.alpha = 1f - Mathf.Clamp01((t - 9f) / 9f);
                    float darkness = Mathf.Lerp(0f, 0.5f, Mathf.Clamp01((t - 4f) / 18f));
                    // the fog wall: comes up white between 22 and 28 s, thins enough to show the ship, closes in again at the end
                    float fogA = Mathf.Clamp01((t - 22f) / 6f) * 0.62f - Mathf.Clamp01((t - 29f) / 7f) * 0.36f + Mathf.Clamp01((t - 52f) / 8f) * 0.14f;
                    fog.color = new Color(0.62f, 0.78f, 0.66f, Mathf.Clamp01(fogA));
                    dark.color = new Color(0f, 0.02f, 0f, darkness * (1f - fogA * 0.6f));
                    for (int i = 0; i < banks.Count; i++)
                    {
                        var bk = banks[i];
                        var a = bk.rt.anchorMin;
                        a.x += bk.speed * Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                        if (a.x > 1.3f) a.x = -0.3f;
                        if (a.x < -0.3f) a.x = 1.3f;
                        bk.rt.anchorMin = bk.rt.anchorMax = a;
                        float ba = Mathf.Clamp01((t - 20f) / 6f) * (0.16f + 0.08f * Mathf.Sin(t * 0.3f + bk.phase));
                        bk.img.color = new Color(0.7f, 0.85f, 0.72f, ba);
                    }

                    // the camera's read-outs
                    int secs = ClockAtTurn - Mathf.RoundToInt(TurnAt) + Mathf.FloorToInt(t);
                    rec.text = ((int)(t * 1.6f) % 2 == 0 ? "<color=#ff4a3c>●</color>" : "  ") + " REC   14.10.2026   " + Clock(secs);
                    float d = t < 3.4f ? 0f : (t < 26f ? Mathf.Lerp(1.2f, 37.6f, (t - 3.4f) / 22.6f) : Mathf.Lerp(37.6f, 41.3f, Mathf.Clamp01((t - 26f) / 20f)));
                    depth.text = "DEPTH  " + d.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m";
                    heading.text = "HDG " + Mathf.RoundToInt(214f + Mathf.Sin(t * 0.21f) * 6f) + "°   TEMP 9 °C";
                    noise.color = new Color(0.7f, 1f, 0.7f, 0.03f + 0.04f * Random.value + glitch * 0.25f);

                    // breathing out: bubbles past the visor
                    if (splash && t > nextExhale && !cut)
                    {
                        nextExhale = t + (breathFast ? 3.4f : 5.6f);
                        Game.Audio.Play2D("sfx_prologue_bubbles", Bus.Effects, 0.45f, Random.Range(0.92f, 1.08f));
                    }
                    // sonar
                    if (t > nextPing && t < 50f)
                    {
                        nextPing = t + 4.2f;
                        Game.Audio.Play2D("sfx_sonar_ping", Bus.Effects, 0.55f);
                        ringRt.localScale = Vector3.one * 0.1f;
                        if (t < 18f) subs.Caption(Game.Loc["caption.prologue_sonar"], 2.4f);
                    }
                    float since = 4.2f - (nextPing - t);
                    if (t > 13.5f && t < 50f)
                    {
                        ringRt.localScale = Vector3.one * Mathf.Lerp(0.1f, 1f, Mathf.Clamp01(since / 1.6f));
                        ring.color = new Color(0.7f, 1f, 0.7f, 0.7f * (1f - Mathf.Clamp01(since / 1.6f)));
                    }
                    else ring.color = new Color(0.7f, 1f, 0.7f, 0f);
                    bool contact = t > 21.8f && t < 50f;
                    blip.color = new Color(0.8f, 1f, 0.8f, contact ? 0.5f + 0.5f * Mathf.Clamp01(1f - since / 1.6f) : 0f);
                    sonarText.text = t < 13.5f ? "SONAR  STBY" : (contact ? "CONTACT  " + Mathf.RoundToInt(Mathf.Lerp(44f, 9f, Mathf.Clamp01((t - 21.8f) / 26f))) + " m  ·  LARGE" : "SONAR  SEARCH");
                    if (!contactLine && t > 22.6f)
                    {
                        contactLine = true;
                        Game.Audio.Play2D("vo_prologue_diver_2_en", Bus.Voice, 0.95f);
                        subs.Say(Game.Loc["ui.prologue.diver"], Game.Loc["ui.prologue.line_contact"], 3.9f);
                    }
                    if (!groan && t > 30f)
                    {
                        groan = true;
                        Game.Audio.Play2D("sfx_hull_groan_big", Bus.Effects, 0.55f, 0.6f);
                        Game.Audio.Play2D("sfx_whale_far", Bus.Effects, 0.25f, 0.8f);
                    }
                    if (!shipLine && t > 34.5f)
                    {
                        shipLine = true;
                        Game.Audio.Play2D("vo_prologue_diver_3_en", Bus.Voice, 0.95f);
                        subs.Say(Game.Loc["ui.prologue.diver"], Game.Loc["ui.prologue.line_ship"], 3.8f);
                    }
                    // a music box, somewhere in the water; the link to the surface starts to break up
                    if (!box && t > 42f)
                    {
                        box = true;
                        var mb = StartLoop("mb_lullaby_isabel", layer, 0.22f);
                        if (mb != null) mb.pitch = 0.94f;
                        subs.Caption(Game.Loc["caption.prologue_musicbox"], 3.5f);
                        link.text = "CH 3  ·  SURFACE LINK  ·  WEAK";
                    }
                    if (t > 44f && Random.value < 0.012f) glitch = Mathf.Max(glitch, Random.Range(0.2f, 0.6f));
                    // the girl
                    float ga = _dive != null ? 0f : Mathf.Clamp01((t - 49.5f) / 4f);
                    girl.color = new Color(1f, 1f, 1f, ga * (0.82f + 0.1f * Mathf.Sin(t * 2.1f)));
                    // once she has looked back she runs, off into the fog, as the picture dies
                    float flee = Mathf.Clamp01((t - TurnAt - 0.55f) / 0.75f);
                    girlRt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.4f) * 6f + flee * flee * 260f, Mathf.Sin(t * 0.7f) * 2f + Mathf.Abs(Mathf.Sin(t * 14f)) * 6f * flee);
                    girlRt.localScale = Vector3.one * (1f - 0.35f * flee);
                    glowRt.anchoredPosition = girlRt.anchoredPosition + new Vector2(46f, 96f);
                    glow.color = new Color(1f, 0.85f, 0.45f, ga * (0.5f + 0.2f * Mathf.PerlinNoise(t * 7f, 0.5f)));
                    if (!breathFast && t > 51f)
                    {
                        breathFast = true;
                        if (breath != null) breath.pitch = 1.18f;
                        Game.Audio.Play2D("sfx_heartbeat", Bus.Effects, 0.5f, 0.9f);
                    }
                    if (!turned && t > TurnAt)
                    {
                        turned = true;
                        if (girlTurn != null) girl.texture = girlTurn;
                        float s = Game.Settings != null ? Mathf.Lerp(0.5f, 1f, Game.Settings.SanityEffects) : 1f;
                        glitch = 0.9f * s;
                        Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 0.9f, 1.1f);
                        Game.Audio.Play2D("sfx_radio_static", Bus.Effects, 0.75f, 1.2f);
                        subs.Caption(Game.Loc["caption.prologue_static"], 2f);
                        link.text = "CH 3  ·  NO LINK";
                    }
                    if (!cut && t > TurnAt + 1.3f)
                    {
                        // cut to black: the camera dies
                        cut = true;
                        cutAt = t;
                        if (_dive != null) Object.Destroy(_dive.gameObject);
                        _dive = null;
                        StopLoops(0f);
                        sceneGroup.alpha = 0f;
                        camGroup.alpha = 0f;
                        subs.Clear();
                        Game.Audio.Play2D("sfx_radio_click", Bus.Effects, 0.8f, 0.8f);
                        Game.Audio.SetAmbience(null, 0.2f);
                    }
                    if (cut)
                    {
                        float peak = Game.Settings != null && Game.Settings.ReduceFlashes ? 0.22f : 0.95f;
                        float k = Mathf.Clamp01((t - cutAt) / 1.6f);
                        white.color = new Color(0.92f, 1f, 0.92f, peak * (1f - k) * (1f - k));
                    }
                    // glitches: the picture jumps, a bright tear runs across it
                    if (!cut)
                    {
                        glitch = Mathf.Max(0f, glitch - Mathf.Min(Time.unscaledDeltaTime, 0.1f) * 1.6f);
                        bool flashes = Game.Settings == null || !Game.Settings.ReduceFlashes;
                        scene.anchoredPosition = glitch > 0.05f ? new Vector2(Random.Range(-1f, 1f) * glitch * 40f, Random.Range(-1f, 1f) * glitch * 10f) : Vector2.zero;
                        tear.color = new Color(0.85f, 1f, 0.85f, glitch > 0.15f && flashes ? glitch * 0.35f : 0f);
                        tearRt.anchoredPosition = new Vector2(0f, Random.Range(-500f, 500f));
                        tint.color = new Color(0.1f, 0.9f, 0.25f, 0.2f + 0.04f * Mathf.PerlinNoise(t * 20f, 0f) + glitch * (flashes ? 0.25f : 0.05f));
                    }
                    subs.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
                    yield return null;
                }
                StopLoops(0.3f);
                if (!run.Skipped)
                {
                    // SIGNAL LOST, blinking on black; then the jump back in time
                    sceneGroup.alpha = 0f;
                    camGroup.alpha = 0f;
                    subs.Clear();
                }
                if (!run.Skipped) yield return Cards(run, layer);
            }
            finally
            {
                if (_dive != null) Object.Destroy(_dive.gameObject);
                _dive = null;
                StopLoops(0.2f);
                Game.Audio?.SetAmbience(ambience, 1.5f);
                if (_active == layer) _active = null;
                Object.Destroy(layer.gameObject);
                if (_scanTex != null) Object.Destroy(_scanTex);
                _scanTex = null;
            }
        }

        /// <summary>After the cut: "SIGNAL LOST" blinks on black, then "Twenty-nine years earlier".</summary>
        static IEnumerator Cards(Run run, RectTransform layer)
        {
            var lost = UIKit.Label(layer, "Lost", Game.Loc["ui.prologue.lost"], 34, FontRole.Ui, TextAnchor.MiddleCenter, Osd);
            UIKit.Anchor((RectTransform)lost.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 60f));
            float start = run.T;
            while (run.T - start < 3.2f)
            {
                float e = run.T - start;
                lost.color = new Color(Osd.r, Osd.g, Osd.b, e < 0.6f ? 0f : ((int)(e * 2.2f) % 2 == 0 ? 0.9f : 0.15f) * Mathf.Clamp01((3.2f - e) / 0.4f));
                if (run.Step()) yield break;
                yield return null;
            }
            Object.Destroy(lost.gameObject);
            var earlier = UIKit.Label(layer, "Earlier", Game.Loc["ui.prologue.earlier"], 44, FontRole.Document, TextAnchor.MiddleCenter, UIKit.Ink);
            earlier.fontStyle = FontStyle.Italic;
            UIKit.Anchor((RectTransform)earlier.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 90f));
            Game.Audio.Play2D("sfx_hull_creak_2", Bus.Effects, 0.25f);
            start = run.T;
            while (run.T - start < 4.2f)
            {
                float e = run.T - start;
                float a = Mathf.Clamp01(e / 1.2f) * Mathf.Clamp01((4.2f - e) / 1.0f);
                earlier.color = new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, a);
                if (run.Step()) yield break;
                yield return null;
            }
            Object.Destroy(earlier.gameObject);
        }

        // ------------------------------------------------------------------ helpers
        static AudioSource StartLoop(string id, Transform holder, float volume)
        {
            if (Game.Audio == null) return null;
            var s = Game.Audio.Loop(id, holder, Bus.Effects, volume);
            if (s == null) return null;
            s.spatialBlend = 0f;    // heard inside the helmet, not from a place
            s.time = 0f;
            Loops.Add(s);
            return s;
        }

        static void StopLoops(float fade)
        {
            if (Game.Audio != null)
                foreach (var s in Loops)
                    if (s != null) Game.Audio.Stop(s, fade);
            Loops.Clear();
        }

        static Rect Lerp(Rect a, Rect b, float k) =>
            new Rect(Mathf.Lerp(a.x, b.x, k), Mathf.Lerp(a.y, b.y, k), Mathf.Lerp(a.width, b.width, k), Mathf.Lerp(a.height, b.height, k));

        static string Clock(int s)
        {
            s = ((s % 86400) + 86400) % 86400;
            return (s / 3600).ToString("00") + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        /// <summary>The camera's corner brackets.</summary>
        static void Corners(RectTransform cam)
        {
            const float len = 70f, th = 3f, inset = 54f;
            var c = new Color(0.72f, 1f, 0.72f, 0.55f);
            foreach (var a in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                float sx = a.x < 0.5f ? 1f : -1f, sy = a.y < 0.5f ? 1f : -1f;
                var h = UIKit.Image(cam, "CornerH", c);
                UIKit.Anchor((RectTransform)h.transform, a, a, new Vector2(sx * (inset + len * 0.5f), sy * inset), new Vector2(len, th));
                var v = UIKit.Image(cam, "CornerV", c);
                UIKit.Anchor((RectTransform)v.transform, a, a, new Vector2(sx * inset, sy * (inset + len * 0.5f)), new Vector2(th, len));
            }
        }

        /// <summary>The prologue's own subtitle line (it draws above the game's subtitles), respecting the settings.</summary>
        sealed class Subs
        {
            readonly Text _text;
            float _left;
            public Subs(Text t) { _text = t; }

            public void Say(string speaker, string line, float seconds)
            {
                var s = Game.Settings;
                if (s != null && !s.Subtitles) return;
                bool names = s == null || s.SpeakerNames;
                _text.text = names ? "<color=#9fe8a8>" + speaker + "</color>  " + line : line;
                _left = seconds;
            }

            public void Caption(string text, float seconds)
            {
                var s = Game.Settings;
                if (s != null && (!s.Subtitles || !s.SoundCaptions)) return;   // as the game's own captions: both settings
                if (_left > 0.4f) return;   // a line that is being spoken wins
                _text.text = "<i><color=#b9c7bb>[" + text + "]</color></i>";
                _left = seconds;
            }

            public void Clear() { _text.text = ""; _left = 0f; }

            public void Tick(float dt)
            {
                if (_left <= 0f) return;
                _left -= dt;
                if (_left <= 0f) _text.text = "";
            }
        }
    }
}
