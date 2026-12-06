using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0 helpers for the temple (Act4Dressing, Act4Director) and the endings (EndingsDirector): static models from
    /// Resources/Undertow/Models placed at a given scale, story characters posed with their arms around someone,
    /// moss on a face, and spoken lines with subtitles. A missing model returns null and the caller keeps its code
    /// geometry, so a missing file never breaks a scene.
    /// </summary>
    public static class Act4Kit
    {
        /// <summary>Instantiates a static model with its own pivot at <paramref name="pos"/>, uniform <paramref name="scale"/>.</summary>
        public static GameObject Model(string file, Transform parent, Vector3 pos, Quaternion rot, float scale, string hideChild = null)
        {
            var src = ModelLib.Load(file);
            if (src == null) return null;
            GameObject go = null;
            try
            {
                go = Object.Instantiate(src, parent);
                go.name = "model_" + file;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                if (hideChild != null)
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        if (t != go.transform && t.name == hideChild) t.gameObject.SetActive(false);
                go.transform.position = pos;
                go.transform.rotation = rot;
                go.transform.localScale = Vector3.one * scale;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                return go;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Undertow] model " + file + " skipped: " + e.Message);
                if (go != null) Object.Destroy(go);
                return null;
            }
        }

        /// <summary>Like <see cref="Model"/>, but scaled so the visible height is <paramref name="height"/> and the bottom sits on pos.y.</summary>
        public static GameObject ModelHeight(string file, Transform parent, Vector3 pos, Quaternion rot, float height, string hideChild = null)
        {
            var go = Model(file, parent, pos, rot, 1f, hideChild);
            if (go == null) return null;
            var b = Bounds(go);
            if (b.size.y < 1e-4f) return go;
            go.transform.localScale = Vector3.one * (height / b.size.y);
            b = Bounds(go);
            go.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            return go;
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(false);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>A story character (CharacterStage), kept off the interaction raycasts (layer 2) and given a body to bump into.</summary>
        public static GameObject Actor(string model, Transform parent, Vector3 pos, float yaw, StagePose pose = StagePose.Stand, StageMode mode = StageMode.Still, float height = 0f, bool solid = false)
        {
            var go = CharacterStage.Spawn(model, parent, pos, yaw, pose, mode, height);
            if (go == null) return null;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            if (solid)
            {
                var cap = go.AddComponent<CapsuleCollider>();
                float h = height > 0f ? height : CharacterStage.DefaultHeight(model);
                cap.height = h;
                cap.radius = 0.28f;
                cap.center = new Vector3(0f, h * 0.5f, 0f);
            }
            return go;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        static void Aim(Transform bone, Vector3 childPos, Vector3 target)
        {
            var cur = childPos - bone.position;
            var want = target - bone.position;
            if (cur.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
            bone.rotation = Quaternion.FromToRotation(cur.normalized, want.normalized) * bone.rotation;
        }

        /// <summary>
        /// Wraps the character's arms round a body whose chest is at <paramref name="chest"/> (a hug, or the Keeper holding
        /// someone from behind). World-space aiming of the upper and lower arm bones; skipped quietly on a figure without bones.
        /// </summary>
        public static void ArmsAround(GameObject who, Vector3 chest, float reach = 0.2f)
        {
            if (who == null) return;
            var root = who.transform;
            var fwd = root.forward;
            foreach (var side in new[] { "L", "R" })
            {
                var u = Find(root, "upperarm01." + side);
                var l = Find(root, "lowerarm01." + side);
                var h = Find(root, "wrist." + side);
                if (u == null || l == null) continue;
                var outward = u.position - root.position;
                outward.y = 0f;
                outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : root.right;
                var elbow = chest + outward * reach - fwd * 0.08f;
                Aim(u, l.position, elbow);
                if (h != null) Aim(l, h.position, chest + fwd * (reach * 0.9f) - outward * 0.1f);
            }
        }

        /// <summary>One arm held out (reaching for a hand, or for the light). side: "L" or "R".</summary>
        public static void Reach(GameObject who, string side, Vector3 target)
        {
            if (who == null) return;
            var u = Find(who.transform, "upperarm01." + side);
            var l = Find(who.transform, "lowerarm01." + side);
            var h = Find(who.transform, "wrist." + side);
            if (u == null || l == null) return;
            Aim(u, l.position, target);
            if (h != null) Aim(l, h.position, target);
        }

        /// <summary>Strands of weed hanging from a head (the fog growing on Elis). Local to <paramref name="parent"/>.</summary>
        public static GameObject Moss(Transform parent, Vector3 headLocal, float size, int seed)
        {
            var rng = new Rng(seed);
            var pm = new PropMesh();
            for (int i = 0; i < 22; i++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f);
                float r = size * rng.Range(0.07f, 0.11f);
                var top = headLocal + new Vector3(Mathf.Cos(a) * r, size * rng.Range(0.02f, 0.08f), Mathf.Sin(a) * r);
                var path = new List<Vector3> { top };
                float len = size * rng.Range(0.12f, 0.34f);
                for (int k = 1; k <= 4; k++)
                    path.Add(top + new Vector3(Mathf.Cos(a) * k * 0.012f + rng.Range(-0.01f, 0.01f), -len * k / 4f, Mathf.Sin(a) * k * 0.012f));
                pm["algae"].Tube(path, size * 0.006f, 4, 0.3f);
            }
            for (int i = 0; i < 6; i++)
            {
                // patches on the cheeks and forehead
                float a = rng.Range(-1.1f, 1.1f);
                var p = headLocal + new Vector3(Mathf.Sin(a) * size * 0.075f, -size * rng.Range(0.02f, 0.06f), Mathf.Cos(a) * size * 0.08f);
                pm["algae"].Disc(p, Quaternion.LookRotation(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a))) * Quaternion.Euler(90f, 0f, 0f), size * rng.Range(0.012f, 0.025f), 7);
            }
            var go = pm.Spawn("moss", parent, Vector3.zero, Quaternion.identity, false);
            go.layer = 2;
            return go;
        }

        /// <summary>
        /// A spoken line: the subtitle in the player's language and the English recording (vo_&lt;key without "voice."&gt;),
        /// or the speaker's hum when there is no recording. Positional when <paramref name="from"/> is given. Returns the hold time.
        /// </summary>
        public static float Say(VoiceKind who, string key, Vector3? from = null, float min = 3f)
        {
            if (Game.Loc == null || !Game.Loc.Has(key)) return 0f;
            string text = Game.Loc[key];
            float seconds = Mathf.Clamp(2.2f + text.Split(' ').Length * 0.36f, min, 9f);
            var id = ActRuntime.VoiceClipId("vo_" + key.Replace("voice.", ""));
            var rec = id != null ? Game.Audio.Clip(id) : null;
            if (rec != null) seconds = Mathf.Max(seconds, rec.length + 0.4f);
            else
            {
                id = "vo_hum_" + who.ToString().ToLowerInvariant();
                if (Game.Audio.Clip(id) == null) id = null;
            }
            Game.UI.Subtitles.Say(who, text, seconds, who == VoiceKind.Adrian ? null : from);
            if (id != null)
            {
                if (from.HasValue && who != VoiceKind.Adrian) Game.Audio.PlayAt(id, from.Value, Bus.Voice, 1f, 1f, 2.5f, 40f, true);
                else Game.Audio.Play2D(id, Bus.Voice, 0.95f);
            }
            return seconds;
        }

        public static void Caption(string key, float seconds, Vector3? at = null)
        {
            if (Game.Settings != null && Game.Settings.SoundCaptions && Game.Loc.Has(key)) Game.UI.Subtitles.Caption(Game.Loc[key], seconds, at);
        }
    }
}
