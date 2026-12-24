using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Act III — Saltmere, the fishing town the fog keeps in 1724 (2.0). Rain, fog, black water in the streets
    /// until the clock tower is set; then Lord Ashcombe's house, the headland lit by Dad's lanterns, the chapel
    /// where Daniel kept his camp for forty years, Saint Piran's well and the stairs down into the sea.
    /// This file: style, the order of building, shared helpers, light and the story events.
    /// Act3Dressing.Town.cs: the quay, the streets and the town's houses, the square, the clock tower.
    /// Act3Dressing.Headland.cs: the mansion, the garden, the cliff path, the chapel, the well, the sea stairs, characters.
    /// Every hand-made model is optional: when one is missing the procedural prop stands in (never a hole).
    /// </summary>
    public sealed partial class Act3Dressing : IActDressing
    {
        Rng _rng;
        readonly List<WaterSurface> _streetWater = new List<WaterSurface>();
        WaterSurface _sea, _font;
        GameObject _daniel, _bloodSmear, _seaGlow, _gardenTamsin;
        readonly List<Flicker> _chapelFlames = new List<Flicker>();
        readonly List<RectXZ> _reservedFronts = new List<RectXZ>();   // street frontage taken by model houses
        Vector3 _altarLight;
        bool _chapelDark;

        static Quaternion Yaw(float d) => Quaternion.Euler(0, d, 0);
        static bool Building(RoomDef r) => r.Ceil;
        static bool IsStone(RoomDef r) => r.Id == "a3_ware" || r.Id == "a3_tower" || r.Id == "a3_chapel" || r.Id == "a3_well" || r.Id == "a3_mhall";
        static bool IsMansion(RoomDef r) => r.Id == "a3_mhall" || r.Id == "a3_study" || r.Id == "a3_lordroom" || r.Id == "a3_gallery";

        // ------------------------------------------------------------------ style
        public LevelStyle Style(World w)
        {
            var st = new LevelStyle();
            st.FloorMat = r =>
            {
                if (r.Id == "a3_garden") return "mud";
                if (r.Kind == RoomKind.Street) return r.IsRamp || r.Id == "a3_porch" ? "stone" : "cobble";
                if (r.Id == "a3_mhall") return "temple_floor";
                switch (r.Surface)
                {
                    case Surface.Wood: case Surface.WetWood: case Surface.Rug: return "wood";
                    default: return "stone";
                }
            };
            st.CeilMat = r =>
            {
                if (r.Id == "a3_chapel" || r.Id == "a3_well" || r.Id == "a3_tower" || r.Id == "a3_ware") return "wood_dark";
                if (IsMansion(r)) return "plaster";
                return "wood_dark";
            };
            st.FrameMat = o => o.Style == "arch" ? "stone" : "wood_dark";
            st.Wall = wp =>
            {
                var r = wp.Room;
                var o = wp.Other;
                if (r.Id == "a3_sea") return new WallLook(WallMode.Railing, "stone", "stone");
                if (r.Id == "a3_cliff") return new WallLook(WallMode.Railing, "wood_dark", "wood_dark");
                // the well's open side: an invisible guard, the parapet is dressed by hand
                if (r.Id == "a3_well" && o == null && wp.Normal.Z > 0.5f) return new WallLook(WallMode.None, "stone");
                if (r.Kind == RoomKind.Street && (o == null || o.Kind == RoomKind.Street)) return new WallLook(WallMode.Hidden, "plaster");
                var b = r.Kind == RoomKind.Street && o != null ? o : r;
                if (IsStone(b) || (o != null && IsStone(o))) return new WallLook(WallMode.Solid, "stone");
                return new WallLook(WallMode.Solid, "plaster");
            };
            st.Steps = r => r.IsRamp;
            return st;
        }

        // ------------------------------------------------------------------ build order
        public void Dress(World w, GameState state)
        {
            _rng = new Rng(3171);
            // stuck recovery: a save taken in the middle of the well moment comes back with the choice still to make
            if (state.Has("a3_choice") && state.Answered < 0) state.Clear("a3_choice");
            bool drained = state.Has("a3_clocks");
            float wl = drained ? -0.3f : Act3Content.WaterLevel;
            _sea = WaterSurface.CreateSea(w.Root, new Vector3(40f, 0f, 30f), 420f, drained ? -0.9f : Act3Content.WaterLevel - 0.12f, 84);
            // At peak wind the .07 m swell and .012 m foam rise less than .10 m.
            // Leave clearance below the flat street flood, including while draining.
            _sea.Swell = 0.07f;
            _sea.Breakers((x,z) => Mathf.Max(Mathf.Abs(x-12f)-12f,Mathf.Max(-z,z-14f)), 2.3f);
            w.Waters.Add(_sea);
            foreach (var r in w.Act.Rooms)
            {
                if (float.IsNaN(r.Water)) continue;
                var ws = WaterSurface.CreateFlat(w.Root, "water_" + r.Id, r.Rect, wl, true);
                _streetWater.Add(ws);
                w.Waters.Add(ws);
            }
            Harbour(w);
            StreetLife(w);
            ModelHouses(w);
            Houses(w);
            BuildingShells(w);
            Customs(w);
            Tavern(w);
            Warehouse(w);
            MerrowHouse(w);
            HesterRoom(w);
            Cottage(w);
            Square(w);
            Tower(w);
            MansionOutside(w);
            MansionHall(w);
            Study(w);
            Bedchamber(w);
            Gallery(w);
            Garden(w, state);
            CliffPath(w);
            Headland(w);
            Chapel(w, state);
            Well(w, state);
            SeaStairs(w, state);
            // a long ladder leaning on the west wall of the warehouse, up to the shuttered loft (solid: it is in the room)
            var ladderAt = new Vector3(-10.4f, 0f, 39.3f);
            if (DressUtil.Clear(w, ladderAt, 1.5f)) ModelLib.Place("merdiven", w.Root, ladderAt, Yaw(-90f), new Vector3(0f, 3.0f, 0f), true);
            Characters(w, state);
            Footprints(w);
            Sounds(w);
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>A hand-made model (Resources/Undertow/Models), feet at pos, its front (+Z) turned by yaw. Null when missing.</summary>
        static GameObject Model(World w, string file, Vector3 pos, float yaw, float scale = 1f)
        {
            var src = ModelLib.Load(file);
            if (src == null) return null;
            var go = Object.Instantiate(src, w.Root);
            go.name = "m_" + file;
            go.transform.position = pos;
            go.transform.rotation = Yaw(yaw);
            go.transform.localScale = Vector3.one * scale;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return go;
        }

        /// <summary>Furniture: the model fitted into size if there is one, else the procedural prop; a box collider either way (size.y = height).</summary>
        static void Furn(World w, string chunk, string model, PropMesh fallback, Vector3 pos, float yaw, Vector3 size, bool collide = true)
        {
            ModelLib.PlaceOrBake(model, w, chunk, fallback, pos, Yaw(yaw), size, collide ? size : (Vector3?)null);
        }

        static void Chair(World w, string chunk, Vector3 pos, float yaw) => Furn(w, chunk, "sandalye", Props.Chair(), pos, yaw, new Vector3(0.45f, 0.95f, 0.42f));
        static void TableM(World w, string chunk, Vector3 pos, float yaw) => Furn(w, chunk, "masa", Props.Table(1.6f, 0.85f, 0.79f, "wood_dark"), pos, yaw, new Vector3(1.6f, 0.79f, 0.85f));
        static void Barrel(World w, string chunk, Vector3 pos, float yaw) => Furn(w, chunk, "fici", Props.Barrel(1.0f, 0.36f), pos, yaw, new Vector3(0.7f, 1.0f, 0.7f));
        static void CrateM(World w, string chunk, Vector3 pos, float yaw) => Furn(w, chunk, "kasa", Props.Crate(new Vector3(0.94f, 0.9f, 0.95f)), pos, yaw, new Vector3(0.94f, 0.9f, 0.95f));
        static void ShelfM(World w, string chunk, Vector3 pos, float yaw, Rng rng) => Furn(w, chunk, "raf", Props.Shelf(1.25f, 2.0f, 0.36f, rng, "wood_dark"), pos, yaw, new Vector3(1.25f, 2.0f, 0.36f));
        static void Stool(World w, string chunk, Vector3 pos, float yaw) => Furn(w, chunk, "tabure", Props.Stool(), pos, yaw, new Vector3(0.38f, 0.48f, 0.36f), false);

        /// <summary>Wall lamp on an iron bracket: back on the wall, facing along yaw. Lit ones throw warm light.</summary>
        static Light WallLamp(World w, string name, Vector3 wallFoot, float yaw, bool lit, float lumens = 420f, float range = 11f)
        {
            if (ModelLib.Place("duvar_feneri", w.Root, wallFoot + Yaw(yaw) * new Vector3(0, 1.75f, 0.2f), Yaw(yaw), new Vector3(0.32f, 0.6f, 0.42f), false) == null)
                Props.HangingLantern(lit).BakeInto(w.Kit, "lamps", wallFoot + Yaw(yaw) * new Vector3(0, 2.1f, 0.33f), Quaternion.identity);
            if (!lit) return null;
            var p = wallFoot + Yaw(yaw) * new Vector3(0, 2.12f, 0.36f);
            var l = Flame(w, name, p, lumens, range, false);
            w.LightZones.Add(new LightZone { Pos = p + Vector3.down * 0.8f, Radius = 3.2f, Safe = false });
            return l;
        }

        /// <summary>A flickering flame light (candles, lamps, embers).</summary>
        static Light Flame(World w, string name, Vector3 pos, float lumens, float range, bool shadows, float amount = 0.1f)
        {
            var l = LightKit.Point(name, w.Root, pos, LightKit.Candle, lumens, range, shadows, shadows, 0.7f, 0.05f);
            var f = l.gameObject.AddComponent<Flicker>();
            f.Target = l; f.Base = lumens; f.Amount = amount; f.Speed = 6.5f;
            w.FlickerLights.Add(l);
            return l;
        }

        /// <summary>Candles on a surface: the model if present, a warm light over them.</summary>
        Light CandlesAt(World w, string chunk, string name, Vector3 pos, float lumens = 160f, float range = 5f, bool lightIt = true)
        {
            if (ModelLib.Place("mumlar", w.Root, pos, Yaw(_rng.Range(0f, 360f)), new Vector3(0.32f, 0.3f, 0.32f), false) == null) Props.Candles(_rng, 5).BakeInto(w.Kit, chunk, pos, Yaw(0));
            return lightIt ? Flame(w, name, pos + Vector3.up * 0.42f, lumens, range, false, 0.14f) : null;
        }

        /// <summary>A clock face with hands set to h:m, facing +Z of rot.</summary>
        static void Clock(World w, string chunk, Vector3 pos, Quaternion rot, int h, int m, float scale = 1f)
        {
            var c = new PropMesh();
            c["wood_dark"].Cylinder(Vector3.zero, Quaternion.Euler(90, 0, 0), 0.05f, 0.24f, 0.24f, 18);
            c["paper"].Disc(new Vector3(0, 0, 0.052f), Quaternion.Euler(90, 0, 0), 0.2f, 64);
            c["brass"].Lathe(Vector3.zero, Quaternion.Euler(90,0,0), new[] {
                new Vector2(.236f,.04f),new Vector2(.231f,.058f),new Vector2(.206f,.065f),
                new Vector2(.198f,.055f),new Vector2(.198f,.049f) },64);
            c["brass"].Cylinder(new Vector3(0,0,.06f),Quaternion.Euler(90,0,0),.01f,.013f,.011f,20);
            for (int mark=1; mark<60; mark++)
            {
                if (mark%5==0) continue;
                var turn=Quaternion.Euler(0,0,-6*mark);
                c["black"].Box(turn*new Vector3(0,.184f,.055f),new Vector3(.003f,.012f,.001f),turn);
            }
            for (int i = 0; i < 12; i++)
                c["black"].Box(Quaternion.Euler(0, 0, -i * 30f) * new Vector3(0, 0.17f, 0) + new Vector3(0, 0, 0.055f), new Vector3(0.012f, 0.035f, 0.002f), Quaternion.Euler(0, 0, -i * 30f));
            float ha = ((h % 12) + m / 60f) * 30f, ma = m * 6f;
            c["black"].Box(Quaternion.Euler(0, 0, -ha) * new Vector3(0, 0.055f, 0) + new Vector3(0, 0, 0.058f), new Vector3(0.016f, 0.11f, 0.003f), Quaternion.Euler(0, 0, -ha));
            c["black"].Box(Quaternion.Euler(0, 0, -ma) * new Vector3(0, 0.08f, 0) + new Vector3(0, 0, 0.061f), new Vector3(0.01f, 0.16f, 0.003f), Quaternion.Euler(0, 0, -ma));
            c.BakeInto(w.Kit, chunk, pos, rot, scale);
        }

        /// <summary>Tally marks on a wall in groups of five (four strokes and one across), facing along n.</summary>
        static void Tally(World w, string chunk, Vector3 origin, Vector3 n, int groups, int perRow, string mat = "chalk")
        {
            var b = w.Kit.B(chunk, mat, 0.5f);
            var rot = Quaternion.LookRotation(n, Vector3.up);
            var side = rot * Vector3.right;
            for (int g = 0; g < groups; g++)
            {
                int row = g / perRow, col = g % perRow;
                var c = origin + side * (col * 0.2f) + Vector3.down * (row * 0.2f) + n * 0.004f;
                for (int s = 0; s < 4; s++) b.Box(c + side * (s * 0.032f), new Vector3(0.008f, 0.12f, 0.002f), rot);
                b.Box(c + side * 0.048f, new Vector3(0.008f, 0.16f, 0.002f), rot * Quaternion.Euler(0, 0, 62f));
            }
        }

        /// <summary>Puts a hand-made model on an item's prop (like ModelLib.Dress, for props ModelLib does not map).</summary>
        static void SwapItemModel(World w, string itemId, string file)
        {
            if (!w.Items.TryGetValue(itemId, out var ia) || ia == null) return;
            var src = ModelLib.Load(file);
            if (src == null) return;
            var old = ia.GetComponentsInChildren<MeshRenderer>(true);
            if (old.Length == 0) return;
            var b = old[0].bounds;
            foreach (var r in old) b.Encapsulate(r.bounds);
            var inst = Object.Instantiate(src, ia.transform);
            inst.name = "model_" + file;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            var nr = inst.GetComponentsInChildren<Renderer>(true);
            if (nr.Length == 0) { Object.Destroy(inst); return; }
            var nb = nr[0].bounds;
            foreach (var r in nr) nb.Encapsulate(r.bounds);
            float newMax = Mathf.Max(nb.size.x, nb.size.y, nb.size.z);
            if (newMax < 1e-4f) { Object.Destroy(inst); return; }
            inst.transform.localScale = Vector3.one * (Mathf.Max(b.size.x, b.size.y, b.size.z) / newMax);
            nb = nr[0].bounds;
            foreach (var r in nr) nb.Encapsulate(r.bounds);
            inst.transform.position += new Vector3(b.center.x - nb.center.x, b.min.y - nb.min.y, b.center.z - nb.center.z);
            foreach (var r in old) if (!r.transform.IsChildOf(inst.transform)) r.enabled = false;
            ia.Moving = ModelLib.Find(inst.transform, "ChestHinge");
            ia.Visuals = inst.GetComponentsInChildren<Renderer>(true);
        }

        /// <summary>Upper storeys and pitched roofs over the rooms the player walks through.</summary>
        void BuildingShells(World w)
        {
            var rng = _rng;
            foreach (var r in w.Act.Rooms)
            {
                if (!Building(r) || r.Id == "a3_tower" || r.Id == "a3_chapel" || r.Id == "a3_well") continue;
                float top = r.Floor + r.CeilH + 0.25f;
                float total = IsMansion(r) ? 10.5f : Mathf.Max(top + 2.8f, rng.Range(6.5f, 8.5f));
                string mat = IsStone(r) || IsMansion(r) ? "stone" : "plaster";
                var rc = r.Rect;
                // Ceiling meshes have only top and bottom faces. Cover their exposed
                // edges with a continuous exterior timber band, away from door clearance.
                var c = new Vector3(rc.X + rc.W * 0.5f, (top + total) * 0.5f, rc.Z + rc.D * 0.5f);
                w.Kit.Box("shells", "wood_dark", new Vector3(c.x, top - 0.125f, c.z),
                    new Vector3(rc.W + 0.44f, 0.31f, rc.D + 0.44f), Quaternion.identity, false, 63 & ~8, 2f);
                w.Kit.Box("shells", mat, c, new Vector3(rc.W + 0.4f, total - top, rc.D + 0.4f), Quaternion.identity, false, 63 & ~8, 2f);
                for (float y = top + 0.9f; y < total - 1f; y += 2.8f)
                {
                    WindowRow(w, new Vector3(rc.X - 0.21f, y, rc.Z), new Vector3(rc.X - 0.21f, y, rc.MaxZ), Vector3.left, rng, IsMansion(r) ? 0.3f : 0.12f);
                    WindowRow(w, new Vector3(rc.MaxX + 0.21f, y, rc.Z), new Vector3(rc.MaxX + 0.21f, y, rc.MaxZ), Vector3.right, rng, IsMansion(r) ? 0.3f : 0.12f);
                    WindowRow(w, new Vector3(rc.X, y, rc.Z - 0.21f), new Vector3(rc.MaxX, y, rc.Z - 0.21f), Vector3.back, rng, IsMansion(r) ? 0.3f : 0.12f);
                    WindowRow(w, new Vector3(rc.X, y, rc.MaxZ + 0.21f), new Vector3(rc.MaxX, y, rc.MaxZ + 0.21f), Vector3.forward, rng, IsMansion(r) ? 0.3f : 0.12f);
                }
                Roof(w, rc, total, mat);
            }
        }

        static void Roof(World w, RectXZ rc, float total, string gableMat)
        {
            bool alongX = rc.W >= rc.D;
            float half = (alongX ? rc.D : rc.W) * 0.5f + 0.4f;
            float ridgeH = Mathf.Clamp(half * 0.8f, 1.5f, 4.5f);
            var rb = w.Kit.B("shells", "roof", 1.4f);
            var gb = w.Kit.B("shells", gableMat, 2f);
            Vector3 e0a, e0b, e1a, e1b, ra, rbb;
            if (alongX)
            {
                e0a = new Vector3(rc.X - 0.4f, total, rc.Z - 0.4f); e0b = new Vector3(rc.MaxX + 0.4f, total, rc.Z - 0.4f);
                e1a = new Vector3(rc.X - 0.4f, total, rc.MaxZ + 0.4f); e1b = new Vector3(rc.MaxX + 0.4f, total, rc.MaxZ + 0.4f);
                ra = new Vector3(rc.X - 0.4f, total + ridgeH, rc.Z + rc.D * 0.5f); rbb = new Vector3(rc.MaxX + 0.4f, total + ridgeH, rc.Z + rc.D * 0.5f);
                rb.Quad(e0a, e0b, rbb, ra);
                rb.Quad(e1b, e1a, ra, rbb);
                gb.Tri(e0a, ra, e1a); gb.Tri(e1a, ra, e0a);
                gb.Tri(e0b, e1b, rbb); gb.Tri(e1b, e0b, rbb);
            }
            else
            {
                e0a = new Vector3(rc.X - 0.4f, total, rc.Z - 0.4f); e0b = new Vector3(rc.X - 0.4f, total, rc.MaxZ + 0.4f);
                e1a = new Vector3(rc.MaxX + 0.4f, total, rc.Z - 0.4f); e1b = new Vector3(rc.MaxX + 0.4f, total, rc.MaxZ + 0.4f);
                ra = new Vector3(rc.X + rc.W * 0.5f, total + ridgeH, rc.Z - 0.4f); rbb = new Vector3(rc.X + rc.W * 0.5f, total + ridgeH, rc.MaxZ + 0.4f);
                rb.Quad(e0b, e0a, ra, rbb);
                rb.Quad(e1a, e1b, rbb, ra);
                gb.Tri(e0a, e1a, ra); gb.Tri(e1a, e0a, ra);
                gb.Tri(e0b, rbb, e1b); gb.Tri(e1b, rbb, e0b);
            }
        }

        static void WindowRow(World w, Vector3 a, Vector3 b, Vector3 n, Rng rng, float litChance)
        {
            float len = Vector3.Distance(a, b);
            int cols = Mathf.Max(1, Mathf.FloorToInt(len / 2.2f));
            var u = (b - a) / Mathf.Max(0.01f, len);
            var rot = Quaternion.LookRotation(n, Vector3.up);
            for (int i = 0; i < cols; i++)
            {
                if (rng.Chance(0.2f)) continue;
                var c = a + u * ((i + 0.5f) / cols * len) + Vector3.up * 0.6f + n * 0.01f;
                w.Kit.Box("shells", rng.Chance(litChance) ? "glow_warm" : "glass", c, new Vector3(0.7f, 1.1f, 0.02f), rot);
                w.Kit.Box("shells", "wood_dark", c + n * 0.03f + Vector3.down * 0.58f, new Vector3(0.85f, 0.07f, 0.1f), rot);
                w.Kit.Box("shells", "wood_dark", c + n * 0.02f, new Vector3(0.04f, 1.1f, 0.03f), rot);
            }
        }

        // ------------------------------------------------------------------ light and story events
        public void Light(World w, GameState state)
        {
            var act = w.Act;
            w.Atmos = Atmos.Create(w.Root, new AtmosPreset
            {
                FogDistance = act.FogDistance,
                FogTint = new Color(act.FogColor[0], act.FogColor[1], act.FogColor[2]),
                FogAlbedo = new Color(0.64f, 0.7f, 0.74f),
                FogHeight = 10f,
                SkyTop = new Color(0.03f, 0.04f, 0.058f),
                SkyMid = new Color(0.07f, 0.085f, 0.1f),
                SkyBottom = new Color(0.1f, 0.11f, 0.12f),
                SkyExposure = 1.6f,
                Exposure = 1.85f,
                Saturation = -22f,
                Contrast = 10f,
                Filter = new Color(0.92f, 0.96f, 1f),
                Bloom = 0.24f,
                Vignette = Lift.MaxVignette,
            });
            w.MoonLux = 4.5f * act.Moon;
            w.Moon = LightKit.Directional("Moon", w.Root, Quaternion.Euler(30f, 150f, 0f), LightKit.Moon, w.MoonLux, true);
            // no room is ever pitch dark: interiors keep at least Lift.InteriorMin of the sky's fill
            foreach (var r in act.Rooms)
                if (r.Ceil) w.Atmos.Interior(r.Id, new Vector3(r.Rect.X + r.Rect.W * 0.5f, r.Floor + r.CeilH * 0.5f, r.Rect.Z + r.Rect.D * 0.5f), new Vector3(r.Rect.W, r.CeilH, r.Rect.D), Mathf.Max(r.Ambient, Lift.InteriorMin), 34f);

            // the chapel candles: the one warm, safe place on the headland (they gutter when the Keeper comes)
            var al = LightKit.Point("chapel_candles", w.Root, _altarLight, LightKit.Candle, 900f, 14f, true, true, 1f, 0.3f);
            var fl = al.gameObject.AddComponent<Flicker>();
            fl.Target = al; fl.Base = 900f; fl.Amount = 0.12f; fl.Speed = 5f;
            _chapelFlames.Add(fl);
            w.FlickerLights.Add(al);
            w.LightZones.Add(new LightZone { Pos = _altarLight, Radius = 8f, Safe = true, Active = () => !_chapelDark });
            // moonlight through the chapel's tall windows
            for (int i = 0; i < 2; i++)
                LightKit.Spot("chapel_moon_" + i, w.Root, new Vector3(77f + i * 5f, 7.6f, 75.4f), Quaternion.Euler(58f, 180f, 0f), LightKit.Moon, 1400f, 12f, 46f, false, false, 1.2f);

            // models on items that ModelLib does not map
            SwapItemModel(w, "a3_seal", "muhurlu_sandik");
            SwapItemModel(w, "a3_chest", "deniz_sandigi");

            // the clocks are right: the water drains out of the town, the gate of the big house opens (Blocker)
            w.On("a3_clocks", rt =>
            {
                foreach (var ws in _streetWater) if (ws != null) ws.AnimateTo(-0.3f, 9f);
                if (_sea != null) _sea.AnimateTo(-0.9f, 9f);
                Game.Audio.Play2D("sfx_water_drain", Bus.Effects, 1f);
                if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.water_drain"], 4f);
                rt.Player.Shake(0.3f, 3f);
            });
            // the letter: Tamsin is waiting in the garden, watching
            w.On("a3_letter", rt => ShowGardenTamsin(w));
            // Elis forgives her (optional, in the garden): the achievement, and Tamsin lets go
            w.On("a3_forgave", rt => rt.StartCoroutine(TamsinForgiven(rt)));
            // Dad's journal: the Keeper comes for him (Breakdown, StoryMoments, runs on the same flag)
            w.On("a3_chapel", rt => rt.StartCoroutine(ChapelTaken(rt)));
            // Elis answered: the grate over the sea stairs lifts (Blocker), the well water sinks, a light at the bottom
            w.On("a3_sea_open", rt =>
            {
                if (_font != null) _font.AnimateTo(-1.5f, 6f);
                if (_seaGlow != null) _seaGlow.SetActive(true);
            });
        }

        IEnumerator ChapelTaken(ActRuntime rt)
        {
            if (_daniel == null || !_daniel.activeSelf) yield break;
            yield return new WaitForSeconds(0.3f);     // (the journal pauses the game; this runs once it is closed)
            var at = _daniel.transform.position;
            _chapelDark = true;
            foreach (var f in _chapelFlames) if (f != null) f.Strength = 0.18f;
            Game.Audio.PlayAt("sfx_candle_out", _altarLight, Bus.Effects, 0.9f);
            Game.Audio.PlayAt("sfx_undertow_breath", at + Vector3.up, Bus.Effects, 1f, 0.8f, 1.5f, 20f, true);
            if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.a3_candles"], 2.5f, _altarLight);
            yield return new WaitForSeconds(0.7f);
            Game.Audio.PlayAt("sfx_undertow_pull", at, Bus.Effects, 1f, 1f, 2f, 30f, true);
            rt.Player.Shake(0.55f, 1.3f);
            rt.World.Atmos.Flash(0.25f);
            _daniel.SetActive(false);
            if (_bloodSmear != null) _bloodSmear.SetActive(true);
            if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.a3_dragged"], 4f, at);
            yield return new WaitForSeconds(9f);
            // the Keeper has gone back into the water; Dad's candles come back
            _chapelDark = false;
            foreach (var f in _chapelFlames) if (f != null) f.Strength = 1f;
            Game.Audio.PlayAt("sfx_fire_ignite", _altarLight, Bus.Effects, 0.6f);
        }
    }

    /// <summary>Bobs a small floating thing (or a moored boat) on a water surface.</summary>
    public sealed class Floater : MonoBehaviour
    {
        public WaterSurface Water;
        public float Offset = 0.012f;
        public float Drift = 0.12f;
        public float Rock = 2f;
        float _ph;
        Vector3 _base;
        Quaternion _rot;

        void Start()
        {
            _ph = Random.value * 10f;
            _base = transform.position;
            _rot = transform.rotation;
        }

        void Update()
        {
            float level = Water != null ? Water.Level : _base.y;
            float t = Time.time + _ph;
            if (Water != null && Water.Sea)
            {
                float time=Time.time;
                float wind=MaritimeWeather.Gust(time);
                Vector3 OnWave(Vector3 p) => MaritimeWeather.Swell(p,time,Water.Swell,wind,out _);
                var centre=new Vector3(_base.x,0f,_base.z);
                var along=OnWave(centre+Vector3.forward)-OnWave(centre-Vector3.forward);
                var across=OnWave(centre+Vector3.right)-OnWave(centre-Vector3.right);
                var normal=Vector3.Cross(along,across).normalized;
                transform.position=OnWave(centre)+new Vector3(Drift*Mathf.Sin(t*.21f),level+Offset,Drift*Mathf.Cos(t*.17f));
                transform.rotation=Quaternion.FromToRotation(Vector3.up,normal)*_rot;
                return;
            }
            bool sunk = Water != null && !Water.Sea && level < -0.05f;
            transform.position = new Vector3(_base.x + Mathf.Sin(t * 0.21f) * Drift, sunk ? 0.005f : level + Offset + Mathf.Sin(t * 1.3f) * 0.008f, _base.z + Mathf.Cos(t * 0.17f) * Drift);
            transform.rotation = _rot * Quaternion.Euler(Mathf.Sin(t * 1.1f) * Rock, Drift > 0.05f ? t * 3f : 0f, Mathf.Cos(t * 0.9f) * Rock);
        }
    }

    /// <summary>
    /// A sound that keeps coming back from one place (surf on the quay, a music box nobody wound). Plain one-shots
    /// from the audio pool, replayed after a pause: nothing is parented to the world, so a scene change never
    /// destroys a pooled source.
    /// </summary>
    public sealed class SoundSpot : MonoBehaviour
    {
        public string Clip;
        public float Volume = 0.6f, MinDist = 2f, MaxDist = 25f, GapMin = 1f, GapMax = 4f;
        public Bus Bus = Bus.Ambience;
        AudioSource _src;
        AudioClip _clip;
        float _wait = 1.5f;

        void Update()
        {
            if (Game.Act == null || Game.Audio == null || Game.Paused) return;
            if (_clip == null) _clip = Game.Audio.Clip(Clip);
            if (_clip == null) return;
            bool mine = _src != null && _src.clip == _clip && _src.isPlaying;
            if (mine) return;
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = Random.Range(GapMin, GapMax);
            _src = Game.Audio.PlayAt(Clip, transform.position, Bus, Volume, 1f, MinDist, MaxDist);
        }
    }
}
