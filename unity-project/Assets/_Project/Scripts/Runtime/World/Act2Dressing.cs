using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Act II (2.0) — the ship graveyard. Plank walks between the curved sides of wrecks of every age, black water
    /// below, clearings on the decks of sunken hulks. The place tells the story as Elis walks it: Tamsin's first
    /// glimpse at the end of the plank walk, Dad's camp of 1999 on a hulk beside the family's own boat (the Vera),
    /// his belt in the Keeper's water where the tall lady stands, Tamsin's own lugger of 1893 by the Constance,
    /// the masked diver in the dark, the dead lighthouse that wakes when the bells are rung, the Keeper's room with
    /// its tally of children, and the fork: the fog gate or the cove, where a post carries every child's name.
    /// </summary>
    public sealed class Act2Dressing : IActDressing
    {
        const float WaterY = -0.7f;
        Rng _rng;
        GameState _state;
        static bool Corridor(RoomDef r) => r.Id == "a2_g1" || r.Id == "a2_g2" || r.Id == "a2_plank" || r.Id == "a2_g3"
                                           || r.Id == "a2_sunk" || r.Id == "a2_g3b" || r.Id == "a2_g4" || r.Id == "a2_g5";
        static bool Bridge(RoomDef r) => r.Id == "a2_g2" || r.Id == "a2_plank";
        static Quaternion Yaw(float d) => Quaternion.Euler(0, d, 0);
        static Vector3 At(RoomDef r, float x, float z) => new Vector3(x, r != null ? r.FloorAt(x, z) : 0f, z);
        bool Has(string flag) => _state != null && _state.Has(flag);

        public LevelStyle Style(World w)
        {
            var st = new LevelStyle();
            st.FloorMat = r =>
            {
                if (r.Kind == RoomKind.Cove) return "mud";
                if (r.Kind == RoomKind.Shore) return "sand";
                if (r.Id == "a2_e") return "deck_dry";
                if (r.Id == "a2_tent" || r.Id == "a2_pell") return "wood";
                if (r.Id == "a2_keeper") return "stone";
                return "deck";
            };
            st.FloorVisible = r => !Corridor(r) && r.Id != "a2_gate";
            st.Steps = r => false;   // every slope here is a plank walk, a rope bridge or a gangplank: the dressing lays the boards
            st.CeilMat = r => r.Id == "a2_tent" ? "sail" : (r.Id == "a2_keeper" ? "stone" : "deck_dry");
            st.FrameMat = o => "wood_dark";
            st.Wall = wp =>
            {
                var r = wp.Room;
                string o = wp.Other != null ? wp.Other.Id : null;
                if (r.Id == "a2_tent" || o == "a2_tent") return new WallLook(WallMode.Solid, "sail");
                if (r.Id == "a2_e" || o == "a2_e") return new WallLook(WallMode.Solid, "hull_dark");
                if (r.Id == "a2_pell" || o == "a2_pell") return new WallLook(WallMode.Solid, "panel", "wood_dark");
                if (r.Id == "a2_keeper" || o == "a2_keeper") return new WallLook(WallMode.Solid, "stone");
                if (wp.Kind == EdgeKind.Partition && (r.Kind == RoomKind.Cove || (wp.Other != null && wp.Other.Kind == RoomKind.Cove))) return new WallLook(WallMode.Solid, "stone");
                return new WallLook(WallMode.Hidden, "hull");
            };
            return st;
        }

        public void Dress(World w, GameState state)
        {
            _rng = new Rng(2207);
            _state = state;
            var rng = _rng;
            var sea = WaterSurface.CreateSea(w.Root, new Vector3(6f, 0f, 125f), 400f, WaterY, 90);
            sea.Swell = 0.12f;
            var beach=w.Act.Room("a2_boat").Rect;
            var cove=w.Act.Room("a2_cove").Rect;
            sea.Breakers((x,z) => CoastalRelief.Strand(z < 125f ? beach : cove,x,z)-WaterY, .64f);
            w.Waters.Add(sea);

            // wreck sides along every open edge of the graveyard (not along the bridges, Dad's deck or the gate's fog side)
            var look = new WreckKit.HullLook { Water = WaterY };
            foreach (var wp in w.Level.Walls)
            {
                var r = wp.Room;
                if (wp.Kind != EdgeKind.Void) continue;
                if (r.Kind != RoomKind.Grave) continue;
                if (Bridge(r) || r.Id == "a2_camp") continue;
                if (r.Id == "a2_gate" && wp.AlongX && wp.A.Z > 245.9f) continue;   // the fog side stays open
                if (r.Id == "a2_sunk") continue;                                    // open water: the tall lady stands out there
                look.MinH = Corridor(r) ? 5f : 4f;
                look.MaxH = Corridor(r) ? 9.5f : 7f;
                WreckKit.HullWall(w, "hulls_" + r.Id, wp, rng, look);
            }
            foreach (var r in w.Act.Rooms)
                if (Corridor(r) || r.Id == "a2_gate") Walkway(w, r);
            Masts(w);
            Shore(w, w.Act.Room("a2_boat"), true);
            Shore(w, w.Act.Room("a2_cove"), false);
            PlankWalk(w);
            GoodHope(w);
            DadsHulk(w);
            Tent(w);
            FallenMast(w);
            KeepersWater(w);
            Constance(w);
            Margaret(w);
            Meridian(w);
            BellHulk(w);
            Lighthouse(w);
            KeepersRoom(w);
            Gate(w);
            Cove(w);
            foreach (var id in new[] { "a2_b", "a2_c", "a2_d", "a2_hulk", "a2_camp" })
                DressUtil.Puddles(w, w.Act.Room(id), 8, rng);
        }

        // ------------------------------------------------------------------ walkways, the rope bridge, the gangplank
        void Walkway(World w, RoomDef r)
        {
            var rng = _rng;
            var planks = w.Kit.B("walk_" + r.Id, "deck", 1.6f);
            var under = w.Kit.B("walk_" + r.Id, "wood_dark", 1f);
            float x0 = r.Rect.X, x1 = r.Rect.MaxX;
            float pitch = r.IsRamp ? -Mathf.Atan2(r.FloorTo - r.Floor, r.Rect.D) * Mathf.Rad2Deg : 0f;
            bool bridge = Bridge(r);
            float z = r.Rect.Z;
            while (z < r.Rect.MaxZ)
            {
                float wdt = rng.Range(0.22f, 0.3f);
                if (z + wdt > r.Rect.MaxZ) wdt = r.Rect.MaxZ - z;
                if (wdt <= 0.02f) break;
                float shortL = !bridge && rng.Chance(0.12f) ? rng.Range(0.2f, 0.7f) : 0f;
                float shortR = !bridge && rng.Chance(0.12f) ? rng.Range(0.2f, 0.7f) : 0f;
                float zc = z + wdt * 0.5f;
                var c = new Vector3((x0 + shortL + x1 - shortR) * 0.5f, r.FloorAt(x0, zc) - 0.04f + rng.Range(-0.012f, 0.012f), zc);
                float width=x1-x0-shortL-shortR;
                var boardRot=Quaternion.Euler(pitch + rng.Range(-0.6f, 0.6f), rng.Range(-1.2f, 1.2f), rng.Range(-0.8f, 0.8f));
                planks.Box(c, new Vector3(width, 0.07f, wdt / Mathf.Cos(pitch * Mathf.Deg2Rad) - 0.015f), boardRot);
                // Fasten each plank to the actual stringers, including the two narrower bridges.
                float inset=bridge ? .15f : .5f;
                for(int side=0;side<2;side++)
                {
                    float localX=(side==0?x0+inset:x1-inset)-c.x;
                    if(Mathf.Abs(localX)>width*.5f-.045f || wdt<.09f) continue;
                    var p=c+boardRot*new Vector3(localX,.033f,0);
                    w.Kit.B("Walk bolts","darkmetal",.27f).Cylinder(p,boardRot,.013f,.024f,.018f,6);
                }
                z += wdt + (bridge ? rng.Range(0.04f, 0.1f) : rng.Range(0.015f, 0.06f));
            }
            float len = Mathf.Sqrt(r.Rect.D * r.Rect.D + Mathf.Pow(r.MaxFloor - r.MinFloor, 2f));
            var mid = new Vector3(0f, (r.Floor + (r.IsRamp ? r.FloorTo : r.Floor)) * 0.5f - 0.2f, r.Rect.Z + r.Rect.D * 0.5f);
            foreach (float x in bridge ? new[] { x0 + 0.15f, x1 - 0.15f } : new[] { x0 + 0.5f, (x0 + x1) * 0.5f, x1 - 0.5f })
                under.Box(new Vector3(x, mid.y, mid.z), new Vector3(0.22f, 0.24f, len), Quaternion.Euler(pitch, 0, 0));

            if (bridge)
            {
                // rope rails at a child's chest height, posts every metre and a half, the ropes sagging between them
                var rope = w.Kit.B("walk_" + r.Id, "rope", 1f);
                for (int s = 0; s < 2; s++)
                {
                    float x = s == 0 ? x0 + 0.08f : x1 - 0.08f;
                    Vector3 prev = Vector3.zero;
                    int i = 0;
                    for (float pz = r.Rect.Z + 0.3f; pz <= r.Rect.MaxZ - 0.2f; pz += 1.5f, i++)
                    {
                        var foot = At(r, x, pz);
                        under.Box(foot + new Vector3(0, 0.38f, 0), new Vector3(0.1f, 1.1f, 0.1f), Quaternion.Euler(0, 0, s == 0 ? 4f : -4f));
                        var top = foot + new Vector3(s==0 ? -.035f : .035f, 0.88f, 0);
                        var binding=new Vector3[31];
                        for(int j=0;j<binding.Length;j++)
                        {
                            float a=j*Mathf.PI/5f;
                            binding[j]=top+new Vector3(Mathf.Cos(a)*.107f,.006f*j-.12f,Mathf.Sin(a)*.107f);
                        }
                        rope.Tube(binding,.014f,5,.18f);
                        if (i > 0)
                        {
                            rope.Rope(prev, top, 0.12f, 0.022f, 8);
                            rope.Rope(prev + Vector3.down * 0.45f, top + Vector3.down * 0.45f, 0.08f, 0.018f, 8);
                        }
                        prev = top;
                    }
                }
                // the bridge's piers go down into the water at both ends and in the middle
                foreach (float t in new[] { 0.02f, 0.5f, 0.98f })
                {
                    float pz = Mathf.Lerp(r.Rect.Z, r.Rect.MaxZ, t);
                    float fy = r.FloorAt(x0, pz);
                    foreach (float x in new[] { x0 + 0.15f, x1 - 0.15f })
                        under.Cylinder(new Vector3(x, WaterY - 1.5f, pz), Quaternion.identity, fy - 0.25f - (WaterY - 1.5f), 0.14f, 0.12f, 8);
                }
                return;
            }

            // pilings at the edges, crusted where the water laps
            for (float pz = r.Rect.Z + 1.2f; pz < r.Rect.MaxZ; pz += rng.Range(2.6f, 3.6f))
            {
                float fy = r.FloorAt(x0, pz);
                foreach (float x in new[] { x0 + 0.12f, x1 - 0.12f })
                {
                    float top = fy + rng.Range(0.1f, 0.45f);
                    under.Cylinder(new Vector3(x, WaterY - 1.5f, pz), Quaternion.Euler(rng.Range(-3f, 3f), 0, rng.Range(-3f, 3f)), top - (WaterY - 1.5f), 0.13f, 0.12f, 8);
                    w.Kit.B("walk_" + r.Id, "algae").Cylinder(new Vector3(x, WaterY - 0.1f, pz), Quaternion.identity, 0.45f, 0.14f, 0.135f, 8, false);
                    if (top - fy > 0.2f) w.Kit.Collider(new Vector3(x, fy + (top - fy) * 0.5f, pz), new Vector3(0.24f, top - fy, 0.24f));
                }
            }
            if (r.Id == "a2_sunk") return;   // nothing stays on boards that are under the sea
            // a few things washed up on the planks
            for (int i = 0; i < 3; i++)
            {
                float px = rng.Chance(0.5f) ? x0 + 0.45f : x1 - 0.45f;
                float pz = rng.Range(r.Rect.Z + 2f, r.Rect.MaxZ - 2f);
                var p = At(r, px, pz);
                if (!DressUtil.Clear(w, p, 0.5f)) continue;
                switch (rng.Range(0, 4))
                {
                    case 0: DressUtil.Bake(w, "walk_" + r.Id, Props.RopeCoil(0.3f), p, Yaw(0)); break;
                    case 1: DressUtil.Bake(w, "walk_" + r.Id, Props.Bottle(rng), p, Quaternion.Euler(0, rng.Range(0, 360), 90)); break;
                    case 2: DressUtil.Bake(w, "walk_" + r.Id, Props.Barrel(0.8f, 0.28f), p, Yaw(rng.Range(0, 360)), new Vector3(0.56f, 0.8f, 0.56f)); break;
                    default: DressUtil.Bake(w, "walk_" + r.Id, Props.Planks(rng, 2, 1.2f), p, Yaw(rng.Range(-30, 30))); break;
                }
            }
        }

        void Masts(World w)
        {
            var rng = _rng;
            // broken masts propped across the corridors, high overhead; in the dark passage they form a tunnel of arches
            foreach (var r in w.Act.Rooms)
            {
                if (!Corridor(r) || Bridge(r) || r.Id == "a2_sunk") continue;
                bool arches = r.Landmark == "arches";
                float step = arches ? 5.5f : rng.Range(9f, 13f);
                for (float z = r.Rect.Z + 4f; z < r.Rect.MaxZ - 3f; z += arches ? step : rng.Range(9f, 14f))
                {
                    bool fromWest = rng.Chance(0.5f);
                    float h0 = rng.Range(3.8f, 5.5f), h1 = rng.Range(6.5f, 9f);
                    var foot = new Vector3(fromWest ? r.Rect.X - 1.6f : r.Rect.MaxX + 1.6f, h0, z);
                    var tip = new Vector3(fromWest ? r.Rect.MaxX + 2.4f : r.Rect.X - 2.4f, h1, z + rng.Range(-2f, 2f));
                    WreckKit.LeaningMast(w, "masts", foot, tip, rng.Range(0.22f, 0.34f), rng, rng.Chance(0.4f));
                    if (arches)
                    {
                        var foot2 = new Vector3(fromWest ? r.Rect.MaxX + 1.6f : r.Rect.X - 1.6f, h0 + rng.Range(-0.5f, 0.5f), z + 0.4f);
                        var tip2 = new Vector3(fromWest ? r.Rect.X - 2.4f : r.Rect.MaxX + 2.4f, h1 + rng.Range(-0.5f, 0.5f), z + 0.6f);
                        WreckKit.LeaningMast(w, "masts", foot2, tip2, rng.Range(0.22f, 0.3f), rng, false);
                    }
                }
            }
            // tall masts standing in the water as landmarks against the moon (all outside the walkable rooms)
            foreach (var (x, z, h) in new[] { (-5.0f, 44f, 16f), (18.0f, 100f, 18f), (16.5f, 147f, 15f), (-7.0f, 203f, 20f) })
            {
                var pm = Props.Mast(h, 0.38f, h * 0.48f, 9f);
                pm.BakeInto(w.Kit, "masts", new Vector3(x, WaterY - 1f, z), Quaternion.Euler(_rng.Range(-6f, 6f), _rng.Range(0, 180), _rng.Range(-8f, 8f)));
                Props.Sail(6f, 4.5f, _rng, "sail", 0.45f).BakeInto(w.Kit, "masts", new Vector3(x, WaterY - 1f + h * 0.48f - 0.2f, z + 0.3f), Yaw(_rng.Range(0, 360)));
            }
        }

        // ------------------------------------------------------------------ beaches
        void Shore(World w, RoomDef r, bool landing)
        {
            var rng = _rng;
            var sand = w.Kit.B("shore_" + r.Id, "sand", 3f);
            var rc = r.Rect;
            // One seamless apron around the actual beach, with tidal channels rather than four flat faces.
            float skirt = 4f;
            sand.Grid(new Vector3(rc.X-skirt,0f,rc.Z-skirt),new Vector2(rc.W+2*skirt,rc.D+2*skirt),
                Mathf.RoundToInt((rc.W+2*skirt)*5),Mathf.RoundToInt((rc.D+2*skirt)*5),
                (x,z) => CoastalRelief.Strand(rc,x+rc.X-skirt,z+rc.Z-skirt),2.5f,
                (x,z) => x<skirt || z<skirt || x>rc.W+skirt || z>rc.D+skirt);
            CoastalRelief.Wrack(w,rc);
            for (int i = 0; i < 18; i++)
            {
                float t = rng.Value();
                int side = rng.Range(0, 4);
                Vector3 p;
                switch (side)
                {
                    case 0: p = new Vector3(Mathf.Lerp(rc.X, rc.MaxX, t), 0, rc.Z - rng.Range(0.3f, 1.8f)); break;
                    case 1: p = new Vector3(rc.MaxX + rng.Range(0.3f, 1.8f), 0, Mathf.Lerp(rc.Z, rc.MaxZ, t)); break;
                    case 2: p = new Vector3(Mathf.Lerp(rc.X, rc.MaxX, t), 0, rc.MaxZ + rng.Range(0.3f, 1.8f)); break;
                    default: p = new Vector3(rc.X - rng.Range(0.3f, 1.8f), 0, Mathf.Lerp(rc.Z, rc.MaxZ, t)); break;
                }
                p.y = CoastalRelief.Strand(rc,p.x,p.z);
                if (w.Act.RoomAt(p.x, p.z) != null && w.Act.RoomAt(p.x, p.z) != r) continue;
                if (rng.Chance(0.6f)) Props.Rubble(rng, rng.Range(2, 5), 0.5f, "stone").BakeInto(w.Kit, "shore_" + r.Id, p, Yaw(rng.Range(0, 360)), rng.Range(1.5f, 3f));
                else w.Kit.B("shore_" + r.Id, "wood_dark").Cylinder(p + Vector3.up * 0.1f, Quaternion.Euler(0, rng.Range(0, 180), 88), rng.Range(1.2f, 3f), 0.1f, 0.07f, 7);
            }
            if (!landing) return;
            // the galleon's jolly boat that carried Elis here, pulled up on the sand, its lamp still lit
            var boat = Props.Rowboat();
            boat["wood_dark"].Box(new Vector3(0, 0.55f, -1.75f), new Vector3(0.5f, 0.5f, 0.35f), Quaternion.identity);
            boat["darkmetal"].Box(new Vector3(0, 0.25f, -2.0f), new Vector3(0.12f, 0.6f, 0.12f), Quaternion.identity);
            boat["wood_dark"].Cylinder(new Vector3(0, 0.45f, 0.9f), Quaternion.identity, 2.2f, 0.04f, 0.035f, 6);
            boat.BakeInto(w.Kit, "shore_a2_boat", new Vector3(2.6f, -0.05f, 12.2f), Quaternion.Euler(0, 205, 6), 1.5f);
            w.Kit.Collider(new Vector3(2.6f, 0.45f, 12.2f), new Vector3(2.4f, 0.9f, 5.6f), Yaw(205));
            BoatLamp = new Vector3(2.6f, 0f, 12.2f) + Yaw(205) * new Vector3(0, 3.9f, 1.35f);
            // a man's boot prints, very old and filled with sand, from the waterline towards the walk (Dad came this way)
            var fb = w.Kit.B("shore_a2_boat", "footprint", 1f);
            var fpL = Props.Footprint(true); var fpR = Props.Footprint(false);
            for (int i = 0; i < 14; i++)
            {
                var p = Vector3.Lerp(new Vector3(9.6f, 0f, 1.0f), new Vector3(6.6f, 0f, 15.4f), i / 13f);
                var side = (i % 2 == 0 ? -0.12f : 0.12f) * Vector3.right;
                fb.Append(i % 2 == 0 ? fpL : fpR, Matrix4x4.TRS(p + side, Yaw(-12 + rng.Range(-6, 6)), Vector3.one * 1.7f));
            }
            // and small bare prints, a child's, coming from the boat: Elis's own
            for (int i = 0; i < 10; i++)
            {
                var p = Vector3.Lerp(new Vector3(3.8f, 0f, 9.6f), new Vector3(5.6f, 0f, 5.4f), i / 9f);
                var side = (i % 2 == 0 ? -0.07f : 0.07f) * Vector3.right;
                fb.Append(i % 2 == 0 ? fpL : fpR, Matrix4x4.TRS(p + side, Yaw(160 + rng.Range(-6, 6)), Vector3.one * 0.9f));
            }
        }

        Vector3 BoatLamp;

        // ------------------------------------------------------------------ shared pieces
        void BellFrame(World w, string chunk, Vector3 floorPos, float pivotY, float span = 1.6f)
        {
            var fr = w.Kit.B(chunk, "wood_dark", 1f);
            float top = pivotY + 0.22f;
            foreach (float s in new[] { -0.5f, 0.5f })
            {
                fr.Box(floorPos + new Vector3(s * span, top * 0.5f, 0), new Vector3(0.18f, top, 0.18f), Quaternion.identity);
                fr.Box(floorPos + new Vector3(s * span * 1.25f, 0.6f, 0), new Vector3(0.12f, 1.4f, 0.12f), Quaternion.Euler(0, 0, s * -28f));
                w.Kit.Collider(floorPos + new Vector3(s * span, top * 0.5f, 0), new Vector3(0.2f, top, 0.2f));
            }
            fr.Box(floorPos + new Vector3(0, top + 0.08f, 0), new Vector3(span + 0.5f, 0.18f, 0.2f), Quaternion.identity);
            w.Kit.B(chunk, "iron").Cylinder(floorPos + new Vector3(0, pivotY, 0), Quaternion.identity, top - pivotY, 0.015f, 0.015f, 6, false);
        }

        static float Pivot(float height, int index) => height + (0.26f - index * 0.03f) * 0.71f + 0.05f;

        void DeckDebris(World w, RoomDef r, int count, float keepX = 6f)
        {
            var rng = _rng;
            for (int i = 0; i < count * 3 && count > 0; i++)
            {
                bool edge = rng.Chance(0.75f);
                float x = edge ? (rng.Chance(0.5f) ? r.Rect.X + rng.Range(0.5f, 1.5f) : r.Rect.MaxX - rng.Range(0.5f, 1.5f)) : rng.Range(r.Rect.X + 1f, r.Rect.MaxX - 1f);
                float z = rng.Range(r.Rect.Z + 1f, r.Rect.MaxZ - 1f);
                if (edge && rng.Chance(0.5f)) { z = rng.Chance(0.5f) ? r.Rect.Z + rng.Range(0.6f, 1.4f) : r.Rect.MaxZ - rng.Range(0.6f, 1.4f); x = rng.Range(r.Rect.X + 1f, r.Rect.MaxX - 1f); }
                var p = At(r, x, z);
                if (!DressUtil.Clear(w, p, 0.8f)) continue;
                if (Mathf.Abs(p.x - keepX) < 2.4f) continue;   // the line between the entrances stays clear
                count--;
                var rot = Yaw(rng.Range(0, 360));
                switch (rng.Range(0, 7))
                {
                    case 0: DressUtil.Bake(w, r.Id, Props.Barrel(0.9f, 0.3f), p, rot, new Vector3(0.6f, 0.9f, 0.6f)); break;
                    case 1: { float s = rng.Range(0.6f, 1f); DressUtil.Bake(w, r.Id, Props.Crate(new Vector3(s, s, s)), p, rot, new Vector3(s, s, s)); break; }
                    case 2: DressUtil.Bake(w, r.Id, Props.Barrel(0.9f, 0.3f), p + Vector3.up * 0.3f, rot * Quaternion.Euler(0, 0, 90)); w.Kit.Collider(p + Vector3.up * 0.3f, new Vector3(0.9f, 0.6f, 0.6f), rot); break;
                    case 3: DressUtil.Bake(w, r.Id, Props.RopeCoil(0.4f), p, rot); break;
                    case 4: DressUtil.Bake(w, r.Id, Props.Planks(rng, rng.Range(3, 6), 2.4f), p, rot); break;
                    case 5: DressUtil.Bake(w, r.Id, Props.SeaChest(), p, rot, new Vector3(0.82f, 0.6f, 0.5f)); break;
                    default: DressUtil.Bake(w, r.Id, Props.Cannon(), p, rot, new Vector3(0.66f, 0.7f, 1.7f)); break;
                }
            }
        }

        static void Grate(World w, string chunk, Vector3 c, float wx, float wz)
        {
            var b = w.Kit.B(chunk, "wood_dark", 1f);
            for (float x = -wx * 0.5f + 0.1f; x < wx * 0.5f; x += 0.2f)
                b.Box(c + new Vector3(x, 0.03f, 0), new Vector3(0.05f, 0.05f, wz), Quaternion.identity);
            for (float z = -wz * 0.5f + 0.1f; z < wz * 0.5f; z += 0.2f)
                b.Box(c + new Vector3(0, 0.05f, z), new Vector3(wx, 0.02f, 0.05f), Quaternion.identity);
        }

        /// <summary>A barrel stood on end under a paper (the cuttings the items lay on top of it).</summary>
        void PaperBarrel(World w, string chunk, Vector3 floorPos, float top)
        {
            DressUtil.Bake(w, chunk, Props.Barrel(top, 0.3f), floorPos, Yaw(_rng.Range(0, 360)), new Vector3(0.6f, top, 0.6f));
        }

        /// <summary>A small shoe (a child's), for the rows of them.</summary>
        static PropMesh Shoe(string mat, float len)
        {
            var shoe = new PropMesh();
            shoe[mat].Box(new Vector3(0, len * 0.11f, 0), new Vector3(len * 0.45f, len * 0.2f, len), Quaternion.identity);
            shoe[mat].Box(new Vector3(0, len * 0.3f, -len * 0.25f), new Vector3(len * 0.42f, len * 0.22f, len * 0.4f), Quaternion.identity);
            shoe["black"].Box(new Vector3(0, 0.004f, 0), new Vector3(len * 0.47f, 0.008f, len * 1.02f), Quaternion.identity);
            return shoe;
        }

        // ------------------------------------------------------------------ the plank walk: Tamsin's first glimpse
        void PlankWalk(World w)
        {
            // at the far end of the walk, against the lantern of the Good Hope: a pale girl with no lantern, who is gone
            CharacterStage.Spawn("karakter_tamsin", w.Root, new Vector3(6.6f, 0f, 38.6f), 190f, StagePose.Stand, StageMode.Fleeting);
        }

        // ------------------------------------------------------------------ the Good Hope (one lantern)
        void GoodHope(World w)
        {
            var rng = _rng;
            var r = w.Act.Room("a2_b");
            BellFrame(w, "a2_b", new Vector3(6f, 0f, 44f), Pivot(1.8f, 0));
            LanternB = WreckKit.LanternPost(w, "count_b", new Vector3(8.6f, 0f, 44.6f), 2.7f, true, 320f, rng);
            PaperBarrel(w, "a2_b", new Vector3(11.6f, 0f, 40.2f), 0.94f);   // the 1998 cutting lies on it
            DeckDebris(w, r, 10);
            Props.Helm().BakeInto(w.Kit, "a2_b", new Vector3(11.5f, 0.12f, 49.2f), Quaternion.Euler(80, 30, 0));
            Grate(w, "a2_b", new Vector3(0.6f, 0f, 42.5f), 1.6f, 1.4f);
            // a modern lifebuoy among the old wreckage: this graveyard keeps everything
            var buoy = new PropMesh();
            var ring = new List<Vector3>();
            for (int i = 0; i <= 16; i++) { float a = i / 16f * Mathf.PI * 2f; ring.Add(new Vector3(Mathf.Cos(a) * 0.3f, 0.06f, Mathf.Sin(a) * 0.3f)); }
            buoy["cloth_red"].Tube(ring, 0.06f, 6);
            buoy.BakeInto(w.Kit, "a2_b", new Vector3(12.8f, 0f, 45.8f), Yaw(20));
        }

        Light LanternB;

        // ------------------------------------------------------------------ Dad's hulk, 1999: the camp and the Vera
        void DadsHulk(World w)
        {
            var r = w.Act.Room("a2_camp");
            var rng = _rng;
            float y = r.Floor;
            var rc = r.Rect;
            // Dad as he was in 1997, at the rail of his own camp looking out for her: gone the moment he is looked at
            CharacterStage.Spawn("karakter_daniel_genc", w.Root, new Vector3(rc.X + 1.2f, y, rc.MaxZ - 1.4f), -90f, StagePose.Stand, StageMode.Ghost);
            // the hulk itself: black sides down into the sea under the deck
            var hull = w.Kit.B("a2_camp", "hull_dark", 2.4f);
            float x0 = rc.X - 0.15f, x1 = rc.MaxX + 0.15f + 5f, z0 = rc.Z - 0.15f, z1 = rc.MaxZ + 0.15f;   // the hull runs on under the tent
            float lo = WaterY - 1.2f;
            hull.Quad(new Vector3(x0, lo, z0), new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, lo, z0));
            hull.Quad(new Vector3(x1, lo, z1), new Vector3(x1, y, z1), new Vector3(x0, y, z1), new Vector3(x0, lo, z1));
            hull.Quad(new Vector3(x0, lo, z1), new Vector3(x0, y, z1), new Vector3(x0, y, z0), new Vector3(x0, lo, z0));
            hull.Quad(new Vector3(x1, lo, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1, lo, z1));
            // a low bulwark round the deck, broken where the bridge and the gangplank come aboard and where the tent is
            var rail = w.Kit.B("a2_camp", "wood_dark", 1f);
            void Bulwark(Vector3 a, Vector3 b)
            {
                var d = b - a;
                if (d.magnitude < 0.3f) return;
                rail.Box((a + b) * 0.5f + Vector3.up * 0.32f, new Vector3(0.12f, 0.64f, d.magnitude), Quaternion.LookRotation(d.normalized));
            }
            Bulwark(new Vector3(rc.X, y, rc.Z), new Vector3(4.7f, y, rc.Z));
            Bulwark(new Vector3(7.8f, y, rc.Z), new Vector3(rc.MaxX, y, rc.Z));
            Bulwark(new Vector3(rc.X, y, rc.MaxZ), new Vector3(3.7f, y, rc.MaxZ));
            Bulwark(new Vector3(7.3f, y, rc.MaxZ), new Vector3(rc.MaxX, y, rc.MaxZ));
            Bulwark(new Vector3(rc.X, y, rc.Z), new Vector3(rc.X, y, rc.MaxZ));
            Bulwark(new Vector3(rc.MaxX, y, rc.Z), new Vector3(rc.MaxX, y, 69f));
            Bulwark(new Vector3(rc.MaxX, y, 76f), new Vector3(rc.MaxX, y, rc.MaxZ));

            // THE VERA: the family's own boat, the one Mum's voice came from, lying against the hulk, rotted by years
            // that Elis has not lived. Dad found it here in 1999 and made his camp beside it.
            var vera = ModelLib.Place("vera_tekne", w.Root, new Vector3(-5.2f, WaterY - 0.55f, 72.5f), Quaternion.Euler(-3f, 172f, 9f), new Vector3(4.2f, 0f, 10.5f), false);
            if (vera == null)
            {
                var rb = Props.Rowboat();
                rb.BakeInto(w.Kit, "a2_camp", new Vector3(-4.0f, WaterY - 0.2f, 72.5f), Quaternion.Euler(0, 172, 9), 2.2f);
            }
            // her mooring line, made fast to the hulk's rail
            w.Kit.B("a2_camp", "rope").Rope(new Vector3(-2.6f, WaterY + 0.9f, 69.4f), new Vector3(0.05f, y + 0.6f, 70.6f), 0.5f, 0.03f, 10);
            w.Kit.B("a2_camp", "rope").Rope(new Vector3(-2.8f, WaterY + 0.9f, 76.2f), new Vector3(0.05f, y + 0.6f, 75.6f), 0.5f, 0.03f, 10);

            // his camp: a dead fire in a ring of stones, the tins he lived on, a washing line with his shirts
            var fire = new PropMesh();
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                fire["stone"].Box(new Vector3(Mathf.Cos(a) * 0.45f, 0.07f, Mathf.Sin(a) * 0.45f), new Vector3(0.2f, 0.14f, 0.16f), Quaternion.Euler(0, a * Mathf.Rad2Deg, rng.Range(-8, 8)));
            }
            fire["black"].Disc(new Vector3(0, 0.02f, 0), Quaternion.identity, 0.38f, 12);
            for (int i = 0; i < 4; i++) fire["wood_dark"].Cylinder(new Vector3(0, 0.04f, 0), Quaternion.Euler(80, i * 90f + 20f, 0), 0.4f, 0.035f, 0.025f, 6);
            DressUtil.Bake(w, "a2_camp", fire, new Vector3(5.2f, y, 72.6f), Quaternion.identity, new Vector3(1.1f, 0.25f, 1.1f));
            var tins = new PropMesh();
            for (int i = 0; i < 9; i++)
                tins["darkmetal"].Cylinder(new Vector3((i % 3) * 0.12f, (i / 3) * 0.11f, rng.Range(-0.02f, 0.02f)), Quaternion.identity, 0.105f, 0.05f, 0.05f, 10);
            DressUtil.Bake(w, "a2_camp", tins, new Vector3(1.0f, y, 77.6f), Yaw(10), new Vector3(0.4f, 0.35f, 0.15f));
            var line = w.Kit.B("a2_camp", "rope");
            var poleA = new Vector3(1.0f, y, 67.0f); var poleB = new Vector3(1.0f, y, 74.5f);
            w.Kit.B("a2_camp", "wood_dark").Cylinder(poleA, Quaternion.identity, 2.1f, 0.05f, 0.04f, 6);
            w.Kit.B("a2_camp", "wood_dark").Cylinder(poleB, Quaternion.identity, 2.1f, 0.05f, 0.04f, 6);
            w.Kit.Collider(poleA + Vector3.up * 1.05f, new Vector3(0.1f, 2.1f, 0.1f));
            w.Kit.Collider(poleB + Vector3.up * 1.05f, new Vector3(0.1f, 2.1f, 0.1f));
            line.Rope(poleA + Vector3.up * 2.05f, poleB + Vector3.up * 2.05f, 0.3f, 0.012f, 10);
            foreach (var (t, mat) in new[] { (0.25f, "cloth_blue"), (0.5f, "cloth"), (0.72f, "cloth_blue") })
            {
                var p = Vector3.Lerp(poleA, poleB, t) + Vector3.up * (2.05f - 0.3f * 4f * t * (1f - t) - 0.32f);
                w.Kit.Box("a2_camp", mat, p, new Vector3(0.03f, 0.62f, 0.55f), Quaternion.Euler(0, 0, rng.Range(-4f, 4f)));
            }
            // on the mast stump, a lantern he never lets go out (it went out); on the rail by the Vera, ELIS painted on a plank
            var stump = new Vector3(8.4f, y, 76.2f);
            w.Kit.B("a2_camp", "wood_dark").Cylinder(stump, Quaternion.identity, 3.2f, 0.26f, 0.22f, 10);
            w.Kit.Collider(stump + Vector3.up * 1.6f, new Vector3(0.5f, 3.2f, 0.5f));
            DressUtil.Lantern(w, "camp_lamp_dead", stump + new Vector3(0.0f, 2.5f, -0.35f), false, 0f, 1f, false, false, 1.5f);
            var sign = new PropMesh();
            sign["wood"].Box(new Vector3(0, 0, 0), new Vector3(1.6f, 0.36f, 0.04f), Quaternion.identity);
            // the four letters, painted thick in white (strokes: E, L, I, S)
            float sx = -0.58f;
            void St(float x, float yy, float wdt, float h) => sign["paper"].Box(new Vector3(sx + x, yy, -0.025f), new Vector3(wdt, h, 0.01f), Quaternion.identity);
            St(0f, 0f, 0.04f, 0.24f); St(0.06f, 0.1f, 0.12f, 0.04f); St(0.05f, 0f, 0.1f, 0.04f); St(0.06f, -0.1f, 0.12f, 0.04f);
            sx = -0.24f; St(0f, 0f, 0.04f, 0.24f); St(0.06f, -0.1f, 0.12f, 0.04f);
            sx = 0.1f; St(0f, 0f, 0.04f, 0.24f);
            sx = 0.38f; St(0.04f, 0.1f, 0.14f, 0.04f); St(-0.02f, 0.05f, 0.04f, 0.1f); St(0.04f, 0f, 0.14f, 0.04f); St(0.1f, -0.05f, 0.04f, 0.1f); St(0.04f, -0.1f, 0.14f, 0.04f);
            sign.BakeInto(w.Kit, "a2_camp", new Vector3(0.2f, y + 0.95f, 72.2f), Yaw(-90));   // painted side towards the deck, the boat behind it

            // tally marks on the bulwark by the gangplank: a man counting days, then giving up counting
            var tally = w.Kit.B("a2_camp", "chalk", 1f);
            for (int g = 0; g < 14; g++)
            {
                float gx = 0.4f + g * 0.24f;
                if (gx > 3.4f) break;
                for (int k = 0; k < 4; k++) tally.Box(new Vector3(gx + k * 0.035f, y + 0.4f, rc.MaxZ - 0.07f), new Vector3(0.008f, 0.14f, 0.004f), Quaternion.identity);
                tally.Box(new Vector3(gx + 0.05f, y + 0.4f, rc.MaxZ - 0.072f), new Vector3(0.16f, 0.008f, 0.004f), Quaternion.Euler(0, 0, 35f));
            }
            DeckDebris(w, r, 5, 5.5f);
        }

        // ------------------------------------------------------------------ Dad's tent on the hulk
        void Tent(World w)
        {
            var r = w.Act.Room("a2_tent");
            var rng = _rng;
            float y = r.Floor;
            // an A-frame of sailcloth over a broken hull: it is the shape of a tent, and it is not an accident
            var cloth = w.Kit.B("a2_tent", "sail", 1.5f);
            float y0 = y + r.CeilH, ridge = y + r.CeilH + 1.2f;
            float cz = r.Rect.Z + r.Rect.D * 0.5f;
            // the ridge runs along X here (the tent opens to the west, onto the deck)
            for (int s = -1; s <= 1; s += 2)
            {
                var a0 = new Vector3(r.Rect.X, y0, cz + s * r.Rect.D * 0.5f);
                var a1 = new Vector3(r.Rect.MaxX, y0, cz + s * r.Rect.D * 0.5f);
                var b1 = new Vector3(r.Rect.MaxX, ridge, cz);
                var b0 = new Vector3(r.Rect.X, ridge, cz);
                cloth.Quad(a0, a1, b1, b0);
                cloth.Quad(a1, a0, b0, b1);
            }
            w.Kit.B("a2_tent", "wood_dark").Cylinder(new Vector3(r.Rect.X - 0.4f, ridge, cz), Quaternion.Euler(0, 0, -90), r.Rect.W + 0.8f, 0.08f, 0.08f, 8);
            // his sleeping bag along the back, the camp lamp that went out, the photographs pinned to the cloth
            var bag = new PropMesh();
            bag["cloth_blue"].Box(new Vector3(0, 0.06f, 0), new Vector3(0.75f, 0.12f, 1.9f), Quaternion.identity);
            bag["cloth_blue"].Box(new Vector3(0, 0.13f, -0.75f), new Vector3(0.6f, 0.1f, 0.35f), Quaternion.identity);
            DressUtil.Bake(w, "a2_tent", bag, new Vector3(14.9f, y, 70.4f), Yaw(92), new Vector3(1.9f, 0.2f, 0.75f));
            var lamp = new PropMesh();
            lamp["darkmetal"].Cylinder(Vector3.zero, Quaternion.identity, 0.04f, 0.07f, 0.07f, 10);
            lamp["glass"].Cylinder(new Vector3(0, 0.04f, 0), Quaternion.identity, 0.14f, 0.055f, 0.055f, 10, false);
            lamp["darkmetal"].Cylinder(new Vector3(0, 0.18f, 0), Quaternion.identity, 0.03f, 0.065f, 0.04f, 10);
            lamp.BakeInto(w.Kit, "a2_tent", new Vector3(13.2f, y, 70.0f), Quaternion.Euler(0, 0, 80));
            // photographs of a girl in a yellow raincoat, the same one again and again, pinned in a row inside the tent
            for (int i = 0; i < 5; i++)
                Props.Pinned(i % 2 == 0 ? "portrait" : "paper", 0.14f, 0.1f).BakeInto(w.Kit, "a2_tent", new Vector3(11.8f + i * 0.62f, y + 1.25f + rng.Range(-0.06f, 0.06f), r.Rect.MaxZ - 0.12f), Yaw(180 + rng.Range(-5, 5)));
            // a small red rubber boot beside the bag, kept like a relic (the one Elis lost on the galleon)
            Shoe("cloth_red", 0.2f).BakeInto(w.Kit, "a2_tent", new Vector3(14.2f, y, 71.6f), Yaw(140));
            // a box for the headphones and the hand radio
            DressUtil.Bake(w, "a2_tent", Props.Crate(new Vector3(0.5f, 0.4f, 0.45f)), new Vector3(12.3f, y, 74.9f), Yaw(10), new Vector3(0.5f, 0.4f, 0.45f));
            // a dim lantern so the logbook can be read: it is the only light he left burning
            TentLamp = new Vector3(13.9f, y + 2.05f, 72.6f);
        }

        Vector3 TentLamp;

        // ------------------------------------------------------------------ the Fallen Mast: two crates to the ring
        void FallenMast(World w)
        {
            var rng = _rng;
            var r = w.Act.Room("a2_c");
            // the mast itself, lying across the western deck with its top in the sea
            var foot = new Vector3(0.4f, 0.32f, 93.2f);
            var top = new Vector3(-9.0f, -0.4f, 104.5f);
            var dir = (top - foot);
            w.Kit.B("a2_c", "wood_dark").Cylinder(foot, Quaternion.FromToRotation(Vector3.up, dir.normalized), dir.magnitude, 0.34f, 0.24f, 12);
            w.Kit.Collider(Vector3.Lerp(foot, new Vector3(-2f, 0.3f, 96.1f), 0.5f), new Vector3(0.6f, 0.64f, 3.8f), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z).normalized));
            Props.Sail(5f, 3.5f, rng, "sail", 0.5f).BakeInto(w.Kit, "a2_c", new Vector3(-1.4f, 0.05f, 97.5f), Quaternion.Euler(84, 40, 0));
            // the chalk ring on the starboard side, big enough for both crates, and arrows that point to it
            var c = new Vector3(12.5f, 0.006f, 98.2f);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 28; i++) { float a = i / 28f * Mathf.PI * 2f; ring.Add(c + new Vector3(Mathf.Cos(a) * 1.25f, 0f, Mathf.Sin(a) * 2.05f)); }
            w.Kit.B("a2_c", "chalk").Tube(ring, 0.016f, 3, 0.2f);
            var ch = w.Kit.B("a2_c", "chalk", 1f);
            foreach (var (fa, ta) in new[] { (new Vector3(7.2f, 0.006f, 102.4f), new Vector3(10.6f, 0.006f, 100.2f)), (new Vector3(4.0f, 0.006f, 98.6f), new Vector3(10.4f, 0.006f, 97.6f)) })
            {
                var d = ta - fa;
                ch.Box((fa + ta) * 0.5f, new Vector3(0.035f, 0.004f, d.magnitude), Quaternion.LookRotation(d.normalized));
                foreach (float s in new[] { -1f, 1f })
                    ch.Box(ta - Quaternion.LookRotation(d.normalized) * new Vector3(s * 0.12f, 0, 0.14f), new Vector3(0.035f, 0.004f, 0.36f), Quaternion.LookRotation(d.normalized) * Quaternion.Euler(0, s * -35f, 0));
            }
            // drag marks: someone has done this before
            var drag = w.Kit.B("a2_c", "wood_dark", 1f);
            for (int i = 0; i < 12; i++) drag.Box(Vector3.Lerp(new Vector3(3.2f, 0.004f, 99.0f), new Vector3(10.8f, 0.004f, 97.3f), i / 11f) + new Vector3(0, 0, rng.Range(-0.2f, 0.2f)), new Vector3(0.3f, 0.004f, 0.03f), Yaw(-12 + rng.Range(-5, 5)));
            DeckDebris(w, r, 9);
        }

        // ------------------------------------------------------------------ the Keeper's water
        void KeepersWater(World w)
        {
            var r = w.Act.Room("a2_sunk");
            float fy = r.Floor;
            // Dad's belt, hung over the stump of a piling just above the water, its buckle scratched D.W.
            var post = new Vector3(6.9f, fy, 119.6f);
            var pm = new PropMesh();
            pm["wood_dark"].Cylinder(Vector3.zero, Quaternion.identity, 0.42f, 0.1f, 0.09f, 8);
            pm["black"].Box(new Vector3(0.0f, 0.36f, 0.0f), new Vector3(0.05f, 0.02f, 0.22f), Quaternion.identity);
            pm["black"].Box(new Vector3(0.0f, 0.22f, 0.11f), new Vector3(0.05f, 0.3f, 0.012f), Quaternion.Euler(-8, 0, 0));
            pm["black"].Box(new Vector3(0.0f, 0.18f, -0.11f), new Vector3(0.05f, 0.36f, 0.012f), Quaternion.Euler(6, 0, 0));
            pm["brass"].Box(new Vector3(0.0f, 0.06f, 0.125f), new Vector3(0.07f, 0.055f, 0.01f), Quaternion.identity);
            DressUtil.Bake(w, "a2_sunk", pm, post, Yaw(0), new Vector3(0.22f, 0.42f, 0.22f));
            // the tall lady: she stands out in the water and does not move. Don't look at her face.
            CharacterStage.Spawn("karakter_hester_keeper", w.Root, new Vector3(0.6f, WaterY - 0.85f, 121.0f), 90f, StagePose.Stand, StageMode.Ghost);
            // the rails of the sunken walk still show above the water, a line to follow
            var rail = w.Kit.B("a2_sunk", "wood_dark", 1f);
            foreach (float x in new[] { r.Rect.X + 0.25f, r.Rect.MaxX - 0.25f })
            {
                for (float z = r.Rect.Z + 0.6f; z < r.Rect.MaxZ; z += 2.2f)
                    rail.Box(new Vector3(x, fy + 0.45f, z), new Vector3(0.09f, 0.9f, 0.09f), Quaternion.Euler(_rng.Range(-6f, 6f), 0, _rng.Range(-6f, 6f)));
                rail.Box(new Vector3(x, fy + 0.86f, r.Rect.Z + r.Rect.D * 0.5f), new Vector3(0.07f, 0.06f, r.Rect.D - 0.6f), Quaternion.Euler(0, 0, 3f));
            }
        }

        // ------------------------------------------------------------------ the Constance (three lanterns)
        void Constance(World w)
        {
            var rng = _rng;
            var r = w.Act.Room("a2_d");
            BellFrame(w, "a2_d", new Vector3(6f, 0f, 142f), Pivot(1.8f, 2));
            LanternsD = new[]
            {
                WreckKit.LanternPost(w, "count_d1", new Vector3(8.7f, 0f, 140.7f), 2.6f, true, 300f, rng),
                WreckKit.LanternPost(w, "count_d2", new Vector3(9.3f, 0f, 142.1f), 2.9f, true, 300f, rng),
                WreckKit.LanternPost(w, "count_d3", new Vector3(8.7f, 0f, 143.5f), 2.5f, true, 300f, rng),
            };
            PaperBarrel(w, "a2_d", new Vector3(12.2f, 0f, 147.6f), 0.94f);   // the 2004 cutting
            DeckDebris(w, r, 9);
            // the Margaret's little hull, built round her cabin on the west side
            var hull = w.Kit.B("a2_pell", "hull", 2.4f);
            float x0 = -8.25f, x1 = -1.95f, z0 = 137.6f, z1 = 146.4f, top = 2.6f, lo = WaterY - 1.0f;
            hull.Quad(new Vector3(x0, lo, z0), new Vector3(x0, top, z0 - 0.4f), new Vector3(x1, top, z0 - 0.4f), new Vector3(x1, lo, z0));
            hull.Quad(new Vector3(x1, lo, z1), new Vector3(x1, top, z1 + 0.4f), new Vector3(x0, top, z1 + 0.4f), new Vector3(x0, lo, z1));
            hull.Quad(new Vector3(x0, lo, z1), new Vector3(x0 - 0.5f, top, z1 + 0.4f), new Vector3(x0 - 0.5f, top, z0 - 0.4f), new Vector3(x0, lo, z0));
            // her name on the bow board, in faded paint: MARGARET — PELL — 1893 (a board, the letters long gone to blur)
            w.Kit.Box("a2_pell", "wood", new Vector3(-5.1f, 2.35f, 137.25f), new Vector3(2.6f, 0.3f, 0.05f), Yaw(0));
            w.Kit.Box("a2_pell", "sail_light", new Vector3(-5.1f, 2.35f, 137.22f), new Vector3(2.1f, 0.12f, 0.01f), Yaw(0));
            // a lugger's short mast with its tan sail furled
            w.Kit.B("a2_pell", "wood_dark").Cylinder(new Vector3(-5.1f, 2.6f, 141.0f), Quaternion.identity, 5.5f, 0.12f, 0.08f, 8);
            w.Kit.B("a2_pell", "sail").Cylinder(new Vector3(-5.1f, 4.2f, 141.0f), Quaternion.Euler(0, 0, 90), 2.6f, 0.16f, 0.12f, 8);
        }

        Light[] LanternsD;

        // ------------------------------------------------------------------ the Margaret: Tamsin Pell's cabin, 1893
        void Margaret(World w)
        {
            var r = w.Act.Room("a2_pell");
            var rng = _rng;
            // a little bunk with a patchwork blanket and a rag doll on the pillow
            var bunk = Props.Bunk(1.5f, 0.7f, false);
            DressUtil.Bake(w, "a2_pell", bunk, new Vector3(-7.4f, 0f, 144.4f), Yaw(90), new Vector3(1.5f, 0.6f, 0.7f));
            var blanket = new PropMesh();
            for (int i = 0; i < 4; i++)
                blanket[i % 2 == 0 ? "cloth_red" : "cloth_blue"].Box(new Vector3(-0.5f + i * 0.33f, 0.5f, 0), new Vector3(0.33f, 0.04f, 0.66f), Quaternion.identity);
            blanket.BakeInto(w.Kit, "a2_pell", new Vector3(-7.4f, 0f, 144.4f), Yaw(90));
            Props.Doll().BakeInto(w.Kit, "a2_pell", new Vector3(-7.7f, 0.52f, 145.0f), Quaternion.Euler(-70, 120, 0));
            // the slate table: a slate with sums and letters, the chalk worn to a stub
            DressUtil.Bake(w, "a2_pell", Props.Table(0.8f, 0.55f, 0.6f, "wood_dark"), new Vector3(-6.9f, 0f, 140.6f), Yaw(90), new Vector3(0.8f, 0.6f, 0.55f));
            w.Kit.Box("a2_pell", "black", new Vector3(-6.7f, 0.612f, 140.85f), new Vector3(0.32f, 0.012f, 0.24f), Yaw(14));
            DressUtil.Bake(w, "a2_pell", Props.Stool(), new Vector3(-5.9f, 0f, 140.4f), Yaw(rng.Range(0, 360)), new Vector3(0.36f, 0.45f, 0.36f));
            // her pinafore on a hook, small as a child's, and her boots side by side under it
            Props.Hook().BakeInto(w.Kit, "a2_pell", new Vector3(-4.0f, 1.55f, 145.9f), Yaw(180));
            w.Kit.Box("a2_pell", "sail_light", new Vector3(-4.0f, 1.12f, 145.86f), new Vector3(0.42f, 0.8f, 0.03f), Yaw(180));
            Shoe("black", 0.18f).BakeInto(w.Kit, "a2_pell", new Vector3(-4.1f, 0f, 145.6f), Yaw(180));
            Shoe("black", 0.18f).BakeInto(w.Kit, "a2_pell", new Vector3(-3.88f, 0f, 145.6f), Yaw(176));
            // her father's oilskin and a fishing net: a fisherman's daughter
            w.Kit.Box("a2_pell", "darkmetal", new Vector3(-7.9f, 1.3f, 139.3f), new Vector3(0.05f, 1.1f, 0.55f));
            DressUtil.Bake(w, "a2_pell", Props.SeaChest(), new Vector3(-3.0f, 0f, 139.0f), Yaw(-90), new Vector3(0.82f, 0.6f, 0.5f));
            // candles on the chest: somebody keeps them lit. It is the only warm room in the graveyard.
            Props.Candles(rng, 4).BakeInto(w.Kit, "a2_pell", new Vector3(-3.0f, 0.6f, 139.0f), Quaternion.identity);
            PellCandle = new Vector3(-3.0f, 1.0f, 139.0f);
        }

        Vector3 PellCandle;

        // ------------------------------------------------------------------ the Meridian's hold (two lanterns)
        void Meridian(World w)
        {
            var r = w.Act.Room("a2_e");
            var rng = _rng;
            var rib = w.Kit.B("a2_e", "wood_dark", 1f);
            for (float z = r.Rect.Z + 0.8f; z < r.Rect.MaxZ; z += 1.6f)
            {
                rib.Box(new Vector3(r.Rect.X + 0.12f, r.CeilH * 0.5f, z), new Vector3(0.24f, r.CeilH, 0.26f), Quaternion.identity);
                rib.Box(new Vector3(r.Rect.MaxX - 0.12f, r.CeilH * 0.5f, z), new Vector3(0.24f, r.CeilH, 0.26f), Quaternion.identity);
            }
            DressUtil.CeilingBeams(w, r, 1.6f);
            float pv = Pivot(1.8f, 1);
            w.Kit.B("a2_e", "iron").Cylinder(new Vector3(8f, pv, 184f), Quaternion.identity, r.CeilH - pv, 0.016f, 0.016f, 6, false);
            LanternsE = new[]
            {
                DressUtil.Lantern(w, "count_e1", new Vector3(6.6f, 3.3f, 184.8f), true, 280f, 9f, true, false, 2f),
                DressUtil.Lantern(w, "count_e2", new Vector3(9.4f, 3.3f, 184.8f), true, 280f, 9f, false, false, 2f),
            };
            foreach (float x in new[] { 6.6f, 9.4f })
                w.Kit.B("a2_e", "iron").Cylinder(new Vector3(x, 3.42f, 184.8f), Quaternion.identity, r.CeilH - 3.42f, 0.01f, 0.01f, 4, false);
            foreach (var (p, s) in new[] { (new Vector3(-3.0f, 0, 177.2f), 0.9f), (new Vector3(-2.0f, 0, 177.3f), 0.8f), (new Vector3(14.9f, 0, 177.3f), 1.0f), (new Vector3(15.0f, 0, 187.0f), 0.9f), (new Vector3(-3.1f, 0, 185.5f), 0.85f) })
                DressUtil.Bake(w, "a2_e", Props.Crate(new Vector3(s, s * 0.9f, s)), p, Yaw(rng.Range(-8, 8)), new Vector3(s, s * 0.9f, s));
            foreach (float z in new[] { 179.5f, 180.2f, 181.0f })
                DressUtil.Bake(w, "a2_e", Props.Barrel(0.92f, 0.31f), new Vector3(15.2f, 0, z), Yaw(rng.Range(0, 360)), new Vector3(0.62f, 0.92f, 0.62f));
            for (int i = 0; i < 6; i++)
                DressUtil.Sack(w, "a2_e", new Vector3(rng.Range(10.5f, 14.5f), 0, rng.Range(188.6f, 191.2f)), Yaw(rng.Range(0, 180)), rng);
            DressUtil.Puddles(w, r, 6, rng);
            for (int i = 0; i < 5; i++)
                w.Kit.Box("a2_e", "glow_cold", new Vector3(rng.Range(-2f, 14f), r.CeilH - 0.005f, rng.Range(178f, 191f)), new Vector3(rng.Range(0.6f, 1.8f), 0.004f, 0.05f), Yaw(rng.Range(0, 180)));
            // the masked diver: for a moment, between the cargo, a big shape with a glass face. He comes to light.
            CharacterStage.Spawn("karakter_callum_maskeli", w.Root, new Vector3(13.6f, 0f, 179.4f), -130f, StagePose.Stand, StageMode.Fleeting);
            // wet boot prints of a diver's fins across the hold, towards the far arch
            var fb = w.Kit.B("a2_e", "footprint", 1f);
            var fpL = Props.Footprint(true); var fpR = Props.Footprint(false);
            for (int i = 0; i < 10; i++)
            {
                var p = Vector3.Lerp(new Vector3(13.0f, 0.004f, 180.2f), new Vector3(7.4f, 0.004f, 190.6f), i / 9f);
                fb.Append(i % 2 == 0 ? fpL : fpR, Matrix4x4.TRS(p + (i % 2 == 0 ? -0.16f : 0.16f) * Vector3.right, Yaw(-28), new Vector3(2.2f, 1f, 2.6f)));
            }
            // and seen from the last walk: a diver standing on a far wreck in the fog, watching the lantern
            CharacterStage.Spawn("karakter_callum_maskeli", w.Root, new Vector3(-9.5f, 0.9f, 207.0f), 90f, StagePose.Stand, StageMode.Watcher);
            w.Kit.B("hulls_far", "hull_dark", 2.4f).Box(new Vector3(-9.5f, -0.2f, 207.0f), new Vector3(3.4f, 2.2f, 6.0f), Yaw(14));
        }

        Light[] LanternsE;

        // ------------------------------------------------------------------ the bell hulk under the lighthouse
        void BellHulk(World w)
        {
            var r = w.Act.Room("a2_hulk");
            var rng = _rng;
            var fr = w.Kit.B("a2_hulk", "wood_dark", 1f);
            float top = 2.45f;
            foreach (float x in new[] { -0.2f, 4.5f, 9.5f, 14.2f })
            {
                fr.Box(new Vector3(x, top * 0.5f, 222f), new Vector3(0.22f, top, 0.22f), Quaternion.identity);
                w.Kit.Collider(new Vector3(x, top * 0.5f, 222f), new Vector3(0.24f, top, 0.24f));
            }
            fr.Box(new Vector3(7f, top + 0.1f, 222f), new Vector3(14.8f, 0.2f, 0.24f), Quaternion.identity);
            float[] hs = { 1.6f, 1.75f, 1.9f };
            float[] xs = { 2f, 7f, 12f };
            for (int i = 0; i < 3; i++)
            {
                float pv = Pivot(hs[i], i);
                w.Kit.B("a2_hulk", "iron").Cylinder(new Vector3(xs[i], pv, 222f), Quaternion.identity, top - pv, 0.016f, 0.016f, 6, false);
                var plate = new Vector3(xs[i], top - 0.18f, 221.86f);
                w.Kit.Box("a2_hulk", "brass", plate, new Vector3(0.36f, 0.16f, 0.01f));
                DressUtil.Dots(w, "a2_hulk", plate + Vector3.back * 0.006f, Vector3.back, i + 1, 0.08f, 0.022f);
            }
            // the figurehead's bowsprit rises behind her over the fog, high above the walk
            w.Kit.B("a2_hulk", "wood_dark").Cylinder(new Vector3(7f, 3.2f, 232.4f), Quaternion.Euler(-62, 0, 0), 9f, 0.3f, 0.14f, 10);
            DeckDebris(w, r, 9, 7f);
            // shells and bones heaped round the horn: what it has already called
            var heap = new PropMesh();
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(rng.Range(-0.6f, 0.6f), 0.02f, rng.Range(-0.5f, 0.5f));
                float sz = rng.Range(0.04f, 0.1f);
                heap["bone"].Lathe(p, Quaternion.Euler(rng.Range(60, 120), rng.Range(0, 360), 0), new[] { new Vector2(0.001f, 0f), new Vector2(sz, sz * 0.6f), new Vector2(sz * 0.3f, sz * 1.6f), new Vector2(0.001f, sz * 1.8f) }, 6);
            }
            heap.BakeInto(w.Kit, "a2_hulk", new Vector3(4f, 0f, 218f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ the dead lighthouse (wakes with the bells)
        GameObject _lamp;
        Light _lampLight;

        void Lighthouse(World w)
        {
            var b = new Vector3(23.5f, WaterY - 1.5f, 224f);
            var tower = new PropMesh();
            tower["stone"].Cylinder(Vector3.zero, Quaternion.identity, 16.5f, 2.4f, 1.6f, 16);
            for (int i = 0; i < 4; i++)
                tower["black"].Box(new Vector3(-1.75f + i * 0.04f, 4f + i * 3.4f, 0), new Vector3(0.1f, 0.7f, 0.4f), Quaternion.identity);
            tower["darkmetal"].Cylinder(new Vector3(0, 16.5f, 0), Quaternion.identity, 0.12f, 2.1f, 2.1f, 16);
            tower["glass"].Cylinder(new Vector3(0, 16.62f, 0), Quaternion.identity, 1.6f, 1.15f, 1.15f, 12, false);
            tower["darkmetal"].Cylinder(new Vector3(0, 18.2f, 0), Quaternion.identity, 0.9f, 1.3f, 0.1f, 12);
            tower.BakeInto(w.Kit, "lighthouse", b, Quaternion.identity);
            Props.Rubble(_rng, 6, 2.6f, "stone").BakeInto(w.Kit, "lighthouse", new Vector3(b.x, WaterY - 0.2f, b.z), Quaternion.identity, 2.5f);
            // the lamp: dark until La, Do, Mi
            var glow = new PropMesh();
            glow["glow_warm"].Cylinder(Vector3.zero, Quaternion.identity, 0.9f, 0.5f, 0.5f, 10);
            _lamp = glow.Spawn("lighthouse_lamp", w.Root, b + new Vector3(0, 16.95f, 0), Quaternion.identity, false);
            _lampLight = LightKit.Point("lighthouse_light", _lamp.transform, new Vector3(0, 0.5f, 0), LightKit.Lantern, 9000f, 60f, false, true, 2.5f, 0.4f);
            bool on = Has("a2_bells");
            _lamp.SetActive(on);
        }

        // ------------------------------------------------------------------ the Keeper's room
        void KeepersRoom(World w)
        {
            var r = w.Act.Room("a2_keeper");
            var rng = _rng;
            // the tally on the west wall: marks in fives, hundreds of them, a child for every mark
            var marks = w.Kit.B("a2_keeper", "bone", 1f);
            float wx = r.Rect.X + 0.012f;
            for (float yy = 0.45f; yy < 2.25f; yy += 0.2f)
                for (float z = r.Rect.Z + 0.5f; z < r.Rect.MaxZ - 0.5f; z += 0.22f)
                {
                    if (rng.Chance(0.12f)) continue;
                    for (int k = 0; k < 4; k++) marks.Box(new Vector3(wx, yy, z + k * 0.035f), new Vector3(0.006f, 0.13f, 0.01f), Quaternion.Euler(rng.Range(-4f, 4f), 0, 0));
                    marks.Box(new Vector3(wx + 0.002f, yy, z + 0.05f), new Vector3(0.006f, 0.01f, 0.17f), Quaternion.Euler(35f, 0, 0));
                }
            // the children's shoes along the north wall, in pairs, every size, every century
            string[] mats = { "black", "cloth_red", "cloth_blue", "wood_dark", "black", "sail_light" };
            for (int i = 0; i < 16; i++)
            {
                float len = rng.Range(0.14f, 0.22f);
                var p = new Vector3(r.Rect.X + 0.4f + i * 0.4f, 0f, r.Rect.MaxZ - 0.25f);
                if (p.x > r.Rect.MaxX - 0.3f) break;
                string m = mats[rng.Range(0, mats.Length)];
                Shoe(m, len).BakeInto(w.Kit, "a2_keeper", p + Vector3.left * 0.06f, Yaw(180 + rng.Range(-8, 8)));
                Shoe(m, len).BakeInto(w.Kit, "a2_keeper", p + Vector3.right * 0.06f, Yaw(180 + rng.Range(-8, 8)));
            }
            // her bed: nets and torn sailcloth heaped in the corner, the hollow of something very long lying in it
            var nest = new PropMesh();
            for (int i = 0; i < 9; i++)
                nest[i % 3 == 0 ? "rope" : "sail"].Box(new Vector3(rng.Range(-0.5f, 0.5f), 0.06f + i * 0.02f, rng.Range(-1f, 1f)), new Vector3(rng.Range(0.6f, 1.1f), 0.08f, rng.Range(0.8f, 1.4f)), Yaw(rng.Range(0, 180)));
            DressUtil.Bake(w, "a2_keeper", nest, new Vector3(-3.2f, 0f, 220.6f), Yaw(0), new Vector3(1.4f, 0.3f, 2.4f));
            // a girl's dress of 1724 on a hook, far too small for the thing that sleeps here now (Hester's)
            Props.Hook().BakeInto(w.Kit, "a2_keeper", new Vector3(-5.6f, 1.8f, r.Rect.Z + 0.05f), Yaw(0));
            var dress = new PropMesh();
            dress["cloth_blue"].Box(new Vector3(0, -0.3f, 0), new Vector3(0.32f, 0.38f, 0.04f), Quaternion.identity);
            dress["cloth_blue"].Box(new Vector3(0, -0.72f, 0), new Vector3(0.5f, 0.5f, 0.05f), Quaternion.identity);
            dress["sail_light"].Box(new Vector3(0, -0.14f, 0.005f), new Vector3(0.2f, 0.06f, 0.04f), Quaternion.identity);
            dress.BakeInto(w.Kit, "a2_keeper", new Vector3(-5.6f, 1.78f, r.Rect.Z + 0.08f), Yaw(0));
            // an empty shelf, a clean square in the dust where a box stood: something of hers is missing (the music box)
            DressUtil.Bake(w, "a2_keeper", Props.Shelf(0.9f, 1.2f, 0.3f, rng, "wood_dark"), new Vector3(-7.6f, 0f, r.Rect.Z + 0.2f), Yaw(0), new Vector3(0.9f, 1.2f, 0.3f));
            w.Kit.Box("a2_keeper", "sail_light", new Vector3(-7.6f, 1.205f, r.Rect.Z + 0.2f), new Vector3(0.24f, 0.004f, 0.18f));
            KeeperLamp = new Vector3(-5.5f, 2.3f, 223.0f);
        }

        Vector3 KeeperLamp;

        // ------------------------------------------------------------------ the fork: fog gate and cove
        void Gate(World w)
        {
            var rng = _rng;
            WreckKit.LeaningMast(w, "gate", new Vector3(1.0f, -0.5f, 244.5f), new Vector3(7.2f, 9.5f, 247.5f), 0.4f, rng, true);
            WreckKit.LeaningMast(w, "gate", new Vector3(13.0f, -0.5f, 244.0f), new Vector3(6.8f, 9.8f, 247.8f), 0.38f, rng, true);
            var fogGo = new GameObject("gate_fog");
            fogGo.transform.SetParent(w.Root, false);
            fogGo.transform.position = new Vector3(7f, 2.4f, 251f);
            var f = fogGo.AddComponent<LocalVolumetricFog>();
            var p = f.parameters;
            p.albedo = new Color(0.72f, 0.78f, 0.8f);
            p.meanFreePath = 1.4f;
            p.size = new Vector3(16f, 7f, 9f);
            p.blendingMode = LocalVolumetricFogBlendingMode.Additive;
            f.parameters = p;
            for (int i = 0; i < 6; i++)
                w.Kit.Box("gate", "deck", new Vector3(7f, -0.04f, 246.2f + i * 0.34f), new Vector3(3.6f - i * 0.4f, 0.07f, 0.26f), Yaw(rng.Range(-3f, 3f)));
            // once the nail is out: the tall lady waits inside the white, her hand held out
            if (Has("a2_nail")) KeeperAtGate(w);
            else w.On("a2_nail", rt => KeeperAtGate(w));
        }

        bool _keeperAtGate, _tamsinAtBoat;

        void KeeperAtGate(World w)
        {
            if (_keeperAtGate || w.Root == null) return;
            _keeperAtGate = true;
            CharacterStage.Spawn("karakter_hester_keeper", w.Root, new Vector3(7f, 0f, 249.5f), 180f, StagePose.Stand, StageMode.Ghost);
        }

        void TamsinAtBoat(World w)
        {
            if (_tamsinAtBoat || w.Root == null) return;
            _tamsinAtBoat = true;
            CharacterStage.Spawn("karakter_tamsin", w.Root, new Vector3(21.4f, 0f, 242.6f), 215f, StagePose.Stand, StageMode.Watcher);
        }

        void Cove(World w)
        {
            var rng = _rng;
            var ring = new PropMesh();
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                ring["stone"].Box(new Vector3(Mathf.Cos(a) * 0.5f, 0.07f, Mathf.Sin(a) * 0.5f), new Vector3(0.2f, 0.14f, 0.16f), Quaternion.Euler(rng.Range(-10, 10), a * Mathf.Rad2Deg, rng.Range(-10, 10)));
            }
            for (int i = 0; i < 5; i++) ring["wood_dark"].Cylinder(new Vector3(0, 0.05f, 0), Quaternion.Euler(70, i * 72f, 0), 0.5f, 0.04f, 0.03f, 6);
            ring["ember"].Disc(new Vector3(0, 0.06f, 0), Quaternion.identity, 0.3f, 12);
            ring.BakeInto(w.Kit, "a2_cove", new Vector3(16.2f, 0f, 240.4f), Quaternion.identity);
            w.Kit.Collider(new Vector3(16.2f, 0.15f, 240.4f), new Vector3(1.1f, 0.3f, 1.1f));
            var fm = new PropMesh();
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                fm["flame"].Lathe(new Vector3(Mathf.Cos(a) * 0.1f, 0f, Mathf.Sin(a) * 0.1f), Quaternion.identity, new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0.07f), new Vector2(0.045f, 0.26f), new Vector2(0f, 0.4f) }, 6);
            }
            var fire = fm.Spawn("cove_fire", w.Root, new Vector3(16.2f, 0.06f, 240.4f), Quaternion.identity, false);
            var l = LightKit.Point("cove_fire_light", fire.transform, new Vector3(0, 0.5f, 0), LightKit.Candle, 750f, 11f, true, true, 1f, 0.2f);
            var fl = fire.AddComponent<Flicker>();
            fl.Target = l; fl.Base = 750f; fl.Amount = 0.22f; fl.Speed = 8f;
            fl.Flame = fire.GetComponentInChildren<Renderer>();
            w.FlickerLights.Add(l);
            w.LightZones.Add(new LightZone { Pos = new Vector3(16.2f, 1f, 240.4f), Radius = 6f, Safe = true });
            // a child's shell collection laid out in a row on the sand
            var shells = new PropMesh();
            for (int i = 0; i < 9; i++)
                shells["porcelain"].Lathe(new Vector3(i * 0.16f, 0, rng.Range(-0.03f, 0.03f)), Quaternion.Euler(rng.Range(-15, 15), rng.Range(0, 360), rng.Range(-15, 15)), new[] { new Vector2(0f, 0f), new Vector2(0.045f, 0.015f), new Vector2(0.05f, 0.03f), new Vector2(0f, 0.045f) }, 7);
            shells.BakeInto(w.Kit, "a2_cove", new Vector3(17.6f, 0f, 237.4f), Yaw(-20));
            // the names post: a driftwood post cut all over with children's names, one under another; the last cut is fresh
            var post = new PropMesh();
            post["wood"].Cylinder(Vector3.zero, Quaternion.Euler(0, 0, 2f), 1.9f, 0.13f, 0.11f, 10);
            for (int i = 0; i < 22; i++)
            {
                float yy = 0.3f + i * 0.068f;
                float a = rng.Range(-50f, 50f);
                float wdt = rng.Range(0.07f, 0.16f);
                post[i == 21 ? "sail_light" : "black"].Box(Quaternion.Euler(0, a, 0) * new Vector3(0, yy, -0.128f), new Vector3(wdt, 0.022f, 0.008f), Quaternion.Euler(0, a, 0));
            }
            DressUtil.Bake(w, "a2_cove", post, new Vector3(14.6f, 0f, 245.1f), Yaw(180), new Vector3(0.3f, 1.9f, 0.3f));
            // whoever cut it left the knife in the sand
            w.Kit.Box("a2_cove", "darkmetal", new Vector3(15.0f, 0.02f, 244.3f), new Vector3(0.02f, 0.02f, 0.2f), Yaw(30));
            // Tamsin waits by the rowboat once the nail is out
            if (Has("a2_nail")) TamsinAtBoat(w);
            else w.On("a2_nail", rt => TamsinAtBoat(w));
        }

        // ------------------------------------------------------------------ light
        public void Light(World w, GameState state)
        {
            var act = w.Act;
            _state = state ?? _state;
            w.Atmos = Atmos.Create(w.Root, new AtmosPreset
            {
                FogDistance = act.FogDistance,
                FogTint = new Color(act.FogColor[0], act.FogColor[1], act.FogColor[2]),
                FogAlbedo = new Color(0.6f, 0.68f, 0.74f),
                FogHeight = 7f,
                SkyTop = new Color(0.025f, 0.035f, 0.055f),
                SkyMid = new Color(0.06f, 0.08f, 0.11f),
                SkyBottom = new Color(0.09f, 0.11f, 0.13f),
                SkyExposure = 1.6f,
                Exposure = 1.85f,
                Saturation = -18f,
                Contrast = 13f,
                Filter = new Color(0.9f, 0.96f, 1f),
                Bloom = 0.26f,
                Vignette = 0.28f,
            });
            w.MoonLux = 4.6f * act.Moon;
            w.Moon = LightKit.Directional("Moon", w.Root, Quaternion.Euler(34f, 168f, 0f), LightKit.Moon, w.MoonLux, true);
            foreach (var r in act.Rooms)
                if (r.Ceil) w.Atmos.Interior(r.Id, new Vector3(r.Rect.X + r.Rect.W * 0.5f, r.Floor + r.CeilH * 0.5f, r.Rect.Z + r.Rect.D * 0.5f), new Vector3(r.Rect.W, r.CeilH, r.Rect.D), r.Ambient, 30f);
            // the jolly boat's own lamp on the beach: the first light of the act
            DressUtil.Lantern(w, "boat_lamp", BoatLamp, true, 260f, 8f, true, false, 3f);
            w.LightZones.Add(new LightZone { Pos = BoatLamp + Vector3.down * 1.6f, Radius = 3.5f });
            foreach (var l in new[] { LanternB }) if (l != null) w.LightZones.Add(new LightZone { Pos = l.transform.position + Vector3.down * 1f, Radius = 3.4f });
            if (LanternsD != null) foreach (var l in LanternsD) if (l != null) w.LightZones.Add(new LightZone { Pos = l.transform.position + Vector3.down * 1f, Radius = 3f });
            if (LanternsE != null) foreach (var l in LanternsE) if (l != null) w.LightZones.Add(new LightZone { Pos = l.transform.position + Vector3.down * 1.4f, Radius = 3.2f });
            // Dad's tent: one low lamp over his logbook
            DressUtil.Lantern(w, "tent_lamp", TentLamp, true, 180f, 6f, true, false, 1.2f, 0.8f);
            w.LightZones.Add(new LightZone { Pos = TentLamp + Vector3.down * 1.2f, Radius = 2.6f });
            // the Margaret: Tamsin's candles, the one warm room (safe)
            var pc = LightKit.Point("pell_candles", w.Root, PellCandle, LightKit.Candle, 320f, 7f, true, false, 1f, 0.1f);
            w.FlickerLights.Add(pc);
            w.LightZones.Add(new LightZone { Pos = PellCandle, Radius = 3.4f, Safe = true });
            // the Keeper's room: no flame, only a cold sea-glow from the cracks
            LightKit.Point("keeper_glow", w.Root, KeeperLamp, LightKit.Sea, 140f, 7f, false, false, 1.5f, 0.3f);
            // something pale glows behind the fog gate, too cold to be a lamp
            LightKit.Point("gate_glow", w.Root, new Vector3(7f, 1.6f, 250.5f), LightKit.Sea, 420f, 12f, false, false, 2.2f, 0.4f);
            // the lighthouse lamp is a safe light over the whole hulk once it burns
            w.LightZones.Add(new LightZone { Pos = new Vector3(7f, 1f, 223f), Radius = 9f, Active = () => _lamp != null && _lamp.activeSelf });

            w.On("a2_clear", rt => rt.Player.Shake(0.35f, 0.8f));
            w.On("a2_bells", rt =>
            {
                // the dead lighthouse answers the bells: its lamp burns again after a hundred years
                Game.Audio.PlayAt("sfx_hull_groan_big", new Vector3(7f, 1f, 230f), Bus.Effects, 0.8f, 1.1f, 4f, 60f);
                rt.Player.Shake(0.3f, 1.5f);
                if (_lamp != null) _lamp.SetActive(true);
            });
        }
    }
}
