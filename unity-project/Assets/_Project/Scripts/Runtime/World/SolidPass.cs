using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0.0 play-test: the player walked through much of the furniture and clutter, because the dressings baked it
    /// as pure mesh. After an act is dressed, every baked prop that stands on a walkable floor and is big enough to be
    /// in the way (at least 0.5 m tall and 0.25 m across) gets a box collider round its solid parts, unless that box
    /// would stand in a doorway, on a story item, on a blocker, at the spawn, or leave less than a child's width of a
    /// narrow room free. The colliders (and the low beams below) are listed so the Keeper's body ignores them: it
    /// still moves the way it always did.
    ///
    /// Low beams: in a few passages a fallen beam lies across at 1.1 m, so the way on is under it, crouched (Ctrl).
    /// Standing, she is stopped; a short hint says to crouch.
    /// </summary>
    public static class SolidPass
    {
        public static readonly List<Collider> Colliders = new List<Collider>();
        static readonly List<(Vector3 A, Vector3 B)> s_beams = new List<(Vector3, Vector3)>();
        public static IReadOnlyList<(Vector3 A, Vector3 B)> Beams => s_beams;

        public const float BeamUnder = 1.15f;  // crouched she is 0.95 m (+ skin, + a ramp's slope), standing 1.32 m

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Colliders.Clear(); s_beams.Clear(); }

        public static void Apply(World w)
        {
            Colliders.RemoveAll(c => c == null);
            s_beams.Clear();
            var holder = new GameObject("SolidPass").transform;
            holder.SetParent(w.Root, false);
            int added = 0;
            foreach (var (local, m, chunk) in w.Kit.Baked)
            {
                if (chunk != null && (chunk.StartsWith("hull") || chunk.StartsWith("walk_"))) continue;
                // world box: the solid parts' corners through the prop's matrix
                var wb = new Bounds(m.MultiplyPoint3x4(local.min), Vector3.zero);
                for (int i = 1; i < 8; i++)
                {
                    var c = new Vector3((i & 1) != 0 ? local.max.x : local.min.x, (i & 2) != 0 ? local.max.y : local.min.y, (i & 4) != 0 ? local.max.z : local.min.z);
                    wb.Encapsulate(m.MultiplyPoint3x4(c));
                }
                if (wb.size.y < 0.5f || wb.size.y > 6f) continue;
                if (Mathf.Min(wb.size.x, wb.size.z) < 0.25f) continue;
                if (wb.size.x * wb.size.z > 6f) continue;
                if (!Allowed(w, wb)) continue;
                var go = new GameObject("solid");
                go.transform.SetParent(holder, false);
                var bc = go.AddComponent<BoxCollider>();
                // the prop's own orientation when it is only turned about Y (most are); otherwise the world box
                var rot = m.rotation;
                bool upright = Vector3.Dot(rot * Vector3.up, Vector3.up) > 0.999f;
                if (upright)
                {
                    go.transform.SetPositionAndRotation(m.MultiplyPoint3x4(local.center), rot);
                    var sc = m.lossyScale;
                    bc.size = Vector3.Scale(local.size, new Vector3(Mathf.Abs(sc.x), Mathf.Abs(sc.y), Mathf.Abs(sc.z))) - new Vector3(0.04f, 0.02f, 0.04f);
                }
                else
                {
                    go.transform.position = wb.center;
                    bc.size = wb.size - new Vector3(0.04f, 0.02f, 0.04f);
                }
                Colliders.Add(bc);
                added++;
            }
            LowBeams(w, holder);
            Game.Log("solid pass: " + added + " props made solid, " + s_beams.Count + " low beams");
        }

        static bool Allowed(World w, Bounds b)
        {
            var act = w.Act;
            // on a walkable floor: some room under it whose floor is at its foot
            RoomDef room = null;
            foreach (var r in act.Rooms)
            {
                if (!r.Rect.Contains(b.center.x, b.center.z)) continue;
                if (Mathf.Abs(r.FloorAt(b.center.x, b.center.z) - b.min.y) > 0.35f) continue;
                room = r;
                break;
            }
            if (room == null) return false;
            // a narrow room keeps a child's width free beside it
            float across = room.Rect.W <= room.Rect.D ? b.size.x : b.size.z;
            if (Mathf.Min(room.Rect.W, room.Rect.D) - across < 1.1f) return false;
            float x0 = b.min.x, x1 = b.max.x, z0 = b.min.z, z1 = b.max.z;
            // doorways
            foreach (var o in w.Level.Openings)
            {
                // the whole approach stays free on both sides: a door leaf opens only when she gets within
                // SwingDoor.Reach of it, so a solid barrel a metre in front of it must never keep her back
                float half = o.Width * 0.5f + 0.9f;
                const float depth = 2.4f;
                float ox0, ox1, oz0, oz1;
                if (o.EdgeAlongX) { ox0 = o.Center.X - half; ox1 = o.Center.X + half; oz0 = o.Center.Z - depth; oz1 = o.Center.Z + depth; }
                else { oz0 = o.Center.Z - half; oz1 = o.Center.Z + half; ox0 = o.Center.X - depth; ox1 = o.Center.X + depth; }
                if (x0 < ox1 && ox0 < x1 && z0 < oz1 && oz0 < z1) return false;
            }
            // shared open edges between rooms (no door): keep them clear too
            foreach (var r in act.Rooms)
            {
                if (r == room) continue;
                bool openEdge = (LevelCompiler.OpenKind(r.Kind) && LevelCompiler.OpenKind(room.Kind)) || r.IsRamp || room.IsRamp;
                if (!openEdge) continue;   // a wall stands between them (or a door, handled above)
                var e = r.Rect.Expanded(0.6f);
                if (x0 < e.MaxX && e.X < x1 && z0 < e.MaxZ && e.Z < z1 && Mathf.Abs(r.FloorAt(b.center.x, b.center.z) - b.min.y) < 1.0f) return false;
            }
            foreach (var bl in act.Blockers)
            {
                var br = bl.Rect.Expanded(0.3f);
                if (x0 < br.MaxX && br.X < x1 && z0 < br.MaxZ && br.Z < z1) return false;
            }
            foreach (var it in act.Items)
            {
                // pushable crates need their whole run free, not just where they start
                float m = it.Kind == ItemKind.Crate ? 1.6f : 0.45f;
                if (it.Pos.X > x0 - m && it.Pos.X < x1 + m && it.Pos.Z > z0 - m && it.Pos.Z < z1 + m) return false;
                if (it.Slots != null)
                    foreach (var sl in it.Slots)
                        if (sl.X > x0 - 1.6f && sl.X < x1 + 1.6f && sl.Z > z0 - 1.6f && sl.Z < z1 + 1.6f) return false;
            }
            // a room with a crate puzzle keeps all its floor free: crates are pushed anywhere in it
            foreach (var it in act.Items)
                if (it.Kind == ItemKind.Crate && it.Room == room.Id) return false;
            foreach (var g in act.Goals)
                if (g.Pos.X > x0 - 0.45f && g.Pos.X < x1 + 0.45f && g.Pos.Z > z0 - 0.45f && g.Pos.Z < z1 + 0.45f) return false;
            if (act.Spawn.X > x0 - 0.8f && act.Spawn.X < x1 + 0.8f && act.Spawn.Z > z0 - 0.8f && act.Spawn.Z < z1 + 0.8f) return false;
            return true;
        }

        // ------------------------------------------------------------------ crouch-under beams
        static void LowBeams(World w, Transform holder)
        {
            switch (w.Act.Id)
            {
                case 1: Beam(w, holder, "a1_spine", new Vector2(6f, 52f), new Vector2(10f, 52.4f)); break;      // between the music room and the surgeon's
                case 2: Beam(w, holder, "a2_g4", new Vector2(4f, 162f), new Vector2(8f, 161.2f)); break;        // a yard across the dark passage
                case 4: Beam(w, holder, "a4_tide3", new Vector2(40f, 114f), new Vector2(44f, 114.3f)); break;   // a fallen lintel in the tide tunnel
            }
        }

        static void Beam(World w, Transform holder, string roomId, Vector2 a2, Vector2 b2)
        {
            var r = w.Act.Room(roomId);
            if (r == null) return;
            var mid = (a2 + b2) * 0.5f;
            float floor = r.FloorAt(mid.x, mid.y);
            float cy = floor + BeamUnder + 0.15f;
            // a little past the walls at both ends, so it rests in them
            var dir = new Vector3(b2.x - a2.x, 0f, b2.y - a2.y).normalized;
            var a = new Vector3(a2.x, cy, a2.y) - dir * 0.25f;
            var b = new Vector3(b2.x, cy, b2.y) + dir * 0.25f;
            string mat = w.Act.Id == 4 ? "stone" : "wood_dark";
            w.Kit.B(roomId, mat, 1f).Cylinder(a, Quaternion.FromToRotation(Vector3.up, (b - a).normalized), (b - a).magnitude, 0.15f, 0.14f, 10);
            var go = new GameObject("lowbeam_" + roomId);
            go.transform.SetParent(holder, false);
            go.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(dir));
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.3f, 0.3f, (b - a).magnitude);
            // above the beam up to head height of an adult, so standing she cannot squeeze over it either
            var up = new GameObject("lowbeam_above");
            up.transform.SetParent(go.transform, false);
            up.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var uc = up.AddComponent<BoxCollider>();
            uc.size = new Vector3(0.3f, 1.5f, (b - a).magnitude);
            Colliders.Add(bc);
            Colliders.Add(uc);
            s_beams.Add((a, b));
        }

        /// <summary>Distance on the ground from p to the nearest low beam (infinity when there is none).</summary>
        public static float NearestBeam(Vector3 p)
        {
            float best = float.PositiveInfinity;
            foreach (var (a, b) in s_beams)
            {
                var ab = new Vector2(b.x - a.x, b.z - a.z);
                var ap = new Vector2(p.x - a.x, p.z - a.z);
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                float d = (ap - ab * t).magnitude;
                if (Mathf.Abs(p.y - (a.y - BeamUnder - 0.15f)) < 1.2f) best = Mathf.Min(best, d);
            }
            return best;
        }
    }
}
