using System;
using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The ship's own timbers inside enclosed rooms, so a cabin reads as the inside of a hull and not as a box:
    /// frames (ribs) up the side walls at half the deck-beam spacing, one under every beam end that
    /// DressUtil.CeilingBeams laid, a hanging knee where each of those beams meets a side wall, and a waterway
    /// timber along the foot of every wall. Baked into the room's Kit chunk with existing materials. No colliders;
    /// frames stand at most 15 cm off the wall and knees hug the beams above head height. Doors, blockers, story
    /// items, keep-clear points and furniture with colliders are left clear. Where everything goes is worked out by
    /// ShipFramePlan (plain arithmetic on the compiled level), so it can be checked outside Unity.
    /// </summary>
    public static class ShipFrames
    {
        // the world being dressed (weak: acts that never call Dress must not keep an old world alive)
        static readonly WeakReference<World> _world = new WeakReference<World>(null);
        static readonly Dictionary<RoomDef, float> Steps = new Dictionary<RoomDef, float>();

        static bool Current(World w) => w != null && _world.TryGetTarget(out var cur) && ReferenceEquals(cur, w);

        static void Forget()
        {
            Steps.Clear();
            _world.SetTarget(null);
        }

        /// <summary>Totals of the last Dress call.</summary>
        public static int LastFrames, LastKnees, LastWaterways, LastTriangles;

        /// <summary>Called by DressUtil.CeilingBeams: remembers the beam spacing so frames and knees land under the beams.</summary>
        public static void NoteBeams(World w, RoomDef room, float step)
        {
            if (w == null || room == null || step < 0.3f) return;
            if (!Current(w)) { Steps.Clear(); _world.SetTarget(w); }
            Steps[room] = step;
        }

        /// <summary>
        /// Frames, knees and waterways in every enclosed room of this world that has deck beams. Call once, after the
        /// rooms are dressed (furniture colliders are read to keep timbers out of shelves and bunks).
        /// <paramref name="keepClear"/>: points (decorations without colliders) no timber may come within 0.45 m of.
        /// </summary>
        public static void Dress(World w, LevelStyle style, params Vector3[] keepClear)
        {
            LastFrames = LastKnees = LastWaterways = LastTriangles = 0;
            if (w == null || w.Kit == null || w.Level == null || w.Act == null || !Current(w))
            {
                Forget();
                return;
            }
            try
            {
                var boxes = ObstacleBoxes(w, style, keepClear);
                bool dense = Game.Settings == null || Game.Settings.Quality >= 2;
                float halfT = style != null ? style.WallThickness * 0.5f : 0.1f;
                Func<WallPiece, bool> solid = wp => style == null || style.Wall(wp).Mode == WallMode.Solid;
                // the outer skin: a wall with no room beside it that the act would draw in hull planking if it were open
                // to the outside (cabins under the upper deck border a higher floor, so their side walls are not Void)
                Func<WallPiece, bool> hull = wp => style != null && wp.Kind != EdgeKind.Partition
                    && (style.Wall(new WallPiece { Room = wp.Room, A = wp.A, B = wp.B, Bot0 = wp.Bot0, Bot1 = wp.Bot1, Top0 = wp.Top0, Top1 = wp.Top1, Normal = wp.Normal, Kind = EdgeKind.Void }).Mat ?? "")
                        .StartsWith("hull", StringComparison.Ordinal);
                ShipFramePlan.Blocked blocked = (x0, y0, z0, x1, y1, z1) => Hits(boxes, x0, y0, z0, x1, y1, z1);
                foreach (var room in w.Act.Rooms)
                {
                    if (room == null || !Steps.TryGetValue(room, out float step) || !ShipFramePlan.Eligible(room)) continue;
                    var parts = ShipFramePlan.Plan(w.Level, w.Act, room, step, dense, halfT, solid, hull, blocked);
                    foreach (var p in parts) Emit(w.Kit, room.Id, p, dense);
                }
            }
            catch (Exception e)
            {
                // decoration only: never let it stop a chapter from loading
                Game.Warn("ship frames: " + e.Message);
            }
            finally
            {
                Forget();
            }
        }

        // ------------------------------------------------------------------ obstacles
        struct Aabb { public Vector3 Min, Max; }

        static List<Aabb> ObstacleBoxes(World w, LevelStyle style, Vector3[] keepClear)
        {
            var res = new List<Aabb>();
            // the level's own wall colliders (as GeometryBuilder.Wall makes them) are not furniture: a waterway runs
            // into the corner where a partition's collider stands; floors never count, timbers start 5 mm above them
            var walls = new List<Aabb>();
            float t = style != null ? style.WallThickness : 0.2f;
            foreach (var wp in w.Level.Walls)
            {
                float top = Mathf.Max(wp.Top0, wp.Top1), bot = Mathf.Min(wp.Bot0, wp.Bot1);
                float colTop = Mathf.Max(top, Mathf.Max(wp.Bot0, wp.Bot1) + 1.15f);
                var a = new Vector3(wp.A.X, 0f, wp.A.Z);
                var b = new Vector3(wp.B.X, 0f, wp.B.Z);
                var n = new Vector3(wp.Normal.X, 0f, wp.Normal.Z);
                var c = (a + b) * 0.5f + (wp.Kind == EdgeKind.Partition ? Vector3.zero : -n * (t * 0.5f)) + Vector3.up * ((colTop + bot) * 0.5f);
                var h = new Vector3(Mathf.Abs(b.x - a.x) * 0.5f + Mathf.Abs(n.x) * t * 0.5f, (colTop - bot) * 0.5f, Mathf.Abs(b.z - a.z) * 0.5f + Mathf.Abs(n.z) * t * 0.5f);
                walls.Add(new Aabb { Min = c - h, Max = c + h });
            }
            // furniture: every other collider box of the kit (bunks, shelves, chests, barrels ...)
            var cols = w.Kit.Root != null ? w.Kit.Root.Find("Colliders") : null;
            if (cols != null)
            {
                for (int i = 0; i < cols.childCount; i++)
                {
                    var tr = cols.GetChild(i);
                    var bc = tr.GetComponent<BoxCollider>();
                    if (bc == null) continue;
                    var box = Box(tr.localPosition + tr.localRotation * bc.center, bc.size * 0.5f, tr.localRotation);
                    if (!SameAsAny(box, walls)) res.Add(box);
                }
            }
            // things that move while unseen: their resting spot and anywhere they may be nudged to
            foreach (var d in w.Distortables)
            {
                if (d == null) continue;
                var p = w.Root != null ? w.Root.InverseTransformPoint(d.transform.position) : d.transform.position;
                res.Add(new Aabb { Min = p + new Vector3(-0.95f, -0.1f, -0.95f), Max = p + new Vector3(0.95f, 1.3f, 0.95f) });
            }
            if (keepClear != null)
                foreach (var p in keepClear)
                    res.Add(new Aabb { Min = p - Vector3.one * 0.45f, Max = p + Vector3.one * 0.45f });
            return res;
        }

        static Aabb Box(Vector3 c, Vector3 h, Quaternion rot)
        {
            var ax = rot * new Vector3(h.x, 0f, 0f);
            var ay = rot * new Vector3(0f, h.y, 0f);
            var az = rot * new Vector3(0f, 0f, h.z);
            var e = new Vector3(Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x), Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y), Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Aabb { Min = c - e, Max = c + e };
        }

        static bool SameAsAny(Aabb box, List<Aabb> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if ((box.Min - o.Min).sqrMagnitude < 4e-4f && (box.Max - o.Max).sqrMagnitude < 4e-4f) return true;
            }
            return false;
        }

        static bool Hits(List<Aabb> boxes, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                var b = boxes[i];
                if (x0 < b.Max.x && b.Min.x < x1 && y0 < b.Max.y && b.Min.y < y1 && z0 < b.Max.z && b.Min.z < z1) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ geometry
        static void Emit(Kit kit, string chunk, ShipFramePlan.Part p, bool dense)
        {
            var b = kit.B(chunk, "wood_dark", 1f);
            var iron = kit.B(chunk, "iron", 1f);
            int before = b.T.Count + iron.T.Count;
            switch (p.Kind)
            {
                case ShipFramePlan.Kind.Frame: Frame(b, p, dense); LastFrames++; break;
                case ShipFramePlan.Kind.Knee:
                    Knee(b, p, dense);
                    if (dense) Bolts(iron, p);
                    LastKnees++;
                    break;
                case ShipFramePlan.Kind.Waterway: Waterway(b, p); LastWaterways++; break;
            }
            LastTriangles += (b.T.Count + iron.T.Count - before) / 3;
        }

        /// <summary>A point given by position along the wall, distance off the wall face and height.</summary>
        static Vector3 P(ShipFramePlan.Part p, float s, float d, float y)
            => p.WallAlongX ? new Vector3(s, y, p.Face + p.Dir * d) : new Vector3(p.Face + p.Dir * d, y, s);

        static Vector3 Along(ShipFramePlan.Part p) => p.WallAlongX ? Vector3.right : Vector3.forward;
        static Vector3 Across(ShipFramePlan.Part p) => (p.WallAlongX ? Vector3.forward : Vector3.right) * p.Dir;

        /// <summary>Quad a-b-c-d facing 'outward', with the texture's u running from a to b.</summary>
        static void Face(MeshBuilder b, Vector3 a, Vector3 bb, Vector3 c, Vector3 d, Vector3 outward)
        {
            var n = Vector3.Cross(d - a, bb - a);
            if (Vector3.Dot(n, outward) >= 0f) b.Quad(a, bb, c, d);
            else b.Quad(bb, a, d, c);
        }

        static void Tri(MeshBuilder b, Vector3 a, Vector3 bb, Vector3 c, Vector3 outward)
        {
            var n = Vector3.Cross(c - a, bb - a);
            if (Vector3.Dot(n, outward) >= 0f) b.Tri(a, bb, c);
            else b.Tri(a, c, bb);
        }

        static readonly float[] DenseLevels = { 0f, 0.45f, 0.8f, 1f };
        static readonly float[] SparseLevels = { 0f, 1f };

        /// <summary>Tapered timber up the wall; on the hull it swells a little at mid height like a real futtock.</summary>
        static void Frame(MeshBuilder b, ShipFramePlan.Part p, bool dense)
        {
            float s = (p.S0 + p.S1) * 0.5f;
            var lv = dense ? DenseLevels : SparseLevels;
            var al = Along(p);
            var ac = Across(p);
            for (int i = 0; i < lv.Length - 1; i++)
            {
                float k0 = lv[i], k1 = lv[i + 1];
                float y0 = Mathf.Lerp(p.Y0, p.Y1, k0), y1 = Mathf.Lerp(p.Y0, p.Y1, k1);
                float w0 = ShipFramePlan.FrameHalfWidth(k0), w1 = ShipFramePlan.FrameHalfWidth(k1);
                float d0 = ShipFramePlan.FrameDepth(p.Hull, k0, dense), d1 = ShipFramePlan.FrameDepth(p.Hull, k1, dense);
                // face into the room, grain running up
                Face(b, P(p, s - w0, d0, y0), P(p, s - w1, d1, y1), P(p, s + w1, d1, y1), P(p, s + w0, d0, y0), ac);
                Face(b, P(p, s - w0, 0f, y0), P(p, s - w1, 0f, y1), P(p, s - w1, d1, y1), P(p, s - w0, d0, y0), -al);
                Face(b, P(p, s + w0, d0, y0), P(p, s + w1, d1, y1), P(p, s + w1, 0f, y1), P(p, s + w0, 0f, y0), al);
            }
        }

        /// <summary>Hanging knee: an L-shaped bracket with a curved throat under a beam end.</summary>
        static void Knee(MeshBuilder b, ShipFramePlan.Part p, bool dense)
        {
            var q = ShipFramePlan.KneeOutline(dense);       // (distance off the wall, height below the beam's underside)
            float s0 = p.S0, s1 = p.S1, top = p.Y1;
            var al = Along(p);
            var ac = Across(p);
            Vector3 Q(float s, int i) => P(p, s, q[i].d, top - q[i].h);
            // both flat sides, as a fan from the corner against the wall under the beam (the outline is star-shaped from there)
            for (int i = 1; i < q.Length - 1; i++)
            {
                Tri(b, Q(s0, 0), Q(s0, i), Q(s0, i + 1), -al);
                Tri(b, Q(s1, 0), Q(s1, i), Q(s1, i + 1), al);
            }
            // the edge all round except the top (against the beam) and the back (against the wall)
            for (int i = 1; i < q.Length - 1; i++)
            {
                float ed = q[i + 1].d - q[i].d, eh = -(q[i + 1].h - q[i].h);   // edge direction in (off-wall, up)
                var outward = ac * (-eh) + Vector3.up * ed;                      // left of a clockwise outline
                Face(b, Q(s0, i), Q(s1, i), Q(s1, i + 1), Q(s0, i + 1), outward);
            }
        }

        static readonly (float d, float h)[] BoltSpots = { (0.12f, 0.12f) };

        /// <summary>A through-bolt head on each side of a knee, in its heel.</summary>
        static void Bolts(MeshBuilder b, ShipFramePlan.Part p)
        {
            var al = Along(p);
            var rot = Quaternion.LookRotation(al, Vector3.up);
            foreach (var (d, h) in BoltSpots)
            {
                var c = P(p, (p.S0 + p.S1) * 0.5f, d, p.Y1 - h);
                float half = (p.S1 - p.S0) * 0.5f + 0.008f;
                // a small cap proud of each side face; the face against the knee is left out
                b.Box(c + al * half, new Vector3(0.035f, 0.035f, 0.016f), rot, 63 & ~32);
                b.Box(c - al * half, new Vector3(0.035f, 0.035f, 0.016f), rot, 63 & ~16);
            }
        }

        /// <summary>Waterway / skirting timber along the foot of a wall.</summary>
        static void Waterway(MeshBuilder b, ShipFramePlan.Part p)
        {
            var al = Along(p);
            var ac = Across(p);
            float d = ShipFramePlan.WaterDepth, y0 = p.Y0, y1 = p.Y1;
            Face(b, P(p, p.S0, d, y0), P(p, p.S1, d, y0), P(p, p.S1, d, y1), P(p, p.S0, d, y1), ac);
            Face(b, P(p, p.S0, d, y1), P(p, p.S1, d, y1), P(p, p.S1, 0f, y1), P(p, p.S0, 0f, y1), Vector3.up);
            Face(b, P(p, p.S0, 0f, y0), P(p, p.S0, d, y0), P(p, p.S0, d, y1), P(p, p.S0, 0f, y1), -al);
            Face(b, P(p, p.S1, d, y0), P(p, p.S1, 0f, y0), P(p, p.S1, 0f, y1), P(p, p.S1, d, y1), al);
        }
    }

    #region plan
    /// <summary>
    /// Where the ship's timbers go in one room: plain arithmetic on the compiled level, no Unity types
    /// (a throwaway check recomputes it outside Unity from the same data).
    /// </summary>
    public static class ShipFramePlan
    {
        public enum Kind { Frame, Knee, Waterway }

        /// <summary>True when something (furniture, a keep-clear point) is inside this box.</summary>
        public delegate bool Blocked(float x0, float y0, float z0, float x1, float y1, float z1);

        public struct Part
        {
            public Kind Kind;
            public bool WallAlongX;     // the wall runs along X (its face is at a constant Z)
            public float S0, S1;        // extent along the wall
            public float Face;          // the wall's face on the room side (X, or Z when WallAlongX)
            public float Dir;           // +1 / -1: the way into the room across the face
            public float Depth;         // furthest the part stands off the face
            public float Y0, Y1;
            public bool Hull;           // on the ship's outer skin
            public float MinX => WallAlongX ? S0 : Math.Min(Face, Face + Dir * Depth);
            public float MaxX => WallAlongX ? S1 : Math.Max(Face, Face + Dir * Depth);
            public float MinZ => WallAlongX ? Math.Min(Face, Face + Dir * Depth) : S0;
            public float MaxZ => WallAlongX ? Math.Max(Face, Face + Dir * Depth) : S1;
        }

        public const float FrameWidth = 0.16f;      // along the wall at the foot
        public const float HullDepth = 0.12f;       // off the wall at the foot (hull frames)
        public const float StudDepth = 0.09f;       // off the wall at the foot (frames on inner bulkheads)
        public const float Swell = 0.025f;          // mid-height swell of hull frames
        public const float KneeWidth = 0.12f;
        public const float KneeReach = 0.36f;       // along the beam's underside
        public const float KneeDrop = 0.5f;         // down the wall
        public const float BeamDepth = 0.18f;       // DressUtil.CeilingBeams: beams 0.18 m deep under the ceiling
        public const float WaterHeight = 0.12f;
        public const float WaterDepth = 0.06f;
        public const float EndGap = 0.12f;          // frames keep this far from the end of a wall run (corners, gaps)
        public const float DoorGap = 0.15f;         // ... and this far from a door opening
        public const float ItemRadius = 0.6f;       // ... and from a story item's interaction point

        public static bool Eligible(RoomDef r) => r != null && r.Ceil && !r.IsRamp && !r.Outdoor && r.Enclosed;

        public static float FrameHalfWidth(float k) => FrameWidth * 0.5f * (1f - 0.18f * k);

        public static float FrameDepth(bool hull, float k, bool swell)
        {
            if (!hull) return StudDepth * (1f - 0.2f * k);
            float d = HullDepth * (1f - 0.25f * k);
            return swell ? d + Swell * (float)Math.Sin(Math.PI * k) : d;
        }

        public static float MaxDepth(bool hull) => hull ? HullDepth + Swell : StudDepth;

        /// <summary>Knee outline, clockwise: (distance off the wall, depth below the beam's underside).</summary>
        public static (float d, float h)[] KneeOutline(bool dense)
        {
            int arc = dense ? 4 : 1;
            var res = new (float d, float h)[3 + arc + 1];
            res[0] = (0f, 0f);
            res[1] = (KneeReach, 0f);
            float rx = KneeReach - 0.1f, ry = KneeDrop - 0.08f;
            // throat: a quarter ellipse round the far corner (KneeReach, KneeDrop), from under the beam down to the wall
            for (int i = 0; i <= arc; i++)
            {
                double phi = Math.PI * 0.5 * (1.0 - i / (double)arc);
                res[2 + i] = ((float)(KneeReach - rx * Math.Cos(phi)), (float)(KneeDrop - ry * Math.Sin(phi)));
            }
            res[res.Length - 1] = (0f, KneeDrop);
            return res;
        }

        /// <summary>
        /// Every timber of one room. 'step' is the room's deck-beam spacing (DressUtil.CeilingBeams); 'halfT' half the
        /// wall thickness (partitions are centred on their line); 'solid' says which walls are drawn as solid walls;
        /// 'hull' which of them are the ship's outer skin; 'blocked' is the furniture test (may be null).
        /// </summary>
        public static List<Part> Plan(CompiledLevel lv, ActDef act, RoomDef room, float step, bool dense, float halfT,
            Func<WallPiece, bool> solid, Func<WallPiece, bool> hull, Blocked blocked)
        {
            var res = new List<Part>();
            if (lv == null || act == null || !Eligible(room) || step < 0.3f) return res;
            var r = room.Rect;
            bool beamsAlongX = r.W <= r.D;                       // same rule as DressUtil.CeilingBeams
            float from = beamsAlongX ? r.Z : r.X, to = beamsAlongX ? r.MaxZ : r.MaxX;
            float floor = room.Floor, ceil = room.Floor + room.CeilH;
            float beamUnder = ceil - BeamDepth;
            foreach (var wp in lv.Walls)
            {
                bool mine = wp.Room == room;
                bool theirs = !mine && wp.Other == room && wp.Kind == EdgeKind.Partition;
                if (!mine && !theirs) continue;
                if (wp.Kind == EdgeKind.Drop) continue;
                if (solid != null && !solid(wp)) continue;
                bool alongX = wp.AlongX;
                float nx = mine ? wp.Normal.X : -wp.Normal.X, nz = mine ? wp.Normal.Z : -wp.Normal.Z;
                float dir = alongX ? Math.Sign(nz) : Math.Sign(nx);
                if (dir == 0f) continue;
                float line = alongX ? wp.A.Z : wp.A.X;
                float face = line + dir * (wp.Kind == EdgeKind.Partition ? halfT : 0f);
                float s0 = alongX ? Math.Min(wp.A.X, wp.B.X) : Math.Min(wp.A.Z, wp.B.Z);
                float s1 = alongX ? Math.Max(wp.A.X, wp.B.X) : Math.Max(wp.A.Z, wp.B.Z);
                bool isHull = hull != null && mine && hull(wp);
                var proto = new Part { WallAlongX = alongX, Face = face, Dir = dir, Hull = isHull };

                // waterway along every wall: cut into runs that keep clear of furniture
                const float piece = 0.5f;
                int n = Math.Max(1, (int)Math.Ceiling((s1 - s0) / piece));
                float runStart = float.NaN;
                for (int i = 0; i <= n; i++)
                {
                    bool ok = false;
                    float a = s0 + (s1 - s0) * i / n, c = s0 + (s1 - s0) * (i + 1) / n;
                    if (i < n)
                    {
                        var wpart = proto; wpart.Kind = Kind.Waterway; wpart.S0 = a; wpart.S1 = c; wpart.Depth = WaterDepth; wpart.Y0 = floor; wpart.Y1 = floor + (alongX ? WaterHeight - 0.01f : WaterHeight);
                        ok = Clear(lv, act, wpart, -0.01f, false, blocked);   // runs right up to a door's jamb
                    }
                    if (ok && float.IsNaN(runStart)) runStart = a;
                    if (!ok && !float.IsNaN(runStart))
                    {
                        var run = proto; run.Kind = Kind.Waterway; run.S0 = runStart; run.S1 = a; run.Depth = WaterDepth; run.Y0 = floor; run.Y1 = floor + (alongX ? WaterHeight - 0.01f : WaterHeight);
                        res.Add(run);
                        runStart = float.NaN;
                    }
                }

                // frames and knees only on the side walls the beams rest on
                if (alongX == beamsAlongX) continue;
                for (int j = 0; ; j++)
                {
                    float s = from + step * 0.5f * (j + 1);
                    if (s > to - 0.05f) break;
                    bool underBeam = j % 2 == 0 && s < to - 0.2f;
                    if (!dense && !underBeam) continue;
                    float hw = FrameWidth * 0.5f;
                    if (s - hw < s0 + EndGap || s + hw > s1 - EndGap) continue;
                    var f = proto; f.Kind = Kind.Frame; f.S0 = s - hw; f.S1 = s + hw; f.Depth = MaxDepth(isHull); f.Y0 = floor; f.Y1 = ceil;
                    if (!Clear(lv, act, f, DoorGap, true, blocked)) continue;
                    res.Add(f);
                    if (!underBeam) continue;
                    var k = proto; k.Kind = Kind.Knee; k.S0 = s - KneeWidth * 0.5f; k.S1 = s + KneeWidth * 0.5f; k.Depth = KneeReach; k.Y0 = beamUnder - KneeDrop; k.Y1 = beamUnder;
                    if (Clear(lv, act, k, DoorGap, true, blocked)) res.Add(k);
                }
            }
            return res;
        }

        /// <summary>Clear of door openings and their frames, blockers, story items and (optionally) furniture.</summary>
        public static bool Clear(CompiledLevel lv, ActDef act, Part p, float doorGap, bool items, Blocked blocked)
        {
            float x0 = p.MinX, x1 = p.MaxX, z0 = p.MinZ, z1 = p.MaxZ;
            foreach (var o in lv.Openings)
            {
                if (p.Y1 < o.Y - 0.1f || p.Y0 > o.Y + 3.2f) continue;
                float half = o.Width * 0.5f + doorGap;
                float ox0, ox1, oz0, oz1;
                if (o.EdgeAlongX) { ox0 = o.Center.X - half; ox1 = o.Center.X + half; oz0 = o.Center.Z - 0.35f; oz1 = o.Center.Z + 0.35f; }
                else { oz0 = o.Center.Z - half; oz1 = o.Center.Z + half; ox0 = o.Center.X - 0.35f; ox1 = o.Center.X + 0.35f; }
                if (x0 < ox1 && ox0 < x1 && z0 < oz1 && oz0 < z1) return false;
            }
            foreach (var b in act.Blockers)
            {
                var br = b.Rect.Expanded(0.1f);
                if (x0 < br.MaxX && br.X < x1 && z0 < br.MaxZ && br.Z < z1) return false;
            }
            if (items)
            {
                foreach (var it in act.Items)
                {
                    var ir = act.Room(it.Room);
                    float iy = (ir != null ? ir.FloorAt(it.Pos.X, it.Pos.Z) : 0f) + it.Height;
                    if (Dist(it.Pos.X, iy, it.Pos.Z, x0, p.Y0, z0, x1, p.Y1, z1) < ItemRadius) return false;
                    if (it.Slots != null)
                        foreach (var sl in it.Slots)
                            if (Dist(sl.X, iy, sl.Z, x0, p.Y0, z0, x1, p.Y1, z1) < ItemRadius + 0.3f) return false;
                }
            }
            // furniture test on a box shrunk by 5 mm, so the wall slab and floor the timber rests on never count
            if (blocked != null && blocked(x0 + 0.005f, p.Y0 + 0.005f, z0 + 0.005f, x1 - 0.005f, p.Y1 - 0.005f, z1 - 0.005f)) return false;
            return true;
        }

        static float Dist(float px, float py, float pz, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            float dx = Math.Max(0f, Math.Max(x0 - px, px - x1));
            float dy = Math.Max(0f, Math.Max(y0 - py, py - y1));
            float dz = Math.Max(0f, Math.Max(z0 - pz, pz - z1));
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }
    #endregion
}
