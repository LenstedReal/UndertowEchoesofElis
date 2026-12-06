using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The Creature (karakter_varlik: black water and seaweed) - the one that jumps at you. Never the Keeper: Hester
    /// chases (KeeperAI), the Creature only frightens, and it is gone the moment it has.
    /// Kinds:
    ///  - Lunge: it rears up out of the floor 0.6-0.9 m in front of the player's face for ~0.6 s - a loud sting, a wet
    ///    shriek, the camera shakes, sanity drops, gone.
    ///  - Behind: it stands a few metres behind you; turn round and it is there for a heartbeat, then not.
    ///  - Corridor: the lantern stutters and at the end of the passage it stands, until the light comes back.
    ///  - Window: a seaweed hand slaps flat against the wall/glass in front of you and slides away.
    /// A per-act table names the rooms (validated against the act at runtime: unknown rooms are skipped, so content
    /// changes never break it). At most one scare every <see cref="Gap"/> seconds, never in the first minute of an act,
    /// and never while the Keeper hunts, while hiding, reading, in a menu, a cutscene or a safe room.
    /// Flashing lights / shake are softened when <see cref="GameSettings.ReduceFlashes"/> is on.
    /// Driven from <see cref="StoryMoments"/> through <see cref="Tick"/>.
    /// </summary>
    public sealed class JumpScare : MonoBehaviour
    {
        public enum Kind { Lunge, Behind, Corridor, Window }

        struct Entry
        {
            public string Id, Room, Flag;
            public Kind Kind;
            public Entry(string id, string room, Kind kind, string flag = null) { Id = id; Room = room; Kind = kind; Flag = flag; }
        }

        /// <summary>Seconds between two Creature scares (4 minutes and a bit).</summary>
        public const float Gap = 250f;
        /// <summary>No scare in an act's first minute (prologue, Callum's camera, arrival).</summary>
        public const float Grace = 60f;
        /// <summary>Extra seconds after <see cref="Gap"/> before a leftover scare may play outside its own room.</summary>
        public const float Overdue = 90f;
        const string Model = "karakter_varlik";

        // Every act has five or more candidates (never a safe room); at the 4-minute spacing three or more of them land
        // in a normal playthrough. If the player has rushed past them, a leftover one plays wherever it next fits
        // (see Overdue), so a long act never goes quiet.
        static readonly Dictionary<int, Entry[]> Table = new Dictionary<int, Entry[]>
        {
            [1] = new[]
            {
                new Entry("a1_crew", "a1_crew", Kind.Behind),
                new Entry("a1_spine", "a1_spine", Kind.Corridor),
                new Entry("a1_store", "a1_store", Kind.Window),
                new Entry("a1_cargo", "a1_cargo", Kind.Lunge),
                new Entry("a1_surg", "a1_surg", Kind.Lunge),
                new Entry("a1_well", "a1_well", Kind.Corridor),
            },
            [2] = new[]
            {
                new Entry("a2_tent", "a2_tent", Kind.Window),
                new Entry("a2_sunk", "a2_sunk", Kind.Lunge),
                new Entry("a2_g2", "a2_g2", Kind.Behind),
                new Entry("a2_hulk", "a2_hulk", Kind.Corridor),
                new Entry("a2_g3", "a2_g3", Kind.Lunge),
            },
            [3] = new[]
            {
                new Entry("a3_lane", "a3_lane", Kind.Corridor),
                new Entry("a3_tavern", "a3_tavern", Kind.Window),
                new Entry("a3_ware", "a3_ware", Kind.Lunge),
                new Entry("a3_gallery", "a3_gallery", Kind.Behind),
                new Entry("a3_well", "a3_well", Kind.Lunge),
            },
            [4] = new[]
            {
                new Entry("a4_hall", "a4_hall", Kind.Corridor),
                new Entry("a4_gal", "a4_gal", Kind.Behind),
                new Entry("a4_shrine", "a4_shrine", Kind.Window),
                new Entry("a4_tide2", "a4_tide2", Kind.Lunge),
                new Entry("a4_ramp", "a4_ramp", Kind.Lunge),
            },
        };

        static JumpScare _inst;
        ActRuntime _act;
        readonly List<Entry> _valid = new List<Entry>();
        float _actStart, _last = -9999f, _roomSince;
        string _roomId;
        bool _running;
        LanternRig _dark;          // lantern held dark (applied right before rendering, after everything else)
        bool _dim;
        // everything a running scare has put in the world: removed when the act changes, whatever it was parented to
        readonly List<GameObject> _live = new List<GameObject>();

        static void Track(GameObject go)
        {
            if (_inst == null || go == null) return;
            _inst._live.RemoveAll(x => x == null);
            _inst._live.Add(go);
        }

        void ClearLive()
        {
            foreach (var g in _live) if (g != null) Destroy(g);
            _live.Clear();
        }

        /// <summary>True while a Creature scare is playing.</summary>
        public static bool Running => _inst != null && _inst._running;

        /// <summary>Called every frame by StoryMoments.</summary>
        public static void Tick(ActRuntime act)
        {
            if (_inst == null)
            {
                var go = new GameObject("JumpScare");
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<JumpScare>();
            }
            _inst.Step(act);
        }

        /// <summary>Plays one scare now (debug / scripted use). Returns false when it is not safe to.</summary>
        public static bool Force(Kind kind)
        {
            var act = Game.Act;
            if (_inst == null || act == null || _inst._running || !Safe(act)) return false;
            return _inst.Play(act, kind, "js_forced");
        }

        void OnEnable() { Application.onBeforeRender += BeforeRender; }
        void OnDisable() { Application.onBeforeRender -= BeforeRender; }

        void BeforeRender()
        {
            if (_dark != null && _dark.Light != null && _dim) _dark.Light.enabled = false;
        }

        void Step(ActRuntime act)
        {
            if (act != _act)
            {
                StopAllCoroutines();
                ClearLive();        // a Creature or hand left by the scare the act change cut short
                _running = false; _dim = false; _dark = null;
                _act = act;
                _valid.Clear();
                _actStart = Time.time;
                // _last is kept: the gap between two Creature scares also holds across a death, a reload and an act change
                _roomId = null;
                if (act == null || act.Act == null) return;
                if (Table.TryGetValue(act.Act.Id, out var list))
                    foreach (var e in list)
                    {
                        var rd = act.Act.Room(e.Room);
                        if (rd == null) Game.Warn("JumpScare: room '" + e.Room + "' not in act " + act.Act.Id + ", entry skipped");
                        else if (rd.Safe) Game.Warn("JumpScare: room '" + e.Room + "' is a safe room, entry skipped");
                        else _valid.Add(e);
                    }
                if (_valid.Count < 3) Game.Warn("JumpScare: act " + act.Act.Id + " has only " + _valid.Count + " valid Creature scares (want 3+)");
            }
            if (act == null || act.Act == null || act.Player == null || _running || _valid.Count == 0) return;
            var room = act.Room;
            string rid = room != null ? room.Id : null;
            if (rid != _roomId) { _roomId = rid; _roomSince = Time.time; }
            if (rid == null || Time.time - _actStart < Grace || Time.time - _last < Gap) return;
            if (Time.time - _roomSince < 2.5f) return;          // not in the doorway: a few steps in
            if (!Safe(act)) return;
            foreach (var e in _valid)
            {
                if (e.Room != rid) continue;
                if (act.State.Has("js_" + e.Id)) continue;
                if (!string.IsNullOrEmpty(e.Flag) && !act.State.Has(e.Flag)) continue;
                if (Play(act, e.Kind, "js_" + e.Id)) return;
            }
            // overdue: the player walked past the table's rooms - the next unused scare plays here instead
            if (Time.time - _last < Gap + Overdue || Time.time - _actStart < Gap) return;
            foreach (var e in _valid)
            {
                if (act.State.Has("js_" + e.Id)) continue;
                if (!string.IsNullOrEmpty(e.Flag) && !act.State.Has(e.Flag)) continue;
                if (Play(act, e.Kind, "js_" + e.Id)) return;
            }
        }

        /// <summary>Nothing else is going on: no chase, no hiding, no note or menu, no cutscene, not a safe room.</summary>
        static bool Safe(ActRuntime act)
        {
            if (Game.Paused || Game.UI == null || !Game.UI.InGame || Game.UI.Cinematic || Game.UI.Loading || Game.UI.ScreenCount > 0) return false;
            if (act.Finishing || act.Player == null || act.Player.InputLocked || act.Player.Hidden || HideSpot.Current != null) return false;
            if (KeeperAI.Hunting || KeeperAI.ScriptedChase || KeeperAI.Threat01 > 0.25f) return false;
            if (act.Room != null && act.Room.Safe) return false;
            return true;
        }

        static Camera Cam(ActRuntime act)
        {
            if (act != null && act.Player != null && act.Player.Cam != null) return act.Player.Cam;
            return Camera.main;
        }

        bool Play(ActRuntime act, Kind kind, string flag)
        {
            var cam = Cam(act);
            if (cam == null) return false;
            IEnumerator run = null;
            switch (kind)
            {
                case Kind.Lunge: run = Lunge(act, cam); break;
                case Kind.Behind: run = Behind(act, cam); break;
                case Kind.Corridor: run = Corridor(act, cam); break;
                case Kind.Window: run = Window(act, cam); break;
            }
            if (run == null) return false;
            // the place must work for it (room for the body, a wall for the hand): if not, try again later
            if (!Fits(act, cam, kind)) return false;
            act.State.Set(flag);
            _last = Time.time;
            _running = true;
            StartCoroutine(Wrap(run));
            return true;
        }

        IEnumerator Wrap(IEnumerator inner)
        {
            yield return inner;
            _running = false;
            _dim = false;
            _dark = null;
        }

        static bool Fits(ActRuntime act, Camera cam, Kind kind)
        {
            var o = cam.transform.position;
            var f = Flat(cam.transform.forward);
            switch (kind)
            {
                case Kind.Lunge: return !Physics.Raycast(o, f, 0.75f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore);
                case Kind.Behind: return !Physics.Raycast(o, -f, 3.6f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore);
                case Kind.Corridor:
                    return !Physics.Raycast(o, f, 6f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore) && act.Player.Lantern != null;
                case Kind.Window:
                    return Physics.Raycast(o, f, out var h, 3.2f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)
                        && h.distance > 0.5f && Mathf.Abs(h.normal.y) < 0.3f;
            }
            return false;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward;
        }

        static bool Gentle => Game.Settings != null && Game.Settings.ReduceFlashes;

        static Transform Parent(ActRuntime act) => act.World != null && act.World.Root != null ? act.World.Root : null;

        /// <summary>The Creature, a relief turned to the viewer, no colliders, invisible to line-of-sight casts.</summary>
        static GameObject Spawn(ActRuntime act, Vector3 feet, float height)
        {
            var go = CharacterStage.Spawn(Model, Parent(act), feet, 0f, StagePose.Stand, StageMode.Still, height);
            if (go == null) return null;
            go.name = "Creature_scare";
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Track(go);
            return go;
        }

        static void SetVisible(GameObject go, bool on)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = on;
        }

        static void Caption(string key, float seconds, Vector3? from)
        {
            if (Game.Settings == null || !Game.Settings.SoundCaptions || Game.UI == null || Game.UI.Subtitles == null) return;
            Game.UI.Subtitles.Caption(Game.Loc[key], seconds, from);
        }

        static void Hurt(ActRuntime act, float sanity)
        {
            if (act != null && act.Session != null) act.Session.Sanity.Apply(-sanity);
        }

        // ------------------------------------------------------------------ Lunge: in your face
        IEnumerator Lunge(ActRuntime act, Camera cam)
        {
            var p = act.Player;
            var f = Flat(cam.transform.forward);
            float near = Random.Range(0.6f, 0.9f);
            if (Physics.Raycast(cam.transform.position, f, out var hit, near + 0.2f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore))
                near = Mathf.Max(0.5f, hit.distance - 0.2f);
            const float h = 1.9f;
            // it rises out of the black water under the boards: its face level with the child's eyes
            float y = cam.transform.position.y + 0.08f - 0.88f * h;
            var go = Spawn(act, cam.transform.position + f * 2.4f, h);
            if (go == null) yield break;
            go.transform.position = new Vector3(go.transform.position.x, y - 0.5f, go.transform.position.z);
            Game.Audio.Play2D("sfx_creature_lunge", Bus.Effects, 1f, Random.Range(0.95f, 1.05f));
            Game.Audio.Play2D("sfx_sting_low", Bus.Effects, Gentle ? 0.75f : 1f, 1.2f);
            p.Shake(Gentle ? 0.25f : 0.8f, 0.55f);
            if (Game.Input != null && Game.Settings != null && Game.Settings.Rumble) Game.Input.Rumble(0.9f, 0.7f, 0.4f);
            Hurt(act, 8f);
            Caption("caption.creature_lunge", 2f, null);
            float t = 0f;
            while (t < 0.62f && go != null)
            {
                t += Time.deltaTime;
                // it follows your face: no looking away from it
                var o = cam.transform.position;
                var ff = Flat(cam.transform.forward);
                float k = Mathf.Clamp01(t / 0.14f);
                float d = Mathf.Lerp(2.4f, near, 1f - (1f - k) * (1f - k));
                float rise = Mathf.Lerp(-0.5f, 0f, k);
                var pos = o + ff * d;
                pos.y = y + rise + Mathf.Sin(t * 47f) * 0.015f;
                go.transform.position = pos;
                // a wet tremor; without the flicker when flashes are reduced
                if (!Gentle && t > 0.45f) SetVisible(go, ((int)(t * 40f) % 3) != 0);
                yield return null;
            }
            if (go != null) Destroy(go);
            Game.Audio.Play2D("sfx_seaweed_slap", Bus.Effects, 0.6f, 0.8f);
        }

        // ------------------------------------------------------------------ Behind: there when you turn round
        IEnumerator Behind(ActRuntime act, Camera cam)
        {
            var p = act.Player;
            var back = -Flat(cam.transform.forward);
            var feet = p.Feet + back * 3.4f;
            if (Physics.Raycast(feet + Vector3.up * 1.5f, Vector3.down, out var g, 4f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) feet = g.point;
            var go = Spawn(act, feet, 0f);
            if (go == null) yield break;
            // a drip behind you, to make you turn
            Game.Audio.PlayAt("sfx_creature_near", feet + Vector3.up * 1.6f, Bus.Effects, 0.55f, 0.9f, 1.5f, 14f);
            Caption("caption.creature_drip", 2f, feet);
            float t = 0f, seen = 0f;
            while (t < 9f && go != null)
            {
                t += Time.deltaTime;
                var o = cam.transform.position;
                var to = feet + Vector3.up * 1.7f - o;
                float dot = Vector3.Dot(cam.transform.forward, to.normalized);
                if (dot > 0.8f && !Physics.Linecast(o, feet + Vector3.up * 1.7f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) seen += Time.deltaTime;
                if (seen > 0.12f) break;
                // walked off: it is not there any more
                if (to.magnitude > 9f) { Destroy(go); yield break; }
                // the Keeper is coming, the player hid or something else took over: the Creature never shares the scene
                if (seen <= 0f && (p == null || p.Hidden || HideSpot.Current != null || KeeperAI.Hunting || KeeperAI.ScriptedChase
                                   || act.Finishing || Game.UI.Cinematic)) { Destroy(go); yield break; }
                yield return null;
            }
            if (go == null) yield break;
            if (seen <= 0f) { Destroy(go); yield break; }
            Game.Audio.Play2D("sfx_creature_near", Bus.Effects, 0.9f, 1.15f);
            Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 0.7f, 1.3f);
            p.Shake(Gentle ? 0.12f : 0.35f, 0.3f);
            Hurt(act, 5f);
            yield return Out(go, 0.2f);
        }

        // ------------------------------------------------------------------ Corridor: when the lantern stutters
        IEnumerator Corridor(ActRuntime act, Camera cam)
        {
            var p = act.Player;
            var o = cam.transform.position;
            var f = Flat(cam.transform.forward);
            float d = 11f;
            if (Physics.Raycast(o, f, out var hit, 12f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(5f, hit.distance - 0.6f);
            var feet = o + f * d;
            if (Physics.Raycast(feet + Vector3.up * 0.5f, Vector3.down, out var g, 4f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) feet = g.point;
            else feet.y = p.Feet.y;
            var go = Spawn(act, feet, 0f);
            if (go == null) yield break;
            SetVisible(go, false);
            _dark = p.Lantern;
            if (Gentle)
            {
                // one slow dip of the light instead of a strobe
                _dim = true;
                yield return new WaitForSeconds(0.5f);
                SetVisible(go, true);
                _dim = false;
                Game.Audio.PlayAt("sfx_creature_near", feet + Vector3.up * 1.7f, Bus.Effects, 0.9f, 0.95f, 2f, 30f);
                Caption("caption.creature_near", 2f, feet);
                yield return new WaitForSeconds(0.9f);
                _dim = true;
                Destroy(go);
                yield return new WaitForSeconds(0.4f);
                _dim = false;
            }
            else
            {
                float[] beats = { 0.09f, 0.07f, 0.12f, 0.06f, 0.35f, 0.5f, 0.16f };
                bool[] lit = { false, true, false, true, false, true, false };
                for (int i = 0; i < beats.Length; i++)
                {
                    _dim = !lit[i];
                    if (i == 3) SetVisible(go, true);
                    if (i == 5) { Game.Audio.PlayAt("sfx_creature_near", feet + Vector3.up * 1.7f, Bus.Effects, 1f, 0.95f, 2f, 30f); Caption("caption.creature_near", 2f, feet); }
                    if (i == 6) Destroy(go);
                    yield return new WaitForSeconds(beats[i]);
                }
                _dim = false;
            }
            Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 0.55f, 1.4f);
            Hurt(act, 4f);
            if (go != null) Destroy(go);
        }

        // ------------------------------------------------------------------ Window: a seaweed hand on the glass
        IEnumerator Window(ActRuntime act, Camera cam)
        {
            var p = act.Player;
            var o = cam.transform.position;
            var f = Flat(cam.transform.forward);
            if (!Physics.Raycast(o, f, out var hit, 3.2f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) yield break;
            var n = Flat(hit.normal);
            var at = hit.point + n * 0.025f;
            at.y = Mathf.Max(p.Feet.y + 0.9f, o.y + Random.Range(-0.05f, 0.25f));
            var hand = BuildHand(Parent(act), at, n);
            Game.Audio.PlayAt("sfx_seaweed_slap", at, Bus.Effects, 1f, Random.Range(0.92f, 1.05f), 1.2f, 16f);
            Game.Audio.PlayAt("sfx_creature_near", at, Bus.Effects, 0.5f, 0.8f, 1.2f, 16f);
            Caption("caption.creature_slap", 2f, at);
            p.Shake(Gentle ? 0.1f : 0.3f, 0.25f);
            Hurt(act, 4f);
            yield return new WaitForSeconds(1.1f);
            // it drags down the glass, leaving nothing, and is gone
            for (float t = 0f; t < 0.7f && hand != null; t += Time.deltaTime)
            {
                hand.transform.position = at + Vector3.down * (t * t * 0.9f);
                yield return null;
            }
            if (hand != null) Destroy(hand);
        }

        /// <summary>A long-fingered hand of black water and weed, palm flat to the surface with normal <paramref name="n"/>.</summary>
        static GameObject BuildHand(Transform parent, Vector3 at, Vector3 n)
        {
            var root = new GameObject("Creature_hand");
            Track(root);
            if (parent != null) root.transform.SetParent(parent, true);
            root.layer = 2;
            root.transform.position = at;
            // local +z points out of the wall, local +y up the wall
            root.transform.rotation = Quaternion.LookRotation(n, Vector3.up);
            var skin = MatLib.Get("silhouette");
            var weed = MatLib.Get("algae");
            Part(root.transform, skin, new Vector3(0f, 0f, 0f), new Vector3(0.11f, 0.13f, 0.03f), 0f, PrimitiveType.Sphere);
            float[] xs = { -0.045f, -0.015f, 0.015f, 0.045f };
            float[] ls = { 0.15f, 0.19f, 0.2f, 0.16f };
            float[] tilt = { 14f, 4f, -4f, -12f };
            for (int i = 0; i < 4; i++)
                Part(root.transform, skin, new Vector3(xs[i] + Mathf.Sin(-tilt[i] * Mathf.Deg2Rad) * ls[i] * 0.5f, 0.06f + ls[i] * 0.5f, 0f),
                    new Vector3(0.018f, ls[i] * 0.5f, 0.018f), tilt[i], PrimitiveType.Capsule);
            Part(root.transform, skin, new Vector3(-0.08f, -0.01f, 0f), new Vector3(0.02f, 0.06f, 0.02f), 55f, PrimitiveType.Capsule);
            // the wrist and the weed hanging off it
            Part(root.transform, skin, new Vector3(0.01f, -0.14f, -0.02f), new Vector3(0.05f, 0.1f, 0.04f), -6f, PrimitiveType.Capsule);
            for (int i = 0; i < 5; i++)
                Part(root.transform, weed, new Vector3(-0.05f + i * 0.025f, -0.12f - (i % 2) * 0.05f, 0.012f),
                    new Vector3(0.008f, 0.09f + (i % 3) * 0.03f, 0.008f), (i - 2) * 6f, PrimitiveType.Capsule);
            return root;
        }

        // GameObject.CreatePrimitive needs these component types to survive engine-code stripping in an IL2CPP player
        // (Unity documents that it can fail at runtime otherwise), so they are referenced here on purpose.
        static readonly System.Type[] PrimitiveTypesKept =
        {
            typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider), typeof(SphereCollider), typeof(CapsuleCollider), typeof(MeshCollider)
        };

        static void Part(Transform parent, Material m, Vector3 local, Vector3 scale, float roll, PrimitiveType type)
        {
            var g = GameObject.CreatePrimitive(type);
            var c = g.GetComponent<Collider>();
            if (c != null) Destroy(c);
            g.layer = 2;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local;
            g.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            g.transform.localScale = type == PrimitiveType.Capsule ? new Vector3(scale.x * 2f, scale.y, scale.z * 2f) : scale * 2f;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        IEnumerator Out(GameObject go, float seconds)
        {
            if (Gentle) { if (go != null) Destroy(go); yield break; }
            for (float e = 0f; e < seconds && go != null; e += Time.deltaTime)
            {
                SetVisible(go, ((int)(e * 26f) % 3) != 0);
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
