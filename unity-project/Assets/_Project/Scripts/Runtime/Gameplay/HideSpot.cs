using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    public enum HideKind { Barrel, Wardrobe, UnderBunk, UnderTable, Crawl }

    /// <summary>
    /// 2.0: a place a child can fold herself into: a barrel, a wardrobe, the dark under a bunk or a table, a gap
    /// under planks. Interact to get in and out. Inside, the view is what a hiding child sees (a slit, slats, a
    /// fringe of blanket), the look is held to what the opening allows, and Elis breathes - louder and faster the
    /// closer the Keeper is. Holding the breath (button) silences it, costs a little of her mind and cannot last:
    /// when the air runs out she gasps, and the Keeper hears that.
    ///
    /// Rules the Keeper follows (KeeperAI): a child who gets in unseen is lost to her; she may come close and
    /// listen, and the breath gives a hider away at arm's length. A hiding place she watched you climb into is
    /// the first place she opens.
    ///
    /// Built in code: <see cref="Create"/> (HideSpotPlan places them per act). Front = local +Z (into the room).
    /// </summary>
    public sealed class HideSpot : MonoBehaviour
    {
        // breath
        public const float HoldSeconds = 6.5f;       // a full breath held
        public const float RecoverSeconds = 4.5f;    // empty to full again
        public const float HoldSanityPerSecond = 1.3f;
        public const float GaspNoise = 7.5f;         // metres the Keeper hears a forced gasp
        public const float BreathHeardCalm = 1.5f;   // metres she hears quiet breathing in a hiding place
        public const float BreathHeardPanic = 2.6f;  // ... and frightened, fast breathing

        public static readonly List<HideSpot> All = new List<HideSpot>();
        public static HideSpot Current { get; private set; }
        public static float Breath01 { get; private set; } = 1f;
        public static bool Holding { get; private set; }
        /// <summary>0..1 how hard Elis is breathing right now (head motion, sound).</summary>
        public static float Panting { get; private set; }

        public HideKind Kind;
        static int _buildAct;
        /// <summary>The Keeper watched Elis get in: this is where she looks first.</summary>
        public bool SeenEntering;

        // layout (local space)
        Vector3 _inside;
        float _eye, _front, _promptH, _yawLimit, _pitchUp, _pitchDown;
        bool _enclosed;
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Transform> _doors = new List<Transform>();
        readonly List<float> _doorSign = new List<float>();
        float _doorOpen;            // 0 shut .. 1 open
        float _doorTarget;
        float _rattle;
        bool _relight;
        bool _busy;
        float _breathT, _gaspLock, _captionT, _heldFor, _hideTime;
        bool _breathIn;

        public Vector3 Front => transform.TransformPoint(new Vector3(0f, 0f, _front));
        public Vector3 PromptPoint => transform.TransformPoint(new Vector3(0f, _promptH, Mathf.Min(0.35f, _front * 0.4f)));
        public Vector3 EyeWorld => transform.TransformPoint(_inside + Vector3.up * _eye);
        public float FacingYaw => transform.eulerAngles.y;

        public string PromptKey
        {
            get
            {
                switch (Kind)
                {
                    case HideKind.Barrel: return "ui.hide.barrel";
                    case HideKind.Wardrobe: return "ui.hide.wardrobe";
                    case HideKind.UnderBunk: return "ui.hide.bunk";
                    case HideKind.UnderTable: return "ui.hide.table";
                    default: return "ui.hide.crawl";
                }
            }
        }

        // ------------------------------------------------------------------ building
        /// <summary>Builds a hiding place standing on the floor at worldPos, its opening facing yawDeg (0 = +Z).</summary>
        public static HideSpot Create(Transform parent, Vector3 worldPos, float yawDeg, HideKind kind, int actId = 0)
        {
            _buildAct = actId;
            var go = new GameObject("Hide_" + kind);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            var s = go.AddComponent<HideSpot>();
            s.Kind = kind;
            s.Build();
            return s;
        }

        /// <summary>Footprint (width along local X, depth along local Z, height) used for placement checks.</summary>
        public static Vector3 Footprint(HideKind kind)
        {
            switch (kind)
            {
                case HideKind.Barrel: return new Vector3(0.82f, 1.12f, 0.82f);
                case HideKind.Wardrobe: return new Vector3(1.26f, 2.05f, 0.67f);
                case HideKind.UnderBunk: return new Vector3(1.98f, 1.7f, 0.88f);
                case HideKind.UnderTable: return new Vector3(1.52f, 0.76f, 0.81f);
                default: return new Vector3(1.35f, 0.86f, 1.0f);
            }
        }

        void Build()
        {
            var fp = Footprint(Kind);
            var model = new GameObject("model").transform;
            model.SetParent(transform, false);
            switch (Kind)
            {
                case HideKind.Barrel:
                    _inside = Vector3.zero; _eye = 0.84f; _front = 0.82f; _promptH = 0.9f; _enclosed = true;
                    _yawLimit = 58f; _pitchUp = -26f; _pitchDown = 30f;
                    if (!Model("fici", model, 1.12f)) Props.Barrel(1.1f, 0.42f).Spawn("barrel", model, Vector3.zero, Quaternion.identity);
                    break;
                case HideKind.Wardrobe:
                    _inside = new Vector3(0f, 0f, -0.02f); _eye = 1.12f; _front = 0.82f; _promptH = 1.15f; _enclosed = true;
                    _yawLimit = 42f; _pitchUp = -22f; _pitchDown = 26f;
                    if (!Model("dolap", model, 1f)) BuildWardrobe(model);
                    foreach (var t in model.GetComponentsInChildren<Transform>(true))
                        if ((t.name == "sol_kapak" || t.name == "sag_kapak" || t.name == "door_l" || t.name == "door_r") && Mathf.Abs(t.localPosition.x) > 0.05f)
                        {
                            _doors.Add(t);
                            _doorSign.Add(Mathf.Sign(t.localPosition.x));
                        }
                    break;
                case HideKind.UnderBunk:
                    _inside = new Vector3(0.48f, 0f, -0.08f); _eye = 0.2f; _front = 0.92f; _promptH = 0.45f; _enclosed = false;
                    _yawLimit = 55f; _pitchUp = -12f; _pitchDown = 14f;
                    if (!Model("ranza", model, 1f)) Props.Bunk(1.9f, 0.8f, true).Spawn("bunk", model, Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                    // a blanket hanging over half of the open side: the dark a child crawls behind
                    var blanket = new PropMesh();
                    blanket["cloth_blue"].Box(new Vector3(-0.42f, 0.25f, 0.455f), new Vector3(1.1f, 0.27f, 0.015f), Quaternion.Euler(4f, 0f, 0f));
                    blanket["cloth_blue"].Box(new Vector3(-0.42f, 0.4f, 0.3f), new Vector3(1.1f, 0.02f, 0.32f), Quaternion.identity);
                    blanket.Spawn("blanket", model, Vector3.zero, Quaternion.identity);
                    break;
                case HideKind.UnderTable:
                    _inside = new Vector3(0f, 0f, -0.05f); _eye = 0.4f; _front = 0.92f; _promptH = 0.55f; _enclosed = false;
                    _yawLimit = 55f; _pitchUp = -16f; _pitchDown = 20f;
                    if (!Model("masa", model, 0.95f)) Props.Table(1.5f, 0.8f, 0.76f, "wood_dark").Spawn("table", model, Vector3.zero, Quaternion.identity);
                    // a long cloth to the floor on three sides, parted at the front
                    var cloth = new PropMesh();
                    cloth["cloth"].Box(new Vector3(0f, 0.775f, 0f), new Vector3(1.6f, 0.012f, 0.88f), Quaternion.identity);
                    cloth["cloth"].Box(new Vector3(0f, 0.43f, -0.44f), new Vector3(1.6f, 0.7f, 0.012f), Quaternion.identity);
                    cloth["cloth"].Box(new Vector3(-0.8f, 0.43f, 0f), new Vector3(0.012f, 0.7f, 0.88f), Quaternion.identity);
                    cloth["cloth"].Box(new Vector3(0.8f, 0.43f, 0f), new Vector3(0.012f, 0.7f, 0.88f), Quaternion.identity);
                    cloth["cloth"].Box(new Vector3(-0.47f, 0.47f, 0.445f), new Vector3(0.66f, 0.62f, 0.012f), Quaternion.Euler(-3f, 0f, 0f));
                    cloth["cloth"].Box(new Vector3(0.47f, 0.47f, 0.445f), new Vector3(0.66f, 0.62f, 0.012f), Quaternion.Euler(-3f, 0f, 0f));
                    cloth.Spawn("cloth", model, Vector3.zero, Quaternion.identity);
                    break;
                default:
                    _inside = new Vector3(0f, 0f, -0.12f); _eye = 0.32f; _front = 0.98f; _promptH = 0.5f; _enclosed = false;
                    _yawLimit = 50f; _pitchUp = -12f; _pitchDown = 18f;
                    // the act is not Game.Act yet while the level is being built: Create is told which one it is
                    BuildCrawl(model, _buildAct == 4 || (_buildAct == 0 && Game.Act != null && Game.Act.Act != null && Game.Act.Act.Id == 4));
                    break;
            }
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                _renderers.Add(r);
            }
            // solid: the Keeper's eyes and the player's body stop here; it is also what the prompt ray hits
            var col = new GameObject("solid");
            col.transform.SetParent(transform, false);
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, fp.y * 0.5f, 0f);
            bc.size = fp;
        }

        bool Model(string file, Transform parent, float scale)
        {
            GameObject src = null;
            try { src = ModelLib.Load(file); } catch (System.Exception) { src = null; }
            if (src == null) return false;
            var inst = Object.Instantiate(src, parent);
            inst.name = "model_" + file;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * scale;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            return inst.GetComponentsInChildren<Renderer>(true).Length > 0;
        }

        static void BuildWardrobe(Transform model)
        {
            var body = new PropMesh();
            body["wood_dark"].Box(new Vector3(0f, 1.02f, -0.3f), new Vector3(1.2f, 2.04f, 0.04f), Quaternion.identity);
            body["wood_dark"].Box(new Vector3(-0.6f, 1.02f, 0f), new Vector3(0.04f, 2.04f, 0.62f), Quaternion.identity);
            body["wood_dark"].Box(new Vector3(0.6f, 1.02f, 0f), new Vector3(0.04f, 2.04f, 0.62f), Quaternion.identity);
            body["wood_dark"].Box(new Vector3(0f, 2.03f, 0f), new Vector3(1.26f, 0.05f, 0.67f), Quaternion.identity);
            body["wood_dark"].Box(new Vector3(0f, 0.03f, 0f), new Vector3(1.2f, 0.06f, 0.62f), Quaternion.identity);
            body.Spawn("body", model, Vector3.zero, Quaternion.identity);
            foreach (float side in new[] { -1f, 1f })
            {
                var hinge = new GameObject(side < 0 ? "door_l" : "door_r").transform;
                hinge.SetParent(model, false);
                hinge.localPosition = new Vector3(0.58f * side, 0f, 0.3f);
                var leaf = new PropMesh();
                for (int i = 0; i < 9; i++)
                    leaf["wood_dark"].Box(new Vector3(-0.29f * side, 0.25f + i * 0.2f, 0f), new Vector3(0.54f, 0.09f, 0.025f), Quaternion.Euler(-24f, 0f, 0f));
                leaf["wood_dark"].Box(new Vector3(-0.02f * side, 1.0f, 0f), new Vector3(0.04f, 1.95f, 0.03f), Quaternion.identity);
                leaf["wood_dark"].Box(new Vector3(-0.56f * side, 1.0f, 0f), new Vector3(0.04f, 1.95f, 0.03f), Quaternion.identity);
                leaf.Spawn("leaf", hinge, Vector3.zero, Quaternion.identity);
            }
        }

        static void BuildCrawl(Transform model, bool temple)
        {
            var pm = new PropMesh();
            if (temple)
            {
                // a fallen slab leaning on two broken blocks
                pm["temple"].Box(new Vector3(-0.56f, 0.38f, -0.05f), new Vector3(0.26f, 0.76f, 0.9f), Quaternion.Euler(0f, 4f, 0f));
                pm["temple"].Box(new Vector3(0.56f, 0.36f, 0.02f), new Vector3(0.28f, 0.72f, 0.86f), Quaternion.Euler(0f, -6f, 2f));
                pm["temple"].Box(new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 0.14f, 1.02f), Quaternion.Euler(0f, 0f, 2.5f));
                pm["temple"].Box(new Vector3(0.1f, 0.4f, -0.47f), new Vector3(1.05f, 0.78f, 0.12f), Quaternion.Euler(6f, 0f, 0f));
                pm["algae"].Box(new Vector3(0.2f, 0.88f, 0.1f), new Vector3(0.9f, 0.02f, 0.6f), Quaternion.Euler(0f, 0f, 2.5f));
            }
            else
            {
                // planks laid over two crates, a sailcloth hanging down the back and one side
                pm.Parts.Clear();
                foreach (float x in new[] { -0.47f, 0.47f })
                    foreach (var part in Props.Crate(new Vector3(0.4f, 0.74f, 0.9f), true).Parts)
                    {
                        var m = Matrix4x4.TRS(new Vector3(x, 0f, 0f), Quaternion.identity, Vector3.one);
                        pm[part.Key].Append(part.Value, m);
                    }
                for (int i = 0; i < 5; i++)
                    pm["wood"].Box(new Vector3(0f, 0.77f, -0.4f + i * 0.2f), new Vector3(1.38f, 0.04f, 0.18f), Quaternion.Euler(0f, (i % 2 == 0 ? 1.5f : -2f), 0f));
                pm["sail"].Box(new Vector3(0f, 0.4f, -0.46f), new Vector3(1.3f, 0.76f, 0.012f), Quaternion.Euler(3f, 0f, 0f));
                pm["sail"].Box(new Vector3(-0.66f, 0.45f, 0.1f), new Vector3(0.012f, 0.66f, 0.7f), Quaternion.Euler(0f, 0f, -4f));
            }
            pm.Spawn("crawl", model, Vector3.zero, Quaternion.identity);
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }

        void OnDisable()
        {
            All.Remove(this);
            if (Current == this) Clear();
            // torn down half way through getting in or out (a reload): never leave the picture black
            if (_busy) { _busy = false; HideView.Fade(0f, 0.2f); }
        }

        // ------------------------------------------------------------------ focus
        /// <summary>The hiding place the player is looking at and can reach, or null.</summary>
        public static HideSpot FindFocus(Vector3 eye, Vector3 fwd, float range)
        {
            HideSpot best = null;
            float bestScore = 0f;
            foreach (var s in All)
            {
                if (s == null || s._busy || !s.isActiveAndEnabled) continue;
                var to = s.PromptPoint - eye;
                float d = to.magnitude;
                if (d > range + 0.3f || d < 0.05f) continue;
                // from the front only: nobody climbs into a wardrobe through its back
                var toPlayer = eye - s.transform.position; toPlayer.y = 0f;
                if (Vector3.Dot(s.transform.forward, toPlayer.normalized) < 0.05f) continue;
                float ang = Vector3.Angle(fwd, to);
                float maxAng = Mathf.Lerp(30f, 14f, d / (range + 0.3f));
                if (ang > maxAng) continue;
                if (Physics.Raycast(eye, to / d, out var hit, Mathf.Max(0f, d - 0.2f), PlayerRig.LosMask, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(s.transform)) continue;
                float score = (1f - ang / maxAng) * 0.7f + (1f - d / (range + 0.3f)) * 0.3f;
                if (score > bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        // ------------------------------------------------------------------ in and out
        public void Enter(ActRuntime act)
        {
            if (Current != null || _busy || act == null || act.Player == null) return;
            StartCoroutine(EnterCo(act));
        }

        public void Exit(ActRuntime act)
        {
            if (Current != this || _busy || act == null || act.Player == null) return;
            StartCoroutine(ExitCo(act));
        }

        IEnumerator EnterCo(ActRuntime act)
        {
            _busy = true;
            var p = act.Player;
            SeenEntering = KeeperAI.SeesPlayerNow();
            Current = this;
            Breath01 = 1f;
            Holding = false;
            _gaspLock = 0f;
            _heldFor = 0f;
            _hideTime = 0f;
            _breathT = 0.8f;
            p.Lock();
            // the flame goes under the coat: a lit lantern would shine through every crack
            var l = act.Session.Lantern;
            _relight = l.Lit;
            if (l.Lit) { l.Extinguish(); act.Session.SyncToState(); }
            Sound(true);
            if (_doors.Count > 0) _doorTarget = 1f;
            HideView.Fade(1f, 0.22f);
            yield return Wait(0.24f);
            if (Current != this || p == null || Game.Act != act)
            {
                // a rescue, a catch or a reload took her first: she never gets in, and nothing stays locked or black
                HideView.Fade(0f, 0.2f);
                if (p != null) p.Unlock();
                _doorTarget = 0f;
                _busy = false;
                yield break;
            }
            p.EnterHide(EyeFeet(), FacingYaw, _eye, _yawLimit, _pitchUp, _pitchDown);
            if (_enclosed) foreach (var r in _renderers) if (r != null) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            HideView.Show(Kind);
            _doorTarget = 0f;
            KeeperAI.OnPlayerHid(this);
            yield return Wait(0.15f);
            HideView.Fade(0f, 0.35f);
            p.Unlock();
            _busy = false;
            // the first time: what the breath is for
            if (!act.State.Has("tut_hide"))
            {
                act.State.Set("tut_hide");
                Game.UI.Hud.Message(Game.Loc.F("msg.tut_hide", Game.Input.Tag(Game.Input.HoldBreath)), 6f);
            }
        }

        IEnumerator ExitCo(ActRuntime act)
        {
            _busy = true;
            var p = act.Player;
            p.Lock();
            if (_doors.Count > 0) _doorTarget = 1f;
            Sound(false);
            HideView.Fade(1f, 0.2f);
            yield return Wait(0.22f);
            Release(act);
            yield return Wait(0.1f);
            HideView.Fade(0f, 0.3f);
            p.Unlock();
            yield return Wait(0.8f);
            _doorTarget = 0f;
            _busy = false;
        }

        /// <summary>Puts Elis back on the floor in front (also used when the Keeper pulls her out).</summary>
        public void Release(ActRuntime act)
        {
            if (Current != this) return;
            var p = act != null ? act.Player : null;
            if (p != null)
            {
                var spot = FreeFront();
                p.ExitHide(spot, FacingYaw);
            }
            if (Holding) ReleaseBreath(false);
            Clear();
            if (act != null && _relight && act.Session.Lantern.Oil > 0.5f && !act.Session.Lantern.Lit)
            {
                act.Session.Lantern.TryLight();
                act.Session.SyncToState();
            }
            _relight = false;
            KeeperAI.OnPlayerLeft(this);
        }

        /// <summary>The act ended or the player was moved (rescue, reload): forget the hiding without moving anyone.</summary>
        public static void ForceClear()
        {
            if (Current == null) return;
            var c = Current;
            c.Clear();
            c._relight = false;
            KeeperAI.OnPlayerLeft(c);
        }

        void Clear()
        {
            if (Current == this) Current = null;
            Holding = false;
            Panting = 0f;
            Breath01 = 1f;
            SeenEntering = false;
            foreach (var r in _renderers) if (r != null) r.shadowCastingMode = ShadowCastingMode.On;
            HideView.Hide();
            if (Game.UI != null && Game.UI.Hud != null) Game.UI.Hud.BreathVisible = false;
        }

        Vector3 EyeFeet() => transform.TransformPoint(_inside);

        Vector3 FreeFront()
        {
            var fwd = transform.forward;
            var right = transform.right;
            var candidates = new[] { Front, Front + right * 0.5f, Front - right * 0.5f, transform.TransformPoint(new Vector3(0f, 0f, _front + 0.45f)) };
            foreach (var c in candidates)
            {
                var a = c + Vector3.up * (Balance.PlayerRadius + 0.08f);
                var b = c + Vector3.up * (PlayerRig.StandHeight - Balance.PlayerRadius);
                if (!Physics.CheckCapsule(a, b, Balance.PlayerRadius * 0.9f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) return c + Vector3.up * 0.03f;
            }
            return Front + fwd * 0.1f + Vector3.up * 0.03f;
        }

        void Sound(bool entering)
        {
            if (Game.Audio == null) return;
            var at = transform.position + Vector3.up * 0.6f;
            switch (Kind)
            {
                case HideKind.Wardrobe:
                    Game.Audio.PlayAt("sfx_door_creak", at + Vector3.up * 0.5f, Bus.Effects, 0.45f, Random.Range(1.1f, 1.2f), 1f, 12f);
                    break;
                case HideKind.Barrel:
                    Game.Audio.PlayAt("sfx_crate_thud", at, Bus.Effects, 0.4f, Random.Range(0.85f, 0.95f), 1f, 10f);
                    Game.Audio.PlayAt("sfx_wood_groan_1", at, Bus.Effects, 0.25f, 1.4f, 1f, 10f);
                    break;
                default:
                    Game.Audio.PlayAt("sfx_hide_rustle", at, Bus.Effects, 0.55f, Random.Range(0.92f, 1.08f), 1f, 10f);
                    break;
            }
        }

        /// <summary>The Keeper's hand on it: the door or lid shakes.</summary>
        public void Rattle()
        {
            _rattle = 0.6f;
            if (Game.Audio != null) Game.Audio.PlayAt(Kind == HideKind.Wardrobe ? "sfx_locked" : "sfx_crate_scrape", transform.position + Vector3.up * 0.8f, Bus.Effects, 0.75f, 0.8f, 1f, 12f);
        }

        /// <summary>Doors thrown open (the Keeper found her).</summary>
        public void ThrowOpen()
        {
            if (_doors.Count > 0) { _doorTarget = 1f; _doorOpen = 0.8f; }
            _rattle = 0.4f;
        }

        static CustomYieldInstruction Wait(float s)
        {
            float until = Time.unscaledTime + s;
            return new WaitUntil(() => Time.unscaledTime >= until);
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            float dt = Time.deltaTime;
            // doors and shaking
            if (_doors.Count > 0)
            {
                _doorOpen = Mathf.MoveTowards(_doorOpen, _doorTarget, dt * (_doorTarget > _doorOpen ? 4f : 2.2f));
                for (int i = 0; i < _doors.Count; i++)
                    if (_doors[i] != null) _doors[i].localRotation = Quaternion.Euler(0f, 95f * _doorSign[i] * Mathf.SmoothStep(0f, 1f, _doorOpen) + (_rattle > 0f ? Mathf.Sin(Time.time * 60f) * 2.5f * _doorSign[i] : 0f), 0f);
            }
            if (_rattle > 0f)
            {
                _rattle -= dt;
                if (_doors.Count == 0 && transform.childCount > 0)
                    transform.GetChild(0).localRotation = _rattle > 0f ? Quaternion.Euler(Mathf.Sin(Time.time * 50f) * 1.2f, 0f, Mathf.Cos(Time.time * 43f) * 1.2f) : Quaternion.identity;
            }
            if (Current != this) return;
            var act = Game.Act;
            if (act == null || act.Player == null) { ForceClear(); return; }
            if (Game.Paused) return;
            BreathTick(act, dt);
        }

        void BreathTick(ActRuntime act, float dt)
        {
            _hideTime += dt;
            float threat = KeeperAI.Threat01;
            float fear = Mathf.Max(threat, act.Session.Sanity.Stress01 * 0.6f);
            bool control = !act.Player.InputLocked && Game.UI.ScreenCount == 0 && !Game.UI.Cinematic && !_busy;
            bool want = control && Game.Input.HoldBreath != null && Game.Input.HoldBreath.IsPressed();
            _gaspLock = Mathf.Max(0f, _gaspLock - dt);

            if (Holding)
            {
                _heldFor += dt;
                Breath01 = Mathf.Max(0f, Breath01 - dt / HoldSeconds);
                act.Session.Sanity.Apply(-HoldSanityPerSecond * dt);
                if (Breath01 <= 0f) Gasp(act);
                else if (!want) ReleaseBreath(true);
            }
            else
            {
                Breath01 = Mathf.Min(1f, Breath01 + dt / RecoverSeconds);
                if (want && _gaspLock <= 0f && Breath01 > 0.15f)
                {
                    Holding = true;
                    _heldFor = 0f;
                    if (Game.Audio != null) Game.Audio.Play2D("sfx_elis_breath_in_1", Bus.Effects, 0.35f, 1.15f);
                }
            }

            // breathing: the closer she is, the faster and louder
            float pant = Holding ? 0f : Mathf.Clamp01(fear + (1f - Breath01) * 0.6f);
            Panting = Mathf.MoveTowards(Panting, pant, dt * 1.5f);
            if (!Holding && Game.Audio != null)
            {
                _breathT -= dt;
                if (_breathT <= 0f)
                {
                    float period = Mathf.Lerp(1.7f, 0.55f, Panting);
                    _breathT = period * Random.Range(0.9f, 1.1f);
                    _breathIn = !_breathIn;
                    string clip = (_breathIn ? "sfx_elis_breath_in_" : "sfx_elis_breath_out_") + Random.Range(1, 3);
                    Game.Audio.Play2D(clip, Bus.Effects, Mathf.Lerp(0.22f, 0.85f, Panting), Random.Range(0.96f, 1.06f) + Panting * 0.08f);
                }
            }
            if (Game.Settings.SoundCaptions && !Holding && threat > 0.55f)
            {
                _captionT -= dt;
                if (_captionT <= 0f)
                {
                    _captionT = 9f;
                    Game.UI.Subtitles.Caption(Game.Loc["caption.elis_breath"], 2.5f);
                }
            }
            var hud = Game.UI.Hud;
            hud.BreathVisible = true;
            hud.Breath01 = Breath01;
            hud.BreathHeld = Holding;
            HideView.Tick(this, act, fear, dt);
        }

        void ReleaseBreath(bool quiet)
        {
            Holding = false;
            _breathT = 0.9f;
            if (Game.Audio != null) Game.Audio.Play2D("sfx_elis_breath_out_1", Bus.Effects, quiet ? Mathf.Lerp(0.25f, 0.6f, _heldFor / HoldSeconds) : 0.4f, 0.95f);
        }

        void Gasp(ActRuntime act)
        {
            Holding = false;
            _gaspLock = 1.6f;
            _breathT = 0.5f;
            Panting = 1f;
            if (Game.Audio != null) Game.Audio.Play2D("sfx_elis_gasp", Bus.Effects, 0.95f);
            if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.elis_gasp"], 2.5f);
            act.Player.Shake(0.15f, 0.5f);
            KeeperAI.Noise(EyeWorld, GaspNoise);
        }

        /// <summary>Metres at which the Keeper hears the hider right now (0 while the breath is held).</summary>
        public static float BreathHeardRadius(ActRuntime act)
        {
            if (Current == null || Holding) return 0f;
            float r = Mathf.Lerp(BreathHeardCalm, BreathHeardPanic, Panting);
            if (RadioRig.On) r = Mathf.Max(r, 4f);     // the hiss carries through wood
            return r;
        }
    }

    /// <summary>
    /// What a hiding child sees: a frame drawn over the picture (a slit in a barrel, louvred doors, the blanket's
    /// fringe, a cloth parting, gaps between planks), a vignette that breathes with her, a dark pulse when the
    /// Keeper is close, and short fades in and out. Own canvas, under the HUD and menus.
    /// </summary>
    public static class HideView
    {
        static GameObject _root;
        static RawImage _frame;
        static Image _vignette, _black;
        static RectTransform _frameRt;
        static float _fadeFrom, _fadeTo, _fadeT, _fadeDur;
        static readonly Dictionary<HideKind, Texture2D> Frames = new Dictionary<HideKind, Texture2D>();
        static float _breathPhase;

        static void Ensure()
        {
            if (_root != null) return;
            _root = new GameObject("HideView");
            Object.DontDestroyOnLoad(_root);
            _root.layer = 5;
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var rt = (RectTransform)_root.transform;
            _frameRt = UIKit.Rect(rt, "Frame");
            UIKit.Stretch(_frameRt, -120, -80, -120, -80);
            _frame = _frameRt.gameObject.AddComponent<RawImage>();
            _frame.raycastTarget = false;
            _frame.color = new Color(1f, 1f, 1f, 0.97f);
            _vignette = UIKit.Image(rt, "Vignette", new Color(0f, 0f, 0f, 0.6f), UIKit.Vignette);
            UIKit.Stretch((RectTransform)_vignette.transform, -260, -260, -260, -260);
            _black = UIKit.Image(rt, "Black", new Color(0f, 0f, 0f, 0f));
            UIKit.Stretch((RectTransform)_black.transform, -10, -10, -10, -10);
            _frame.enabled = false;
            _vignette.enabled = false;
            _root.AddComponent<HideViewTicker>();
        }

        public static void Show(HideKind kind)
        {
            Ensure();
            _frame.texture = Frame(kind);
            _frame.enabled = true;
            _vignette.enabled = true;
            _frameRt.anchoredPosition = Vector2.zero;
        }

        public static void Hide()
        {
            if (_root == null) return;
            _frame.enabled = false;
            _vignette.enabled = false;
        }

        public static void Fade(float to, float seconds)
        {
            Ensure();
            _fadeFrom = _black.color.a;
            _fadeTo = to;
            _fadeT = 0f;
            _fadeDur = Mathf.Max(0.01f, seconds);
        }

        /// <summary>Called by the ticker every frame (fades run even while the frame is hidden).</summary>
        internal static void FadeTick()
        {
            if (_black == null) return;
            if (_fadeT < _fadeDur)
            {
                _fadeT += Time.unscaledDeltaTime;
                _black.color = new Color(0f, 0f, 0f, Mathf.Lerp(_fadeFrom, _fadeTo, Mathf.Clamp01(_fadeT / _fadeDur)));
            }
            // never over a menu or a photo
            bool menu = Game.UI != null && Game.UI.Top != null;
            if (_frame != null) _frame.canvasRenderer.SetAlpha(menu ? 0f : 1f);
            if (_vignette != null) _vignette.canvasRenderer.SetAlpha(menu ? 0f : 1f);
        }

        public static void Tick(HideSpot s, ActRuntime act, float fear, float dt)
        {
            if (_root == null) return;
            // the vignette breathes with her (and closes in while she holds it)
            _breathPhase += dt * Mathf.Lerp(2.2f, 6f, HideSpot.Panting);
            float breathe = HideSpot.Holding ? 0.12f + 0.1f * (1f - HideSpot.Breath01) : Mathf.Sin(_breathPhase) * 0.05f * (0.4f + HideSpot.Panting);
            float threat = KeeperAI.Threat01;
            float a = Mathf.Clamp01(0.5f + breathe + threat * 0.3f);
            _vignette.color = new Color(0.02f * threat, 0f, 0f, a);
            float scale = 1f - breathe * 0.25f;
            ((RectTransform)_vignette.transform).localScale = new Vector3(scale, scale, 1f);
            // the frame stays with the hiding place: it slides against the look
            var p = act.Player;
            float yawOff = Mathf.DeltaAngle(s.FacingYaw, p.Yaw);
            float pitchOff = p.Pitch;
            var target = new Vector2(-yawOff * 1.6f, pitchOff * 1.6f);
            _frameRt.anchoredPosition = Vector2.Lerp(_frameRt.anchoredPosition, target, dt * 10f);
        }

        // ------------------------------------------------------------------ frames (made once, white-on-alpha tinted dark)
        static Texture2D Frame(HideKind kind)
        {
            if (Frames.TryGetValue(kind, out var t) && t != null) return t;
            const int W = 384, H = 216;
            var px = new Color32[W * H];
            var rng = new System.Random(7 + (int)kind * 31);
            float[] jitter = new float[64];
            for (int i = 0; i < jitter.Length; i++) jitter[i] = (float)rng.NextDouble();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;     // v = 0 bottom
                    float open = Open(kind, u, v, jitter);              // 1 = see through, 0 = solid
                    float grain = 0.75f + 0.25f * Mathf.PerlinNoise(u * 40f + (int)kind, v * 3f);
                    // the wood/cloth around the opening catches a little of the light coming in
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(open - 0.5f) * 2f);
                    byte r = (byte)(18 * grain + 40 * edge), g = (byte)(13 * grain + 28 * edge), b = (byte)(10 * grain + 18 * edge);
                    byte al = (byte)(255 * Mathf.Clamp01(1f - open));
                    px[y * W + x] = new Color32(r, g, b, al);
                }
            t = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "hide_" + kind, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply(false, true);
            Frames[kind] = t;
            return t;
        }

        static float Soft(float d, float w) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / w));

        /// <summary>How open the frame is at (u, v): 1 through, 0 covered.</summary>
        static float Open(HideKind kind, float u, float v, float[] j)
        {
            switch (kind)
            {
                case HideKind.Barrel:
                {
                    // a gap under the lifted lid, bowed like the barrel's rim, with two staves' cracks below it
                    float cx = u - 0.5f;
                    float mid = 0.56f + cx * cx * 0.35f;
                    float half = 0.075f * (1f - Mathf.Pow(Mathf.Abs(cx) / 0.34f, 4f));
                    float slit = half > 0f ? Soft(half - Mathf.Abs(v - mid), 0.03f) : 0f;
                    float crack1 = Soft(0.006f - Mathf.Abs(u - 0.38f - (v - 0.3f) * 0.02f), 0.004f) * Soft(0.4f - Mathf.Abs(v - 0.25f) * 1.6f, 0.05f);
                    float crack2 = Soft(0.004f - Mathf.Abs(u - 0.63f), 0.004f) * Soft(0.3f - Mathf.Abs(v - 0.28f) * 1.8f, 0.05f);
                    return Mathf.Clamp01(slit + crack1 * 0.7f + crack2 * 0.6f);
                }
                case HideKind.Wardrobe:
                {
                    // louvred doors: slanted slats, and the line of light where the two doors meet
                    float inside = Soft(0.36f - Mathf.Abs(u - 0.5f), 0.02f) * Soft(0.42f - Mathf.Abs(v - 0.5f), 0.02f);
                    float pitch = 1f / 13f;
                    float f = Mathf.Repeat(v + u * 0.004f, pitch) / pitch;
                    float slat = Soft(0.32f - Mathf.Abs(f - 0.5f), 0.08f);
                    float stile = Soft(Mathf.Abs(u - 0.5f) - 0.012f, 0.004f);
                    float crack = Soft(0.0045f - Mathf.Abs(u - 0.5f - Mathf.Sin(v * 9f) * 0.0015f), 0.003f) * Soft(0.47f - Mathf.Abs(v - 0.5f), 0.02f);
                    return Mathf.Clamp01(inside * slat * stile * 0.92f + crack);
                }
                case HideKind.UnderBunk:
                {
                    // the underside of the bunk above, a fringe of blanket hanging from it, the floor's shadow below
                    float fringe = 0.66f + 0.025f * Mathf.Sin(u * 60f + j[(int)(u * 20f) % 64] * 3f) + 0.03f * j[(int)(u * 63f) % 64];
                    float top = Soft(fringe - v, 0.02f);
                    float bottom = Soft(v - 0.06f, 0.05f);
                    float post = Soft(Mathf.Abs(u - 0.08f) - 0.03f, 0.01f) * Soft(Mathf.Abs(u - 0.93f) - 0.03f, 0.01f);
                    return Mathf.Clamp01(top * bottom * post);
                }
                case HideKind.UnderTable:
                {
                    // the cloth hangs to a hand's width above the floor and parts in the middle
                    float hem = 0.2f + 0.02f * Mathf.Sin(u * 22f);
                    float under = Soft(hem - v, 0.02f) * Soft(v - 0.03f, 0.03f);
                    float part = Mathf.Lerp(0.03f, 0.11f, Mathf.Clamp01(1f - v)) ;
                    float gap = Soft(part - Mathf.Abs(u - 0.5f - (1f - v) * 0.02f), 0.02f) * Soft(0.92f - v, 0.04f);
                    return Mathf.Clamp01(under + gap);
                }
                default:
                {
                    // gaps between rough planks
                    float o = 0f;
                    float[] rows = { 0.22f, 0.43f, 0.6f };
                    for (int i = 0; i < rows.Length; i++)
                    {
                        float yv = rows[i] + (u - 0.5f) * (j[i] - 0.5f) * 0.06f;
                        float w = 0.025f + j[i + 5] * 0.03f;
                        float len = Soft(0.42f - Mathf.Abs(u - 0.5f - (j[i + 9] - 0.5f) * 0.2f), 0.05f);
                        o += Soft(w - Mathf.Abs(v - yv), 0.012f) * len;
                    }
                    o += Soft(0.02f - Mathf.Abs(u - 0.27f), 0.01f) * Soft(0.25f - Mathf.Abs(v - 0.4f), 0.03f) * 0.8f;
                    return Mathf.Clamp01(o);
                }
            }
        }
    }

    /// <summary>Runs the view's fades every frame, paused or not.</summary>
    sealed class HideViewTicker : MonoBehaviour
    {
        void Update() => HideView.FadeTick();
    }
}
