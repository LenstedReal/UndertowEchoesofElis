using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Act III, the second half: Lord Ashcombe's house, the garden where Tamsin waits, the cliff path lit by Dad's
    /// lanterns, Saint Piran's chapel (Daniel's last camp), the well where Callum calls, the sea stairs; the characters.
    /// </summary>
    public sealed partial class Act3Dressing
    {
        static float MF => Act3Content.MansionFloor;
        static float CF => Act3Content.ChapelFloor;
        static readonly Vector3 TamsinGarden = new Vector3(50.5f, Act3Content.MansionFloor, 71.2f);

        // ------------------------------------------------------------------ Lord Ashcombe's house, outside
        void MansionOutside(World w)
        {
            // columns and a pediment over the gate on the square
            foreach (float z in new[] { 51.7f, 55.3f })
                Props.Column(4.2f, 0.24f, "stone").BakeInto(w.Kit, "mansion_out", new Vector3(28.35f, 0f, z), Yaw(0));
            w.Kit.Box("mansion_out", "stone", new Vector3(28.6f, 4.35f, 53.5f), new Vector3(1.3f, 0.3f, 4.6f));
            var ped = w.Kit.B("mansion_out", "stone", 2f);
            ped.Tri(new Vector3(28.0f, 4.5f, 51.2f), new Vector3(28.0f, 4.5f, 55.8f), new Vector3(28.0f, 5.9f, 53.5f));
            ped.Tri(new Vector3(28.0f, 4.5f, 55.8f), new Vector3(28.0f, 4.5f, 51.2f), new Vector3(28.0f, 5.9f, 53.5f));
            // the Ashcombe crest: a gold anchor in a wreath, polished while the town drowned
            w.Kit.B("mansion_out", "brass").Disc(new Vector3(27.97f, 5.05f, 53.5f), Quaternion.Euler(0, 0, 90), 0.42f, 16);
            w.Kit.B("mansion_out", "brass").Disc(new Vector3(27.97f, 5.05f, 53.5f), Quaternion.Euler(0, 0, -90), 0.42f, 16);
            // the step up to the door
            w.Kit.Box("mansion_out", "stone", new Vector3(29.4f, 0.15f, 53.5f), new Vector3(1.2f, 0.3f, 2.8f), true);
            // two lamps at the gate, lit: the only house in Saltmere that never ran short of oil
            foreach (float z in new[] { 51.4f, 55.6f })
                WallLamp(w, "gate_lamp_" + z, new Vector3(28.05f, 0f, z), -90f, true, 300f, 8f);
        }

        // ------------------------------------------------------------------ the hall
        void MansionHall(World w)
        {
            var r = w.Act.Room("a3_mhall");
            var rng = _rng;
            float f = MF;
            // the chandelier, its candles lit by nobody
            var ch = new PropMesh();
            ch["brass"].Cylinder(Vector3.zero, Quaternion.identity, 0.06f, 0.8f, 0.8f, 18, false);
            ch["brass"].Cylinder(new Vector3(0, 0.5f, 0), Quaternion.identity, 0.05f, 0.5f, 0.5f, 16, false);
            ch["iron"].Tube(new[] { Vector3.zero, new Vector3(0, 1.9f, 0) }, 0.02f, 4, 0.3f);
            for (int i = 0; i < 10; i++)
            {
                var d = Yaw(i * 36f) * Vector3.forward;
                ch["candle"].Cylinder(d * 0.8f + Vector3.up * 0.03f, Quaternion.identity, 0.12f, 0.02f, 0.02f, 6);
            }
            var chPos = new Vector3(36f, f + r.CeilH - 1.9f, 56f);
            ch.BakeInto(w.Kit, "a3_mhall", chPos, Yaw(0));
            Flame(w, "hall_chandelier", chPos + Vector3.up * 0.2f, 700f, 14f, false, 0.08f);
            // the grand stair along the south wall, up to a landing where His Lordship still stands
            for (int i = 0; i < 10; i++)
                // each step a block from the floor to its tread: 0.32 m rises (the old blocks rose 0.48 m a step, too high to climb)
                w.Kit.Box("a3_mhall", "stone", new Vector3(32.4f + i * 0.4f, f + 0.16f * (i + 1), 49.2f), new Vector3(0.4f, 0.32f * (i + 1), 2.2f), Quaternion.identity, true);
            w.Kit.Box("a3_mhall", "stone", new Vector3(37.9f, f + 1.6f, 49.2f), new Vector3(3.0f, 3.2f, 2.2f), true);
            w.Kit.Box("a3_mhall", "wood_dark", new Vector3(34.4f, f + 2.4f, 50.33f), new Vector3(4.4f, 0.08f, 0.08f), Quaternion.Euler(0, 0, 38));
            for (int i = 0; i < 8; i++)
                w.Kit.Box("a3_mhall", "wood_dark", new Vector3(32.8f + i * 0.5f, f + 0.9f + i * 0.4f, 50.33f), new Vector3(0.04f, 0.9f, 0.04f), Quaternion.identity);
            // the family portraits, the faces scraped off the canvas. (The east wall between the study and bedchamber
            // doors, z 53..59, is kept bare: WorldFlags hangs His Lordship's sequined Union painting there.)
            foreach (var (pos, yaw) in new[] { (new Vector3(30.03f, f + 1.8f, 50.6f), 90f), (new Vector3(33.0f, f + 1.8f, 63.97f), 180f) })
            {
                var pf = Props.Framed("portrait", 0.9f, 1.2f, "brass", 0.05f);
                pf["black"].Box(new Vector3(0, 0.82f, 0.058f), new Vector3(0.36f, 0.42f, 0.004f), Quaternion.Euler(0, 0, rng.Range(-12, 12)));
                pf.BakeInto(w.Kit, "a3_mhall", pos, Yaw(yaw));
            }
            // a long-case clock: midnight, as His Lordship ordered every clock in the town to say
            var lc = new PropMesh();
            lc["wood_dark"].Box(new Vector3(0, 1.1f, 0), new Vector3(0.6f, 2.2f, 0.4f), Quaternion.identity);
            DressUtil.Bake(w, "a3_mhall", lc, new Vector3(39.6f, f, 63.6f), Yaw(180), new Vector3(0.6f, 2.2f, 0.4f));
            Clock(w, "a3_mhall", new Vector3(39.6f, f + 1.85f, 63.38f), Yaw(180), 12, 0);
            // the cold hearth on the west wall, between the front door and His Lordship's portrait
            var hearth = new PropMesh();
            hearth["stone"].Box(new Vector3(0, 0.75f, 0), new Vector3(2.0f, 1.5f, 0.6f), Quaternion.identity, 63 & ~16);
            hearth["black"].Box(new Vector3(0, 0.5f, 0.29f), new Vector3(1.2f, 0.9f, 0.02f), Quaternion.identity);
            DressUtil.Bake(w, "a3_mhall", hearth, new Vector3(30.35f, f, 57.4f), Yaw(90), new Vector3(2.0f, 1.5f, 0.6f));
            DressUtil.Rug(w, r, new Vector3(36f, f, 56.5f), 4f, 9f, "cloth_red", 0f);
            foreach (var p in new[] { new Vector3(31.0f, f, 62.6f), new Vector3(33.2f, f, 62.6f) }) Chair(w, "a3_mhall", p, 180f);
        }

        // ------------------------------------------------------------------ the study (the covenant)
        void Study(World w)
        {
            var r = w.Act.Room("a3_study");
            var rng = _rng;
            float f = MF;
            Furn(w, "a3_study", "kaptan_masasi", Props.Table(1.6f, 0.85f, 0.93f, "wood_dark"), new Vector3(46.4f, f, 51.4f), 180f, new Vector3(1.6f, 0.93f, 0.85f));
            Furn(w, "a3_study", "sandalye", Props.Chair("wood_dark"), new Vector3(46.4f, f, 52.5f), 200f, new Vector3(0.5f, 1.0f, 0.5f));
            ShelfM(w, "a3_study", new Vector3(49.8f, f, 50.0f), -90f, rng);
            ShelfM(w, "a3_study", new Vector3(49.8f, f, 51.4f), -90f, rng);
            ShelfM(w, "a3_study", new Vector3(45.0f, f, 48.2f), 0f, rng);
            CandlesAt(w, "a3_study", "study_candles", new Vector3(45.9f, f + 0.93f, 51.2f), 260f, 7f);
            // the chart of every wreck, each one marked with a child's name and what it carried
            Props.Framed("seachart", 1.8f, 1.1f, "brass").BakeInto(w.Kit, "a3_study", new Vector3(46.4f, f + 1.6f, 55.97f), Yaw(180));
            // what the wrecks paid: a strongbox of coin, a figurehead, bolts of silk
            var box = Props.Chest(true);
            box["brass"].Box(new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.06f, 0.36f), Quaternion.identity);
            DressUtil.Bake(w, "a3_study", box, new Vector3(43.0f, f, 49.0f), Yaw(30), new Vector3(0.7f, 0.45f, 0.45f));
            for (int i = 0; i < 10; i++)
                w.Kit.B("a3_study", "brass").Cylinder(new Vector3(43.6f + rng.Range(-0.3f, 0.4f), f + 0.002f, 49.6f + rng.Range(-0.2f, 0.4f)), Quaternion.Euler(rng.Range(-8f, 8f), 0, 0), 0.006f, 0.022f, 0.022f, 8);
            DressUtil.Rug(w, r, new Vector3(46f, f, 52f), 3.2f, 2.4f, "cloth_red", 0f);
        }

        // ------------------------------------------------------------------ the bedchamber (Tamsin's letter in the sealed chest)
        void Bedchamber(World w)
        {
            var r = w.Act.Room("a3_lordroom");
            var rng = _rng;
            float f = MF;
            // a four-poster bed with its curtains drawn
            var bed = Props.Bunk(2.1f, 1.6f, false);
            bed["velvet"].Box(new Vector3(0, 0.5f, 0), new Vector3(1.6f, 0.06f, 2.1f), Quaternion.identity);
            foreach (var (x, z) in new[] { (-0.78f, -1.0f), (0.78f, -1.0f), (-0.78f, 1.0f), (0.78f, 1.0f) })
                bed["wood_dark"].Box(new Vector3(x, 1.2f, z), new Vector3(0.08f, 2.4f, 0.08f), Quaternion.identity);
            bed["velvet"].Box(new Vector3(0, 2.4f, 0), new Vector3(1.7f, 0.06f, 2.2f), Quaternion.identity);
            bed["velvet"].Box(new Vector3(-0.8f, 1.4f, 0), new Vector3(0.02f, 2.0f, 2.1f), Quaternion.identity);
            DressUtil.Bake(w, "a3_lordroom", bed, new Vector3(43.4f, f, 58.4f), Yaw(0), new Vector3(1.7f, 2.4f, 2.2f));
            ModelLib.PlaceOrBake("dolap", w, "a3_lordroom", Props.Shelf(1.1f, 2.0f, 0.6f, rng, "wood_dark"), new Vector3(49.6f, f, 57.2f), Yaw(-90), new Vector3(1.1f, 2.0f, 0.6f), new Vector3(0.6f, 2.0f, 1.1f));
            // a washstand with a cracked mirror, and the candle by the chest
            Props.Framed("mirror_old", 0.6f, 0.8f, "brass", 0.04f).BakeInto(w.Kit, "a3_lordroom", new Vector3(44.6f, f + 1.4f, 56.03f), Yaw(0));
            DressUtil.Bake(w, "a3_lordroom", Props.Table(0.8f, 0.45f, 0.8f, "wood_dark"), new Vector3(44.6f, f, 56.35f), Yaw(0), new Vector3(0.8f, 0.8f, 0.45f));
            CandlesAt(w, "a3_lordroom", "lordroom_candle", new Vector3(48.6f, f, 61.2f), 200f, 6f);
            DressUtil.Rug(w, r, new Vector3(46f, f, 60f), 2.6f, 2.2f, "cloth_red", 0f);
        }

        // ------------------------------------------------------------------ the gallery of the Given Children
        void Gallery(World w)
        {
            var r = w.Act.Room("a3_gallery");
            var rng = _rng;
            float f = MF;
            // a child's portrait for every generation, a brass plate under each; one empty frame by the register
            for (int i = 0; i < 7; i++)
            {
                float x = 31.0f + i * 1.6f;
                if (Mathf.Abs(x - 36f) < 1.3f) continue;
                Props.Framed("paint_portrait", 0.6f, 0.8f, "brass", 0.04f).BakeInto(w.Kit, "a3_gallery", new Vector3(x, f + 1.5f, 64.03f), Yaw(0));
                w.Kit.Box("a3_gallery", "brass", new Vector3(x, f + 0.95f, 64.04f), new Vector3(0.28f, 0.07f, 0.01f), Quaternion.identity);
            }
            foreach (var (x, mat) in new[] { (32.2f, "paint_portrait"), (34.0f, "paint_portrait"), (38.0f, "paint_portrait"), (39.8f, "black") })
            {
                Props.Framed(mat, 0.6f, 0.8f, "brass", 0.04f).BakeInto(w.Kit, "a3_gallery", new Vector3(x, f + 1.5f, 70.97f), Yaw(180));
                w.Kit.Box("a3_gallery", "brass", new Vector3(x, f + 0.95f, 70.96f), new Vector3(0.28f, 0.07f, 0.01f), Quaternion.identity);
            }
            DressUtil.Rug(w, r, new Vector3(36f, f, 67.5f), 9f, 2.2f, "cloth_red", 0f);
            var bench = new PropMesh();
            bench["velvet"].Box(new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.12f, 0.5f), Quaternion.identity);
            foreach (float e in new[] { -0.7f, 0.7f }) bench["wood_dark"].Box(new Vector3(e, 0.2f, 0), new Vector3(0.08f, 0.4f, 0.45f), Quaternion.identity);
            DressUtil.Bake(w, "a3_gallery", bench, new Vector3(36f, f, 68.0f), Yaw(0), new Vector3(1.6f, 0.5f, 0.5f));
            WallLamp(w, "gallery_lamp", new Vector3(33.2f, f, 70.95f), 180f, true, 320f, 8f);
            // a small yellow raincoat folded on the bench: somebody has been sitting here, waiting
            w.Kit.Box("a3_gallery", "sail_light", new Vector3(36.4f, f + 0.53f, 68.0f), new Vector3(0.35f, 0.05f, 0.3f), Yaw(12f));
            // a tall standing mirror at the far (east) end, glass facing back down the gallery: in it, a girl in a
            // nightgown who is not quite Elis (StoryMoments.MirrorGlimpse). The west end stays clear for the wardrobe
            // hiding place (HideSpotPlan: a3_gallery 'W').
            var mRot = Yaw(-90f);
            var foot = new Vector3(r.Rect.MaxX, f, r.Rect.Z + r.Rect.D * 0.5f);
            float depth = 0.3f;
            var mirror = ModelLib.Place("buyuk_ayna", w.Root, foot, mRot, new Vector3(1.6f, 2.6f, 0f), true);
            if (mirror != null)
            {
                var bc = mirror.GetComponent<BoxCollider>();
                if (bc != null) depth = bc.size.z;
                mirror.transform.position = foot + mRot * Vector3.forward * (depth * 0.5f + 0.03f);
                mirror.name = "Set_buyuk_ayna";
            }
            else
            {
                depth = 0.08f;
                Props.Framed("mirror_old", 1.2f, 2.2f, "brass", 0.06f).BakeInto(w.Kit, "a3_gallery", foot + mRot * Vector3.forward * 0.04f + Vector3.up * 0.2f, mRot);
            }
            GalleryMirror.Mount(w.Root,foot+mRot*Vector3.forward*(depth+.045f),mRot*Vector3.forward);
            StoryMoments.MirrorGlimpse(foot + mRot * Vector3.forward * (depth + 0.03f), -90f, false);
        }

        // ------------------------------------------------------------------ the garden
        void Garden(World w, GameState state)
        {
            var r = w.Act.Room("a3_garden");
            var rng = _rng;
            float f = MF;
            // dead box hedges in squares, a dry fountain, a swing on a dead tree
            foreach (var (c, sx, sz) in new[] { (new Vector3(45.6f, f, 70.0f), 2.4f, 4.0f), (new Vector3(53.0f, f, 74.4f), 4.6f, 1.4f) })
                w.Kit.Box("a3_garden", "hedge", c + Vector3.up * 0.45f, new Vector3(sx, 0.9f, sz), Quaternion.identity, true);
            var fountain = new PropMesh();
            fountain["stone"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(1.2f, 0f), new Vector2(1.25f, 0.45f), new Vector2(1.05f, 0.5f), new Vector2(1.0f, 0.1f) }, 20);
            fountain["stone"].Cylinder(Vector3.zero, Quaternion.identity, 1.4f, 0.15f, 0.12f, 10);
            DressUtil.Bake(w, "a3_garden", fountain, new Vector3(49.0f, f, 67.6f), Yaw(0), new Vector3(2.4f, 0.5f, 2.4f));
            var tree = new PropMesh();
            tree["wood_dark"].Cylinder(Vector3.zero, Quaternion.Euler(0, 0, 4), 3.6f, 0.26f, 0.12f, 9);
            tree["wood_dark"].Cylinder(new Vector3(0.1f, 3.0f, 0), Quaternion.Euler(0, 0, -72), 2.2f, 0.1f, 0.04f, 7);
            tree["wood_dark"].Cylinder(new Vector3(0.1f, 3.2f, 0), Quaternion.Euler(0, 0, 58), 1.6f, 0.08f, 0.03f, 7);
            DressUtil.Bake(w, "a3_garden", tree, new Vector3(53.8f, f, 70.4f), Yaw(0), new Vector3(0.5f, 3.6f, 0.5f));
            w.Kit.B("a3_garden", "rope", 0.3f).Rope(new Vector3(54.7f, f + 3.3f, 70.15f), new Vector3(54.7f, f + 0.6f, 70.15f), 0f, 0.015f, 2);
            w.Kit.B("a3_garden", "rope", 0.3f).Rope(new Vector3(54.7f, f + 3.3f, 70.65f), new Vector3(54.7f, f + 0.6f, 70.65f), 0f, 0.015f, 2);
            var seat = new PropMesh();
            seat["wood"].Box(Vector3.zero, new Vector3(0.22f, 0.04f, 0.6f), Quaternion.identity);
            var sgo = seat.Spawn("swing", w.Root, new Vector3(54.7f, f + 0.6f, 70.4f), Yaw(0));
            var sw = sgo.AddComponent<Sway>(); sw.Amp = 3f; sw.Speed = 0.6f;
            // a row of little stones by the wall: one for every child His Lordship gave
            for (int i = 0; i < 9; i++)
            {
                var st = new PropMesh();
                st["stone"].Box(new Vector3(0, 0.22f, 0), new Vector3(0.36f, 0.44f, 0.08f), Quaternion.identity);
                st["stone"].Cylinder(new Vector3(0, 0.44f, 0), Quaternion.Euler(90, 0, 0), 0.08f, 0.18f, 0.18f, 10);
                st.BakeInto(w.Kit, "a3_garden", new Vector3(43.2f + i * 1.1f, f, 75.3f), Quaternion.Euler(rng.Range(-6f, 6f), 180f + rng.Range(-6f, 6f), 0));
            }
            w.Kit.Collider(new Vector3(47.6f, f + 0.3f, 75.3f), new Vector3(10f, 0.6f, 0.3f));
            // the yellow raincoat, hung on the gate to the cliff path
            w.Kit.Box("a3_garden", "sail_light", new Vector3(55.85f, f + 1.4f, 65.6f), new Vector3(0.05f, 0.7f, 0.42f), Quaternion.identity);
            DressUtil.Lantern(w, "garden_lamp", new Vector3(55.6f, f + 2.3f, 71.2f), true, 300f, 8f, false, false, 1.5f);
        }

        // ------------------------------------------------------------------ the cliff path: Dad's lanterns
        void CliffPath(World w)
        {
            var r = w.Act.Room("a3_cliff");
            // a lantern on a post every few metres, all lit: forty years of keeping them burning
            for (int i = 0; i < 6; i++)
            {
                float x = 57.5f + i * 3.1f;
                foreach (float z in new[] { 66.25f, 70.75f })
                {
                    if ((i + (z > 68f ? 1 : 0)) % 2 == 1) continue;
                    float y = r.FloorAt(x, z);
                    w.Kit.B("a3_cliff", "wood_dark").Cylinder(new Vector3(x, y, z), Quaternion.identity, 1.5f, 0.05f, 0.045f, 7);
                    DressUtil.Lantern(w, "dad_lantern_" + i + "_" + z, new Vector3(x, y + 1.62f, z), true, 240f, 7f, false, false, 1.8f, 0.8f);
                    w.Kit.Collider(new Vector3(x, y + 0.75f, z), new Vector3(0.12f, 1.5f, 0.12f));
                }
            }
            // a tin of matches and a can of oil at the foot of the first post, kept dry under a stone
            var tin = new PropMesh();
            tin["darkmetal"].Box(new Vector3(0, 0.03f, 0), new Vector3(0.12f, 0.06f, 0.08f), Quaternion.identity);
            tin.BakeInto(w.Kit, "a3_cliff", new Vector3(57.7f, r.FloorAt(57.7f, 66.6f), 66.6f), Yaw(20f));
            Props.OilFlask().BakeInto(w.Kit, "a3_cliff", new Vector3(57.4f, r.FloorAt(57.4f, 66.6f), 66.6f), Yaw(-10f));
        }

        // ------------------------------------------------------------------ the headland: rock, the chapel's shell, the dark lighthouse
        void Headland(World w)
        {
            // the rock the chapel stands on, falling away to the sea
            // (2.0.0 play-test: one block 36 m wide used to stand here with its top at the chapel floor. Over the cliff path,
            // which climbs from 0.3 m, it stood up as a wall you walked through, and in the chapel its top lay in the
            // plank floor, the two flickering. Now the rock always stays just under what is walked on: one block under
            // the chapel and the well, a lower one under the cliff path, none over the sea stairs.)
            float chapelRockTop = CF - 0.08f;
            w.Kit.Box("headland", "stone", new Vector3(83f, (chapelRockTop - 6f) * 0.5f, 70.5f), new Vector3(18f, chapelRockTop + 6f, 17f), Quaternion.identity, false, 63, 4f);
            var wellR = w.Act.Room("a3_well");
            w.Kit.Box("headland", "stone", new Vector3(wellR.Rect.X + wellR.Rect.W * 0.5f, (chapelRockTop - 6f) * 0.5f, wellR.Rect.Z + wellR.Rect.D * 0.5f),
                new Vector3(wellR.Rect.W, chapelRockTop + 6f, wellR.Rect.D), Quaternion.identity, false, 63, 4f);
            var cliff = w.Act.Room("a3_cliff");
            float pathRockTop = cliff.MinFloor - 0.08f;
            w.Kit.Box("headland", "stone", new Vector3(cliff.Rect.X + cliff.Rect.W * 0.5f, (pathRockTop - 6f) * 0.5f, cliff.Rect.Z + cliff.Rect.D * 0.5f),
                new Vector3(cliff.Rect.W, pathRockTop + 6f, cliff.Rect.D), Quaternion.identity, false, 63, 4f);
            // the chapel's stone walls and steep roof, a bell-cote at the west end
            var c = w.Act.Room("a3_chapel");
            float top = CF + c.CeilH + 0.25f;
            Roof(w, new RectXZ(c.Rect.X, c.Rect.Z, c.Rect.W, c.Rect.D), top, "stone");
            w.Kit.Box("headland", "stone", new Vector3(73.6f, top + 2.6f, 69f), new Vector3(0.8f, 3.2f, 1.6f));
            Props.Bell(0.4f, "brass").BakeInto(w.Kit, "headland", new Vector3(73.6f, top + 1.9f, 69f), Yaw(90));
            var wr = w.Act.Room("a3_well");
            Roof(w, new RectXZ(wr.Rect.X, wr.Rect.Z, wr.Rect.W, wr.Rect.D), CF + wr.CeilH + 0.25f, "stone");
            // the lighthouse on the far point: dark. Elis drew it, the way boats find home
            var lh = new PropMesh();
            lh["plaster"].Cylinder(Vector3.zero, Quaternion.identity, 16f, 2.2f, 1.5f, 16);
            lh["iron"].Cylinder(new Vector3(0, 16f, 0), Quaternion.identity, 2.2f, 1.4f, 1.4f, 12, false);
            lh["roof"].Cylinder(new Vector3(0, 18.2f, 0), Quaternion.identity, 1.4f, 1.6f, 0.1f, 12);
            lh.BakeInto(w.Kit, "headland", new Vector3(118f, -1f, 30f), Yaw(0));
        }

        // ------------------------------------------------------------------ Saint Piran's chapel: Daniel's camp
        void Chapel(World w, GameState state)
        {
            var r = w.Act.Room("a3_chapel");
            var rng = _rng;
            float f = CF;
            // pews in two banks with the aisle from the door to the altar
            for (int row = 0; row < 4; row++)
                foreach (float z in new[] { 65.4f, 72.0f })
                {
                    var pew = new PropMesh();
                    pew["wood_dark"].Box(new Vector3(0, 0.42f, 0), new Vector3(0.45f, 0.06f, 3.4f), Quaternion.identity);
                    pew["wood_dark"].Box(new Vector3(-0.22f, 0.7f, 0), new Vector3(0.05f, 0.6f, 3.4f), Quaternion.Euler(0, 0, -8));
                    foreach (float e in new[] { -1.65f, 1.65f }) pew["wood_dark"].Box(new Vector3(0, 0.45f, e), new Vector3(0.5f, 0.9f, 0.06f), Quaternion.identity);
                    DressUtil.Bake(w, "a3_chapel", pew, new Vector3(77.2f + row * 1.3f, f, z), Yaw(0), new Vector3(0.5f, 0.9f, 3.4f));
                }
            // the altar at the east end, crowded with forty years of candles
            ModelLib.PlaceOrBake("sunak", w, "a3_chapel", Props.Altar(), new Vector3(86.9f, f, 69f), Yaw(-90), new Vector3(2.4f, 1.1f, 1.0f), new Vector3(1.0f, 1.1f, 2.4f));
            _altarLight = new Vector3(86.6f, f + 1.8f, 69f);
            CandlesAt(w, "a3_chapel", "altar_a", new Vector3(86.9f, f + 1.1f, 68.3f), 0f, 0f, false);
            CandlesAt(w, "a3_chapel", "altar_b", new Vector3(86.9f, f + 1.1f, 69.7f), 0f, 0f, false);
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector3(rng.Range(83.6f, 87.4f), f, rng.Range(62.6f, 75.4f));
                if (Mathf.Abs(p.z - 69f) < 1.6f && p.x > 85.5f) continue;
                if (p.x < 85.5f && p.z > 65.6f && p.z < 69.4f) continue;   // Dad's camp
                if (p.z < 63.4f && p.x > 84.4f) continue;                   // the sea door
                var l = CandlesAt(w, "a3_chapel", "floor_candles_" + i, p, 120f, 4f, i < 2);
                if (l != null) { var fl = l.GetComponent<Flicker>(); if (fl != null) _chapelFlames.Add(fl); }
            }
            Props.Column(r.CeilH, 0.22f, "stone").BakeInto(w.Kit, "a3_chapel", new Vector3(76.0f, f, 62.6f), Yaw(0));
            Props.Column(r.CeilH, 0.22f, "stone").BakeInto(w.Kit, "a3_chapel", new Vector3(76.0f, f, 75.4f), Yaw(0));
            // tall windows, cold blue
            foreach (float x in new[] { 77f, 82f })
            {
                w.Kit.Box("a3_chapel", "glow_cold", new Vector3(x, f + 3.4f, 75.97f), new Vector3(1.0f, 2.6f, 0.02f), Yaw(180));
                w.Kit.Box("a3_chapel", "stone", new Vector3(x, f + 2.05f, 75.9f), new Vector3(1.3f, 0.12f, 0.14f), Yaw(180));
            }
            var cross = w.Kit.B("a3_chapel", "wood_dark");
            cross.Box(new Vector3(87.94f, f + 3.4f, 69f), new Vector3(0.08f, 2.2f, 0.16f), Quaternion.identity);
            cross.Box(new Vector3(87.94f, f + 3.9f, 69f), new Vector3(0.08f, 0.16f, 1.2f), Quaternion.identity);

            // Dad's camp: a bedroll by the altar rail, his table with the journal, a kettle on a spirit stove
            var camp = new PropMesh();
            camp["cloth_blue"].Box(new Vector3(0, 0.06f, 0), new Vector3(0.8f, 0.12f, 1.9f), Quaternion.identity);
            camp["cloth"].Box(new Vector3(0, 0.16f, -0.75f), new Vector3(0.5f, 0.12f, 0.32f), Quaternion.identity);
            camp.BakeInto(w.Kit, "a3_chapel", new Vector3(86.2f, f, 64.6f), Yaw(90));
            DressUtil.Bake(w, "a3_chapel", Props.Table(1.1f, 0.7f, 0.78f, "wood"), new Vector3(83.6f, f, 67.0f), Yaw(90), new Vector3(1.1f, 0.78f, 0.7f));
            var kettle = new PropMesh();
            kettle["darkmetal"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.09f, 0f), new Vector2(0.1f, 0.1f), new Vector2(0.05f, 0.16f), new Vector2(0f, 0.17f) }, 10);
            kettle.BakeInto(w.Kit, "a3_chapel", new Vector3(83.5f, f + 0.78f, 66.6f), Yaw(0));
            DressUtil.Lantern(w, "dad_camp_lantern", new Vector3(83.7f, f + 0.78f + 0.2f, 67.45f), true, 260f, 6f, false, false, 0f, 0.7f);
            // the walls: tally marks in groups of five, year after year, from the floor to as high as a man can reach
            Tally(w, "a3_chapel", new Vector3(84.2f, f + 2.4f, 75.96f), Vector3.back, 60, 18);
            Tally(w, "a3_chapel", new Vector3(80.8f, f + 2.2f, 62.04f), Vector3.forward, 12, 6);
            // and his drawings of her, pinned in rows: the same little girl, drawn a hundred times from memory
            for (int i = 0; i < 12; i++)
                Props.Pinned("paper", 0.21f, 0.28f).BakeInto(w.Kit, "a3_chapel", new Vector3(87.96f, f + 1.2f + (i / 6) * 0.36f, 64.2f + (i % 6) * 0.3f), Yaw(-90));
            // where the Keeper drags him: a smear across the stone to the well (shown when it happens)
            var smear = new PropMesh();
            var from = new Vector3(84.6f, 0f, 67.6f); var to = new Vector3(80.5f, 0f, 61.6f);
            var dir = (to - from).normalized;
            for (int i = 0; i < 9; i++)
            {
                var p = Vector3.Lerp(from, to, i / 8f) + Vector3.up * 0.006f;
                smear["cloth_red"].Box(p, new Vector3(0.24f + rng.Range(-0.06f, 0.06f), 0.003f, 0.62f), Quaternion.LookRotation(dir) * Yaw(rng.Range(-8f, 8f)));
            }
            _bloodSmear = smear.Spawn("drag_smear", w.Root, new Vector3(0f, f, 0f), Quaternion.identity, false);
            _bloodSmear.SetActive(state.Has("a3_chapel"));
            // the oil he left by the door for whoever came next, on the font's step
            DressUtil.Bake(w, "a3_chapel", Props.Crate(new Vector3(0.6f, 0.85f, 0.6f)), new Vector3(75.6f, f, 74.6f), Yaw(6f), new Vector3(0.6f, 0.85f, 0.6f));
        }

        // ------------------------------------------------------------------ Saint Piran's well (Callum calls from the water)
        void Well(World w, GameState state)
        {
            var r = w.Act.Room("a3_well");
            float f = CF;
            // the well head: a round stone lip, the water inside black and close to the top
            var font = new PropMesh();
            font["stone"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.95f, 0f), new Vector2(0.98f, 0.5f), new Vector2(0.86f, 0.56f), new Vector2(0.76f, 0.5f), new Vector2(0.74f, -2.5f) }, 64);
            for (int course=0; course<3; course++)
            for (int stone=0; stone<19; stone++)
            {
                float angle=(stone+course*.5f)*360f/19f;
                var q=Yaw(angle);
                font[stone%4==0 ? "temple" : "stone"].Box(q*new Vector3(0,.086f+course*.173f,.948f),
                    new Vector3(.306f,.16f,.102f),q);
            }
            DressUtil.Bake(w, "a3_well", font, new Vector3(80.5f, f, 59.3f), Yaw(0), new Vector3(1.9f, 0.56f, 1.9f));
            bool open = state.Has("a3_sea_open");
            _font = WaterSurface.CreateFlat(w.Root, "well_water", new RectXZ(80.0f, 58.8f, 1.0f, 1.0f), open ? -1.5f : f + 0.36f, false);
            w.Waters.Add(_font);
            // a parapet on the open side, the sea far below
            w.Kit.Box("a3_well", "stone", new Vector3(80.5f, f + 0.45f, 58.1f), new Vector3(5f, 0.9f, 0.3f), true);
            Props.Column(r.CeilH, 0.18f, "stone").BakeInto(w.Kit, "a3_well", new Vector3(78.3f, f, 58.2f), Yaw(0));
            Props.Column(r.CeilH, 0.18f, "stone").BakeInto(w.Kit, "a3_well", new Vector3(82.7f, f, 58.2f), Yaw(0));
            // offerings round the lip: shells, a ribbon, a child's tin boat
            var rng = _rng;
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * 360f + rng.Range(-15f, 15f);
                var p = new Vector3(80.5f, f + 0.56f, 59.3f) + Yaw(a) * new Vector3(0, 0, 0.9f);
                w.Kit.Box("a3_well", i % 2 == 0 ? "bone" : "cloth_red", p, new Vector3(0.06f, 0.02f, 0.05f), Yaw(a));
            }
            // in the water: Callum. A diver's mask looking up, hidden until the moment (the mirror_self anchor)
            var self = CharacterStage.Spawn("karakter_callum_maskeli", w.Root, new Vector3(80.5f, f - 1.75f, 59.3f), 180f, StagePose.Stand, StageMode.Still);
            if (self == null)
            {
                var pm = new PropMesh();
                HumanFigure.AddTo(pm, new FigureSpec { Height = 1.6f, Build = 0.9f }.All("silhouette"), Vector3.zero);
                self = pm.Spawn("well_self", w.Root, new Vector3(80.5f, f - 1.75f, 59.3f), Yaw(180), false);
            }
            self.SetActive(false);
            w.Anchors["mirror_self"] = self.transform;
            // the light at the bottom of the sea stairs once Elis answers
            var glow = LightKit.Point("sea_glow", w.Root, new Vector3(86f, -1.4f, 48.5f), LightKit.Sea, 900f, 12f, false, false, 1f, 0.2f);
            _seaGlow = glow.gameObject;
            _seaGlow.SetActive(open);
        }

        // ------------------------------------------------------------------ the sea stairs
        void SeaStairs(World w, GameState state)
        {
            var r = w.Act.Room("a3_sea");
            var rng = _rng;
            foreach (float z in new[] { 61.4f, 54.0f, 47.0f })
                foreach (float x in new[] { 84.2f, 87.8f })
                    Props.Column(1.1f, 0.14f, "stone").BakeInto(w.Kit, "a3_sea", new Vector3(x, r.FloorAt(x, z), z), Yaw(0));
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(rng.Range(84.6f, 87.4f), 0f, rng.Range(46.5f, 52f));
                p.y = r.FloorAt(p.x, p.z);
                Props.Rubble(rng, 4, 0.4f, "stone").BakeInto(w.Kit, "a3_sea", p, Yaw(rng.Range(0, 360)));
            }
            // weed on the lower steps, where the tide reaches
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3(rng.Range(84.4f, 87.6f), 0f, rng.Range(46.2f, 53f));
                w.Kit.Box("a3_sea", "algae", p + Vector3.up * (r.FloorAt(p.x, p.z) + 0.01f), new Vector3(rng.Range(0.3f, 0.8f), 0.01f, rng.Range(0.2f, 0.5f)), Yaw(rng.Range(0, 180)));
            }
            ModelLib.Place("deniz_merdiveni", w.Root, new Vector3(86f, r.FloorAt(86f, 47f), 46.6f), Yaw(0), new Vector3(3.6f, 0f, 0f), false);
            w.Anchor("sea_stairs", new Vector3(86f, -1.6f, 48f));
        }

        // ------------------------------------------------------------------ characters
        void Characters(World w, GameState state)
        {
            bool drained = state.Has("a3_clocks");
            // Daniel, forty years older, sitting by his journal and facing the door (until the Keeper takes him)
            if (!state.Has("a3_chapel"))
                _daniel = CharacterStage.Spawn("karakter_daniel_yasli", w.Root, new Vector3(84.75f, CF, 67.0f), -90f, StagePose.Sit, StageMode.Still);
            // Lord Ashcombe on his landing, watching the little girl in his hall
            CharacterStage.Spawn("karakter_ashcombe", w.Root, new Vector3(38.4f, MF + 3.2f, 49.2f), 0f, StagePose.Stand, StageMode.Watcher);
            // Captain Merrow at his own window, looking out to sea for the daughter he left
            CharacterStage.Spawn("karakter_merrow", w.Root, new Vector3(7.6f, HF, 36.2f), 90f, StagePose.Stand, StageMode.Ghost);
            // Tamsin running ahead up Water Street
            CharacterStage.Spawn("karakter_tamsin", w.Root, new Vector3(12.0f, 0f, 43.5f), 0f, StagePose.Stand, StageMode.Fleeting);
            // the children playing tag in the flooded square, until the clocks are right
            if (!drained)
            {
                CharacterStage.Spawn("karakter_kiz", w.Root, new Vector3(22.5f, 0f, 49.5f), -120f, StagePose.Stand, StageMode.Fleeting);
                CharacterStage.Spawn("karakter_kiz", w.Root, new Vector3(8.0f, 0f, 58.6f), 150f, StagePose.Stand, StageMode.Ghost);
                CharacterStage.Spawn("karakter_kiz", w.Root, new Vector3(25.5f, 0f, 60.0f), -160f, StagePose.Stand, StageMode.Ghost);
            }
            // Tamsin in the garden, after the letter: she knows Elis has read it
            _gardenTamsin = CharacterStage.Spawn("karakter_tamsin", w.Root, TamsinGarden, -150f, StagePose.Stand, StageMode.Watcher);
            if (_gardenTamsin != null) _gardenTamsin.SetActive(state.Has("a3_letter") && !state.Has("a3_forgave"));
        }

        void ShowGardenTamsin(World w)
        {
            if (_gardenTamsin == null) return;
            _gardenTamsin.SetActive(true);
            Game.Audio.PlayAt("sfx_whisper_2", TamsinGarden + Vector3.up * 1.2f, Bus.Effects, 0.7f);
        }

        /// <summary>Elis forgives Tamsin in the garden: the achievement, and the girl lets go of the swing and is gone.</summary>
        IEnumerator TamsinForgiven(ActRuntime rt)
        {
            Game.Achievements.Unlock("forgave_tamsin");
            rt.SaveCheckpointNow("a3_forgave");
            while (Game.UI.ScreenCount > 0 || Game.Paused) yield return null;
            rt.BeginMoment();
            try
            {
                yield return rt.Player.LookAt(TamsinGarden + Vector3.up * 1.18f, 0.65f, false);
                yield return Moments.Portrait(rt.Player, 2.7f);
            }
            finally { rt.EndMoment(); }
            if (_gardenTamsin != null && _gardenTamsin.activeSelf)
            {
                Game.Audio.PlayAt("sfx_release", TamsinGarden + Vector3.up, Bus.Effects, 0.6f);
                if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.a3_tamsin_gone"], 3f, TamsinGarden);
                _gardenTamsin.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ Tamsin's footprints through the town (they shine in the lantern light)
        void Footprints(World w)
        {
            var rng = _rng;
            var b = w.Kit.B("prints", "footprint", 1f);
            var fpL = Props.Footprint(true); var fpR = Props.Footprint(false);
            var path = new[]
            {
                new Vector3(8f, 0f, 6f), new Vector3(11.5f, 0f, 13f), new Vector3(12.2f, 0f, 22f), new Vector3(11.2f, 0f, 27f),
                new Vector3(12.6f, 0f, 36f), new Vector3(12.0f, 0f, 45f), new Vector3(14.0f, 0f, 50f), new Vector3(18.6f, 0f, 53f),
                new Vector3(17.0f, 0f, 58.5f), new Vector3(15.0f, 0f, 61.6f),
            };
            int idx = 0;
            for (int s = 0; s < path.Length - 1; s++)
            {
                var a = path[s]; var c = path[s + 1];
                float len = Vector3.Distance(a, c);
                int steps = Mathf.Max(1, Mathf.FloorToInt(len / 0.42f));
                var dir = (c - a) / len;
                for (int i = 0; i < steps; i++)
                {
                    var p = Vector3.Lerp(a, c, i / (float)steps);
                    var side = Vector3.Cross(Vector3.up, dir) * ((idx % 2 == 0) ? -0.06f : 0.06f);
                    var room = w.Act.RoomAt(p.x, p.z);
                    if (room == null) continue;
                    p.y = room.FloorAt(p.x, p.z) + 0.003f;
                    b.Append(idx % 2 == 0 ? fpL : fpR, Matrix4x4.TRS(p + side, Quaternion.LookRotation(dir) * Yaw(rng.Range(-8, 8)), Vector3.one * 0.7f));
                    idx++;
                }
            }
        }

        // ------------------------------------------------------------------ sounds that keep coming back
        void Sounds(World w)
        {
            Spot(w, "snd_quay_bell", new Vector3(12f, 1f, -6f), "sfx_ship_bell", 0.35f, 4f, 40f, 18f, 34f, Bus.Ambience);
            Spot(w, "snd_ware_drip", new Vector3(-7f, 3f, 36f), "sfx_drip_2", 0.5f, 1.5f, 12f, 2f, 5f, Bus.Ambience);
            Spot(w, "snd_tavern_drip", new Vector3(19f, 2.6f, 22f), "sfx_drip_1", 0.45f, 1.5f, 10f, 3f, 7f, Bus.Ambience);
            Spot(w, "snd_hester_box", new Vector3(4.6f, HF + 0.7f, 41.4f), "mb_note_a2_1", 0.3f, 1f, 7f, 9f, 16f, Bus.Effects);
            Spot(w, "snd_gallery_whisper", new Vector3(40f, MF + 1.4f, 68f), "sfx_whisper_3", 0.35f, 1.5f, 9f, 10f, 20f, Bus.Effects);
            Spot(w, "snd_tower_mech", new Vector3(15f, MF + 4.5f, 66f), "sfx_mechanism", 0.25f, 2f, 14f, 12f, 24f, Bus.Ambience);
            Spot(w, "snd_well", new Vector3(80.5f, CF - 1f, 59.3f), "sfx_drip_3", 0.5f, 1f, 10f, 2.5f, 6f, Bus.Ambience);
        }

        static void Spot(World w, string name, Vector3 pos, string clip, float vol, float min, float max, float gapMin, float gapMax, Bus bus)
        {
            var go = new GameObject(name);
            go.transform.SetParent(w.Root, false);
            go.transform.position = pos;
            var s = go.AddComponent<SoundSpot>();
            s.Clip = clip; s.Volume = vol; s.MinDist = min; s.MaxDist = max; s.GapMin = gapMin; s.GapMax = gapMax; s.Bus = bus;
        }
    }
}
