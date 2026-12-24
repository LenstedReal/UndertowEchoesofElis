using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0 story moments, hooked to real story flags of each act:
    ///  - Act I, after Captain Merrow's deck log: his ghost stands at the bow, and is gone the moment you look at it.
    ///  - Act III, Dad's notebook in the chapel: Elis breaks down - crying, blood on her hands at the screen's edges.
    ///  - Act IV, the first seconds: Callum's helmet camera (green night vision, REC, battery 6 %), then back to Elis.
    ///  - The first time the Keeper hunts in an act: her face, for a fraction of a second. One earned scare, not a habit.
    ///  - <see cref="MirrorGlimpse"/>: Elis sees herself - a girl in her own nightgown, standing at a mirror with her
    ///    back to you, who looks round over her shoulder and is gone. Act III clean, Act IV with bloody hands (the
    ///    Keeper is taking her). Act dressings may place it where they like; if none does, a default is placed.
    /// All of them respect the Flashing / sanity-effect settings through their strength and never lock the game.
    /// </summary>
    public sealed class StoryMoments : MonoBehaviour
    {
        static StoryMoments _inst;
        ActRuntime _act;
        bool _scaredThisAct;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_inst != null) return;
            var go = new GameObject("StoryMoments");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<StoryMoments>();
        }

        void Update()
        {
            var act = Game.Act;
            JumpScare.Tick(act);   // the Creature's scares (the Keeper's face stays KeeperScare)
            if (act == _act) return;
            _act = act;
            _scaredThisAct = false;
            if (act == null || act.World == null || act.Act == null) return;
            switch (act.Act.Id)
            {
                case 1: act.World.On("a1_log_stern", rt => StartCoroutine(Ghost(rt))); break;
                case 3: act.World.On("a3_chapel", rt => StartCoroutine(Breakdown(rt))); break;
                case 4: if (!act.State.Has("pov_callum")) StartCoroutine(CallumCamera(act)); break;
            }
            DefaultGlimpse(act);
        }

        // ------------------------------------------------------------------ Keeper face (called by KeeperAI)
        public static void KeeperScare()
        {
            if (_inst == null || _inst._scaredThisAct || Game.UI == null) return;
            // never wrench the view out of a hiding place, a cutscene, a menu or a loading card: it waits for the next chase
            var act = Game.Act;
            var pl = act != null ? act.Player : null;
            if (pl == null || pl.Hidden || HideSpot.Current != null || Game.UI.Cinematic || Game.UI.Loading || Game.UI.ScreenCount > 0 || JumpScare.Running) return;
            _inst._scaredThisAct = true;
            _inst.StartCoroutine(_inst.FaceFlash());
        }

        /// <summary>
        /// The first time each act the Keeper starts a chase, the view is wrenched round to her (the real figure in the
        /// world, not a picture): a short snap-turn, her shriek under a low sting, a hard shake and a dark red pulse at
        /// the edges. Softer with "reduce flashes".
        /// </summary>
        IEnumerator FaceFlash()
        {
            var rt = Game.Act; var p = rt != null ? rt.Player : null;
            var at = KeeperAI.Position;
            if (p == null || at == null) yield break;
            bool gentle = Game.Settings != null && Game.Settings.ReduceFlashes;
            Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 1f, 1.2f);
            // the Keeper's own breath, pitched up: the Creature's sounds belong to the Creature's scares (JumpScare) only
            Game.Audio.Play2D("sfx_undertow_breath", Bus.Effects, 0.6f, 1.35f);
            p.LookAt(at.Value + Vector3.up * 1.7f, 0.22f, false);
            p.Shake(gentle ? 0.3f : 0.9f, 0.6f);
            if (Game.Input != null && Game.Settings != null && Game.Settings.Rumble) Game.Input.Rumble(0.8f, 0.6f, 0.35f);
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.OverlayLayer, "Scare"));
            layer.SetAsLastSibling();
            var img = layer.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            img.raycastTarget = false;
            var vig = BootCinema.Load("vignette_red");
            img.texture = vig;
            float peak = gentle ? 0.35f : 0.8f;
            for (float e = 0f; e < 0.9f; e += Time.unscaledDeltaTime)
            {
                float a = e < 0.08f ? e / 0.08f : 1f - (e - 0.08f) / 0.82f;
                img.color = vig != null ? new Color(1f, 1f, 1f, a * peak) : new Color(0.35f, 0f, 0f, a * peak * 0.5f);
                yield return null;
            }
            Destroy(layer.gameObject);
        }

        // ------------------------------------------------------------------ Act I: the captain at the bow
        IEnumerator Ghost(ActRuntime rt)
        {
            if (rt.State.Has("ghost_merrow")) yield break;
            rt.State.Set("ghost_merrow");
            yield return new WaitForSeconds(2.5f);
            var p = rt.Player;
            if (p == null) yield break;
            // 13 m ahead along where the player is facing, on the deck
            var fwd = p.Forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            var at = p.Feet + fwd * 13f;
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 8f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            else yield break;
            var go = new GameObject("MerrowGhost");
            go.layer = 2;
            // part of the act: a reload or a return to the menu takes him away with it
            if (rt.World != null && rt.World.Root != null) go.transform.SetParent(rt.World.Root, true);
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(-fwd, Vector3.up);
            // 2.0: the captain himself (karakter_merrow); the old black silhouette only when the model is missing
            if (ModelLib.Load("karakter_merrow") != null)
                CharacterStage.Spawn("karakter_merrow", go.transform, at, go.transform.eulerAngles.y, StagePose.Stand, StageMode.Still);
            else
            {
                var spec = new FigureSpec { Height = 1.86f, Build = 1.05f, Clothes = FigureClothes.Coat, Pose = FigurePose.Stand };
                spec.All("silhouette");
                HumanFigure.Build(spec).Spawn("figure", go.transform, Vector3.zero, Quaternion.identity, false);
            }
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 2;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            Game.Audio.PlayAt("sfx_wood_groan_1", at + Vector3.up, Bus.Effects, 0.6f, 0.8f, 2f, 30f);
            // gone the instant it is looked at, or after a while
            float t = 0f;
            while (t < 9f && go != null)
            {
                t += Time.deltaTime;
                var cam = p.Cam;
                if (cam != null)
                {
                    var dir = (at + Vector3.up * 1.4f - cam.transform.position).normalized;
                    if (Vector3.Dot(cam.transform.forward, dir) > 0.97f && t > 0.3f) break;
                }
                yield return null;
            }
            if (go != null)
            {
                // he stutters out like a bad signal (opaque HDRP materials cannot fade)
                var rs = go.GetComponentsInChildren<Renderer>(true);
                for (float e = 0f; e < 0.4f; e += Time.deltaTime)
                {
                    bool on = ((int)(e * 26f) % 3) != 0 && e < 0.32f;
                    foreach (var r in rs) if (r != null) r.enabled = on;
                    yield return null;
                }
                Destroy(go);
            }
            if (rt == null || Game.Act != rt) yield break;   // the act is gone: no whisper over the next one
            Game.Audio.Play2D("sfx_whisper_1", Bus.Effects, 0.5f, 0.9f);
            rt.Session.Sanity.Apply(-4f);
        }

        // ------------------------------------------------------------------ Act III: Dad's notebook
        IEnumerator Breakdown(ActRuntime rt)
        {
            if (rt.State.Has("breakdown_chapel")) yield break;
            rt.State.Set("breakdown_chapel");
            yield return new WaitForSeconds(1.2f);
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.HudLayer, "BloodHands"));
            var g = layer.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            AddHand(layer, "blood_hand_l", new Vector2(0.12f, 0.16f), -14f);
            AddHand(layer, "blood_hand_r", new Vector2(0.88f, 0.16f), 14f);
            rt.Player.Shake(0.15f, 3f);
            Game.Audio.Play2D("sfx_heartbeat", Bus.Effects, 0.7f, 0.85f);
            Game.UI.Subtitles.Say(VoiceKind.Adrian, Game.Loc["moment.dad"], 4f);
            if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.crying"], 4f);
            for (float e = 0f; e < 7f; e += Time.deltaTime)
            {
                g.alpha = e < 1f ? e : (e > 5.5f ? (7f - e) / 1.5f : 1f);
                yield return null;
            }
            Destroy(layer.gameObject);
        }

        static void AddHand(RectTransform layer, string tex, Vector2 anchor, float tilt)
        {
            var t = BootCinema.Load(tex);
            if (t == null) return;
            var rt = UIKit.Rect(layer, tex);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(t.width, t.height) * 0.9f;
            rt.localRotation = Quaternion.Euler(0f, 0f, tilt);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = t;
            ri.raycastTarget = false;
        }

        // ------------------------------------------------------------------ Elis sees herself
        /// <summary>
        /// Elis meets herself at a mirror. <paramref name="pos"/>: the floor at the foot of the mirror's glass;
        /// <paramref name="yaw"/>: the way the glass faces (into the room). A girl in Elis's nightgown (bloody hands
        /// when <paramref name="bloody"/>) stands 0.9 m in front of it, her back to the room, hidden until the player
        /// comes within sight; when the player stares or comes close she turns her head over her shoulder, a
        /// whisper, and she stutters out. Once per <paramref name="flag"/> (default: one per kind per act).
        /// Call it from an act's dressing (world build) or any time later; it cleans up with the act.
        /// </summary>
        public static GameObject MirrorGlimpse(Vector3 pos, float yaw, bool bloody, string flag = null)
        {
            var go = new GameObject(bloody ? "MirrorGlimpse_blood" : "MirrorGlimpse");
            go.layer = 2;
            var face = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var at = pos + face * 0.9f;
            var stage = CharacterStage.Spawn(bloody ? "karakter_elis_kanli" : "karakter_elis", go.transform, at, yaw + 180f);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            var g = go.AddComponent<MirrorGlimpseRunner>();
            g.Bloody = bloody;
            g.Flag = flag ?? (bloody ? "glimpse_self_blood" : "glimpse_self");
            g.Body = stage.transform;
            return go;
        }

        /// <summary>When no dressing placed a glimpse in Act III/IV, one goes where the story has mirrors.</summary>
        static void DefaultGlimpse(ActRuntime act)
        {
            if (act == null || act.Act == null) return;
            int id = act.Act.Id;
            if (id != 3 && id != 4) return;
            foreach (var r in MirrorGlimpseRunner.Live) if (r != null && (r.Act == null || r.Act == act)) return;
            bool bloody = id == 4;
            if (act.State.Has(bloody ? "glimpse_self_blood" : "glimpse_self")) return;
            if (id == 3)
            {
                // the mirror hall: the long wall of mirrors at its far side, glass facing back into the hall
                var room = act.Act.Room("a3_mirror");
                if (room != null)
                {
                    float x = room.Rect.X + 3.4f, z = room.Rect.Z + room.Rect.D - 0.04f;
                    MirrorGlimpse(new Vector3(x, room.FloorAt(x, z), z), 180f, false);
                    return;
                }
                foreach (var it in act.Act.Items)
                    if (it.Prop == "greatmirror") { GlimpseAtItem(act, it, false); return; }
                // 2.0 Saltmere: Lord Ashcombe's portrait gallery gets a tall standing mirror at its west end,
                // glass facing the hall; she stands at it when the player comes in from the hall's arch
                var gal = act.Act.Room("a3_gallery");
                if (gal != null && act.World != null && act.World.Root != null)
                {
                    float x = gal.Rect.X, z = gal.Rect.Z + gal.Rect.D * 0.5f;
                    var foot = new Vector3(x, gal.FloorAt(x + 0.5f, z), z);
                    var rot = Quaternion.Euler(0f, 90f, 0f);
                    var m = ModelLib.Place("buyuk_ayna", act.World.Root, foot, rot, new Vector3(1.6f, 2.6f, 0f), true);
                    float depth = 0.3f;
                    if (m != null)
                    {
                        var bc = m.GetComponent<BoxCollider>();
                        if (bc != null) depth = bc.size.z;
                        m.transform.position = foot + rot * Vector3.forward * (depth * 0.5f + 0.03f);
                        m.name = "Set_buyuk_ayna";
                    }
                    MirrorGlimpse(foot + rot * Vector3.forward * (depth + 0.03f), 90f, false);
                }
            }
            else
            {
                // the temple: the last turning mirror, seen from the crossing
                Logic.ItemDef best = null;
                foreach (var it in act.Act.Items)
                    if (it.Kind == Logic.ItemKind.Mirror) best = it;
                if (best != null) GlimpseAtItem(act, best, true);
            }
        }

        static void GlimpseAtItem(ActRuntime act, Logic.ItemDef it, bool bloody)
        {
            var room = act.Act.Room(it.Room);
            float floor = room != null ? room.FloorAt(it.Pos.X, it.Pos.Z) : 0f;
            var p = new Vector3(it.Pos.X, floor, it.Pos.Z);
            // face the glass towards the room's middle (where the player comes from)
            var mid = room != null ? new Vector3(room.Rect.X + room.Rect.W * 0.5f, floor, room.Rect.Z + room.Rect.D * 0.5f) : p + Vector3.forward;
            var cross = act.Act.Room("a4_cross");
            if (cross != null && bloody) mid = new Vector3(cross.Rect.X + cross.Rect.W * 0.5f, floor, Mathf.Clamp(it.Pos.Z, cross.Rect.Z, cross.Rect.Z + cross.Rect.D));
            var d = mid - p; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            // stand off the turning mirror's pedestal a little more
            MirrorGlimpse(p + d.normalized * 0.4f, yaw, bloody);
        }

        // ------------------------------------------------------------------ Act IV: Callum's helmet camera
        RectTransform _cameraOverlay;

        void OnDestroy()
        {
            if (_cameraOverlay != null) Destroy(_cameraOverlay.gameObject);
        }

        IEnumerator CallumCamera(ActRuntime rt)
        {
            // wait until the chapter card is gone and the player is in control
            yield return new WaitForSeconds(1f);
            while (rt != null && (Game.UI.Cinematic || Game.Flow.Busy || rt.Finishing)) yield return null;
            if (rt == null || rt.State.Has("pov_callum")) yield break;
            rt.State.Set("pov_callum");
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.OverlayLayer, "CallumCam"));
            _cameraOverlay = layer;
            var fade = layer.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            layer.SetAsLastSibling();
            var tint = UIKit.Image(layer, "Green", new Color(0.1f, 0.9f, 0.25f, 0.33f));
            UIKit.Stretch((RectTransform)tint.transform);
            var vig = UIKit.Image(layer, "Vignette", new Color(0f, 0.05f, 0f, 0.85f), UIKit.Vignette);
            UIKit.Stretch((RectTransform)vig.transform, -120, -120, -120, -120);
            var noise = UIKit.Image(layer, "Lines", new Color(0.6f, 1f, 0.6f, 0.06f));
            UIKit.Stretch((RectTransform)noise.transform);
            var rec = UIKit.Label(layer, "Rec", "● REC   14.10.2026  03:17", 30, FontRole.Ui, TextAnchor.UpperLeft, new Color(0.75f, 1f, 0.75f, 0.95f));
            UIKit.Anchor((RectTransform)rec.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -50), new Vector2(900, 50));
            var bat = UIKit.Label(layer, "Battery", "BATT  6%", 30, FontRole.Ui, TextAnchor.UpperRight, new Color(1f, 0.45f, 0.35f, 0.95f));
            UIKit.Anchor((RectTransform)bat.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -50), new Vector2(500, 50));
            var who = UIKit.Label(layer, "Who", Game.Loc["moment.callum_cam"], 26, FontRole.Ui, TextAnchor.LowerCenter, new Color(0.75f, 1f, 0.75f, 0.9f));
            UIKit.Anchor((RectTransform)who.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1400, 50));
            Game.Audio.Play2D("sfx_radio_static", Bus.Effects, 0.35f);
            Game.Audio.Play2D("sfx_undertow_breath", Bus.Effects, 0.6f, 0.75f);
            for (float e = 0f; e < 8f; e += Time.deltaTime)
            {
                if (layer == null) yield break;
                fade.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(e, 8f - e) / 0.22f);
                if (Game.Settings != null && Game.Settings.ReduceFlashes)
                {
                    rec.enabled = true;
                    yield return null;
                    continue;
                }
                tint.color = new Color(0.1f, 0.9f, 0.25f, 0.3f + 0.05f * Mathf.PerlinNoise(e * 20f, 0f));
                noise.color = new Color(0.6f, 1f, 0.6f, 0.04f + 0.05f * Random.value);
                rec.enabled = (int)(e * 2f) % 2 == 0;
                bat.color = new Color(1f, 0.45f, 0.35f, e > 6f ? ((int)(e * 6f) % 2 == 0 ? 1f : 0.2f) : 0.95f);
                if (e > 7.4f) tint.color = new Color(0.8f, 1f, 0.8f, 0.6f);   // the picture tears
                yield return null;
            }
            Game.Audio.Play2D("sfx_radio_click", Bus.Effects, 0.7f);
            _cameraOverlay = null;
            Destroy(layer.gameObject);
        }
    }

    /// <summary>Runs one <see cref="StoryMoments.MirrorGlimpse"/>: hidden, seen, the look over the shoulder, gone.</summary>
    public sealed class MirrorGlimpseRunner : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<MirrorGlimpseRunner> Live = new System.Collections.Generic.List<MirrorGlimpseRunner>();
        public bool Bloody;
        public string Flag;
        public Transform Body;
        public ActRuntime Act;

        enum Phase { Wait, Shown, Turn, Out }
        Phase _phase;
        float _t, _stare, _shownAt;
        Renderer[] _rs;
        Transform _neck;
        Quaternion _neckRest, _bodyRest;
        float _turnTo;

        void Awake() { Live.Add(this); }
        void OnDestroy() { Live.Remove(this); }

        void Start()
        {
            _rs = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _rs) r.enabled = false;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "neck01") { _neck = t; break; }
            if (_neck != null) _neckRest = _neck.localRotation;
            if (Body != null) _bodyRest = Body.rotation;
        }

        void Update()
        {
            var act = Game.Act;
            if (Act == null)
            {
                if (act == null || act.World == null) return;
                Act = act;
                if (act.World.Root != null) transform.SetParent(act.World.Root, true);
                if (act.State.Has(Flag)) { Destroy(gameObject); return; }
            }
            else if (act != Act) { Destroy(gameObject); return; }
            var p = act.Player;
            if (p == null || p.Cam == null || Body == null) return;
            var cam = p.Cam.transform;
            var chest = Body.position + Vector3.up * (Bloody ? 0.95f : 0.9f);
            var to = chest - cam.position;
            float dist = to.magnitude;
            float dot = dist > 0.01f ? Vector3.Dot(cam.forward, to / dist) : 1f;
            switch (_phase)
            {
                case Phase.Wait:
                    // she is there only when the player first sees the mirror: never pops in under their eyes
                    if (dist < 11f && dist > 3.2f && dot < 0.35f && Clear(cam.position, chest))
                    {
                        foreach (var r in _rs) r.enabled = true;
                        _phase = Phase.Shown;
                        _shownAt = Time.time;
                        act.State.Set(Flag);
                    }
                    break;
                case Phase.Shown:
                    if (dot > 0.93f && Clear(cam.position, chest)) _stare += Time.deltaTime;
                    if (_stare > 0.9f || dist < 2.4f || (_stare > 0f && Time.time - _shownAt > 12f))
                    {
                        _phase = Phase.Turn;
                        _t = 0f;
                        var flat = cam.position - Body.position; flat.y = 0f;
                        _turnTo = Vector3.SignedAngle(Body.forward, flat, Vector3.up);
                        Game.Audio.PlayAt("sfx_whisper_3", chest, Bus.Effects, 0.55f, Bloody ? 0.8f : 0.95f, 1.2f, 12f);
                        if (Bloody) Game.Audio.Play2D("sfx_heartbeat", Bus.Effects, 0.6f, 1.1f);
                    }
                    else if (dist > 16f) { foreach (var r in _rs) r.enabled = false; _phase = Phase.Wait; act.State.Flags.Remove(Flag); }
                    break;
                case Phase.Turn:
                {
                    // the head first, then the shoulders follow: she looks back at you over her shoulder
                    _t += Time.deltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / 0.9f));
                    float total = Mathf.Clamp(_turnTo, -150f, 150f) * k;
                    float head = Mathf.Clamp(total, -75f, 75f);
                    if (_neck != null)
                    {
                        var axis = _neck.parent != null ? _neck.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
                        _neck.localRotation = Quaternion.AngleAxis(head, axis) * _neckRest;
                    }
                    Body.rotation = Quaternion.AngleAxis((total - head) * 0.6f, Vector3.up) * _bodyRest;
                    if (_t > 1.6f)
                    {
                        _phase = Phase.Out;
                        _t = 0f;
                        if (Bloody) Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 0.7f, 1.1f);
                        if (act.Session != null) act.Session.Sanity.Apply(Bloody ? -5f : -3f);
                    }
                    break;
                }
                case Phase.Out:
                {
                    _t += Time.deltaTime;
                    bool on = ((int)(_t * 26f) % 3) != 0 && _t < 0.32f;
                    foreach (var r in _rs) if (r != null) r.enabled = on;
                    if (_t > 0.42f) Destroy(gameObject);
                    break;
                }
            }
        }

        static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, PlayerRig.LosMask, QueryTriggerInteraction.Ignore);
    }
}
