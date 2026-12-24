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
                        yield return run.Show(group, 1.4f, 3.4f, 1.1f, null, t);
                        Object.Destroy(card.gameObject);
                        if (!run.Skipped) yield return run.Wait(0.35f);
                    }
                }
                // 2.0: Act IV opens on the temple: the statue lets its spear fall with a roar, only then the title
                if (actId == 4 && !run.Skipped) yield return SpearDrop(run);
                if (!run.Skipped) yield return TitleCard(run, def, actId, full);
            }
            finally
            {
                if (run.Layer != null) Object.Destroy(run.Layer.gameObject);
                if (_active == run.Layer) _active = null;
            }
        }

        /// <summary>
        /// The temple guardian, lit from above, very still. The floor starts to tremble, dust falls,
        /// the trident tips out of its hand, falls and strikes the stone. Black. Then the title.
        /// Rendered on a small stage far below the world with its own camera; skipped if the model is missing.
        /// </summary>
        static IEnumerator SpearDrop(Run run)
        {
            var src = ModelLib.Load("tapinak_heykeli_3d");
            if (src == null) yield break;
            var stage = new GameObject("SpearStage");
            stage.transform.position = new Vector3(0f, -800f, 0f);
            RenderTexture rt = null;
            Camera stageCamera = null;
            RectTransform view = null;
            try
            {
                var statue = Object.Instantiate(src, stage.transform);
                statue.transform.localPosition = Vector3.zero;
                statue.transform.localRotation = Quaternion.identity;
                foreach (var c in statue.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                Transform spear = null;
                foreach (var t in statue.GetComponentsInChildren<Transform>(true)) if (t.name == "mizrak") spear = t;
                var rs = statue.GetComponentsInChildren<Renderer>(true);
                var b = rs.Length > 0 ? rs[0].bounds : new Bounds(stage.transform.position + Vector3.up * 2f, Vector3.one * 4f);
                foreach (var r in rs) b.Encapsulate(r.bounds);
                float h = Mathf.Max(1f, b.size.y);
                // floor
                var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(floor.GetComponent<Collider>());
                floor.transform.SetParent(stage.transform, false);
                floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                floor.transform.localScale = Vector3.one * 40f;
                floor.GetComponent<Renderer>().sharedMaterial = MatLib.Get("stone");
                // light: a cold shaft from above and two embers at the feet
                LightKit.Spot("Shaft", stage.transform, new Vector3(0f, h * 2.6f, h * 0.9f), Quaternion.LookRotation(new Vector3(0f, -1f, -0.35f)), LightKit.Moon, 52000f, h * 5f, 38f, true, true);
                LightKit.Point("EmberL", stage.transform, new Vector3(-1.6f, 0.9f, 1.4f), LightKit.Lantern, 2600f, 9f, false);
                LightKit.Point("EmberR", stage.transform, new Vector3(1.6f, 0.9f, 1.4f), LightKit.Lantern, 2600f, 9f, false);
                // camera low at the feet, looking up at the guardian
                var camGo = new GameObject("SpearCam");
                camGo.transform.SetParent(stage.transform, false);
                var cam = camGo.AddComponent<Camera>();
                stageCamera = cam;
                cam.fieldOfView = 42f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 200f;
                var look = b.center + Vector3.up * h * 0.12f;
                camGo.transform.position = new Vector3(b.center.x + 0.4f, stage.transform.position.y + 0.9f, b.center.z + h * 1.65f);
                camGo.transform.rotation = Quaternion.LookRotation(look - camGo.transform.position);
                rt = new RenderTexture(Mathf.Max(640, Screen.width), Mathf.Max(360, Screen.height), 24, RenderTextureFormat.DefaultHDR);
                cam.targetTexture = rt;
                view = UIKit.Stretch(UIKit.Rect(run.Layer, "SpearView"));
                var img = view.gameObject.AddComponent<RawImage>();
                img.texture = rt;
                img.raycastTarget = false;
                var group = view.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;

                var basePos = camGo.transform.position;
                var baseRot = camGo.transform.rotation;
                Vector3 pivot = spear != null ? new Vector3(spear.position.x, stage.transform.position.y, spear.position.z) : Vector3.zero;
                float fallen = 0f, total = 7.2f;
                bool rumble = false, tip = false, hit = false;
                for (float e = 0f; e < total; e += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
                {
                    group.alpha = Mathf.Clamp01(e / 1.2f) * Mathf.Clamp01((total - e) / 0.6f);
                    float shake = 0f;
                    if (e > 1.6f && !rumble) { rumble = true; Game.Audio?.Play2D("sfx_hull_groan_big", Bus.Effects, 0.9f, 0.7f); Game.Audio?.Play2D("sfx_statue_dread", Bus.Effects, 0.85f); }
                    if (e > 1.6f && e < 4.4f) shake = 0.012f + 0.02f * Mathf.Clamp01((e - 1.6f) / 2f);
                    if (e > 3.0f && spear != null)
                    {
                        if (!tip) { tip = true; Game.Audio?.Play2D("sfx_wood_groan_2", Bus.Effects, 0.6f, 0.6f); }
                        // tips over around its foot, slow at first then faster (gravity)
                        float k = Mathf.Clamp01((e - 3.0f) / 1.35f);
                        float target = 84f * k * k;
                        spear.RotateAround(pivot, Vector3.forward, -(target - fallen));
                        fallen = target;
                        if (k >= 1f && !hit)
                        {
                            hit = true;
                            Game.Audio?.Play2D("sfx_debris_fall", Bus.Effects, 1f, 0.75f);
                            Game.Audio?.Play2D("sfx_crate_thud", Bus.Effects, 1f, 0.55f);
                            Game.Audio?.Play2D("sfx_chase_sting", Bus.Effects, 0.8f, 0.8f);
                            Game.Audio?.Play2D("sfx_statue_laugh", Bus.Effects, 0.9f);   // a woman's low laugh in the stone
                        }
                    }
                    if (hit && e < 5.4f) shake = 0.06f * Mathf.Clamp01((5.4f - e) / 1.0f);
                    if (Game.Settings != null) shake *= Mathf.Clamp01(Game.Settings.CameraShake);
                    float Wave(float seed) => Mathf.PerlinNoise(e * 14f, seed) * 2f - 1f;
                    camGo.transform.position = basePos + new Vector3(Wave(1f), Wave(2f), Wave(3f)) * shake;
                    camGo.transform.rotation = baseRot * Quaternion.Euler(Wave(4f) * shake * 40f, Wave(5f) * shake * 40f, 0f);
                    // slow push in
                    camGo.transform.position += (look - basePos).normalized * e * 0.12f;
                    if (run.Step()) break;
                    yield return null;
                }
                if (!run.Skipped) yield return run.Wait(0.5f);
            }
            finally
            {
                if (stageCamera != null) { stageCamera.enabled = false; stageCamera.targetTexture = null; }
                if (view != null) { view.gameObject.SetActive(false); Object.Destroy(view.gameObject); }
                Object.Destroy(stage);
                if (rt != null) { rt.Release(); Object.Destroy(rt); }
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
            yield return run.Show(group, 1.5f, hold, 1.3f, ruleRt, line, 1.2f);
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
            public bool Step()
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
            /// <summary>
            /// Fades a card in, holds, fades out. <paramref name="type"/> (optional) writes itself out letter by letter,
            /// starting <paramref name="typeDelay"/> s in, at a calm reading pace; a soft pen-scratch every few letters.
            /// </summary>
            public IEnumerator Show(CanvasGroup group, float fadeIn, float hold, float fadeOut, RectTransform rule = null, Text type = null, float typeDelay = 0.15f)
            {
                float total = fadeIn + hold + fadeOut;
                string full = type != null ? type.text : null;
                int shown = -1;
                float perChar = full != null ? Mathf.Clamp((fadeIn + hold * 0.55f) / Mathf.Max(1, full.Length), 0.018f, 0.055f) : 0f;
                if (type != null) { type.supportRichText = true; type.text = "<color=#00000000>" + full + "</color>"; }
                for (float e = 0f; e < total; e += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
                {
                    float a = e < fadeIn ? e / fadeIn : (e > total - fadeOut ? (total - e) / fadeOut : 1f);
                    if (group != null) group.alpha = Mathf.Clamp01(a);
                    if (full != null)
                    {
                        int n = Mathf.Clamp(Mathf.FloorToInt((e - typeDelay) / perChar), 0, full.Length);
                        if (n != shown)
                        {
                            // keep a surrogate pair (emoji, rare CJK) whole
                            if (n > 0 && n < full.Length && char.IsHighSurrogate(full[n - 1])) n++;
                            // the unwritten rest is laid out but invisible, so centred lines don't slide as they grow
                            type.text = n >= full.Length ? full : full.Substring(0, n) + "<color=#00000000>" + full.Substring(n) + "</color>";
                            if (n > shown && n % 6 == 0 && n < full.Length) Game.Audio?.Play2D("sfx_pen_tick", Bus.Ui, 0.35f, Random.Range(1.3f, 1.6f));
                            shown = n;
                        }
                    }
                    if (rule != null) rule.sizeDelta = new Vector2(Mathf.SmoothStep(0f, 560f, Mathf.Clamp01((e - 0.5f) / 2.2f)), 2f);
                    if (Step()) yield break;
                    yield return null;
                }
                if (group != null) group.alpha = 0f;
                if (type != null) type.text = full;
            }
        }
    }
}
