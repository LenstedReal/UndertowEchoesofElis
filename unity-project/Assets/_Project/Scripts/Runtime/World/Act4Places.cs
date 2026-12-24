using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Act IV (2.0) places that 1.0 did not have: the forecourt with the guardian whose trident fell through the doors,
    /// Dad's carving in the Burnt Hall, the mirror chain, Elis's lost boot, Hester's alcove, the Tide Stair and its
    /// cistern, the round sea door and the Threshold with the fog gate. Called from Act4Dressing.Dress; every model has
    /// a code fallback, so a missing file never leaves a hole.
    /// </summary>
    public static class Act4Places
    {
        static Quaternion Yaw(float d) => Quaternion.Euler(0, d, 0);

        public static void Build(World w, GameState state)
        {
            var rng = new Rng(4471);
            if (w.Act.Room("a4_court") != null) Forecourt(w, rng);
            if (w.Act.Room("a4_hall") != null) DadWall(w, rng);
            if (w.Act.Room("a4_cross") != null) MirrorChain(w);
            if (w.Act.Room("a4_gal") != null) Boot(w);
            if (w.Act.Room("a4_shrine") != null) Shrine(w, rng);
            if (w.Act.Room("a4_altar") != null) Clip(w);
            if (w.Act.Room("a4_tide1") != null) { TideSeal(w, state); TideStair(w, rng); }
            if (w.Act.Room("a4_seadoor") != null) SeaDoor(w, state);
            if (w.Act.Room("a4_gate") != null) Threshold(w, rng);
        }

        static Vector3 At(World w, string room, float x, float z, float up = 0f)
        {
            var r = w.Act.Room(room);
            return new Vector3(x, (r != null ? r.FloorAt(x, z) : 0f) + up, z);
        }

        // ------------------------------------------------------------------ the forecourt: the statue and the trident
        static void Forecourt(World w, Rng rng)
        {
            var sp = Act4Content.StatuePos;
            // the plinth, and the guardian on it with an empty hand (the spear child of the model is hidden)
            w.Kit.Box("a4_court", "temple", new Vector3(sp.X, Act4Content.StatuePlinth * 0.5f, sp.Z), new Vector3(4.2f, Act4Content.StatuePlinth, 4.2f), true);
            w.Kit.Box("a4_court", "algae", new Vector3(sp.X, Act4Content.StatuePlinth + 0.01f, sp.Z), new Vector3(3.6f, 0.02f, 3.6f));
            var statue = Act4Kit.ModelHeight("tapinak_heykeli_3d", w.Root, new Vector3(sp.X, Act4Content.StatuePlinth, sp.Z), Yaw(-125f), 7.5f, "mizrak");
            if (statue == null)
            {
                var pm = new PropMesh();
                pm["temple"].Cylinder(Vector3.zero, Quaternion.identity, 4.6f, 0.9f, 0.6f, 12);
                pm["temple"].Lathe(new Vector3(0, 4.6f, 0), Quaternion.identity, new[] { new Vector2(0.001f, 0f), new Vector2(0.55f, 0.3f), new Vector2(0.5f, 1.1f), new Vector2(0.001f, 1.4f) }, 12);
                pm["temple"].Tube(new[] { new Vector3(0.6f, 3.9f, 0), new Vector3(1.5f, 3.2f, -0.6f), new Vector3(1.9f, 2.6f, -1.2f) }, 0.18f, 6);
                pm.BakeInto(w.Kit, "a4_court", new Vector3(sp.X, Act4Content.StatuePlinth, sp.Z), Yaw(-125f));
            }
            w.Kit.Collider(new Vector3(sp.X, Act4Content.StatuePlinth + 3f, sp.Z), new Vector3(2.2f, 6f, 2.2f));
            // the trident: from the statue's empty hand down across the court, its prongs through the temple doors
            var butt = new Vector3(sp.X - 1.6f, 0.2f, sp.Z + 1.2f);
            var tip = new Vector3(9.6f, 0.55f, 0.6f);
            var dir = (tip - butt).normalized;
            var side = Vector3.Cross(Vector3.up, dir).normalized;
            var tri = new PropMesh();
            tri["darkmetal"].Tube(new[] { butt, Vector3.Lerp(butt, tip, 0.5f) + Vector3.up * 0.05f, tip - dir * 1.4f }, 0.13f, 8, 0.5f);
            var fork = tip - dir * 1.4f;
            tri["darkmetal"].Box(fork, new Vector3(1.6f, 0.18f, 0.22f), Quaternion.LookRotation(side));
            foreach (float s in new[] { -0.7f, 0f, 0.7f })
            {
                var b0 = fork + side * s;
                tri["darkmetal"].Tube(new[] { b0, b0 + dir * 0.9f, b0 + dir * 1.6f + side * s * 0.15f }, 0.07f, 6);
                tri["darkmetal"].Cylinder(b0 + dir * 1.6f + side * s * 0.15f, Quaternion.FromToRotation(Vector3.up, dir), 0.38f, 0.11f, 0.005f, 6);
            }
            tri["algae"].Tube(new[] { butt + Vector3.up * 0.1f, butt + dir * 2f + Vector3.up * 0.16f }, 0.15f, 6);
            tri.BakeInto(w.Kit, "a4_court", Vector3.zero, Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                var p = Vector3.Lerp(butt, tip, 0.15f + i * 0.22f);
                w.Kit.Collider(p, new Vector3(0.35f, 0.5f, 0.35f));
            }
            // where the spear struck: cracked flags, a broken door leaf lying flat
            for (int i = 0; i < 9; i++)
                w.Kit.Box("a4_court", "black", new Vector3(tip.x + rng.Range(-2.6f, 2.6f), 0.006f, rng.Range(-3.6f, -0.4f)), new Vector3(rng.Range(0.6f, 1.8f), 0.003f, 0.03f), Yaw(rng.Range(0, 180)));
            w.Kit.Box("a4_court", "temple", new Vector3(5.2f, 0.12f, -1.8f), new Vector3(2.1f, 0.24f, 3.4f), Quaternion.Euler(0, 24, 3), true);
            Props.Rubble(rng, 10, 1.4f, "temple").BakeInto(w.Kit, "a4_court", new Vector3(12.6f, 0f, -1.6f), Yaw(30));
            // big diver's boot prints going in ahead of Elis (Callum), from the fog to the doors
            var prints = w.Kit.B("a4_court", "footprint", 1f);
            for (int i = 0; i < 26; i++)
            {
                float z = -32f + i * 1.15f;
                if (z > -0.6f) break;
                float x = 8.6f + Mathf.Sin(i * 0.4f) * 0.5f + (i % 2 == 0 ? -0.18f : 0.18f);
                prints.Box(new Vector3(x, 0.004f, z), new Vector3(0.16f, 0.004f, 0.34f), Yaw(Mathf.Sin(i * 0.4f) * 8f));
            }
            // the court: drowned standing stones, kelp, a line of fog lamps nobody lit
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3(rng.Chance(0.5f) ? rng.Range(-3f, 2f) : rng.Range(15f, 23f), 0f, rng.Range(-31f, -12f));
                if (!DressUtil.Clear(w, p, 0.9f)) continue;
                float h = rng.Range(1.2f, 3.4f);
                w.Kit.Box("a4_court", "temple", p + Vector3.up * (h * 0.5f), new Vector3(0.8f, h, 0.6f), Quaternion.Euler(rng.Range(-8, 8), rng.Range(0, 180), rng.Range(-8, 8)), true);
                w.Kit.B("a4_court", "algae").Cylinder(p, Quaternion.identity, rng.Range(0.4f, 1.2f), 0.5f, 0.46f, 10, false);
            }
            for (float z = -28f; z < -2f; z += 6.5f)
            {
                DressUtil.Lantern(w, "court_lamp_w" + z, new Vector3(6.2f, 1.9f, z), false, 0, 0, false, false, 0.6f);
                DressUtil.Lantern(w, "court_lamp_e" + z, new Vector3(12.0f, 1.9f, z + 3f), false, 0, 0, false, false, 0.6f);
            }
        }

        // ------------------------------------------------------------------ Dad was here (2004)
        static void DadWall(World w, Rng rng)
        {
            float x = 11.96f;
            var ink = w.Kit.B("a4_hall", "ink_carve", 0.5f);
            // a tally of days scratched into the stone, five by five, and a small sun drawn the way Elis draws it
            for (int g = 0; g < 7; g++)
            {
                for (int k = 0; k < 4; k++)
                    ink.Box(new Vector3(x, 0.9f, 17.6f + g * 0.34f + k * 0.055f), new Vector3(0.004f, 0.24f, 0.018f));
                ink.Box(new Vector3(x, 0.9f, 17.6f + g * 0.34f + 0.08f), new Vector3(0.004f, 0.3f, 0.018f), Quaternion.Euler(52f, 0, 0));
            }
            ink.Box(new Vector3(x, 1.5f, 19f), new Vector3(0.004f, 0.02f, 1.3f));
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                ink.Box(new Vector3(x, 1.95f + Mathf.Sin(a) * 0.16f, 20.1f + Mathf.Cos(a) * 0.16f), new Vector3(0.004f, 0.02f, 0.09f), Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0));
            }
            // his things: a rusted diving knife and a waterproof torch, dead
            w.Kit.Box("a4_hall", "darkmetal", new Vector3(11.4f, 0.02f, 18.4f), new Vector3(0.05f, 0.03f, 0.3f), Yaw(20));
            var torch = new PropMesh();
            torch["darkmetal"].Cylinder(Vector3.zero, Quaternion.Euler(90, 0, 0), 0.26f, 0.04f, 0.05f, 10);
            torch["glass"].Disc(new Vector3(0, 0, 0.26f), Quaternion.Euler(90, 0, 0), 0.05f, 10);
            torch.BakeInto(w.Kit, "a4_hall", new Vector3(11.2f, 0.05f, 20.6f), Yaw(-70));
        }

        // ------------------------------------------------------------------ the chain that swings the mirrors back
        static void MirrorChain(World w)
        {
            var r = w.Act.Room("a4_cross");
            var p = new Vector3(14.2f, 0f, 27.0f);
            var chain = new PropMesh();
            float top = r.CeilH;
            for (float y = 0.6f; y < top; y += 0.11f)
                chain["iron"].Cylinder(new Vector3(0, y, 0), Quaternion.Euler(0, (y * 90f) % 180f, 90f), 0.03f, 0.035f, 0.035f, 6);
            chain["brass"].Lathe(new Vector3(0, 0.45f, 0), Quaternion.identity, new[] { new Vector2(0.001f, 0f), new Vector2(0.08f, 0.04f), new Vector2(0.09f, 0.14f), new Vector2(0.001f, 0.18f) }, 8);
            chain.BakeInto(w.Kit, "a4_cross", p, Quaternion.identity);
            // a pulley above, with rods running out to the four alcoves
            w.Kit.Box("a4_cross", "darkmetal", new Vector3(p.x, top - 0.3f, p.z), new Vector3(0.4f, 0.4f, 0.4f));
            foreach (var m in Act4Content.MirrorPos)
                w.Kit.B("a4_cross", "iron").Tube(new[] { new Vector3(p.x, top - 0.3f, p.z), new Vector3((p.x + m.X) * 0.5f, top - 0.5f, (p.z + m.Z) * 0.5f), new Vector3(m.X, 4.6f, m.Z) }, 0.02f, 4);
        }

        // ------------------------------------------------------------------ Elis's right boot (lost on Mum's boat)
        static void Boot(World w)
        {
            var p = At(w, "a4_gal", 5.2f, 74.6f);
            // the boot model itself comes with the item (ModelLib.FreeProps "welly"): only a code boot when the file is missing
            if (ModelLib.Load("lastik_cizme") == null)
            {
                var pm = new PropMesh();
                pm["cloth_red"].Cylinder(Vector3.zero, Quaternion.identity, 0.3f, 0.06f, 0.055f, 10);
                pm["cloth_red"].Box(new Vector3(0, 0.035f, 0.07f), new Vector3(0.1f, 0.07f, 0.2f));
                pm.BakeInto(w.Kit, "a4_gal", p, Quaternion.Euler(0, 140f, 82f));
            }
            // the music-box key-tag tied to it, and a ring of shells someone laid around it with care
            var ring = new PropMesh();
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                ring["bone"].Lathe(new Vector3(Mathf.Cos(a) * 0.42f, 0f, Mathf.Sin(a) * 0.42f), Quaternion.Euler(-90, i * 31f, 0), new[] { new Vector2(0.001f, 0f), new Vector2(0.04f, 0.025f), new Vector2(0.012f, 0.07f), new Vector2(0.001f, 0.08f) }, 6);
            }
            ring.BakeInto(w.Kit, "a4_gal", p, Quaternion.identity);
        }

        // ------------------------------------------------------------------ Hester's alcove
        static void Shrine(World w, Rng rng)
        {
            var r = w.Act.Room("a4_shrine");
            float f = r.Floor;
            var c = new Vector3(Act4Content.ShrinePos.X, f, Act4Content.ShrinePos.Z);
            // a low stone bed, a child's shoes side by side, a ribbon gone grey, a carved name over it
            w.Kit.Box("a4_shrine", "temple", c + new Vector3(0.2f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 2.0f), true);
            w.Kit.Box("a4_shrine", "cloth", c + new Vector3(0.2f, 0.52f, 0f), new Vector3(0.7f, 0.04f, 1.7f));
            foreach (float dz in new[] { -0.09f, 0.09f })
                w.Kit.Box("a4_shrine", "black", c + new Vector3(-0.55f, 0.04f, dz), new Vector3(0.16f, 0.08f, 0.07f));
            w.Kit.B("a4_shrine", "cloth_red").Tube(new[] { c + new Vector3(0.4f, 0.56f, -0.5f), c + new Vector3(0.1f, 0.56f, -0.2f), c + new Vector3(0.3f, 0.56f, 0.2f) }, 0.012f, 4);
            var name = w.Kit.B("a4_shrine", "ink_carve", 0.5f);
            for (int i = 0; i < 12; i++)
                name.Box(new Vector3(r.Rect.MaxX - 0.03f, f + 1.55f, c.z - 0.66f + i * 0.12f), new Vector3(0.004f, 0.14f, 0.05f), Quaternion.Euler(i % 3 * 12f, 0, 0));
            Props.Candles(rng, 7).BakeInto(w.Kit, "a4_shrine", c + new Vector3(-0.5f, 0f, 0.9f), Yaw(0));
            Props.Candles(rng, 5).BakeInto(w.Kit, "a4_shrine", c + new Vector3(-0.5f, 0f, -0.9f), Yaw(0));
            LightKit.Point("shrine_candles", w.Root, c + new Vector3(-0.4f, 0.5f, 0f), LightKit.Lantern, 180f, 5f, false, false, 0.5f, 0.1f);
        }

        // ------------------------------------------------------------------ a news cutting in a bottle (2022)
        static void Clip(World w)
        {
            var p = At(w, "a4_altar", 2.2f, 92.2f);
            // the bottle model comes with the item (ModelLib.FreeProps "clipbottle"): only a code bottle when the file is missing
            if (ModelLib.Load("sise_kupur") == null)
            {
                var pm = new PropMesh();
                pm["glass"].Cylinder(Vector3.zero, Quaternion.Euler(90, 0, 0), 0.26f, 0.05f, 0.05f, 10);
                pm["paper"].Cylinder(new Vector3(0, 0, 0.03f), Quaternion.Euler(90, 0, 0), 0.18f, 0.03f, 0.03f, 8);
                pm.BakeInto(w.Kit, "a4_altar", p + Vector3.up * 0.05f, Yaw(60));
            }
        }

        // ------------------------------------------------------------------ the stone that seals the Tide Stair (sinks when the altar wakes)
        static void TideSeal(World w, GameState state)
        {
            if (state.Has("a4_altar")) return;
            var r = w.Act.Room("a4_altar");
            float f = r != null ? r.Floor : -1.6f;
            var slab = new PropMesh();
            slab["temple"].Box(new Vector3(0f, 1.7f, 0f), new Vector3(0.7f, 3.4f, 3.3f));
            var ink = slab["ink_carve"];
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                ink.Box(new Vector3(-0.36f, 1.8f + Mathf.Sin(a) * 0.5f, Mathf.Cos(a) * 0.5f), new Vector3(0.01f, 0.06f, 0.3f), Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0));
            }
            var go = slab.Spawn("tide_seal", w.Root, new Vector3(20f, f, 100f), Quaternion.identity);
            w.On("a4_altar", rt => rt.StartCoroutine(Sink(go.transform)));
        }

        static System.Collections.IEnumerator Sink(Transform t)
        {
            if (t == null) yield break;
            yield return new WaitForSeconds(4f);
            Game.Audio.PlayAt("sfx_debris_fall", t.position + Vector3.up * 1.5f, Bus.Effects, 1f, 0.7f, 3f, 40f);
            var a = t.position;
            for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / 3.5f)
            {
                t.position = a + Vector3.down * (Mathf.SmoothStep(0f, 1f, k) * 3.5f);
                yield return null;
            }
            if (t != null) t.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the way up: the Tide Stair and the cistern
        static void TideStair(World w, Rng rng)
        {
            var t1 = w.Act.Room("a4_tide1");
            for (float x = 22f; x < 37f; x += 4f)
                DressUtil.Lantern(w, "tide_lamp_" + x, new Vector3(x, t1.FloorAt(x, 100f) + 2.6f, t1.Rect.Z + 0.25f), false, 0, 0, false, false, 0.5f);
            // a child's hand-prints in green on the stair walls, all going up
            var hands = w.Kit.B("a4_tide1", "algae", 1f);
            for (int i = 0; i < 9; i++)
            {
                float x = 21.5f + i * 1.8f;
                float y = t1.FloorAt(x, 100f) + rng.Range(0.7f, 1.1f);
                hands.Disc(new Vector3(x, y, t1.Rect.MaxZ - 0.02f), Quaternion.Euler(-90f, 0, 0), 0.07f, 7);
            }
            var t2 = w.Act.Room("a4_tide2");
            if (t2 != null)
            {
                // the cistern: drowned pillars, a rope across, the water pouring in from a crack above
                for (int i = 0; i < 4; i++)
                {
                    var p = new Vector3(i % 2 == 0 ? 39.4f : 44.6f, t2.Floor, 97f + (i / 2) * 6f);
                    Props.Column(t2.CeilH, 0.34f, "temple", false).BakeInto(w.Kit, "a4_tide2", p, Yaw(rng.Range(0, 90)));
                    w.Kit.Collider(p + Vector3.up * (t2.CeilH * 0.5f), new Vector3(0.6f, t2.CeilH, 0.6f));
                    w.Kit.B("a4_tide2", "algae").Cylinder(p, Quaternion.identity, 0.6f, 0.4f, 0.38f, 10, false);
                }
                w.Kit.B("a4_tide2", "cloth").Tube(new[] { new Vector3(38.2f, t2.Floor + 1.0f, 100f), new Vector3(42f, t2.Floor + 0.8f, 101f), new Vector3(45.8f, t2.Floor + 1.0f, 102f) }, 0.025f, 5);
                var pour = new PropMesh();
                pour["water"].Cylinder(Vector3.zero, Quaternion.identity, t2.CeilH, 0.12f, 0.3f, 10, false);
                pour.Spawn("cistern_pour", w.Root, new Vector3(45.2f, t2.Floor, 104.6f), Quaternion.identity, false);
                LightKit.Point("cistern_glow", w.Root, new Vector3(42f, t2.Floor + 0.4f, 100f), LightKit.Sea, 500f, 9f, false, false, 0.6f, 0.4f);
            }
            var t3 = w.Act.Room("a4_tide3");
            if (t3 != null)
                for (float z = 109f; z < 123f; z += 4.5f)
                    DressUtil.Lantern(w, "tide3_lamp_" + z, new Vector3(t3.Rect.X + 0.25f, t3.FloorAt(42f, z) + 2.4f, z), false, 0, 0, false, false, 0.5f);
        }

        // ------------------------------------------------------------------ the round sea door
        static void SeaDoor(World w, GameState state)
        {
            var r = w.Act.Room("a4_seadoor");
            var hinge = new Vector3(40.6f, r.Floor, 127.75f);
            var holder = new GameObject("sea_door").transform;
            holder.SetParent(w.Root, false);
            holder.position = hinge;
            var pm = new PropMesh();
            pm["temple"].Cylinder(new Vector3(1.4f, 1.4f, 0f), Quaternion.Euler(90, 0, 0), 0.34f, 1.4f, 1.4f, 24);
            pm["bone"].Cylinder(new Vector3(1.4f, 1.4f, -0.02f), Quaternion.Euler(90, 0, 0), 0.38f, 0.5f, 0.5f, 16);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                pm["ink_carve"].Box(new Vector3(1.4f + Mathf.Cos(a) * 0.95f, 1.4f + Mathf.Sin(a) * 0.95f, -0.04f), new Vector3(0.4f, 0.05f, 0.02f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg));
            }
            pm.Spawn("door", holder, Vector3.zero, Quaternion.identity);
            if (state.Has("a4_door")) holder.rotation = Yaw(-100f);
            w.On("a4_door", rt => SwingOpen(rt, holder));
            // the light of the Threshold leaking round its rim
            LightKit.Point("seadoor_leak", w.Root, new Vector3(42f, r.Floor + 1.4f, 127.2f), new Color(1f, 0.92f, 0.78f), 300f, 5f, false, false, 0.6f, 0.4f);
        }

        static void SwingOpen(ActRuntime rt, Transform door)
        {
            if (door == null || rt == null) return;
            rt.StartCoroutine(Swing(door));
        }

        static System.Collections.IEnumerator Swing(Transform door)
        {
            Game.Audio.PlayAt("sfx_hatch_open", door.position + Vector3.up, Bus.Effects, 1f);
            var a = door.rotation;
            var b = Yaw(-100f);
            for (float t = 0f; t < 2.4f && door != null; t += Time.deltaTime)
            {
                door.rotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t / 2.4f));
                yield return null;
            }
        }

        // ------------------------------------------------------------------ the Threshold: the fog gate and the light
        static void Threshold(World w, Rng rng)
        {
            var r = w.Act.Room("a4_gate");
            float f = r.Floor;
            // The visible portal is placed at the choice item, 60 cm before GatePos.
            // Keep the gameplay anchor independent from the light aperture.
            var g = new Vector3(Act4Content.GatePos.X, f, Act4Content.GatePos.Z);
            var gate = w.Act.Item("a4_choice_mimic");
            var frame = gate == null ? g : new Vector3(gate.Pos.X, f, gate.Pos.Z);
            float depth = r.Rect.MaxZ - frame.z;
            foreach (float side in new[] { -1f, 1f })
                w.Kit.Box("a4_gate", "temple", frame + new Vector3(side * 1.56f, 1.85f, depth * 0.5f),
                    new Vector3(0.52f, 3.7f, depth + 0.04f));
            w.Kit.Box("a4_gate", "temple", frame + new Vector3(0, 3.78f, depth * 0.5f),
                new Vector3(3.64f, 0.2f, depth + 0.04f));
            // a causeway of flat stones to the gate, the sea grey on both sides
            for (int i = 0; i < 9; i++)
                w.Kit.Box("a4_gate", "temple", new Vector3(42f + rng.Range(-0.3f, 0.3f), f + 0.03f, 130f + i * 1.9f), new Vector3(rng.Range(1.6f, 2.2f), 0.06f, 1.4f), Yaw(rng.Range(-8, 8)));
            // the light beyond: warm, low, like a kitchen window seen from a beach
            LightKit.Spot("gate_light", w.Root, g + new Vector3(0, 3.4f, 3.2f), Quaternion.LookRotation(new Vector3(0, -0.35f, -1f)), new Color(1f, 0.88f, 0.7f), 9000f, 24f, 70f, true, true, 1.6f);
            LightKit.Point("gate_glow", w.Root, g + new Vector3(0, 1.6f, 0.6f), new Color(1f, 0.9f, 0.74f), 2400f, 10f, false, false, 1.4f, 0.8f);
            var glow = new PropMesh();
            glow["glow_warm"].Box(new Vector3(0, 1.85f, 0.26f), new Vector3(2.64f, 3.72f, 0.02f), Quaternion.identity, 63);
            glow.Spawn("gate_veil", w.Root, frame, Quaternion.identity, false);
            w.LightZones.Add(new LightZone { Pos = g + Vector3.up, Radius = 5f, Safe = true });
            // the children's things left on the causeway by the ones who went through
            string[] mats = { "cloth_red", "cloth_blue", "cloth", "bone" };
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector3(rng.Range(36f, 48f), f + 0.03f, rng.Range(131f, 145f));
                if (Mathf.Abs(p.x - 42f) < 1.4f || !DressUtil.Clear(w, p, 0.4f)) continue;
                w.Kit.Box("a4_gate", mats[i % mats.Length], p, new Vector3(rng.Range(0.12f, 0.3f), 0.05f, rng.Range(0.1f, 0.25f)), Yaw(rng.Range(0, 180)));
            }
            // drowned posts along the edge, fog lamps on two of them
            for (int i = 0; i < 8; i++)
            {
                float x = i % 2 == 0 ? 31.2f : 52.8f;
                float z = 131f + (i / 2) * 4.6f;
                w.Kit.Box("a4_gate", "darkmetal", new Vector3(x, f + 0.9f, z), new Vector3(0.22f, 1.8f, 0.22f), true);
                if (i == 2 || i == 5) DressUtil.Lantern(w, "gate_lamp_" + i, new Vector3(x, f + 1.9f, z), false, 0, 0, false, false, 0.7f);
            }
        }
    }
}
