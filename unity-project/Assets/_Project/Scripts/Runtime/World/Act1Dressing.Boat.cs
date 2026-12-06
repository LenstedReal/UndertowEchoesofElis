using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0, the start of Act I (1997): Vera, the family's little sailing boat, moored at the galleon's port quarter,
    /// and the galleon's old boarding gangway that climbs along the hull to the entry port in the stern deck's bulwark.
    /// Elis wakes up alone in the cockpit: Mum's music box still plays on the companionway step, Mum's radio crackles
    /// on the bench, a storm lantern burns on the cabin roof. Her right boot sticks at the foot of the gangway and stays
    /// there. The boat model (vera_tekne, 9 m, bow along its +z) is turned so its bow points away from the galleon's
    /// stern (world -z) and its open stern faces the gangway; it only dresses the rooms, the colliders are the level's.
    /// Also here: the characters Act I stages (Tamsin glimpsed in her cabin, the Keeper on the water, Merrow in his bunk).
    /// </summary>
    public sealed partial class Act1Dressing
    {
        // the boat model's origin in the world: its centre line, the bottom of its keel, the middle of its length
        const float BoatX = -2.0f, BoatZ = -0.9f;
        const float BoatDeckModel = 2.03f;                                        // deck height in the model
        static float BoatFloor => Act1Content.BoatFloor;                           // walking height in the cockpit
        static readonly Vector3 BootSpot = new Vector3(-1.72f, Act1Content.BoatFloor + 0.03f, 2.56f);

        Transform _bootProp;

        /// <summary>The boat, its gear, the gangway and the entry port (called from Dress).</summary>
        void Boat(World w, GameState state)
        {
            var rng = _rng;
            float deck = BoatFloor;

            // ---- the boat: a pivot at the waterline so it can roll a little on the swell
            var pivot = new GameObject("Vera").transform;
            pivot.SetParent(w.Root, false);
            pivot.position = new Vector3(BoatX, Sea, BoatZ);
            var model = ModelLib.Load("vera_tekne");
            if (model != null)
            {
                var boat = Object.Instantiate(model, pivot);
                boat.name = "vera_tekne";
                foreach (var c in boat.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                boat.transform.position = new Vector3(BoatX, deck - BoatDeckModel, BoatZ);
                boat.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (var r in boat.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                // moored: the sails are down (the model has none raised), the main is furled on the boom forward of
                // the cockpit, so nothing stands in the player's face at the start
                var furl = new PropMesh();
                furl["sail_light"].Cylinder(new Vector3(0f, deck - Sea + 0.14f, -0.8f), Quaternion.Euler(90f, 0f, 0f), 2.2f, 0.13f, 0.07f, 10, true);
                furl["rope"].Cylinder(new Vector3(0f, deck - Sea + 0.14f, -0.2f), Quaternion.Euler(90f, 0f, 0f), 0.03f, 0.14f, 0.14f, 10, false);
                furl["rope"].Cylinder(new Vector3(0f, deck - Sea + 0.14f, 0.6f), Quaternion.Euler(90f, 0f, 0f), 0.03f, 0.12f, 0.12f, 10, false);
                furl.Spawn("vera_furled_main", pivot, Vector3.zero, Quaternion.identity);
            }
            else
            {
                // no model: a plain hull and deck so the cockpit is never a floor floating in the air
                var pm = new PropMesh();
                pm["hull"].Box(new Vector3(0f, deck - Sea - 0.45f, 0f), new Vector3(2.9f, 0.9f, 8.4f), Quaternion.identity);
                pm["deck"].Box(new Vector3(0f, deck - Sea - 0.02f, 0f), new Vector3(2.8f, 0.04f, 8.2f), Quaternion.identity);
                pm["hull"].Box(new Vector3(0f, deck - Sea + 0.22f, -0.4f), new Vector3(1.7f, 0.45f, 2.6f), Quaternion.identity);
                pm.Spawn("vera_fallback", pivot, Vector3.zero, Quaternion.identity);   // Spawn takes local coordinates
            }
            var roll = pivot.gameObject.AddComponent<Sway>();
            roll.Amp = 0.35f;
            roll.Speed = 0.45f;

            // ---- in the cockpit: benches along both sides, the companionway into the cabin with a step under it
            var cb = w.Kit.B("a1_boat", "wood", 1f);
            var cd = w.Kit.B("a1_boat", "wood_dark", 1f);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side < 0 ? -3.16f : -0.86f;
                float wdt = side < 0 ? 0.32f : 0.26f;
                cb.Box(new Vector3(x, deck + 0.4f, 1.85f), new Vector3(wdt, 0.05f, 1.5f), Quaternion.identity);
                cd.Box(new Vector3(x - side * (wdt * 0.5f - 0.02f), deck + 0.19f, 1.85f), new Vector3(0.03f, 0.38f, 1.5f), Quaternion.identity);
                w.Kit.Collider(new Vector3(x, deck + 0.21f, 1.85f), new Vector3(wdt, 0.42f, 1.5f));
            }
            // a cushion and Dad's oilskin left on the port bench
            w.Kit.Box("a1_boat", "cloth_blue", new Vector3(-3.15f, deck + 0.45f, 1.35f), new Vector3(0.28f, 0.05f, 0.42f), Quaternion.Euler(0f, 4f, 0f));
            w.Kit.Box("a1_boat", "cloth", new Vector3(-3.12f, deck + 0.44f, 2.38f), new Vector3(0.3f, 0.06f, 0.36f), Quaternion.Euler(3f, -12f, 4f));
            // companionway: a dark doorway in the cabin's aft face, warm light from the cabin below
            cd.Box(new Vector3(BoatX, deck + 0.22f, 0.99f), new Vector3(0.72f, 0.44f, 0.03f), Quaternion.identity, 55);
            w.Kit.Box("a1_boat", "black", new Vector3(BoatX, deck + 0.24f, 1.005f), new Vector3(0.52f, 0.36f, 0.01f), Quaternion.identity);
            w.Kit.Box("a1_boat", "glow_warm", new Vector3(BoatX, deck + 0.1f, 1.0f), new Vector3(0.48f, 0.06f, 0.012f), Quaternion.identity);
            cb.Box(new Vector3(BoatX, deck + 0.16f, 1.13f), new Vector3(0.6f, 0.32f, 0.26f), Quaternion.identity);
            w.Kit.Collider(new Vector3(BoatX, deck + 0.16f, 1.13f), new Vector3(0.6f, 0.32f, 0.26f));
            // a coil of sheet rope, a bucket and a child's raincoat hood thrown on the cockpit sole
            Props.RopeCoil(0.22f).BakeInto(w.Kit, "a1_boat", new Vector3(-1.32f, deck, 2.3f), Quaternion.identity);
            var bucket = new PropMesh();
            bucket["cloth_red"].Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.1f, 0f), new Vector2(0.13f, 0.22f), new Vector2(0.115f, 0.22f), new Vector2(0.088f, 0.015f), new Vector2(0f, 0.015f) }, 12);
            bucket["iron"].Tube(new[] { new Vector3(-0.13f, 0.21f, 0f), new Vector3(0f, 0.3f, 0f), new Vector3(0.13f, 0.21f, 0f) }, 0.004f, 4, 0.2f);
            bucket.BakeInto(w.Kit, "a1_boat", new Vector3(-2.75f, deck, 1.25f), Quaternion.Euler(0f, 25f, 0f));

            // ---- fenders between the boat and the galleon, mooring lines up to the big ship
            var rope = w.Kit.B("a1_boat", "rope", 0.4f);
            foreach (float z in new[] { -0.15f, 1.05f, 2.25f })
            {
                var top = new Vector3(-0.66f, deck + 0.6f, z);
                var f = new Vector3(-0.55f, deck - 0.42f, z);
                rope.Rope(top, f + Vector3.up * 0.3f, 0.02f, 0.008f, 3);
                w.Kit.B("a1_boat", "cloth_blue").Cylinder(f - Vector3.up * 0.25f, Quaternion.identity, 0.55f, 0.11f, 0.11f, 10);
            }
            rope.Rope(new Vector3(BoatX, deck + 0.35f, -5.1f), new Vector3(0.35f, 1.0f, -0.25f), 0.7f, 0.016f, 14);
            rope.Rope(new Vector3(-1.32f, deck + 0.2f, 3.3f), new Vector3(-0.5f, -0.45f, 6.1f), 0.5f, 0.016f, 12);

            // ---- the gangway: stringers, cleats, struts to the hull and chains up to the bulwark
            var gw = w.Act.Room("a1_gangway");
            if (gw != null)
            {
                float z0 = gw.Rect.Z, z1 = gw.Rect.MaxZ, y0 = gw.Floor, y1 = gw.FloorTo;
                float run = z1 - z0, rise = y1 - y0;
                float len = Mathf.Sqrt(run * run + rise * rise);
                var slope = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f);
                var gb = w.Kit.B("a1_gangway", "wood_dark", 1f);
                foreach (float x in new[] { gw.Rect.X + 0.04f, gw.Rect.MaxX - 0.04f })
                {
                    var mid = new Vector3(x, (y0 + y1) * 0.5f - 0.06f, (z0 + z1) * 0.5f);
                    gb.Box(mid, new Vector3(0.09f, 0.24f, len + 0.3f), slope);
                }
                for (float d = 0.25f; d < len - 0.1f; d += 0.38f)
                {
                    float t = d / len;
                    var p = new Vector3(gw.Rect.X + gw.Rect.W * 0.5f, y0 + rise * t + 0.018f, z0 + run * t);
                    gb.Box(p, new Vector3(gw.Rect.W - 0.16f, 0.035f, 0.05f), slope);
                }
                // struts from the hull under the outer edge, and chains from the bulwark to the inner edge
                var chain = w.Kit.B("a1_gangway", "iron", 0.3f);
                for (float z = z0 + 2.0f; z < z1 - 0.8f; z += 2.6f)
                {
                    float y = gw.FloorAt(0f, z);
                    var under = new Vector3(gw.Rect.X + 0.1f, y - 0.2f, z);
                    var hull = new Vector3(L(z, Mathf.Max(-4.9f, y - 1.3f)).x - 0.02f, Mathf.Max(-4.9f, y - 1.3f), z);
                    gb.Box((under + hull) * 0.5f, new Vector3(0.08f, 0.1f, (hull - under).magnitude), Quaternion.LookRotation(hull - under, Vector3.up));
                    gb.Box(new Vector3((gw.Rect.X + hull.x) * 0.5f, y - 0.16f, z), new Vector3(hull.x - gw.Rect.X, 0.08f, 0.1f), Quaternion.identity);
                    var bulwark = new Vector3(L(z, 0f).x - 0.04f, 1.05f, z);
                    chain.Rope(bulwark, new Vector3(gw.Rect.MaxX + 0.04f, y + 0.95f, z), 0.15f, 0.014f, 10);
                    w.Kit.Box("a1_gangway", "iron", bulwark, new Vector3(0.08f, 0.08f, 0.08f));
                }
                // lashings where the foot rests on the boat's transom
                rope.Rope(new Vector3(gw.Rect.X + 0.05f, y0 + 0.62f, 3.45f), new Vector3(BoatX - 0.6f, deck + 0.05f, 3.2f), 0.06f, 0.012f, 4);
                rope.Rope(new Vector3(gw.Rect.MaxX - 0.05f, y0 + 0.62f, 3.45f), new Vector3(BoatX + 0.6f, deck + 0.05f, 3.2f), 0.06f, 0.012f, 4);
            }

            // ---- the entry port: two posts in the gap of the bulwark, brackets under the landing
            var en = w.Act.Room("a1_entry");
            if (en != null)
            {
                var eb = w.Kit.B("a1_entry", "wood_dark", 1f);
                foreach (float z in new[] { en.Rect.Z - 0.08f, en.Rect.MaxZ + 0.08f })
                {
                    eb.Box(new Vector3(-0.1f, 0.8f, z), new Vector3(0.2f, 1.6f, 0.16f), Quaternion.identity);
                    eb.Box(new Vector3(-0.1f, 1.64f, z), new Vector3(0.26f, 0.08f, 0.22f), Quaternion.identity);
                    w.Kit.Collider(new Vector3(-0.1f, 0.8f, z), new Vector3(0.2f, 1.6f, 0.16f));
                }
                for (float x = en.Rect.X + 0.3f; x < -0.3f; x += 0.9f)
                {
                    var a = new Vector3(x, -0.32f, en.Rect.Z + en.Rect.D * 0.5f);
                    var b = new Vector3(L(a.z, -1.7f).x - 0.02f, -1.7f, a.z);
                    eb.Box((a + b) * 0.5f, new Vector3(0.1f, 0.12f, (b - a).magnitude), Quaternion.LookRotation(b - a, Vector3.up));
                }
            }

            // ---- the boot that stays behind (shown once a1_boot is set)
            _bootProp = MakeBoot(w);
            if (_bootProp != null) _bootProp.gameObject.SetActive(state.Has("a1_boot"));
            w.On("a1_boot", rt =>
            {
                if (_bootProp != null) _bootProp.gameObject.SetActive(true);
                Game.Audio.PlayAt("sfx_crate_scrape", BootSpot, Bus.Effects, 0.45f, 1.6f, 1f, 12f);
                Game.Audio.PlayAt("sfx_drip_2", BootSpot, Bus.Effects, 0.8f, 0.8f, 1f, 12f);
                if (rt.Player != null) rt.Player.Shake(0.08f, 0.35f);
                if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.boot_stuck"], 3.2f, BootSpot);
            });

            DressUtil.Puddles(w, w.Act.Room("a1_entry"), 2, rng);
        }

        /// <summary>Elis's right rain boot, wedged on its side where the gangway meets the cockpit sole.</summary>
        static Transform MakeBoot(World w)
        {
            var root = new GameObject("ElisBoot").transform;
            root.SetParent(w.Root, false);
            root.position = BootSpot;
            root.rotation = Quaternion.Euler(0f, 38f, 76f);
            var src = ModelLib.Load("lastik_cizme");
            if (src != null)
            {
                var b = Object.Instantiate(src, root);
                b.transform.localPosition = Vector3.zero;
                b.transform.localRotation = Quaternion.identity;
                foreach (var c in b.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            }
            else
            {
                var pm = new PropMesh();
                pm["cloth_red"].Cylinder(Vector3.zero, Quaternion.identity, 0.24f, 0.05f, 0.055f, 10);
                pm["cloth_red"].Box(new Vector3(0f, 0.03f, 0.06f), new Vector3(0.09f, 0.06f, 0.16f), Quaternion.identity);
                pm.Spawn("boot", root, Vector3.zero, Quaternion.identity);
            }
            return root;
        }

        /// <summary>Lights, item models and sounds of the boat and the gangway (called from Light, after the items exist).</summary>
        void BoatLight(World w, GameState state)
        {
            float deck = BoatFloor;
            // the cabin lamp below, glowing up through the companionway, and Mum's storm lantern on the cabin roof
            var below = LightKit.Point("vera_cabin_glow", w.Root, new Vector3(BoatX, deck + 0.05f, 0.75f), LightKit.Lantern, 180f, 4f, false, false, 0.6f, 0.05f);
            var bf = below.gameObject.AddComponent<Flicker>();
            bf.Target = below; bf.Base = 180f; bf.Amount = 0.06f; bf.Speed = 3f;
            w.FlickerLights.Add(below);
            var lamp = new Vector3(-1.45f, deck + 0.47f, 0.55f);
            Props.HangingLantern(true).BakeInto(w.Kit, "a1_boat", lamp + Vector3.up * 0.36f, Quaternion.Euler(0f, 30f, 0f), 0.9f);
            var lantern = LightKit.Point("vera_lantern", w.Root, lamp + Vector3.up * 0.2f, LightKit.Lantern, 320f, 7f, true, true, 1f, 0.04f);
            var lf = lantern.gameObject.AddComponent<Flicker>();
            lf.Target = lantern; lf.Base = 320f; lf.Amount = 0.12f; lf.Wind = 0.7f;
            w.FlickerLights.Add(lantern);
            w.LightZones.Add(new LightZone { Pos = new Vector3(BoatX, deck + 0.9f, 1.7f), Radius = 2.6f, Safe = true });
            // a lantern at the head of the gangway: the way up is the light
            var head = DressUtil.Lantern(w, "entry_lantern", new Vector3(-0.1f, 2.15f, 10.32f), true, 300f, 7f, true, false, 2.2f);
            if (head != null) w.LightZones.Add(new LightZone { Pos = new Vector3(-0.8f, 0.9f, 11.2f), Radius = 2.4f, Safe = false });
            w.Kit.Box("a1_entry", "iron", new Vector3(-0.1f, 2.48f, 10.38f), new Vector3(0.03f, 0.03f, 0.2f));
            w.Kit.Box("a1_entry", "wood_dark", new Vector3(-0.1f, 2.0f, 10.42f), new Vector3(0.12f, 0.9f, 0.12f));

            // the items' own models (the default item has no visuals); a pickup hides its children with it
            var box = ItemModel(w, "a1_musicbox", "muzik_kutusu", new Vector3(0f, -0.18f, 0f), 0f, 1f);
            if (box == null) ItemProp(w, "a1_musicbox", Props.MusicBox(105f, true), new Vector3(0f, -0.18f, 0f));
            var radio = ItemModel(w, "a1_radio", "el_telsizi", new Vector3(0f, 0f, 0f), 0f, 1f);
            if (radio != null) radio.position = new Vector3(-3.1f, deck + 0.425f, 1.95f);
            else
            {
                var pm = new PropMesh();
                pm["darkmetal"].Box(new Vector3(0f, 0.11f, 0f), new Vector3(0.07f, 0.22f, 0.045f), Quaternion.identity);
                pm["black"].Cylinder(new Vector3(0.022f, 0.22f, 0f), Quaternion.identity, 0.16f, 0.006f, 0.004f, 6);
                var r = ItemProp(w, "a1_radio", pm, Vector3.zero);
                if (r != null) r.position = new Vector3(-3.1f, deck + 0.425f, 1.95f);
            }

            // the music box plays and the radio hisses until they are taken (only once the chapter has begun)
            var fx = new GameObject("VeraSounds").AddComponent<Act1BoatFx>();
            fx.transform.SetParent(w.Root, false);
            fx.Box = w.ItemPoint(w.Act.Item("a1_musicbox"));
            fx.Radio = new Vector3(-3.1f, deck + 0.55f, 1.95f);
            fx.BoxTaken = state.Has("a1_musicbox");
            fx.RadioTaken = state.Has("a1_radio");
            w.On("a1_musicbox", rt => fx.StopBox());
            w.On("a1_radio", rt => fx.StopRadio());
        }

        /// <summary>Puts a model from Resources/Undertow/Models under an item's root (local offset, yaw, scale).</summary>
        static Transform ItemModel(World w, string itemId, string model, Vector3 local, float yaw, float scale)
        {
            if (!w.Items.TryGetValue(itemId, out var ia) || ia == null) return null;
            var src = ModelLib.Load(model);
            if (src == null) return null;
            var go = Object.Instantiate(src, ia.transform);
            go.name = "model_" + model;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            ia.Visuals = ia.GetComponentsInChildren<Renderer>();
            return go.transform;
        }

        static Transform ItemProp(World w, string itemId, PropMesh pm, Vector3 local)
        {
            if (!w.Items.TryGetValue(itemId, out var ia) || ia == null) return null;
            var go = pm.Spawn("prop", ia.transform, local, Quaternion.identity);
            ia.Visuals = ia.GetComponentsInChildren<Renderer>();
            return go.transform;
        }

        // ------------------------------------------------------------------ staged characters
        /// <summary>Merrow in his bunk, Tamsin glimpsed in her cabin, the Keeper standing on the water.</summary>
        void StageCharacters(World w, GameState state)
        {
            // Captain Merrow came back to his ship to wait for Hester, and lay down in his box bed to wait.
            CharacterStage.Spawn("karakter_merrow", w.Root, new Vector3(4.62f, 0.5f, 102.15f), 0f, StagePose.Lie, StageMode.Still);
            // Mum as she was that night, at the far rail of the stern deck, facing the girl coming over the side:
            // the thing that wears her voice. Gone the moment she is looked at, before any word.
            if (!state.Has("a1_log_stern"))
                CharacterStage.Spawn("karakter_vera_genc", w.Root, new Vector3(14.6f, 0f, 1.6f), -120f, StagePose.Stand, StageMode.Ghost);

            // Tamsin, for a moment, inside the cabin across the corridor once the bells have opened its door
            System.Action<ActRuntime> tamsin = rt =>
            {
                if (rt != null && rt.State.Has("a1_letter")) return;
                CharacterStage.Spawn("karakter_tamsin", w.Root, new Vector3(13.0f, G, 44.3f), -90f, StagePose.Stand, StageMode.Ghost);
            };
            if (state.Has("a1_music") && !state.Has("a1_letter")) tamsin(null);
            else if (!state.Has("a1_music")) w.On("a1_music", tamsin);

            // the Keeper, the first time: far out on the water off the port side, only standing there, looking
            if (!state.Has("a1_keeper_seen"))
            {
                var watch = new GameObject("KeeperOnTheWater").AddComponent<Act1KeeperGlimpse>();
                watch.transform.SetParent(w.Root, false);
                watch.Sea = Sea;
            }
        }
    }

    /// <summary>
    /// The boat's sounds: Mum's music box playing the lullaby on the companionway step, and the radio hissing on
    /// the bench. They start when the chapter begins (never under the loading card or the intro) and stop when
    /// each thing is taken. Muted while the game is paused.
    /// </summary>
    public sealed class Act1BoatFx : MonoBehaviour
    {
        public Vector3 Box, Radio;
        public bool BoxTaken, RadioTaken;
        AudioSource _box, _radio;
        Transform _boxAt, _radioAt;
        bool _started;

        void Update()
        {
            if (Game.Audio == null) return;
            if (!_started)
            {
                if (Game.Act == null || Game.UI == null || Game.UI.Cinematic || (Game.Flow != null && Game.Flow.Busy)) return;
                _started = true;
                if (!BoxTaken)
                {
                    _boxAt = Point("box", Box);
                    _box = Game.Audio.Loop("mb_lullaby_isabel", _boxAt, Bus.Effects, 0.55f, 1.2f, 14f, true);
                    if (_box != null) _box.time = 0f;
                    if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.musicbox"], 3f, Box);
                }
                if (!RadioTaken)
                {
                    _radioAt = Point("radio", Radio);
                    _radio = Game.Audio.Loop("sfx_radio_static", _radioAt, Bus.Effects, 0.22f, 0.8f, 7f);
                }
            }
            bool mute = Game.Paused;
            if (_box != null) _box.mute = mute;
            if (_radio != null) _radio.mute = mute;
        }

        Transform Point(string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.position = at;
            return t;
        }

        public void StopBox()
        {
            BoxTaken = true;
            if (_box != null && Game.Audio != null)
            {
                Game.Audio.Stop(_box, 0.25f);
                Game.Audio.PlayAt("sfx_radio_click", Box, Bus.Effects, 0.5f, 0.7f, 1f, 8f);
            }
            _box = null;
        }

        public void StopRadio()
        {
            RadioTaken = true;
            if (_radio != null && Game.Audio != null) Game.Audio.Stop(_radio, 0.4f);
            _radio = null;
        }

        void OnDestroy()
        {
            if (Game.Audio == null) return;
            if (_box != null) Game.Audio.Stop(_box);
            if (_radio != null) Game.Audio.Stop(_radio);
        }
    }

    /// <summary>
    /// The first sight of the Keeper (plan: "only a silhouette, far away in the fog; she does nothing, she only looks").
    /// After Tamsin's note has been read, the next time Elis is out on the main or fore deck, a tall figure stands on
    /// the black water off the port side, about fourteen metres out, facing her. It goes the moment it has been seen
    /// for a breath (CharacterStage's Fleeting mode). Once per save.
    /// </summary>
    public sealed class Act1KeeperGlimpse : MonoBehaviour
    {
        public float Sea = -5.2f;
        bool _done;

        void Update()
        {
            if (_done) return;
            var act = Game.Act;
            if (act == null || act.Player == null || act.Room == null || act.State == null) return;
            if (Game.UI.Cinematic || act.Finishing) return;
            if (act.State.Has("a1_keeper_seen")) { _done = true; return; }
            if (!act.State.Has("a1_letter")) return;
            if (act.Room.Id != "a1_main" && act.Room.Id != "a1_fore") return;
            var feet = act.Player.Feet;
            // only while she looks out towards port, so the moment is never spent behind her back
            var fwd = act.Player.Forward;
            if (fwd.x > -0.35f) return;
            _done = true;
            act.State.Set("a1_keeper_seen");
            var at = new Vector3(-13.5f, Sea, Mathf.Clamp(feet.z + fwd.z * 6f, 20f, 50f));
            var face = Quaternion.LookRotation(new Vector3(feet.x - at.x, 0f, feet.z - at.z)).eulerAngles.y;
            CharacterStage.Spawn("karakter_hester_keeper", transform, at, face, StagePose.Stand, StageMode.Fleeting);
            Game.Audio.PlayAt("sfx_whisper_3", at + Vector3.up * 1.5f, Bus.Effects, 0.5f, 0.85f, 3f, 40f);
        }
    }
}
