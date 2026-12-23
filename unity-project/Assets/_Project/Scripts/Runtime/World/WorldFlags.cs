using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: the hand-made models that are not interactable props, placed once per act after the world is built.
    ///  1. Flags: the Turkish flag on the galleon's stern deck (Act I); Lord Ashcombe's sequined Union Jack painting
    ///     in his hall and the Union flag on the quay's flagpole by the Customs House (Act III, Saltmere is an English
    ///     harbour); in the ship graveyard (Act II) the EU and US flags fly from two modern wrecks - the fog takes
    ///     ships of every age, and the rescue ship of Callum's time (2026, both flags at its mast) lies out there too.
    ///  2. A model pass over spawned code objects: every swinging door leaf becomes the planked door (kapi), every
    ///     hanging lantern the brass lantern (duvar_feneri's lamp), the shifting chairs/stools/barrels/doll their
    ///     models, the ship's bell of Act I the bronze bell. Motion, colliders and lights stay the code's.
    ///  3. Set pieces: furniture and story objects along the walls of rooms where they belong, and ships, houses and
    ///     towers outside the walkable area as silhouettes in the fog. Every spot is checked at runtime (doors,
    ///     items, spawn, blockers, ramps via DressUtil.Clear, and a physics box test against what is already there),
    ///     so a changed room layout skips a piece instead of blocking a path. Decoration only: a missing model or a
    ///     full room simply means that piece is not placed.
    /// </summary>
    public sealed class WorldFlags : MonoBehaviour
    {
        static WorldFlags _inst;
        ActRuntime _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_inst != null) return;
            var go = new GameObject("WorldFlags");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<WorldFlags>();
        }

        void Update()
        {
            var act = Game.Act;
            if (act == null || act == _done || act.World == null || act.Act == null || act.World.Root == null) return;
            _done = act;
            _placed.Clear();
            try
            {
                Physics.SyncTransforms();
                switch (act.Act.Id)
                {
                    case 1: Place(act, "turk_bayragi", "a1_stern", 0.6f, -0.25f, 3.45f, 180f, 1.25f); break;   // the ensign on the taffrail staff, flying astern (yaw = the way the cloth flies)
                    // on the east wall, between the study and bedroom doors: the first thing seen from the porch
                    case 3: Place(act, "tablo_simli_uk", "a3_mhall", 11.97f, 0.5f, 0.9f, -90f, 1f, true); break;
                }
                ModelPass(act.World);
                SetPieces(act);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Undertow] world models: " + ex.Message);
            }
        }

        /// <summary>u, v: position inside the room (metres from its min corner, or 0..1 when relative).</summary>
        static void Place(ActRuntime act, string model, string roomId, float u, float v, float height, float yaw, float scale, bool relativeV = false)
        {
            var room = act.Act.Room(roomId);
            var src = ModelLib.Load(model);
            if (room == null || src == null) return;
            float x = room.Rect.X + u;
            float z = room.Rect.Z + (relativeV ? room.Rect.D * v : v);
            float y = room.FloorAt(x, z) + height;
            var go = Object.Instantiate(src, act.World.Root);
            go.name = "Flag_" + model;
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            if (model.EndsWith("_bayragi")) AimCloth(go, yaw);
            if (model == "turk_bayragi") EnsignWave.Attach(go, yaw, "ensign_tr");   // the real cloth flies in the wind
            if (height < 0.01f)
            {
                // a flag on its own pole: the pole (at the model's origin) is solid
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.5f, 0f);
                bc.size = new Vector3(0.14f, 3.0f, 0.14f);
            }
        }

        /// <summary>
        /// Turns a flag-on-a-pole model about its pole so the cloth flies towards <paramref name="yaw"/> (0 = +Z),
        /// whatever axis the importer gave it (glTF is right-handed, Unity left-handed: the cloth's side can flip).
        /// </summary>
        static void AimCloth(GameObject go, float yaw)
        {
            Renderer cloth = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("kumas") || (r.transform.parent != null && r.transform.parent.name.Contains("kumas"))) { cloth = r; break; }
            if (cloth == null) return;
            var d = cloth.bounds.center - go.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            var want = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float turn = Vector3.SignedAngle(d.normalized, want, Vector3.up);
            go.transform.rotation = Quaternion.AngleAxis(turn, Vector3.up) * go.transform.rotation;
        }

        // ------------------------------------------------------------------ the model pass
        static void ModelPass(World w)
        {
            // door leaves
            foreach (var d in w.Root.GetComponentsInChildren<SwingDoor>(true))
            {
                var leaf = d.transform.Find("hinge/leaf");
                if (leaf != null) ModelLib.DressObject(leaf.gameObject, "kapi", "kapi_kanat", true, new Vector3(0f, 180f, 0f));
            }
            // hanging lanterns (DressUtil.Lantern: a "body" made of iron and glass only)
            foreach (var t in w.Root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "body" || !IsLanternBody(t)) continue;
                var m = ModelLib.DressObject(t.gameObject, "duvar_feneri", "fener");
                if (m != null) NoModelFlame(m);
            }
            // things the unseen fog moves about
            foreach (var d in w.Root.GetComponentsInChildren<Distortable>(true))
            {
                string n = d.name;
                string model = n.Contains("chair") ? "sandalye" : n.Contains("stool") ? "tabure" : n.Contains("barrel") ? "fici"
                    : n.Contains("doll") ? "bebek" : n.Contains("crate") ? "kasa" : n.Contains("chest") ? "deniz_sandigi" : null;
                if (model != null) ModelLib.DressObject(d.gameObject, model);
            }
            // the ship's bell on the foredeck
            var bell = w.Root.Find("ShipBell");
            if (bell != null) ModelLib.DressObject(bell.gameObject, "can");
        }

        static bool IsLanternBody(Transform t)
        {
            if (t.childCount == 0) return false;
            bool glass = false;
            for (int i = 0; i < t.childCount; i++)
            {
                var n = t.GetChild(i).name;
                if (n == "glass") glass = true;
                else if (n != "iron" && n != "flame") return false;
            }
            return glass;
        }

        /// <summary>The model's flame never flickers and never goes out: the code's flame (or darkness) is used instead.</summary>
        static void NoModelFlame(GameObject m)
        {
            Material black = null;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("alev"))
                    {
                        if (black == null) black = MatLib.Get("black");
                        mats[i] = black;
                        changed = true;
                    }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // ------------------------------------------------------------------ set pieces
        enum Spot { Wall, Floor, Outside }

        struct Piece
        {
            public int Act; public string Room; public string Model; public Vector3 Fit; public Spot Spot; public bool Solid;
            public float U, V, Y, Yaw, Dist;   // Outside: side, place along it, height, yaw, distance beyond the act's bounds
        }

        static Piece W(int act, string room, string model, float x, float y, float z, bool solid = true) =>
            new Piece { Act = act, Room = room, Model = model, Fit = new Vector3(x, y, z), Spot = Spot.Wall, Solid = solid };
        static Piece Fl(int act, string room, string model, float x, float y, float z, bool solid = false) =>
            new Piece { Act = act, Room = room, Model = model, Fit = new Vector3(x, y, z), Spot = Spot.Floor, Solid = solid };
        /// <summary>Outside the walkable area: u = side (0 -X, 1 +X, 2 -Z, 3 +Z), v = 0..1 along that side, dist beyond it.</summary>
        static Piece O(int act, string model, float size, int side, float along, float dist, float y, float yaw) =>
            new Piece { Act = act, Model = model, Fit = new Vector3(0f, 0f, size), Spot = Spot.Outside, U = side, V = along, Y = y, Yaw = yaw, Dist = dist };

        // (fit boxes are the most the model may take: width x height x depth, metres; 0 = free)
        static readonly Piece[] Pieces =
        {
            // Act I - the galleon "Merciful Requiem", 1724
            W(1, "a1_crew", "ranza", 1.95f, 1.7f, 0.9f),
            W(1, "a1_crew", "deniz_sandigi", 0.9f, 0.65f, 0.55f),
            W(1, "a1_capt", "kaptan_masasi", 1.6f, 1.25f, 0.7f),
            W(1, "a1_capt", "dolap", 1.1f, 1.85f, 0.6f),
            W(1, "a1_store", "fici", 0.65f, 0.92f, 0.65f),
            W(1, "a1_store", "kasa", 0.85f, 0.85f, 0.85f),
            Fl(1, "a1_store", "sise", 0f, 0.3f, 0f),
            W(1, "a1_cargo", "top", 0.65f, 0.65f, 1.6f),
            W(1, "a1_cargo", "fici_yigini", 2.0f, 1.2f, 1.1f),
            Fl(1, "a1_cargo", "moloz", 1.8f, 0.55f, 1.7f),
            W(1, "a1_main", "capa", 1.5f, 1.7f, 0.3f),
            W(1, "a1_main", "halat_yigini", 0.95f, 0.35f, 0.8f, false),
            W(1, "a1_fore", "kurek", 0.2f, 2.2f, 0.2f, false),
            W(1, "a1_music", "mumlar", 0f, 0.4f, 0f, false),
            W(1, "a1_surg", "sandalye", 0.45f, 0.95f, 0.45f),
            W(1, "a1_surg", "raf", 1.2f, 1.9f, 0.36f),
            W(1, "a1_nessa", "hamak", 2.2f, 0.45f, 0.75f, false),
            // Act II - the ship graveyard
            W(2, "a2_boat", "iskele_babasi", 1.9f, 1.0f, 0.4f),
            W(2, "a2_boat", "kurek", 0.2f, 2.2f, 0.2f, false),
            Fl(2, "a2_tent", "el_telsizi", 0f, 0.3f, 0f),             // his hand radio (the headphones' cable ends in it)
            W(2, "a2_tent", "fener", 0.25f, 0.45f, 0.2f, false),       // the camp lamp that went out
            W(2, "a2_b", "dumen", 1.2f, 1.6f, 0.55f),
            W(2, "a2_c", "ab_bayragi", 1.6f, 3.1f, 0.3f, false),       // a modern wreck's ensign
            W(2, "a2_c", "halat_yigini", 0.95f, 0.35f, 0.8f, false),
            W(2, "a2_d", "abd_bayragi", 1.6f, 3.1f, 0.3f, false),
            W(2, "a2_d", "capa", 1.5f, 1.7f, 0.3f),
            W(2, "a2_e", "balik_agi", 1.9f, 1.9f, 0.25f, false),
            W(2, "a2_e", "fici", 0.65f, 0.92f, 0.65f),
            W(2, "a2_e", "kasa", 0.85f, 0.85f, 0.85f),
            W(2, "a2_hulk", "flama_zipkin", 0.9f, 1.6f, 0.2f, false),
            W(2, "a2_cove", "sandalye", 0.45f, 0.95f, 0.45f),          // someone kept a fire and a chair for him
            O(2, "kalyon", 30f, 0, 0.35f, 30f, -3.2f, 80f),            // the Merciful Requiem, far off in the fog
            O(2, "kurtarma_gemisi", 35f, 1, 0.55f, 24f, -2.2f, -15f),  // the rescue ship of 2026: it found the fog
            O(2, "batik_govde", 22f, 0, 0.7f, 14f, -1.5f, 10f),
            O(2, "vera_tekne", 13f, 1, 0.12f, 14f, -0.9f, 30f),       // the family's boat, 1997, Dad came in it
            O(2, "direk", 12f, 1, 0.85f, 12f, -1.0f, 70f),
            O(2, "yelken", 4.4f, 0, 0.5f, 9f, -0.6f, 95f),
            O(2, "govde_duvar", 4f, 1, 0.3f, 8f, -0.8f, 0f),
            O(2, "guverte_zemin", 4f, 0, 0.15f, 7f, -0.35f, 25f),     // a piece of deck afloat
            // Act III - Saltmere
            W(3, "a3_dock", "uk_bayragi", 1.6f, 3.1f, 0.3f, false),    // the Customs flag
            W(3, "a3_dock", "liman_tabelasi", 1.5f, 3.8f, 0.3f, false),
            W(3, "a3_dock", "ad_levhasi", 1.1f, 1.6f, 0.3f, false),
            W(3, "a3_tavern", "masa", 1.5f, 0.8f, 0.8f),
            W(3, "a3_tavern", "sandalye", 0.45f, 0.95f, 0.45f),
            W(3, "a3_tavern", "tabure", 0.38f, 0.48f, 0.36f),
            W(3, "a3_tavern", "fici", 0.65f, 0.92f, 0.65f),
            W(3, "a3_house", "dolap", 1.1f, 1.85f, 0.6f),
            W(3, "a3_house", "masa", 1.3f, 0.78f, 0.75f),
            W(3, "a3_ware", "fici_yigini", 2.0f, 1.2f, 1.1f),
            W(3, "a3_ware", "kasa", 0.85f, 0.85f, 0.85f),
            W(3, "a3_ware", "halat_yigini", 0.95f, 0.35f, 0.8f, false),
            W(3, "a3_study", "raf", 1.2f, 1.9f, 0.36f),
            W(3, "a3_chapel", "sapel", 5.0f, 4.2f, 2.4f),               // the apse with the coloured glass
            W(3, "a3_chapel", "mumlar", 0f, 0.4f, 0f, false),
            Fl(3, "a3_study", "parke_zemin", 3.2f, 0f, 3.2f),
            O(3, "saat_kulesi", 18f, 3, 0.5f, 16f, 0f, 180f),          // Saltmere's clock over the roofs
            O(3, "liman_evi", 12.3f, 0, 0.3f, 7f, 0f, 90f),
            O(3, "liman_evi", 12.3f, 1, 0.6f, 9f, 0f, -90f),
            O(3, "liman_evi", 12.3f, 0, 0.75f, 8f, 0f, 90f),
            // Act IV - the temple
            W(4, "a4_nave", "tapinak_sutun", 0.95f, 4.1f, 0.95f),
            W(4, "a4_nave", "tapinak_sutun", 0.95f, 4.1f, 0.95f),
            W(4, "a4_nave", "heykel", 1.2f, 3.4f, 1.2f),
            Fl(4, "a4_hall", "kask_kamerasi", 0f, 0.05f, 0f),          // a helmet camera, dropped: Callum's
            W(4, "a4_hall", "moloz", 1.8f, 0.55f, 1.7f),
            W(4, "a4_hall", "tas_duvar", 3.0f, 2.3f, 0.35f),
            W(4, "a4_cross", "heykel_3d", 1.5f, 3.2f, 1.5f),
            W(4, "a4_cross", "tapinak_heykeli", 0.8f, 2.9f, 0.6f),
            W(4, "a4_gal", "tapinak_heykeli_3d", 1.5f, 3.8f, 1.5f),
            W(4, "a4_gal", "tapinak_sutun", 0.95f, 4.1f, 0.95f),
            W(4, "a4_altar", "tapinak_sunak", 5.2f, 5.7f, 5.1f),
            W(4, "a4_altar", "tapinak_mizragi", 0.55f, 3.5f, 0.2f, false),
        };

        static readonly List<(Vector3 p, float r)> _placed = new List<(Vector3, float)>();

        static void SetPieces(ActRuntime act)
        {
            var w = act.World;
            int n = 0;
            for (int i = 0; i < Pieces.Length; i++)
            {
                var pc = Pieces[i];
                if (pc.Act != act.Act.Id) continue;
                var rng = new Rng(Rng.Hash(pc.Model + "_" + pc.Room + "_" + i));
                bool ok = pc.Spot == Spot.Outside ? Outside(act, pc) : InRoom(act, w, pc, rng);
                if (ok) n++;
            }
            Debug.Log("[Undertow] set pieces placed in act " + act.Act.Id + ": " + n);
        }

        static bool InRoom(ActRuntime act, World w, Piece pc, Rng rng)
        {
            var room = act.Act.Room(pc.Room);
            if (room == null || room.IsRamp || ModelLib.Load(pc.Model) == null) return false;
            var fit = pc.Fit;
            // the footprint the fitted model may take (a free axis counts as the model's own proportion: be generous)
            float fx = fit.x > 0f ? fit.x : 0.45f, fz = fit.z > 0f ? fit.z : 0.45f, fy = fit.y > 0f ? fit.y : 1f;
            float r = Mathf.Max(fx, fz) * 0.5f;
            if (Mathf.Min(room.Rect.W, room.Rect.D) < fz * 2f + 1.6f && pc.Solid) return false;   // keep narrow places open
            var spots = new List<(Vector3 pos, Quaternion rot)>();
            if (pc.Spot == Spot.Wall)
                spots = DressUtil.WallSpots(w, room, fx + 0.5f, fz * 0.5f + 0.1f, rng);
            if (pc.Spot == Spot.Floor || spots.Count == 0)
                for (int k = 0; k < 12; k++)
                {
                    float x = room.Rect.X + rng.Range(1.0f + r, Mathf.Max(1.0f + r, room.Rect.W - 1.0f - r));
                    float z = room.Rect.Z + rng.Range(1.0f + r, Mathf.Max(1.0f + r, room.Rect.D - 1.0f - r));
                    spots.Add((new Vector3(x, room.FloorAt(x, z), z), Quaternion.Euler(0f, rng.Range(0f, 360f), 0f)));
                }
            // shuffle a little so two pieces of a room do not take the first spot in turn
            for (int k = spots.Count - 1; k > 0; k--)
            {
                int j = rng.Range(0, k + 1);
                var t = spots[k]; spots[k] = spots[j]; spots[j] = t;
            }
            foreach (var (pos, rot) in spots)
            {
                if (!room.Rect.Contains(pos.x, pos.z)) continue;
                if (!DressUtil.Clear(w, pos, r)) continue;
                bool near = false;
                foreach (var (p, pr) in _placed) if (Flat(p - pos) < pr + r + 0.3f) { near = true; break; }
                if (near) continue;
                var half = new Vector3(fx * 0.5f - 0.04f, fy * 0.5f - 0.06f, fz * 0.5f - 0.04f);
                if (Physics.CheckBox(pos + Vector3.up * (fy * 0.5f + 0.1f), Vector3.Max(half, Vector3.one * 0.02f), rot, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) continue;
                var go = ModelLib.Place(pc.Model, w.Root, pos, rot, fit, pc.Solid);
                if (go == null) return false;
                go.name = "Set_" + pc.Model;
                if (pc.Model.EndsWith("_bayragi"))
                {
                    string cloth=pc.Model=="ab_bayragi" ? "ensign_eu" :
                        pc.Model=="abd_bayragi" ? "ensign_us" : "ensign_uk";
                    EnsignWave.Attach(go,180f,cloth);
                }
                _placed.Add((pos, r));
                return true;
            }
            return false;
        }

        /// <summary>Beyond the walkable area, in the water or the fog: never in reach, never in the way.</summary>
        static bool Outside(ActRuntime act, Piece pc)
        {
            if (ModelLib.Load(pc.Model) == null || act.Act.Rooms.Count == 0) return false;
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var rm in act.Act.Rooms)
            {
                minX = Mathf.Min(minX, rm.Rect.X); minZ = Mathf.Min(minZ, rm.Rect.Z);
                maxX = Mathf.Max(maxX, rm.Rect.X + rm.Rect.W); maxZ = Mathf.Max(maxZ, rm.Rect.Z + rm.Rect.D);
            }
            float dist = pc.Dist;
            float yaw = pc.Yaw;
            float size = pc.Fit.z;
            Vector3 p;
            switch ((int)pc.U)
            {
                case 0: p = new Vector3(minX - dist - size * 0.25f, pc.Y, Mathf.Lerp(minZ, maxZ, pc.V)); break;
                case 1: p = new Vector3(maxX + dist + size * 0.25f, pc.Y, Mathf.Lerp(minZ, maxZ, pc.V)); break;
                case 2: p = new Vector3(Mathf.Lerp(minX, maxX, pc.V), pc.Y, minZ - dist - size * 0.25f); break;
                default: p = new Vector3(Mathf.Lerp(minX, maxX, pc.V), pc.Y, maxZ + dist + size * 0.25f); break;
            }
            // no room may come within reach of it
            foreach (var rm in act.Act.Rooms)
                if (rm.Rect.Expanded(size * 0.5f + 2f).Contains(p.x, p.z)) return false;
            var go = ModelLib.Place(pc.Model, act.World.Root, p, Quaternion.Euler(0f, yaw, 0f), new Vector3(size, size, size), false);
            if (go == null) return false;
            go.name = "Far_" + pc.Model;
            return true;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
