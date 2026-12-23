using System.Collections.Generic;
using UnityEngine;

namespace Undertow
{
    /// <summary>How a staged character stands. Model characters are posed from their bind pose.</summary>
    public enum StagePose { Stand, Sit, Kneel, Lie, Hang }

    /// <summary>
    /// How a staged character behaves:
    /// Still    - always there (a body, a sleeper, a portrait sitter).
    /// Ghost    - fades out when the player looks straight at it or comes within ~4 m.
    /// Watcher  - turns its head/body slowly to face the player while visible.
    /// Fleeting - shows for a moment (~2.5 s) when the player first comes within sight, then is gone for good.
    /// </summary>
    public enum StageMode { Still, Ghost, Watcher, Fleeting }

    /// <summary>
    /// 2.0: places story characters (GLB models from Resources/Undertow/Models) in the world. Every act's
    /// dressing calls <see cref="Spawn"/>; if the model is missing, a HumanFigure silhouette is used instead,
    /// so a missing file can never break a scene. Character model ids: karakter_elis, karakter_elis_kanli,
    /// karakter_callum_dalgic, karakter_callum_maskeli, karakter_daniel_genc, karakter_daniel_yasli,
    /// karakter_vera_genc, karakter_vera_yasli, karakter_merrow, karakter_tamsin, karakter_ashcombe,
    /// karakter_hester_keeper, karakter_kiz, karakter_dalgic, karakter_varlik.
    ///
    /// Poses are made on the MakeHuman rig (default.mhskel bone names) by aiming limbs in the character's own
    /// space (forward +Z, up +Y), so they do not depend on bone roll: Sit = on a seat of knee height (pos = the
    /// floor under the middle of the seat; the feet land ~0.4 m forward), Kneel = both knees on the floor, head
    /// bowed, Lie = on the back, feet at pos, head lying towards -Z,
    /// Hang = feet 0.35 m off the floor, toes down, head fallen to one side. kiz, dalgic and varlik are statues
    /// (no rig): they Stand, Lie or Hang only. Staged characters are static: no per-frame cost unless their
    /// mode reacts to the player (one cheap Update, no allocations).
    /// </summary>
    public static class CharacterStage
    {
        /// <summary>Spawns <paramref name="model"/> at <paramref name="pos"/> (world space, feet on the floor) facing
        /// <paramref name="yawDeg"/> (0 = +Z). Height is the standing height in metres (0 = the character's default).</summary>
        public static GameObject Spawn(string model, Transform parent, Vector3 pos, float yawDeg,
            StagePose pose = StagePose.Stand, StageMode mode = StageMode.Still, float height = 0f)
        {
            var root = new GameObject("Stage_" + model);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            float h = height > 0f ? height : DefaultHeight(model);
            var body = ModelLib.Character(model, root.transform, h);
            bool rigged = false;
            if (body != null)
            {
                rigged = Pose(root.transform, body.transform, pose, h);
                foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    // let Unity cull the staged figure with (generous) fixed bounds
                    smr.updateWhenOffscreen = false;
                    var lb = smr.localBounds;
                    lb.Expand(lb.size.magnitude * 0.6f);
                    smr.localBounds = lb;
                    smr.skinnedMotionVectors = false;
                }
                if (!rigged) WholeBodyPose(body.transform, pose, h, model);
            }
            else
            {
                var spec = new FigureSpec
                {
                    Height = h, Child = h < 1.45f, Female = IsFemale(model), LongHair = IsFemale(model),
                    Clothes = h < 1.45f || IsFemale(model) ? FigureClothes.Nightgown : FigureClothes.Coat,
                    Pose = pose == StagePose.Kneel ? FigurePose.Kneel : (pose == StagePose.Hang ? FigurePose.HeadBowed : FigurePose.Stand),
                };
                var pm = HumanFigure.Build(spec);
                body = pm != null ? pm.Spawn("Figure_" + model, root.transform, Vector3.zero, Quaternion.identity) : null;
                if (body != null) WholeBodyPose(body.transform, pose == StagePose.Kneel ? StagePose.Stand : pose, h, model);
            }
            if (rigged && pose != StagePose.Lie && pose != StagePose.Hang)
                root.AddComponent<CastMotion>().Walk = pose == StagePose.Stand && model == "karakter_callum_dalgic";
            if (mode != StageMode.Still)
            {
                var b = root.AddComponent<StagedCharacter>();
                b.Mode = mode;
            }
            return root;
        }

        /// <summary>Standing height (soles to crown) of each character, from the story bible.</summary>

        public static float DefaultHeight(string model)
        {
            if (model.Contains("elis")) return 1.28f;          // eight years old, the player's own height
            if (model.Contains("tamsin")) return 1.30f;
            if (model.Contains("kiz")) return 1.24f;           // the taken children
            if (model.Contains("vera_yasli")) return 1.60f;    // seventy
            if (model.Contains("vera")) return 1.66f;
            if (model.Contains("daniel_yasli")) return 1.78f;  // stooped after forty years
            if (model.Contains("daniel")) return 1.84f;
            if (model.Contains("callum")) return 1.82f;
            if (model.Contains("dalgic")) return 1.80f;
            if (model.Contains("merrow")) return 1.86f;
            if (model.Contains("ashcombe")) return 1.80f;
            if (model.Contains("hester")) return 2.20f;        // the Keeper (same as KeeperAI)
            if (model.Contains("varlik")) return 2.25f;
            return 1.78f;
        }

        static bool IsFemale(string model) =>
            model.Contains("elis") || model.Contains("tamsin") || model.Contains("kiz") || model.Contains("vera") || model.Contains("hester");

        // ------------------------------------------------------------------ rig poses
        static Transform _root;
        static Dictionary<string, Transform> _bones;

        /// <summary>Poses a rigged body. False when the model has no MakeHuman rig.</summary>
        static bool Pose(Transform root, Transform body, StagePose pose, float h)
        {
            _bones = new Dictionary<string, Transform>();
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                if (!_bones.ContainsKey(t.name)) _bones[t.name] = t;
            if (!_bones.ContainsKey("upperleg01.L") || !_bones.ContainsKey("neck01")) { _bones = null; return false; }
            _root = root;
            float footBind = Y("foot.L");
            float drop = 0f;
            switch (pose)
            {
                case StagePose.Stand:
                    foreach (var side in Sides)
                    {
                        float l=Lat("upperarm01"+side);
                        Aim("upperarm01"+side,"lowerarm01"+side,new Vector3(l*.18f,-1f,-.09f));
                        Aim("lowerarm01"+side,"wrist"+side,new Vector3(-l*.075f,-1f,.24f));
                    }
                    break;
                case StagePose.Sit:
                    foreach (var s in Sides)
                    {
                        float l = Lat("upperleg01" + s);
                        Aim("upperleg01" + s, "lowerleg01" + s, new Vector3(l * 0.12f, -0.06f, 1f));
                        Aim("lowerleg01" + s, "foot" + s, new Vector3(l * 0.04f, -1f, 0.12f));
                        Aim("foot" + s, "toe3-1" + s, new Vector3(0f, -0.25f, 1f));
                        Aim("upperarm01" + s, "lowerarm01" + s, new Vector3(l * 0.12f, -0.8f, 0.45f));
                        Aim("lowerarm01" + s, "wrist" + s, new Vector3(-l * 0.12f, -0.4f, 1f));
                    }
                    Bow("spine01", 6f);
                    Bow("neck01", 12f);
                    drop = Y("foot.L") - footBind;
                    break;
                case StagePose.Kneel:
                    foreach (var s in Sides)
                    {
                        float l = Lat("upperleg01" + s);
                        Aim("upperleg01" + s, "lowerleg01" + s, new Vector3(l * 0.06f, -1f, 0.28f));
                        Aim("lowerleg01" + s, "foot" + s, new Vector3(l * 0.02f, -0.1f, -1f));
                        Aim("foot" + s, "toe3-1" + s, new Vector3(0f, -1f, -0.3f));
                        Aim("upperarm01" + s, "lowerarm01" + s, new Vector3(l * 0.06f, -0.85f, 0.4f));
                        Aim("lowerarm01" + s, "wrist" + s, new Vector3(-l * 0.55f, -0.2f, 0.9f));
                    }
                    Bow("spine02", 10f);
                    Bow("neck01", 28f);
                    drop = Mathf.Min(Y("lowerleg01.L"), Y("lowerleg01.R")) - 0.06f * h / 1.8f;
                    break;
                case StagePose.Lie:
                    foreach (var s in Sides)
                    {
                        float l = Lat("upperleg01" + s);
                        Aim("upperleg01" + s, "lowerleg01" + s, new Vector3(l * 0.1f, -1f, 0.02f));
                        Aim("upperarm01" + s, "lowerarm01" + s, new Vector3(l * 0.2f, -1f, 0.05f));
                    }
                    Roll("neck01", 18f);
                    break;
                case StagePose.Hang:
                    foreach (var s in Sides)
                    {
                        float l = Lat("upperleg01" + s);
                        Aim("upperleg01" + s, "lowerleg01" + s, new Vector3(l * 0.03f, -1f, 0.12f));
                        Aim("lowerleg01" + s, "foot" + s, new Vector3(0f, -1f, -0.08f));
                        Aim("foot" + s, "toe3-1" + s, new Vector3(0f, -1f, 0.45f));
                        Aim("upperarm01" + s, "lowerarm01" + s, new Vector3(l * 0.08f, -1f, 0f));
                        Aim("lowerarm01" + s, "wrist" + s, new Vector3(0f, -1f, 0.05f));
                    }
                    Roll("neck01", 22f);
                    Bow("neck01", 26f);
                    drop = -0.35f * h / 1.8f;
                    break;
            }
            if (Mathf.Abs(drop) > 1e-4f) body.position -= root.up * drop;
            if (pose == StagePose.Lie) WholeBodyPose(body, pose, h, null);
            _bones = null;
            _root = null;
            return true;
        }

        static readonly string[] Sides = { ".L", ".R" };

        static float Y(string bone) => _bones.TryGetValue(bone, out var t) ? _root.InverseTransformPoint(t.position).y : 0f;

        /// <summary>+1 / -1: the side of the body this bone is on, in the character's own space.</summary>
        static float Lat(string bone) => _bones.TryGetValue(bone, out var t) && _root.InverseTransformPoint(t.position).x < 0f ? -1f : 1f;

        /// <summary>Turns bone <paramref name="a"/> so that the bone <paramref name="b"/> lies along dir (character space).</summary>
        static void Aim(string a, string b, Vector3 dir)
        {
            if (!_bones.TryGetValue(a, out var ta) || !_bones.TryGetValue(b, out var tb)) return;
            var cur = tb.position - ta.position;
            if (cur.sqrMagnitude < 1e-10f) return;
            var want = _root.TransformDirection(dir.normalized);
            ta.rotation = Quaternion.FromToRotation(cur, want) * ta.rotation;
        }

        /// <summary>Bends forward (positive) round the character's own left-right axis.</summary>
        static void Bow(string bone, float deg)
        {
            if (_bones.TryGetValue(bone, out var t)) t.rotation = Quaternion.AngleAxis(deg, _root.right) * t.rotation;
        }

        static void Roll(string bone, float deg)
        {
            if (_bones.TryGetValue(bone, out var t)) t.rotation = Quaternion.AngleAxis(deg, _root.forward) * t.rotation;
        }

        /// <summary>Poses that move the whole body (also for the statue models and the silhouette fallback).</summary>
        static void WholeBodyPose(Transform body, StagePose pose, float h, string model)
        {
            switch (pose)
            {
                case StagePose.Lie:
                    // on the back, face up, head towards -Z; lifted by half the body's depth
                    body.localRotation = Quaternion.Euler(-90f, 0f, 0f) * body.localRotation;
                    body.localPosition += new Vector3(0f, 0.11f * h / 1.8f, 0f);
                    break;
                case StagePose.Hang:
                    if (model != null) body.localPosition += new Vector3(0f, 0.35f * h / 1.8f, 0f);
                    break;
                case StagePose.Sit:
                    // a statue cannot sit: it stands (the silhouette fallback sits low, as in 1.0)
                    if (model != null && body.name.StartsWith("Figure_")) body.localPosition += new Vector3(0f, -h * 0.27f, 0f);
                    break;
            }
        }
    }

    /// <summary>Runtime behaviour for staged characters that react to the player (see <see cref="StageMode"/>).</summary>
    public sealed class StagedCharacter : MonoBehaviour
    {
        public StageMode Mode;

        Renderer[] _rs;
        Transform _neck, _cam;
        Quaternion _neckRest;
        float _headYaw;
        float _shownAt = -1f;
        float _vanishAt = -1f;
        float _stare;
        bool _gone;
        float _chestY = 1.2f;

        const float FlickerTime = 0.42f;

        void Start()
        {
            _rs = GetComponentsInChildren<Renderer>(true);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "neck01") { _neck = t; break; }
            if (_neck != null)
            {
                _neckRest = _neck.localRotation;
                _chestY = Mathf.Max(0.6f, transform.InverseTransformPoint(_neck.position).y - 0.15f);
            }
        }

        void Update()
        {
            if (_gone) return;
            if (_vanishAt >= 0f) { Flicker(); return; }
            if (_cam == null)
            {
                // the player's own eye first (Camera.main can be a cutscene or menu camera)
                var c = Game.Act != null && Game.Act.Player != null && Game.Act.Player.Cam != null ? Game.Act.Player.Cam : Camera.main;
                if (c == null) return;
                _cam = c.transform;
            }
            var target = transform.position + Vector3.up * _chestY;
            var to = target - _cam.position;
            float dist = to.magnitude;
            if (dist > 45f) return;
            float dot = dist > 0.01f ? Vector3.Dot(_cam.forward, to / dist) : 1f;
            switch (Mode)
            {
                case StageMode.Ghost:
                    if (dist < 4f) Vanish();
                    else if (dot > 0.985f && dist < 18f && Seen(target))
                    {
                        // a held look, not a passing glance
                        _stare += Time.deltaTime;
                        if (_stare > 0.25f) Vanish();
                    }
                    else _stare = 0f;
                    break;
                case StageMode.Watcher:
                    Watch(dist);
                    break;
                case StageMode.Fleeting:
                    if (_shownAt < 0f && dot > 0.6f && dist < 20f && Seen(target)) _shownAt = Time.time;
                    if (_shownAt >= 0f && (Time.time - _shownAt > 2.5f || dist < 3f)) Vanish();
                    break;
            }
        }

        bool Seen(Vector3 target) =>
            !Physics.Linecast(_cam.position, target, PlayerRig.LosMask, QueryTriggerInteraction.Ignore);

        /// <summary>The head follows the player (up to 70 degrees); past that the whole body turns, slowly.</summary>
        void Watch(float dist)
        {
            if (dist > 25f) return;
            var flat = _cam.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return;
            float want = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
            if (_neck != null)
            {
                float head = Mathf.Clamp(want, -70f, 70f);
                _headYaw = Mathf.MoveTowards(_headYaw, head, 60f * Time.deltaTime);
                var axis = _neck.parent != null ? _neck.parent.InverseTransformDirection(transform.up) : Vector3.up;
                _neck.localRotation = Quaternion.AngleAxis(_headYaw, axis) * _neckRest;
                if (Mathf.Abs(want) > 60f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 18f * Time.deltaTime);
            }
            else
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 25f * Time.deltaTime);
        }

        void Vanish()
        {
            if (_vanishAt >= 0f) return;
            _vanishAt = Time.time;
            if (Game.Audio != null)
                Game.Audio.PlayAt("sfx_whisper_1", transform.position + Vector3.up * _chestY, Bus.Effects, 0.35f, Random.Range(0.85f, 0.95f), 1.5f, 14f);
        }

        /// <summary>HDRP cannot fade the imported opaque materials: the figure stutters out like a bad signal instead.</summary>
        void Flicker()
        {
            float e = Time.time - _vanishAt;
            bool on = e < FlickerTime && ((int)(e * 26f) % 3) != 0 && e < FlickerTime * 0.8f;
            if (e >= FlickerTime)
            {
                _gone = true;
                on = false;
                enabled = false;
            }
            if (_rs != null) foreach (var r in _rs) if (r != null) r.enabled = on;
        }

        /// <summary>Makes it vanish now (story code), with the same stutter and whisper.</summary>
        public void VanishNow() => Vanish();
    }

    /// <summary>Keeps a relief figure turned (about Y only) towards the player's eye, so it never shows its thin side.</summary>
    public sealed class FaceViewer : MonoBehaviour
    {
        void LateUpdate()
        {
            var c = Game.Act != null && Game.Act.Player != null && Game.Act.Player.Cam != null ? Game.Act.Player.Cam : Camera.main;
            if (c == null) return;
            var d = c.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }
}
