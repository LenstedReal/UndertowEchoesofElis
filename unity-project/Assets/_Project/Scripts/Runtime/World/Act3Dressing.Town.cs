using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>Act III, the town half: the quay, Water Street, Fish Lane, the houses, the square and the clock tower.</summary>
    public sealed partial class Act3Dressing
    {
        static float HF => Act3Content.HouseFloor;
        static float WL => Act3Content.WaterLevel;

        // ------------------------------------------------------------------ the quay
        void Harbour(World w)
        {
            var rng = _rng;
            // the quay face, and the old pier running out into the black water
            w.Kit.Box("harbour", "stone", new Vector3(12f, -1.4f, -0.5f), new Vector3(26f, 2.8f, 1.0f));
            for (int i = 0; i < 15; i++)
            {
                float z = -1.6f - i * 1.5f;
                if (i > 10 && rng.Chance(0.45f)) continue;
                w.Kit.Box("harbour", "deck", new Vector3(16f + rng.Range(-0.1f, 0.1f), 0.3f - i * 0.025f, z), new Vector3(3.2f - (i > 9 ? rng.Range(0f, 1.4f) : 0f), 0.08f, 1.35f), Yaw(rng.Range(-3f, 3f)));
                foreach (float x in new[] { 14.5f, 17.5f })
                    w.Kit.B("harbour", "wood_dark").Cylinder(new Vector3(x, -2.6f, z), Quaternion.identity, 3.0f + rng.Range(-0.3f, 0.5f), 0.14f, 0.12f, 8);
            }
            // bollards with rotten hawsers running down into the water
            foreach (float x in new[] { 2.2f, 21.8f })
            {
                var bp = new PropMesh();
                bp["darkmetal"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.16f, 0f), new Vector2(0.14f, 0.4f), new Vector2(0.2f, 0.5f), new Vector2(0.18f, 0.6f), new Vector2(0f, 0.62f) }, 12);
                ModelLib.PlaceOrBake("iskele_babasi", w, "harbour", bp, new Vector3(x, 0f, 0.8f), Yaw(0), new Vector3(0.45f, 0.65f, 0.45f), new Vector3(0.42f, 0.62f, 0.42f));
                w.Kit.B("harbour", "rope", 0.3f).Rope(new Vector3(x, 0.45f, 0.8f), new Vector3(x + (x < 12 ? -1.2f : 1.2f), WL - 0.1f, -2.2f), 0.2f, 0.035f, 8);
            }
            // the galleon that brought her here, at anchor in the fog: the Merciful Requiem
            var gal = ModelLib.Place("kalyon", w.Root, new Vector3(-46f,-4.2f,-70f),
                Yaw(18f), new Vector3(44f,0f,0f), false);
            if (gal == null)
            {
                var hull = new PropMesh();
                var b = hull["hull_dark"];
                for (int i = 0; i < 12; i++)
                {
                    float t0 = i / 12f, t1 = (i + 1) / 12f;
                    float w0 = Mathf.Sin(t0 * Mathf.PI) * 3.2f + 0.3f, w1 = Mathf.Sin(t1 * Mathf.PI) * 3.2f + 0.3f;
                    float z0 = (t0 - 0.5f) * 22f, z1 = (t1 - 0.5f) * 22f;
                    b.Quad(new Vector3(-w1, 0, z1), new Vector3(-w0, 0, z0), new Vector3(-w0, 3.5f, z0), new Vector3(-w1, 3.5f, z1));
                    b.Quad(new Vector3(w0, 0, z0), new Vector3(w1, 0, z1), new Vector3(w1, 3.5f, z1), new Vector3(w0, 3.5f, z0));
                }
                hull["wood_dark"].Cylinder(new Vector3(0, 3f, -3f), Quaternion.identity, 16f, 0.3f, 0.18f, 10);
                hull["wood_dark"].Cylinder(new Vector3(0, 3f, 5f), Quaternion.identity, 18f, 0.32f, 0.2f, 10);
                hull.BakeInto(w.Kit, "harbour", new Vector3(-30f, -1.2f, -44f), Yaw(62f), 1.5f);
            }
            // fishing boats tied to the quay, rising and falling with the swell
            foreach (var (p, yaw) in new[] { (new Vector3(5.5f, WL, -3.2f), 84f), (new Vector3(9.5f, WL, -4.0f), 97f), (new Vector3(22.5f, WL, -3.6f), 76f) })
            {
                var boat = ModelLib.Place("sandal", w.Root, p, Yaw(yaw), new Vector3(1.5f, 0f, 4.2f), false);
                if (boat == null) { var pm = Props.Rowboat(); boat = pm.Spawn("boat", w.Root, p, Yaw(yaw)); }
                var fl = boat.AddComponent<Floater>();
                fl.Water = _sea; fl.Offset = -0.25f; fl.Drift = 0.04f; fl.Rock = 3f;
                w.Kit.B("harbour", "rope", 0.3f).Rope(p + Vector3.up * 0.4f, new Vector3(p.x, 0.5f, 0.8f), 0.4f, 0.025f, 8);
            }
            // the harbour notice, lit by the only lamp the town still keeps
            DressUtil.Lantern(w, "dock_lamp", new Vector3(12.75f, 2.55f, 9.9f), true, 520f, 10f, true, true, 1.2f);
            var post = new PropMesh();
            post["wood_dark"].Box(new Vector3(0, 1.4f, 0), new Vector3(0.14f, 2.8f, 0.14f), Quaternion.identity);
            post["wood_dark"].Box(new Vector3(-0.3f, 2.75f, 0), new Vector3(0.62f, 0.08f, 0.08f), Quaternion.identity);
            DressUtil.Bake(w, "harbour", post, new Vector3(13.05f, 0f, 9.9f), Yaw(0), new Vector3(0.18f, 2.8f, 0.18f));
            // nets, pots, barrels, a rope coil: the quay was working the day the fog came
            Furn(w, "harbour", "balik_agi", Props.RopeCoil(0.5f), new Vector3(3.6f, 0f, 2.6f), 30f, new Vector3(1.6f, 0.4f, 1.2f), false);
            Props.RopeCoil(0.4f).BakeInto(w.Kit, "harbour", new Vector3(19.2f, 0f, 1.9f), Yaw(0));
            Furn(w, "harbour", "halat_yigini", null, new Vector3(7.8f, 0f, 1.6f), 10f, new Vector3(0.95f, 0.35f, 0.8f), false);
            Barrel(w, "harbour", new Vector3(22.6f, 0f, 12.6f), 20f);
            Barrel(w, "harbour", new Vector3(23.1f, 0f, 11.6f), 70f);
            Furn(w, "harbour", "fici_yigini", Props.Barrel(1.0f, 0.36f), new Vector3(1.4f, 0f, 7.4f), 90f, new Vector3(2.0f, 1.2f, 1.1f));
            CrateM(w, "harbour", new Vector3(0.9f, 0f, 12.8f), 8f);
            CrateM(w, "harbour", new Vector3(22.8f, 0f, 7.6f), -12f);
            // a crate by the water's edge with a bottle on it: a newspaper cutting, rolled up inside, from 2013
            DressUtil.Bake(w, "harbour", Props.Crate(new Vector3(0.7f, 0.6f, 0.6f)), new Vector3(20.6f, 0f, 3.2f), Yaw(14f), new Vector3(0.7f, 0.6f, 0.6f));
            if (ModelLib.Place("sise_kupur", w.Root, new Vector3(20.25f, 0.6f, 3.05f), Quaternion.Euler(0, 40f, 90f), new Vector3(0f, 0.09f, 0f), false) == null)
                Props.Bottle(rng).BakeInto(w.Kit, "harbour", new Vector3(20.25f, 0.6f, 3.05f), Quaternion.Euler(0, 40f, 90f));
            // lobster pots in a heap
            for (int i = 0; i < 4; i++)
            {
                var pot = new PropMesh();
                pot["wood"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.3f, 0f), new Vector2(0.32f, 0.2f), new Vector2(0.18f, 0.38f), new Vector2(0.06f, 0.4f) }, 10);
                pot.BakeInto(w.Kit, "harbour", new Vector3(5.2f + (i % 2) * 0.66f, i >= 2 ? 0.36f : 0f, 12.9f + (i == 3 ? 0.3f : 0f)), Yaw(rng.Range(0, 360)));
            }
            w.Kit.Collider(new Vector3(5.55f, 0.4f, 12.9f), new Vector3(1.4f, 0.8f, 0.8f));
        }

        // ------------------------------------------------------------------ the streets
        void StreetLife(World w)
        {
            var rng = _rng;
            // iron street lamps along Water Street: all dead since 1724, but for one that somebody keeps lit
            for (float z = 16f; z < 45f; z += 7f)
            {
                foreach (float x in new[] { 9.1f, 14.9f })
                {
                    float zz = z + (x < 12f ? 0f : 3.5f);
                    if (Mathf.Abs(zz - 19f) < 1.4f || Mathf.Abs(zz - 33f) < 1.2f || Mathf.Abs(zz - 34.5f) < 1.2f) continue;   // doorways
                    bool lit = Mathf.Abs(zz - 37f) < 0.1f;
                    var n = x < 12f ? Vector3.right : Vector3.left;
                    var p = new Vector3(x, 0f, zz);
                    w.Kit.Box("street", "iron", p + n * 0.3f + Vector3.up * 3.1f, new Vector3(Mathf.Abs(n.x) * 0.6f + 0.03f, 0.03f, 0.03f));
                    DressUtil.Lantern(w, "street_lamp_" + z + "_" + x, p + n * 0.58f + Vector3.up * 3.05f, lit, lit ? 360f : 0f, lit ? 9f : 0f, false, false, 0.8f);
                }
            }
            // a hand-cart left in the water, a fallen shop sign, barrels against the walls
            var cart = new PropMesh();
            cart["wood"].Box(new Vector3(0, 0.7f, 0), new Vector3(1.2f, 0.12f, 2.0f), Quaternion.identity);
            cart["wood"].Box(new Vector3(-0.6f, 0.95f, 0), new Vector3(0.06f, 0.4f, 2.0f), Quaternion.identity);
            cart["wood"].Box(new Vector3(0.6f, 0.95f, 0), new Vector3(0.06f, 0.4f, 2.0f), Quaternion.identity);
            foreach (float s in new[] { -0.68f, 0.68f })
            {
                var ring = new List<Vector3>();
                for (int i = 0; i <= 16; i++) { float a = i / 16f * Mathf.PI * 2f; ring.Add(new Vector3(s, 0.45f + Mathf.Sin(a) * 0.45f, -0.3f + Mathf.Cos(a) * 0.45f)); }
                cart["wood_dark"].Tube(ring, 0.04f, 5, 0.3f);
            }
            cart["wood"].Box(new Vector3(0, 0.6f, 1.6f), new Vector3(0.08f, 0.08f, 1.4f), Quaternion.Euler(-12, 4, 0));
            DressUtil.Bake(w, "street", cart, new Vector3(13.6f, 0f, 27.5f), Quaternion.Euler(0, 6, 4), new Vector3(1.3f, 1.2f, 2.2f));
            Barrel(w, "street", new Vector3(9.6f, 0f, 24.8f), 30f);
            Props.Barrel(0.9f, 0.3f).BakeInto(w.Kit, "street", new Vector3(10.4f, 0.3f, 26.0f), Quaternion.Euler(0, 75, 90));
            Props.Planks(rng, 4, 2f).BakeInto(w.Kit, "street", new Vector3(11.5f, 0.02f, 41.0f), Yaw(30));
            Props.Planks(rng, 3, 1.5f).BakeInto(w.Kit, "lane", new Vector3(-6.0f, 0.02f, 26.5f), Yaw(-20));
            // washing lines strung between the upper windows, the clothes still pegged out, grey with salt
            foreach (float z in new[] { 21.5f, 29.0f, 39.5f })
            {
                var a = new Vector3(8.8f, 4.2f, z); var c = new Vector3(15.2f, 4.0f, z + 0.4f);
                w.Kit.B("street", "rope", 0.3f).Rope(a, c, 0.45f, 0.012f, 10);
                for (int k = 1; k < 5; k++)
                {
                    float t = k / 5f;
                    var p = Vector3.Lerp(a, c, t) + Vector3.down * (0.45f * 4f * t * (1f - t)) + Vector3.down * 0.3f;
                    w.Kit.Box("street", k % 2 == 0 ? "cloth" : "sail_light", p, new Vector3(0.5f, 0.6f, 0.02f), Yaw(rng.Range(-8f, 8f)));
                }
            }
            // a child's paper boat and other small things floating on the flood
            for (int i = 0; i < 30; i++)
            {
                var room = w.Act.Rooms[rng.Range(0, w.Act.Rooms.Count)];
                if (float.IsNaN(room.Water) || room.Kind != RoomKind.Street) continue;
                var p = new Vector3(rng.Range(room.Rect.X + 0.4f, room.Rect.MaxX - 0.4f), WL + 0.01f, rng.Range(room.Rect.Z + 0.4f, room.Rect.MaxZ - 0.4f));
                var f = new PropMesh();
                int kind = rng.Range(0, 4);
                if (kind == 0) f["wood"].Box(Vector3.zero, new Vector3(rng.Range(0.3f, 1.1f), 0.04f, rng.Range(0.1f, 0.2f)), Yaw(rng.Range(0, 180)));
                else if (kind == 1) f["paper"].Box(Vector3.zero, new Vector3(0.21f, 0.004f, 0.28f), Yaw(rng.Range(0, 180)));
                else if (kind == 2) { f["paper"].Box(new Vector3(0, 0.03f, 0), new Vector3(0.08f, 0.06f, 0.18f), Quaternion.identity); f["paper"].Box(new Vector3(0, 0.08f, 0), new Vector3(0.01f, 0.08f, 0.1f), Quaternion.identity); }
                else f["cloth_red"].Box(Vector3.zero, new Vector3(0.3f, 0.01f, 0.25f), Yaw(rng.Range(0, 180)));
                var go = f.Spawn("float", w.Root, p, Quaternion.identity, false);
                var bob = go.AddComponent<Floater>();
                bob.Water = _streetWater.Find(x => x.Covers(p));
            }
            DressUtil.Puddles(w, w.Act.Room("a3_square"), 6, rng);
        }

        /// <summary>Hand-made harbour houses close the gaps between the rooms, their fronts on the streets.</summary>
        void ModelHouses(World w)
        {
            // Join the narrow model footprints to the existing quay boundary.
            // Leave the boats and the Water Street entrance open. Visuals only.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = 12f + side * 12.62f;
                w.Kit.Box("quay_returns", "stone", new Vector3(x, 0.27f, 7f), new Vector3(1.16f, 1.84f, 14.04f));
                w.Kit.Box("quay_returns", "wood_dark", new Vector3(x, 1.25f, 7f), new Vector3(1.2f, 0.13f, 14.04f));
                for (int i = 0; i <= 4; ++i)
                    w.Kit.Box("quay_returns", "wood_dark", new Vector3(x - side * 0.48f, 0.63f, 0.25f + i * 3.375f),
                        new Vector3(0.23f, 1.88f, 0.26f));
                // Recessed timber wings connect the houses to the rear street wall.
                w.Kit.Box("quay_returns", "wood_dark", new Vector3(x + side * 0.21f, 2.14f, 12.15f),
                    new Vector3(0.22f, 3.76f, 3.8f));
                w.Kit.Box("quay_returns", "stone", new Vector3(x + side * 0.21f, 4.08f, 12.15f),
                    new Vector3(0.36f, 0.16f, 3.86f));
            }
            // (centre, yaw the front faces, width along the front, depth)
            var slots = new[]
            {
                (new Vector3(19.0f, 0f, 28.0f), -90f, 3.8f, 7.6f),    // Water Street east, between the tavern and the cottage
                (new Vector3(21.5f, 0f, 42.6f), 0f, 12.4f, 6.4f),     // facing the square, above the cottage
                (new Vector3(4.0f, 0f, 44.0f), 0f, 9.6f, 3.8f),       // facing the square, west of the street
                (new Vector3(-0.5f, 0f, 35.0f), 180f, 2.8f, 11.6f),   // Fish Lane north, between the warehouse and the Merrows
                (new Vector3(-8.0f, 0f, 19.6f), 0f, 7.6f, 8.6f),      // Fish Lane south
                (new Vector3(-2.0f, 0f, 19.6f), 0f, 5.6f, 8.6f),
                (new Vector3(28.0f, 0f, 7.0f), -90f, 12.0f, 7.6f),    // the quay, east
                (new Vector3(-4.2f, 0f, 7.0f), 90f, 11.0f, 8.0f),     // the quay, west
                (new Vector3(6.0f, 0f, 66.2f), 180f, 7.6f, 8.0f),     // the square, north
                (new Vector3(24.0f, 0f, 66.2f), 180f, 7.6f, 8.0f),
                (new Vector3(-2.2f, 0f, 50.4f), 90f, 7.6f, 8.2f),     // the square, west
                (new Vector3(-2.2f, 0f, 58.2f), 90f, 7.6f, 8.2f),
            };
            var rng = _rng;
            foreach (var (c, yaw, wide, deep) in slots)
            {
                var go = ModelLib.Place("liman_evi", w.Root, c, Yaw(yaw), new Vector3(wide, 0f, deep), false);
                bool alongX = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) < 0.5f;
                float sx = alongX ? wide : deep, sz = alongX ? deep : wide;
                _reservedFronts.Add(new RectXZ(c.x - sx * 0.5f, c.z - sz * 0.5f, sx, sz));
                if (go != null) continue;
                // no model: a plastered house of two storeys with a pitched roof
                float h = rng.Range(6.0f, 7.6f);
                w.Kit.Box("shells", "plaster", c + Vector3.up * (h * 0.5f - 0.5f), new Vector3(sx, h + 1f, sz), Quaternion.identity, false, 63, 2f);
                Roof(w, new RectXZ(c.x - sx * 0.5f, c.z - sz * 0.5f, sx, sz), h - 0.5f, "plaster");
                var n = Yaw(yaw) * Vector3.forward;
                var front = c + n * ((alongX ? sz : sx) * 0.5f + 0.01f);
                var side = Yaw(yaw) * Vector3.right;
                WindowRow(w, front + Vector3.up * 2.6f - side * (wide * 0.45f), front + Vector3.up * 2.6f + side * (wide * 0.45f), n, rng, 0.15f);
                w.Kit.Box("shells", "wood_dark", front + Vector3.up * 1.05f, new Vector3(1.0f, 2.1f, 0.06f), Yaw(yaw));
            }
        }

        /// <summary>Doorways of the rooms the player can enter: steps, frames, shop signs, a lit window or two.</summary>
        void Houses(World w)
        {
            // hanging signs over the doors: a customs crown, a bell for the tavern, a net for the warehouse
            foreach (var (p, mat, yaw) in new[] { (new Vector3(9.5f, 2.9f, 20.6f), "brass", 90f), (new Vector3(14.5f, 2.9f, 20.6f), "brass", -90f), (new Vector3(-8.6f, 3.0f, 28.6f), "wood", 0f) })
            {
                w.Kit.Box("street", "iron", p + Vector3.up * 0.3f, new Vector3(0.03f, 0.03f, 0.7f), Yaw(yaw - 90f));
                w.Kit.Box("street", "wood_dark", p, new Vector3(0.05f, 0.5f, 0.7f), Yaw(yaw - 90f));
                if (mat == "brass") Props.Bell(0.12f, "brass").BakeInto(w.Kit, "street", p + Vector3.down * 0.45f, Yaw(0));
            }
            // doorsteps up into the houses that stand above the flood
            foreach (var (p, yaw) in new[] { (new Vector3(9.25f, 0f, 33f), 90f), (new Vector3(14.75f, 0f, 34.5f), -90f) })
                w.Kit.Box("street", "stone", p + Vector3.up * 0.15f, new Vector3(1.3f, 0.3f, 0.5f), Yaw(yaw), true);
            // the net-mender's cottage keeps a candle in its window: Dad's
            w.Kit.Box("street", "glow_warm", new Vector3(14.98f, 1.6f, 37.2f), new Vector3(0.02f, 0.8f, 0.7f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ the customs house (03:17)
        void Customs(World w)
        {
            var r = w.Act.Room("a3_customs");
            var rng = _rng;
            DressUtil.CeilingBeams(w, r, 1.6f);
            // the clerk's high desk, the ledger open on it
            w.Kit.Box("a3_customs", "wood_dark", new Vector3(3.9f, 0.48f, 20.5f), new Vector3(0.8f, 0.96f, 1.8f), true);
            w.Kit.Box("a3_customs", "wood", new Vector3(3.9f, 0.98f, 20.5f), new Vector3(0.9f, 0.04f, 1.9f), Quaternion.Euler(0, 0, -6f));
            Stool(w, "a3_customs", new Vector3(3.0f, 0f, 20.6f), 90f);
            // the counter across the room, pigeonholes and shelves of ledgers behind it
            w.Kit.Box("a3_customs", "wood_dark", new Vector3(6.4f, 0.55f, 16.6f), new Vector3(3.0f, 1.1f, 0.6f), true);
            w.Kit.Box("a3_customs", "wood", new Vector3(6.4f, 1.12f, 16.6f), new Vector3(3.1f, 0.05f, 0.72f));
            for (int i = 0; i < 3; i++) ShelfM(w, "a3_customs", new Vector3(1.2f, 0f, 15.4f + i * 1.35f), 90f, rng);
            // the wall clock stopped when the calling began: 03:17
            Clock(w, "a3_customs", new Vector3(5.0f, 2.35f, 23.96f), Yaw(180), 3, 17, 1.2f);
            Props.Framed("seachart", 1.4f, 0.9f, "wood_dark").BakeInto(w.Kit, "a3_customs", new Vector3(5.6f, 1.5f, 14.03f), Yaw(0));
            // a tide board with the last high water chalked on it
            Props.Framed("black", 0.7f, 1.0f, "wood_dark").BakeInto(w.Kit, "a3_customs", new Vector3(8.97f, 1.5f, 22.4f), Yaw(-90));
            Tally(w, "a3_customs", new Vector3(8.95f, 1.75f, 22.6f), Vector3.left, 2, 2);
            Chair(w, "a3_customs", new Vector3(7.4f, 0f, 22.4f), 200f);
            DressUtil.Lantern(w, "customs_lamp", new Vector3(5f, 2.95f, 19f), false, 0, 0, false, false, 0.5f);
            for (int i = 0; i < 9; i++)
                w.Kit.Box("a3_customs", "paper", new Vector3(rng.Range(1.5f, 8.5f), WL + 0.005f, rng.Range(14.5f, 23.5f)), new Vector3(0.21f, 0.002f, 0.28f), Yaw(rng.Range(0, 180)));
        }

        // ------------------------------------------------------------------ the Drowned Bell (the clocks that lie: 11:40)
        void Tavern(World w)
        {
            var r = w.Act.Room("a3_tavern");
            var rng = _rng;
            DressUtil.CeilingBeams(w, r, 1.5f);
            // the bar: the note on the bill waits on it
            w.Kit.Box("a3_tavern", "wood_dark", new Vector3(21.2f, 0.54f, 23.2f), new Vector3(5.0f, 1.08f, 0.7f), true);
            w.Kit.Box("a3_tavern", "wood", new Vector3(21.2f, 1.065f, 23.2f), new Vector3(5.2f, 0.05f, 0.86f));
            ShelfM(w, "a3_tavern", new Vector3(20.0f, 0f, 25.8f), 180f, rng);
            ShelfM(w, "a3_tavern", new Vector3(22.4f, 0f, 25.8f), 180f, rng);
            for (int i = 0; i < 10; i++) Props.Bottle(rng).BakeInto(w.Kit, "a3_tavern", new Vector3(19.6f + i * 0.33f, 1.32f, 25.75f), Yaw(0));
            // over the bar, His Lordship's clock: midnight, set back by his own hand
            Clock(w, "a3_tavern", new Vector3(21.2f, 2.45f, 25.96f), Yaw(180), 12, 0, 1.3f);
            // and on the counter by the bill, the landlord's own clock, propped up where he could see it: 11:40
            Clock(w, "a3_tavern", new Vector3(20.1f, 1.2f, 23.25f), Quaternion.LookRotation(new Vector3(0.1f, 0.45f, -0.89f), Vector3.up), 11, 40, 0.7f);
            w.Kit.Box("a3_tavern", "wood_dark", new Vector3(20.1f, 1.13f, 23.36f), new Vector3(0.3f, 0.08f, 0.12f), Quaternion.identity);
            foreach (var (x, z) in new[] { (17.4f, 16.6f), (21.6f, 16.4f), (17.2f, 21.0f) })
            {
                TableM(w, "a3_tavern", new Vector3(x, 0f, z), rng.Range(-10, 10));
                for (int k = 0; k < 3; k++)
                {
                    var a = k * 120f + rng.Range(-20f, 20f);
                    var off = Yaw(a) * new Vector3(0, 0, 1.05f);
                    if (rng.Chance(0.3f)) Props.Stool().BakeInto(w.Kit, "a3_tavern", new Vector3(x, 0.15f, z) + off, Quaternion.Euler(80, a, 0));
                    else Stool(w, "a3_tavern", new Vector3(x, 0f, z) + off, a);
                }
                var mug = new PropMesh();
                mug["wood_dark"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.045f, 0f), new Vector2(0.05f, 0.1f), new Vector2(0f, 0.1f) }, 8);
                mug.BakeInto(w.Kit, "a3_tavern", new Vector3(x + 0.2f, 0.79f, z - 0.1f), Yaw(0));
            }
            // the hearth, cold for three hundred years
            var hearth = new PropMesh();
            hearth["stone"].Box(new Vector3(0, 1.0f, 0), new Vector3(2.0f, 2.0f, 0.6f), Quaternion.identity, 63 & ~16);
            hearth["black"].Box(new Vector3(0, 0.55f, 0.29f), new Vector3(1.2f, 1.0f, 0.02f), Quaternion.identity);
            hearth["stone"].Box(new Vector3(0, 2.05f, 0.1f), new Vector3(2.3f, 0.14f, 0.8f), Quaternion.identity);
            DressUtil.Bake(w, "a3_tavern", hearth, new Vector3(24.65f, 0f, 19.5f), Yaw(-90), new Vector3(0.6f, 2.0f, 2.0f));
            Props.Framed("paint_storm", 1.4f, 0.95f, "wood_dark", 0.05f, fitSquare: true).BakeInto(w.Kit, "a3_tavern", new Vector3(17.0f, 1.5f, 25.97f), Yaw(180));
            // the drowned bell the tavern is named for, hung from the beam
            Props.Bell(0.32f, "brass").BakeInto(w.Kit, "a3_tavern", new Vector3(19.0f, 2.2f, 19.0f), Yaw(0));
            w.Kit.B("a3_tavern", "rope", 0.3f).Rope(new Vector3(19.0f, 3.0f, 19.0f), new Vector3(19.0f, 2.55f, 19.0f), 0f, 0.02f, 2);
        }

        // ------------------------------------------------------------------ the warehouse on Fish Lane
        void Warehouse(World w)
        {
            var r = w.Act.Room("a3_ware");
            var rng = _rng;
            DressUtil.CeilingBeams(w, r, 1.8f);
            // wreck goods stacked to the beams: His Lordship's share of every ship the fog took
            foreach (var (p, s) in new[] { (new Vector3(-11.3f, 0, 34.6f), 1.0f), (new Vector3(-11.3f, 0, 36.0f), 1.0f), (new Vector3(-11.3f, 0, 40.2f), 0.9f), (new Vector3(-2.7f, 0, 30.4f), 0.9f), (new Vector3(-2.7f, 0, 33.6f), 1.0f) })
            {
                DressUtil.Bake(w, "a3_ware", Props.Crate(new Vector3(s, s, s)), p, Yaw(rng.Range(-6, 6)), new Vector3(s, s * 2f, s));
                Props.Crate(new Vector3(s * 0.85f, s * 0.85f, s * 0.85f)).BakeInto(w.Kit, "a3_ware", p + Vector3.up * s, Yaw(rng.Range(-20, 20)));
            }
            Furn(w, "a3_ware", "fici_yigini", Props.Barrel(1.0f, 0.36f), new Vector3(-3.2f, 0f, 37.0f), -90f, new Vector3(2.0f, 1.2f, 1.1f));
            DressUtil.Bake(w, "a3_ware", Props.Crate(new Vector3(0.8f, 0.85f, 0.8f)), new Vector3(-10.6f, 0f, 31.2f), Yaw(4f), new Vector3(0.8f, 0.85f, 0.8f));
            // the hoist, a cargo net hanging from it
            w.Kit.Box("a3_ware", "wood_dark", new Vector3(-7f, 4.2f, 35f), new Vector3(0.25f, 0.25f, 12f));
            w.Kit.B("a3_ware", "rope", 0.3f).Rope(new Vector3(-8.6f, 4.1f, 34f), new Vector3(-8.6f, 2.2f, 34f), 0f, 0.025f, 2);
            var net = new PropMesh();
            net["rope"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.05f, 0f), new Vector2(0.55f, 0.25f), new Vector2(0.6f, 0.6f), new Vector2(0.2f, 0.95f), new Vector2(0.03f, 1.0f) }, 10);
            var netGo = net.Spawn("cargo_net", w.Root, new Vector3(-8.6f, 1.2f, 34f), Yaw(0));
            var sw = netGo.AddComponent<Sway>(); sw.Amp = 2f; sw.Speed = 0.3f;
            for (int i = 0; i < 6; i++) DressUtil.Sack(w, "a3_ware", new Vector3(rng.Range(-11f, -9.5f), 0f, rng.Range(37.6f, 39.6f)), Yaw(rng.Range(0, 180)), rng);
            // a ship's bell and a figurehead among the spoils, wet names on them
            ModelLib.PlaceOrBake("pruva_figuru", w, "a3_ware", Props.Figurehead(), new Vector3(-10.8f, 0f, 38.4f), Yaw(80f), new Vector3(0.9f, 2.0f, 1.2f), new Vector3(0.8f, 1.8f, 0.8f));
            Props.Bell(0.28f, "brass").BakeInto(w.Kit, "a3_ware", new Vector3(-2.7f, 1.0f, 30.4f), Yaw(0));
            DressUtil.Lantern(w, "ware_lamp", new Vector3(-6f, 3.8f, 36f), false, 0, 0, false, false, 1.2f);
        }

        // ------------------------------------------------------------------ the Merrow house and Hester's room
        void MerrowHouse(World w)
        {
            var r = w.Act.Room("a3_merrow");
            var rng = _rng;
            float f = HF;
            DressUtil.CeilingBeams(w, r, 1.4f);
            // the captain's table: his letter, a candle burnt down to nothing
            DressUtil.Bake(w, "a3_merrow", Props.Table(1.2f, 0.7f, 0.75f, "wood_dark"), new Vector3(3.0f, f, 31.6f), Yaw(0), new Vector3(1.2f, 0.75f, 0.7f));
            Chair(w, "a3_merrow", new Vector3(3.0f, f, 30.7f), 0f);
            ModelLib.PlaceOrBake("deniz_sandigi", w, "a3_merrow", Props.SeaChest(), new Vector3(7.6f, f, 30.0f), Yaw(-90), new Vector3(0.9f, 0.6f, 0.55f), new Vector3(0.55f, 0.6f, 0.9f));
            ModelLib.PlaceOrBake("dolap", w, "a3_merrow", Props.Shelf(1.1f, 1.85f, 0.6f, rng, "wood_dark"), new Vector3(1.35f, f, 34.6f), Yaw(90), new Vector3(1.1f, 1.85f, 0.6f), new Vector3(0.6f, 1.85f, 1.1f));
            // over the hearth: a ship in a bottle and the captain's own sea chart
            var hearth = new PropMesh();
            hearth["stone"].Box(new Vector3(0, 0.9f, 0), new Vector3(1.6f, 1.8f, 0.5f), Quaternion.identity, 63 & ~16);
            hearth["black"].Box(new Vector3(0, 0.5f, 0.24f), new Vector3(0.9f, 0.8f, 0.02f), Quaternion.identity);
            DressUtil.Bake(w, "a3_merrow", hearth, new Vector3(5.6f, f, 29.27f), Yaw(0), new Vector3(1.6f, 1.8f, 0.5f));
            Props.Bottle(rng).BakeInto(w.Kit, "a3_merrow", new Vector3(5.6f, f + 1.82f, 29.3f), Quaternion.Euler(0, 0, 90));
            Props.Framed("paint_galleon", 1.0f, 0.7f, "wood_dark").BakeInto(w.Kit, "a3_merrow", new Vector3(5.6f, f + 2.2f, 29.03f), Yaw(0));
            // a rocking chair turned to the window, as if someone just stood up
            DressUtil.Shifty(w, "merrow_chair", Props.Chair("wood_dark"), new Vector3(7.4f, f, 35.6f), Yaw(60), new Vector3(0.45f, 0.9f, 0.45f), rng);
            DressUtil.Rug(w, r, new Vector3(4.4f, f, 33f), 2.6f, 2f, "cloth_red", 8f);
        }

        void HesterRoom(World w)
        {
            var r = w.Act.Room("a3_marisol");
            var rng = _rng;
            float f = HF;
            // a girl's narrow bed under the window, the doll on the pillow (the item), a music box on the stool
            var bed = Props.Bunk(1.7f, 0.8f, false);
            bed["cloth_blue"].Box(new Vector3(0, 0.48f, -0.2f), new Vector3(0.74f, 0.03f, 1.0f), Quaternion.identity);
            DressUtil.Bake(w, "a3_marisol", bed, new Vector3(5.75f, f, 40.25f), Yaw(0), new Vector3(0.8f, 0.5f, 1.7f));
            DressUtil.Bake(w, "a3_marisol", Props.Table(0.5f, 0.45f, 0.55f, "wood"), new Vector3(4.6f, f, 41.4f), Yaw(0), new Vector3(0.5f, 0.55f, 0.45f));
            ModelLib.PlaceOrBake("muzik_kutusu", w, "a3_marisol", Props.MusicBox(100f, true), new Vector3(4.6f, f + 0.55f, 41.4f), Yaw(160), new Vector3(0.22f, 0f, 0.16f));
            // her shoes by the door, a pinafore on a peg
            foreach (float x in new[] { 3.2f, 3.36f })
            {
                var shoe = new PropMesh();
                shoe["velvet"].Box(new Vector3(0, 0.025f, 0), new Vector3(0.07f, 0.05f, 0.15f), Quaternion.identity);
                shoe.BakeInto(w.Kit, "a3_marisol", new Vector3(x, f, 37.5f), Yaw(80));
            }
            w.Kit.Box("a3_marisol", "cloth", new Vector3(1.05f, f + 1.2f, 39.4f), new Vector3(0.04f, 0.7f, 0.45f), Quaternion.identity);
            // the door frame: her height, marked every birthday, 1718 to 1724, and then no more
            for (int i = 0; i < 7; i++)
                w.Kit.Box("a3_marisol", "ink_carve", new Vector3(2.85f, f + 0.85f + i * 0.055f, 37.04f), new Vector3(0.16f, 0.008f, 0.004f), Quaternion.identity);
            DressUtil.Rug(w, r, new Vector3(4f, f, 39.6f), 1.8f, 1.4f, "cloth_blue", 10f);
        }

        // ------------------------------------------------------------------ the net-mender's cottage, where Dad lodged
        void Cottage(World w)
        {
            var r = w.Act.Room("a3_house");
            var rng = _rng;
            float f = HF;
            DressUtil.CeilingBeams(w, r, 1.3f);
            // Dad's camp bed, his bag, his 1997 diving kit drying by the stove
            var cot = Props.Bunk(1.9f, 0.8f, false);
            cot["cloth_blue"].Box(new Vector3(0, 0.48f, 0.3f), new Vector3(0.74f, 0.04f, 1.1f), Quaternion.identity);
            DressUtil.Bake(w, "a3_house", cot, new Vector3(18.6f, f, 38.1f), Yaw(90), new Vector3(1.9f, 0.5f, 0.8f));
            DressUtil.Bake(w, "a3_house", Props.Table(0.5f, 0.45f, 0.78f, "wood"), new Vector3(20.6f, f, 37.4f), Yaw(0), new Vector3(0.5f, 0.78f, 0.45f));
            // an air tank and a mask, a coil of line: the gear he went over the side in
            var tank = new PropMesh();
            tank["iron"].Cylinder(Vector3.zero, Quaternion.identity, 0.62f, 0.09f, 0.09f, 12);
            tank["black"].Box(new Vector3(0, 0.66f, 0), new Vector3(0.06f, 0.08f, 0.06f), Quaternion.identity);
            tank.BakeInto(w.Kit, "a3_house", new Vector3(22.6f, f, 38.6f), Quaternion.Euler(4, 0, 6));
            var mask = new PropMesh();
            mask["black"].Box(Vector3.zero, new Vector3(0.18f, 0.1f, 0.06f), Quaternion.identity);
            mask["glass"].Box(new Vector3(0, 0, 0.031f), new Vector3(0.15f, 0.07f, 0.004f), Quaternion.identity);
            mask.BakeInto(w.Kit, "a3_house", new Vector3(20.7f, f + 0.8f, 37.2f), Yaw(200f));
            Props.RopeCoil(0.3f).BakeInto(w.Kit, "a3_house", new Vector3(22.3f, f, 31.0f), Yaw(0));
            // a stove, a kettle, a lamp he still lights (the cottage is safe)
            var stove = new PropMesh();
            stove["darkmetal"].Box(new Vector3(0, 0.4f, 0), new Vector3(0.6f, 0.8f, 0.5f), Quaternion.identity);
            stove["darkmetal"].Cylinder(new Vector3(0, 0.8f, -0.1f), Quaternion.identity, 1.5f, 0.07f, 0.07f, 8);
            DressUtil.Bake(w, "a3_house", stove, new Vector3(16.0f, f, 31.0f), Yaw(45), new Vector3(0.6f, 0.8f, 0.5f));
            DressUtil.Bake(w, "a3_house", Props.Table(1.2f, 0.8f, 0.76f, "wood"), new Vector3(19.0f, f, 32.4f), Yaw(0), new Vector3(1.2f, 0.76f, 0.8f));
            Chair(w, "a3_house", new Vector3(19.0f, f, 31.6f), 10f);
            CandlesAt(w, "a3_house", "cottage_candle", new Vector3(19.4f, f + 0.76f, 32.5f), 220f, 7f);
            // the coast chart, every cove pinned and crossed out; the days counted on the plaster
            Props.Framed("seachart", 1.5f, 1.0f, "wood_dark").BakeInto(w.Kit, "a3_house", new Vector3(22.97f, f + 1.5f, 35.8f), Yaw(-90));
            for (int i = 0; i < 9; i++)
                w.Kit.Box("a3_house", "cloth_red", new Vector3(22.93f, f + 1.15f + rng.Range(0f, 0.75f), 35.2f + rng.Range(0f, 1.2f)), new Vector3(0.03f, 0.03f, 0.03f), Quaternion.identity);
            Tally(w, "a3_house", new Vector3(16.0f, f + 2.1f, 30.04f), Vector3.forward, 24, 8);
            Clock(w, "a3_house", new Vector3(15.04f, f + 1.9f, 32.0f), Yaw(90), 6, 5);
        }

        // ------------------------------------------------------------------ the square
        void Square(World w)
        {
            var rng = _rng;
            // a fountain basin round the statue's plinth (the statue itself is an item)
            var basin = new PropMesh();
            basin["stone"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(2.0f, 0f), new Vector2(2.05f, 0.45f), new Vector2(1.85f, 0.5f), new Vector2(1.8f, 0.1f) }, 24);
            DressUtil.Bake(w, "a3_square", basin, new Vector3(15f, 0f, 55.2f), Yaw(0));
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 30f) continue;   // the near side stays open: the statue's plaque
                w.Kit.Collider(new Vector3(15f, 0.25f, 55.2f) + Yaw(a) * new Vector3(0, 0, 1.93f), new Vector3(1.5f, 0.5f, 0.25f), Yaw(a));
            }
            foreach (var (x, z, a) in new[] { (3.0f, 50.0f, 90f), (3.0f, 57.5f, 90f), (26.4f, 58.6f, -90f) })
            {
                var bench = new PropMesh();
                bench["wood"].Box(new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.06f, 0.45f), Quaternion.identity);
                foreach (float e in new[] { -0.75f, 0.75f }) bench["stone"].Box(new Vector3(e, 0.22f, 0), new Vector3(0.2f, 0.44f, 0.4f), Quaternion.identity);
                DressUtil.Bake(w, "a3_square", bench, new Vector3(x, 0f, z), Yaw(a), new Vector3(1.8f, 0.5f, 0.45f));
            }
            // a market stall collapsed into the water, fish baskets floating
            var stall = new PropMesh();
            stall["wood"].Box(new Vector3(0, 0.8f, 0), new Vector3(2.2f, 0.06f, 0.9f), Quaternion.Euler(0, 0, 8));
            foreach (float e in new[] { -1f, 1f }) stall["wood_dark"].Box(new Vector3(e, 1.0f, -0.4f), new Vector3(0.08f, 2.0f, 0.08f), Quaternion.identity);
            stall["sail"].Box(new Vector3(0, 2.0f, -0.1f), new Vector3(2.3f, 0.03f, 1.2f), Quaternion.Euler(-14, 0, 6));
            DressUtil.Bake(w, "a3_square", stall, new Vector3(7.0f, 0f, 60.2f), Yaw(180), new Vector3(2.2f, 1.0f, 0.9f));
            // the children's game, chalked on the steps of the tower: hopscotch, one square scratched out
            for (int i = 0; i < 7; i++)
            {
                float z = 56.6f + (i < 6 ? (i / 2) * 0.52f : 1.56f);
                float x = 18.6f + ((i % 2 == 0) ? -0.26f : 0.26f) * ((i == 2 || i == 3) ? 0f : 1f);
                w.Kit.Box("a3_square", i == 4 ? "black" : "chalk", new Vector3(x, 0.012f, z), new Vector3(0.48f, 0.004f, 0.48f), Quaternion.identity);
            }
            // gas-less lamp posts round the square, one lit at the tower door
            foreach (var p in new[] { new Vector3(3.5f, 0f, 47.5f), new Vector3(26.5f, 0f, 47.5f), new Vector3(12.6f, 0f, 61.2f), new Vector3(17.4f, 0f, 61.2f) })
            {
                w.Kit.B("a3_square", "iron").Cylinder(p, Quaternion.identity, 3.0f, 0.06f, 0.05f, 8);
                bool lit = p.x > 17f && p.z > 60f;
                DressUtil.Lantern(w, "square_lamp_" + p.x, p + Vector3.up * 3.15f, lit, lit ? 420f : 0f, lit ? 10f : 0f, false, false, 0.4f);
                w.Kit.Collider(p + Vector3.up * 1.5f, new Vector3(0.15f, 3f, 0.15f));
            }
            // the iron railing of His Lordship's forecourt, along the east side of the square
            foreach (var (z0, z1) in new[] { (46.2f, 51.8f), (55.2f, 61.8f) })
                for (float z = z0; z <= z1; z += 0.16f)
                    w.Kit.Box("a3_square", "iron", new Vector3(27.85f, 0.75f, z), new Vector3(0.025f, 1.5f, 0.025f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ the clock tower
        void Tower(World w)
        {
            var r = w.Act.Room("a3_tower");
            var rng = _rng;
            float f = Act3Content.MansionFloor;
            // three clock cases, one behind each dial, the works showing through their open backs
            float[] dx = { 12.6f, 15.0f, 17.4f };
            for (int i = 0; i < 3; i++)
            {
                var c = new PropMesh();
                c["wood_dark"].Box(new Vector3(0, 1.1f, 0.25f), new Vector3(1.15f, 2.2f, 0.4f), Quaternion.identity);
                c["wood_dark"].Box(new Vector3(0, 2.3f, 0.25f), new Vector3(1.3f, 0.2f, 0.5f), Quaternion.identity);
                c["brass"].Cylinder(new Vector3(0, 0.6f, 0.04f), Quaternion.Euler(90, 0, 0), 0.02f, 0.12f, 0.12f, 14);
                c["iron"].Tube(new[] { new Vector3(0, 1.4f, 0.02f), new Vector3(0, 0.7f, 0.02f) }, 0.01f, 4, 0.2f);
                DressUtil.Bake(w, "a3_tower", c, new Vector3(dx[i], f, 69.55f), Yaw(180), new Vector3(1.15f, 2.2f, 0.4f), 1.1f);
            }
            // carved over each dial: a house (the town), a bell (the call), a rising sun (the morning)
            var cb = w.Kit.B("a3_tower", "brass");
            var t0 = new Vector3(12.6f, f + 2.75f, 69.3f);
            cb.Box(t0, new Vector3(0.3f, 0.2f, 0.02f), Quaternion.identity);
            cb.Box(t0 + new Vector3(-0.08f, 0.15f, 0), new Vector3(0.24f, 0.04f, 0.02f), Quaternion.Euler(0, 0, 35));
            cb.Box(t0 + new Vector3(0.08f, 0.15f, 0), new Vector3(0.24f, 0.04f, 0.02f), Quaternion.Euler(0, 0, -35));
            Props.Bell(0.14f, "brass").BakeInto(w.Kit, "a3_tower", new Vector3(15.0f, f + 2.62f, 69.3f), Yaw(0));
            var t2 = new Vector3(17.4f, f + 2.7f, 69.3f);
            cb.Disc(t2, Quaternion.Euler(-90, 0, 0), 0.14f, 14);
            for (int k = 0; k < 5; k++)
                cb.Box(t2 + Quaternion.Euler(0, 0, -60f + k * 30f) * new Vector3(0, 0.24f, 0), new Vector3(0.025f, 0.12f, 0.02f), Quaternion.Euler(0, 0, -60f + k * 30f));
            cb.Box(t2 + new Vector3(0, -0.02f, 0), new Vector3(0.42f, 0.03f, 0.02f), Quaternion.identity);
            // great gears overhead, and the pendulum that no longer swings
            for (int i = 0; i < 5; i++)
            {
                var gc = new Vector3(rng.Range(11f, 19f), f + rng.Range(3.8f, 5.4f), rng.Range(63.5f, 68.5f));
                float gr = rng.Range(0.4f, 1.0f);
                var rot = Quaternion.Euler(rng.Chance(0.5f) ? 90f : 0f, rng.Range(0, 90), 0);
                w.Kit.B("a3_tower", "brass").Cylinder(gc, rot, 0.12f, gr, gr, 22);
                for (int k = 0; k < 16; k++)
                {
                    var d = rot * (Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward);
                    w.Kit.B("a3_tower", "brass").Box(gc + rot * Vector3.up * 0.06f + d * (gr + 0.06f), new Vector3(0.1f, 0.12f, 0.14f), Quaternion.LookRotation(d, rot * Vector3.up));
                }
                w.Kit.B("a3_tower", "iron").Cylinder(gc - rot * Vector3.up * 0.3f, rot, 0.7f, 0.06f, 0.06f, 8);
            }
            w.Kit.B("a3_tower", "iron").Tube(new[] { new Vector3(15f, f + 5.9f, 67.6f), new Vector3(15f, f + 3.2f, 67.6f) }, 0.03f, 6, 0.3f);
            w.Kit.B("a3_tower", "brass").Cylinder(new Vector3(15f, f + 3.0f, 67.6f), Quaternion.Euler(90, 0, 0), 0.08f, 0.4f, 0.4f, 18);
            // the bell rope comes down through the ceiling
            w.Kit.B("a3_tower", "rope", 0.3f).Rope(new Vector3(10.8f, f + 6f, 63.2f), new Vector3(10.8f, f + 0.9f, 63.2f), 0f, 0.02f, 2);
            Props.Rubble(rng, 10, 0.7f, "stone").BakeInto(w.Kit, "a3_tower", new Vector3(19.0f, f, 63.4f), Yaw(0));
            DressUtil.Lantern(w, "tower_lamp", new Vector3(15f, f + 2.9f, 64.2f), true, 380f, 9f, false, true, 0.6f);
            // outside: the shaft of the tower over the square, three faces near the top, all stopped at 11:40
            float top = f + r.CeilH + 0.25f;
            w.Kit.Box("a3_tower_out", "stone", new Vector3(15f, (top + 20f) * 0.5f, 66f), new Vector3(10.4f, 20f - top, 8.4f), Quaternion.identity, false, 63 & ~8, 2f);
            foreach (var (pos, rot) in new[] { (new Vector3(15f, 16.5f, 61.75f), Yaw(180)), (new Vector3(9.75f, 16.5f, 66f), Yaw(-90)), (new Vector3(20.25f, 16.5f, 66f), Yaw(90)) })
                Clock(w, "a3_tower_out", pos, rot, 11, 40, 6f);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 10.4f : 19.6f, z = i < 2 ? 62.4f : 69.6f;
                w.Kit.Box("a3_tower_out", "stone", new Vector3(x, 22f, z), new Vector3(0.8f, 4f, 0.8f));
            }
            w.Kit.Box("a3_tower_out", "roof", new Vector3(15f, 24.3f, 66f), new Vector3(11f, 0.6f, 9f));
            Props.Bell(1.0f, "brass").BakeInto(w.Kit, "a3_tower_out", new Vector3(15f, 23.4f, 66f), Yaw(0));
        }
    }
}
