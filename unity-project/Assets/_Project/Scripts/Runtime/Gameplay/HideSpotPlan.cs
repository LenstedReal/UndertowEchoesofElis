using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: where the hiding places stand and when the Keeper's set-piece chases start, per act.
    ///
    /// Everything is placed relative to a room (its id, the wall the hiding place stands against, how far along
    /// that wall), because the act files move their furniture around: each place is checked when the act starts
    /// (walkable floor, nothing solid in the way, room to step out in front, not in a doorway or on an item) and
    /// slides along the wall a little to find space - or is quietly left out. Rooms that no longer exist are skipped.
    /// </summary>
    public static class HideSpotPlan
    {
        struct SpotDef
        {
            public int Act;
            public string Room;
            public char Wall;       // N (max Z), S (min Z), E (max X), W (min X): the wall it stands against
            public float T;         // 0..1 along that wall (from min X / min Z)
            public HideKind Kind;
            public SpotDef(int act, string room, char wall, float t, HideKind kind) { Act = act; Room = room; Wall = wall; T = t; Kind = kind; }
        }

        const HideKind Barrel = HideKind.Barrel, Wardrobe = HideKind.Wardrobe, Bunk = HideKind.UnderBunk, Table = HideKind.UnderTable, Crawl = HideKind.Crawl;

        static readonly SpotDef[] Spots =
        {
            // ---- Act I: the galleon. Barrels on the decks and in the holds, bunks and wardrobes in the cabins.
            new SpotDef(1, "a1_stern", 'W', 0.7f, Barrel),
            new SpotDef(1, "a1_main", 'W', 0.35f, Barrel),
            new SpotDef(1, "a1_main", 'E', 0.62f, Barrel),
            new SpotDef(1, "a1_fore", 'E', 0.3f, Barrel),
            new SpotDef(1, "a1_fore", 'W', 0.6f, Crawl),
            new SpotDef(1, "a1_spine", 'W', 0.42f, Barrel),
            new SpotDef(1, "a1_spine", 'E', 0.7f, Barrel),
            new SpotDef(1, "a1_crew", 'W', 0.24f, Bunk),
            new SpotDef(1, "a1_crew", 'W', 0.74f, Bunk),
            new SpotDef(1, "a1_crew", 'N', 0.35f, Barrel),
            new SpotDef(1, "a1_store", 'E', 0.3f, Barrel),
            new SpotDef(1, "a1_store", 'E', 0.7f, Barrel),
            new SpotDef(1, "a1_store", 'N', 0.5f, Crawl),
            new SpotDef(1, "a1_surg", 'W', 0.5f, Wardrobe),
            new SpotDef(1, "a1_surg", 'N', 0.4f, Table),
            new SpotDef(1, "a1_nessa", 'E', 0.35f, Bunk),
            new SpotDef(1, "a1_nessa", 'N', 0.6f, Wardrobe),
            new SpotDef(1, "a1_cargo", 'W', 0.3f, Barrel),
            new SpotDef(1, "a1_cargo", 'W', 0.62f, Crawl),
            new SpotDef(1, "a1_cargo", 'E', 0.45f, Barrel),
            new SpotDef(1, "a1_cargo", 'S', 0.25f, Barrel),
            new SpotDef(1, "a1_capt", 'N', 0.25f, Wardrobe),
            new SpotDef(1, "a1_capt", 'E', 0.55f, Table),

            // ---- Act II: the ship graveyard. Gaps under wreckage, barrels washed up, the hold and the tent.
            new SpotDef(2, "a2_boat", 'E', 0.6f, Barrel),
            new SpotDef(2, "a2_b", 'W', 0.3f, Barrel),
            new SpotDef(2, "a2_b", 'E', 0.6f, Crawl),
            new SpotDef(2, "a2_g2", 'W', 0.3f, Barrel),
            new SpotDef(2, "a2_tent", 'E', 0.5f, Table),
            new SpotDef(2, "a2_tent", 'N', 0.3f, Barrel),
            new SpotDef(2, "a2_c", 'W', 0.5f, Crawl),
            new SpotDef(2, "a2_c", 'E', 0.3f, Barrel),
            new SpotDef(2, "a2_c", 'E', 0.75f, Barrel),
            new SpotDef(2, "a2_d", 'W', 0.6f, Barrel),
            new SpotDef(2, "a2_d", 'E', 0.4f, Crawl),
            new SpotDef(2, "a2_g4", 'W', 0.5f, Barrel),
            new SpotDef(2, "a2_g4", 'E', 0.8f, Crawl),
            new SpotDef(2, "a2_e", 'W', 0.3f, Barrel),
            new SpotDef(2, "a2_e", 'W', 0.7f, Crawl),
            new SpotDef(2, "a2_e", 'E', 0.5f, Barrel),
            new SpotDef(2, "a2_e", 'N', 0.15f, Barrel),
            new SpotDef(2, "a2_e", 'S', 0.85f, Barrel),
            new SpotDef(2, "a2_hulk", 'W', 0.4f, Crawl),
            new SpotDef(2, "a2_hulk", 'E', 0.6f, Barrel),

            // ---- Act III: Saltmere. Barrels in the flooded street, the tavern's tables, the mansion's wardrobes.
            new SpotDef(3, "a3_dock", 'W', 0.6f, Barrel),
            new SpotDef(3, "a3_street", 'W', 0.35f, Barrel),
            new SpotDef(3, "a3_street", 'E', 0.88f, Barrel),
            new SpotDef(3, "a3_customs", 'W', 0.4f, Wardrobe),
            new SpotDef(3, "a3_customs", 'N', 0.5f, Table),
            new SpotDef(3, "a3_customs", 'S', 0.3f, Barrel),
            new SpotDef(3, "a3_tavern", 'E', 0.3f, Barrel),
            new SpotDef(3, "a3_tavern", 'E', 0.7f, Barrel),
            new SpotDef(3, "a3_tavern", 'N', 0.4f, Table),
            new SpotDef(3, "a3_tavern", 'S', 0.6f, Table),
            new SpotDef(3, "a3_ware", 'W', 0.3f, Barrel),
            new SpotDef(3, "a3_ware", 'W', 0.7f, Barrel),
            new SpotDef(3, "a3_ware", 'N', 0.35f, Crawl),
            new SpotDef(3, "a3_ware", 'S', 0.5f, Barrel),
            new SpotDef(3, "a3_square", 'N', 0.15f, Barrel),
            new SpotDef(3, "a3_square", 'S', 0.85f, Barrel),
            new SpotDef(3, "a3_house", 'W', 0.3f, Wardrobe),
            new SpotDef(3, "a3_house", 'N', 0.6f, Bunk),
            new SpotDef(3, "a3_house", 'S', 0.5f, Table),
            new SpotDef(3, "a3_mhall", 'W', 0.25f, Wardrobe),   // west wall: the south side holds the grand stair
            new SpotDef(3, "a3_study", 'E', 0.5f, Table),
            new SpotDef(3, "a3_marisol", 'E', 0.5f, Bunk),
            new SpotDef(3, "a3_marisol", 'N', 0.3f, Wardrobe),
            new SpotDef(3, "a3_gallery", 'W', 0.5f, Wardrobe),
            new SpotDef(3, "a3_tower", 'W', 0.3f, Crawl),
            new SpotDef(3, "a3_tower", 'E', 0.7f, Barrel),

            // ---- Act IV: the temple. Only the gaps under fallen stone.
            new SpotDef(4, "a4_hall", 'W', 0.5f, Crawl),
            new SpotDef(4, "a4_cross", 'W', 0.47f, Crawl),
            new SpotDef(4, "a4_cross", 'W', 0.92f, Crawl),
            new SpotDef(4, "a4_cross", 'E', 0.18f, Crawl),
            new SpotDef(4, "a4_cross", 'E', 0.65f, Crawl),
            new SpotDef(4, "a4_m1r", 'W', 0.5f, Crawl),
            new SpotDef(4, "a4_m2r", 'E', 0.5f, Crawl),
            new SpotDef(4, "a4_m3r", 'W', 0.5f, Crawl),
            new SpotDef(4, "a4_m4r", 'E', 0.5f, Crawl),
            new SpotDef(4, "a4_gal", 'W', 0.4f, Crawl),
            new SpotDef(4, "a4_gal", 'E', 0.6f, Crawl),
            new SpotDef(4, "a4_gal", 'N', 0.15f, Crawl),
            new SpotDef(4, "a4_gal", 'N', 0.85f, Crawl),
            new SpotDef(4, "a4_altar", 'W', 0.3f, Crawl),
            new SpotDef(4, "a4_altar", 'E', 0.7f, Crawl),
        };

        static readonly float[] Slides = { 0f, 0.05f, -0.05f, 0.1f, -0.1f, 0.16f, -0.16f, 0.24f, -0.24f };

        /// <summary>Builds the act's hiding places (called once when the act begins). Returns how many stand.</summary>
        public static int Place(ActRuntime act)
        {
            if (act == null || act.World == null || act.Act == null) return 0;
            Physics.SyncTransforms();
            var parent = new GameObject("HidingPlaces").transform;
            parent.SetParent(act.World.Root, false);
            int placed = 0, skipped = 0;
            foreach (var d in Spots)
            {
                if (d.Act != act.Act.Id) continue;
                var room = act.Act.Room(d.Room);
                if (room == null) { skipped++; continue; }
                bool ok = false;
                foreach (float slide in Slides)
                {
                    if (!Spot(act, room, d, d.T + slide, out var pos, out float yaw)) continue;
                    HideSpot.Create(parent, pos, yaw, d.Kind, act.Act.Id);
                    Physics.SyncTransforms();
                    ok = true;
                    placed++;
                    break;
                }
                if (!ok) skipped++;
            }
            if (skipped > 0) Game.Log("hiding places: " + placed + " placed, " + skipped + " left out (no room for them)");
            return placed;
        }

        static bool Spot(ActRuntime act, RoomDef room, SpotDef d, float t, out Vector3 pos, out float yaw)
        {
            pos = Vector3.zero;
            yaw = 0f;
            if (t < 0.02f || t > 0.98f) return false;
            var fp = HideSpot.Footprint(d.Kind);
            float inset = fp.z * 0.5f + 0.12f;
            var r = room.Rect;
            float x, z;
            switch (d.Wall)
            {
                case 'N': x = r.X + r.W * t; z = r.MaxZ - inset; yaw = 180f; break;
                case 'S': x = r.X + r.W * t; z = r.Z + inset; yaw = 0f; break;
                case 'E': x = r.MaxX - inset; z = r.Z + r.D * t; yaw = -90f; break;
                default: x = r.X + inset; z = r.Z + r.D * t; yaw = 90f; break;
            }
            // the whole footprint has to fit inside the room along the wall
            float halfAlong = fp.x * 0.5f + 0.1f;
            if (d.Wall == 'N' || d.Wall == 'S') { if (x - halfAlong < r.X || x + halfAlong > r.MaxX) return false; }
            else if (z - halfAlong < r.Z || z + halfAlong > r.MaxZ) return false;
            float y = room.FloorAt(x, z);
            pos = new Vector3(x, y, z);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var front = pos + rot * new Vector3(0f, 0f, fp.z * 0.5f + 0.75f);
            if (!Walkable(act, pos) || !Walkable(act, front)) return false;
            if (act.World.RoomAt(pos + Vector3.up * 0.1f) != room) return false;
            if (Crowded(act, pos, front, fp.x * 0.5f + 0.6f)) return false;
            // nothing solid where it stands (walls, furniture with colliders), and room to stand in front
            var half = new Vector3(fp.x * 0.5f - 0.04f, fp.y * 0.5f - 0.1f, fp.z * 0.5f - 0.04f);
            var center = pos + Vector3.up * (fp.y * 0.5f + 0.08f);
            if (Physics.CheckBox(center, half, rot, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) return false;
            var a = front + Vector3.up * (Balance.PlayerRadius + 0.12f);
            var b = front + Vector3.up * (PlayerRig.StandHeight - Balance.PlayerRadius);
            if (Physics.CheckCapsule(a, b, Balance.PlayerRadius, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        /// <summary>A walkable floor cell at this height (the compiled level's grid).</summary>
        public static bool Walkable(ActRuntime act, Vector3 p)
        {
            var grid = act != null && act.World != null && act.World.Level != null ? act.World.Level.Grid : null;
            if (grid == null) return true;
            var s = grid.Standing(p.x, p.z, p.y);
            return s != null && s.Alive && Mathf.Abs(s.Y - p.y) < 0.35f;
        }

        /// <summary>Doorways, items, blockers, the spawn point and other hiding places keep their space.</summary>
        static bool Crowded(ActRuntime act, Vector3 pos, Vector3 front, float radius)
        {
            var w = act.World;
            var flat = new Vector2(pos.x, pos.z);
            var flatFront = new Vector2(front.x, front.z);
            if (w.Level != null)
                foreach (var o in w.Level.Openings)
                {
                    var c = new Vector2(o.Center.X, o.Center.Z);
                    float keep = o.Width * 0.5f + 1.0f;
                    if (Vector2.Distance(c, flat) < keep + radius * 0.5f || Vector2.Distance(c, flatFront) < keep) return true;
                }
            foreach (var it in act.Act.Items)
            {
                var ip = new Vector2(it.Pos.X, it.Pos.Z);
                if (Vector2.Distance(ip, flat) < radius + 0.1f || Vector2.Distance(ip, flatFront) < 1.0f) return true;
            }
            foreach (var bl in act.Act.Blockers)
            {
                var r = bl.Rect;
                float dx = Mathf.Max(r.X - pos.x, 0f, pos.x - r.MaxX), dz = Mathf.Max(r.Z - pos.z, 0f, pos.z - r.MaxZ);
                if (Mathf.Sqrt(dx * dx + dz * dz) < radius + 0.6f) return true;
            }
            if (Vector2.Distance(new Vector2(act.Act.Spawn.X, act.Act.Spawn.Z), flat) < 3f) return true;
            foreach (var s in HideSpot.All)
                if (s != null && Vector2.Distance(new Vector2(s.transform.position.x, s.transform.position.z), flat) < radius + 0.4f) return true;
            return false;
        }

        // ------------------------------------------------------------------ chases
        /// <summary>The set-piece chases (eight in all, two per act; Act IV's are the long ones).</summary>
        public static readonly ChasePlan[] Chases =
        {
            // I: the hook is off its nail and she is at the far end of the corridor: race her to the music room
            new ChasePlan { Id = "a1_spine", Act = 1, TriggerRoom = "a1_spine", WhenFlag = "a1_hook", SpawnRoom = "a1_spine", SpawnU = 0.5f, SpawnV = 0.25f, SafeRoom = "a1_music", MaxSeconds = 24f, Delay = 1.2f },
            // I: the crates are moved, the grate is open: up the bow ramp, into the captain's cabin
            new ChasePlan { Id = "a1_cargo", Act = 1, TriggerRoom = "a1_cargo", WhenFlag = "a1_crates", SafeRoom = "a1_capt", MaxSeconds = 26f, Delay = 2.5f },
            // II: under the arches, behind you on the boards: the lanterns of the hold are ahead
            new ChasePlan { Id = "a2_arches", Act = 2, TriggerRoom = "a2_g4", SafeRoom = "a2_e", MaxSeconds = 24f, Delay = 3f },
            // II: out of the hold towards the figurehead's wreck
            new ChasePlan { Id = "a2_hulk", Act = 2, TriggerRoom = "a2_g5", WhenFlag = "a2_heard1", SafeRoom = "a2_hulk", MaxSeconds = 22f, Delay = 2f },
            // III: the watch in your pocket, the street knee-deep: wade for the chapel's candles
            new ChasePlan { Id = "a3_street", Act = 3, TriggerRoom = "a3_street", WhenFlag = "a3_house", SafeRoom = "a3_chapel", MaxSeconds = 25f, Delay = 1.5f },
            // III: the pact in hand, she comes up through the mansion hall: lose her, or hide
            new ChasePlan { Id = "a3_mansion", Act = 3, TriggerRoom = "a3_gallery", WhenFlag = "a3_pact", SpawnRoom = "a3_mhall", SpawnU = 0.5f, SpawnV = 0.25f, MaxSeconds = 22f, Delay = 2f },
            // IV: the long run down the crossing while the temple shakes itself apart
            new ChasePlan { Id = "a4_cross", Act = 4, TriggerRoom = "a4_cross", WhenFlag = "a4_prism", SpawnRoom = "a4_hall", SpawnU = 0.5f, SpawnV = 0.3f, SafeRoom = "a4_gal", MaxSeconds = 40f, Big = true, Delay = 2f },
            // IV: the lens lifted from its stand: down the ramp to the altar, the ceiling coming down behind
            new ChasePlan { Id = "a4_lens", Act = 4, TriggerRoom = "a4_gal", WhenFlag = "a4_caught", SafeRoom = "a4_altar", MaxSeconds = 32f, Big = true, Delay = 5f },
        };
    }

    /// <summary>One set-piece chase: where and when it starts, where it ends.</summary>
    public sealed class ChasePlan
    {
        public string Id;
        public int Act;
        public string TriggerRoom;      // starts when Elis is in this room ...
        public string WhenFlag;         // ... and this story flag is set (null: any time)
        public string UnlessFlag;       // never once this is set
        public string SpawnRoom;        // where she bursts in (room-relative), null: on the trail behind Elis
        public float SpawnU = 0.5f, SpawnV = 0.5f;
        public string SafeRoom;         // reaching it ends the chase (a door slams); null: lose her or hide
        public float MaxSeconds = 25f;  // she gives up after this (the plan: never longer than half a minute, IV excepted)
        public bool Big;                // Act IV: quakes, debris, a faster Keeper
        public float Delay = 1.5f;      // seconds between the trigger and her appearance
    }

    /// <summary>Starts the act's scripted chases when their room and flag come up (once each; caught = again after the reload).</summary>
    public static class ChaseDirector
    {
        static ActRuntime _act;
        static float _actTime, _quietUntil;
        static ChasePlan _pending;
        static float _pendingAt, _pendingSince;

        public static void Tick(ActRuntime act, float dt)
        {
            if (act != _act)
            {
                _act = act;
                _actTime = 0f;
                _pending = null;
                _quietUntil = 0f;
            }
            if (act == null || act.Player == null || act.Act == null) return;
            _actTime += dt;
            if (_actTime < 15f || act.Finishing || Game.UI.Cinematic || Game.Flow.Busy || KeeperAI.ScriptedChase) return;
            if (_pending != null)
            {
                if (Time.time < _pendingAt || HideSpot.Current != null || act.Player.InputLocked) return;
                if (KeeperAI.BeginScriptedChase(_pending)) { _pending = null; return; }
                _pendingAt = Time.time + 1.5f;
                if (Time.time - _pendingSince > 25f) _pending = null;   // nowhere fair to start: let it go until the room is entered again
                return;
            }
            if (Time.time < _quietUntil || act.Room == null) return;
            foreach (var c in HideSpotPlan.Chases)
            {
                if (c.Act != act.Act.Id || act.State.Has("chase:" + c.Id)) continue;
                if (c.TriggerRoom != null && act.Room.Id != c.TriggerRoom) continue;
                if (c.WhenFlag != null && !act.State.Has(c.WhenFlag)) continue;
                if (c.UnlessFlag != null && act.State.Has(c.UnlessFlag)) continue;
                if (act.Act.EndFlag != null && act.State.Has(act.Act.EndFlag)) continue;
                _pending = c;
                _pendingAt = Time.time + c.Delay;
                _pendingSince = Time.time;
                return;
            }
        }

        /// <summary>A chase ended: some quiet before the next one may start.</summary>
        public static void Finished(ChasePlan plan, bool survived)
        {
            _quietUntil = Time.time + (survived ? 45f : 5f);
        }
    }
}
