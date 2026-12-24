using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: the hand-made models (Resources/Undertow/Models/*.glb.bytes, read at runtime by GlbLoader, metres, +Y up,
    /// +Z = the model's front, pivot at the bottom centre unless noted in the contact sheets).
    ///
    /// HOW TO USE (act dressings, story moments):
    ///  - <see cref="Place"/>(model, parent, worldPos, worldRot, fitSize): a static model fitted (uniform scale)
    ///    into a box of fitSize metres (0 on an axis = free), standing with its bottom centre on worldPos, facing
    ///    worldRot * +Z. Gets one simple BoxCollider round what you see (pass collider:false for small things).
    ///    Returns null when the model is missing: always keep working without it.
    ///      ModelLib.Place("fici", w.Root, new Vector3(3f, 0f, 12f), Quaternion.Euler(0, 40, 0), new Vector3(0, 0.95f, 0));
    ///  - <see cref="PlaceOrBake"/>: the same, but falls back to baking your code PropMesh (with the same collider
    ///    DressUtil.Bake would give) when the model is missing. Drop-in for DressUtil.Bake:
    ///      ModelLib.PlaceOrBake("fici", w, chunk, Props.Barrel(0.9f, 0.3f), pos, rot, new Vector3(0.62f, 0.9f, 0.62f));
    ///  - <see cref="DressObject"/>: puts a model over a spawned code object (lantern body, door leaf...) and hides
    ///    the code meshes; the object keeps moving/swaying as before.
    ///  - Characters: use <see cref="CharacterStage.Spawn"/> (never this class directly).
    ///
    /// Interactable props are dressed automatically (<see cref="Dress"/>, called by Interactable.Spawn): the prop is
    /// built the old way (colliders, triggers, moving parts) and then the model is fitted over the code meshes,
    /// which are hidden. Where a prop has a moving part (bell, mirror head, hatch lid, lever arm, dial hands, the
    /// brazier fire) the model is mounted ON that part, or the model's own moving node is moved under it, so every
    /// animation still shows. A missing or failing model simply leaves the old look: a model can never break play.
    /// </summary>
    public static class ModelLib
    {
        enum FitAxis { Max, X, Y, Z, Stretch }
        enum Special { None, Dial, Fire, Lever, Tile }

        /// <summary>One model over one part of an interactable prop.</summary>
        sealed class Fit
        {
            public string File;
            public string Part;        // child (any depth) whose meshes are replaced; null = every mesh of the prop
            public string Mount;       // where the model hangs (it follows that transform); null = Part (or the prop)
            public string Only;        // comma list of model node-name prefixes to keep (others hidden)
            public Vector3 Rot;        // model rotation before fitting (degrees, mount space)
            public FitAxis Axis = FitAxis.Max;
            public bool Ground;        // bottom on the prop's floor (its origin) instead of the old meshes' bottom
            public bool Top;           // top on the old meshes' top (things that hang: bells)
            public float Grow = 1f;    // extra size factor after fitting
            public Special Do;
            public string Node;        // Special: the model node that moves (lever arm, flame)
        }

        static Fit F(string file, string part = null) => new Fit { File = file, Part = part };

        // prop id -> models. Checked against Interactable.Spawn: part names are the PropMesh names it spawns.
        static readonly Dictionary<string, Fit[]> PropModels = new Dictionary<string, Fit[]>
        {
            // Each sheet uses its matching story texture from ItemFactory, including in the world.
            { "portrait", new[] { F("cerceve_portre") } },
            { "familytree", new[] { F("soy_agaci") } },
            { "map", new[] { F("harita") } },
            { "sealedletter", new[] { F("mektup") } },
            { "pact", new[] { F("mektup", "pact") } },                       // the quill stays
            { "bunknote", new[] { F("not_kagidi") } },
            { "childnote", new[] { F("not_kagidi") } },
            { "counternote", new[] { F("not_kagidi") } },
            { "pocketwatch", new[] { F("cep_saati") } },                       // hangs on the helm by its chain, face out
            { "wristwatch", new[] { new Fit { File = "kol_saati", Rot = new Vector3(-90f, 0f, 0f) } } },   // lying on the table, face up
            { "locket", new[] { F("halat_yigini", "coil"), F("kolye", "locket") } },
            { "doll", new[] { F("bez_bebek") } },
            { "shellhorn", new[] { F("deniz_kabugu_boru") } },
            { "lens", new[] { F("kaide", "stand"), F("mercek", "lens") } },
            { "pedestal", new[] { F("kaide", "pedestal") } },                  // the bronze plaque and its words stay
            { "logbook", new[] { F("kitap", "book") } },
            { "ledger", new[] { F("kitap", "book") } },
            { "logstand", new[] { F("seyir_defteri") } },
            { "lectern", new[] { F("kursu") } },
            { "oilflask", new[] { F("yag_sisesi") } },
            { "oilskin", new[] { F("yag_sisesi") } },
            { "musicbox", new[] { F("muzik_kutusu", "box") } },
            { "echobox", new[] { new Fit { File = "iki_kutu", Part = "box", Only = "kutu_yanki" } } },
            { "mimicbox", new[] { new Fit { File = "iki_kutu", Part = "box", Only = "kutu_taklit" } } },
            { "twoboxes", new[] { new Fit { File = "iki_kutu", Part = "boxEcho", Only = "kutu_yanki" },
                                  new Fit { File = "iki_kutu", Part = "boxMimic", Only = "kutu_taklit" } } },
            { "bell", new[] { new Fit { File = "can", Part = "bell", Axis = FitAxis.X, Top = true, Grow = 0.85f } } },   // swings with its pivot
            { "surgtable", new[] { F("cerrah_masasi") } },
            { "hook", new[] { new Fit { File = "kanca", Part = "hook", Grow = 1.5f } } },              // the short boat hook
            { "nail", new[] { F("pruva_figuru", "figurehead"), new Fit { File = "civi", Part = "nail", Rot = new Vector3(90f, 0f, 0f) } } },
            { "hatch", new[] { new Fit { File = "ambar_kapagi", Part = "lid", Do = Special.Tile } } },  // lifts with the lid
            { "crate", new[] { F("kasa") } },
            { "debriscrate", new[] { F("kasa", "crate") } },
            { "lever", new[] { new Fit { File = "kol", Axis = FitAxis.Y, Ground = true, Do = Special.Lever, Node = "kol_kolu" } } },
            { "kegs", new[] { new Fit { File = "fici_yigini", Only = "fici_0,fici_1,fici_2" } } },
            { "headphones", new[] { F("kulaklik") } },
            { "rowboat", new[] { F("sandal", "boat") } },
            { "greatmirror", new[] { F("buyuk_ayna", "mirror") } },
            { "sealedchest", new[] { F("muhurlu_sandik") } },
            { "chest", new[] { F("deniz_sandigi") } },
            { "dial", new[] { new Fit { File = "saat_kadrani", Part = "face", Do = Special.Dial } } },
            { "mirror", new[] { new Fit { File = "ayna", Mount = "head", Ground = true, Axis = FitAxis.Y, Grow = 0.85f } } },   // turns with the head
            { "brazier", new[] { new Fit { File = "mangal", Part = "brazier", Axis = FitAxis.Y, Do = Special.Fire, Node = "alev" } } },
            { "taperecorder", new[] { F("kasetcalar") } },
            { "altar", new[] { new Fit { File = "sunak", Axis = FitAxis.X } } },
        };

        /// <summary>Props with no meshes of their own (only a trigger): a model at a fixed size, standing on the floor
        /// under the item point. Act dressings must not place a second model for these items.</summary>
        static readonly Dictionary<string, (string File, Vector3 Size, string Only)> FreeProps = new Dictionary<string, (string, Vector3, string)>
        {
            { "foggate", ("sis_kapisi", new Vector3(3.8f, 0f, 0f), null) },
            { "welly", ("lastik_cizme", new Vector3(0f, 0.25f, 0f), null) },          // Elis's lost right boot (Act IV, a4_boot)
            { "clipbottle", ("sise_kupur", new Vector3(0.3f, 0f, 0f), "sise_2022") },  // the 2022 bottle with its clipping, lying
        };

        static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        /// <summary>The model's hidden template (Instantiate it), or null when it is missing or unreadable.</summary>
        public static GameObject Load(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (Cache.TryGetValue(file, out var g)) return g;
            g = GlbLoader.Load(file);   // Resources/Undertow/Models/<file>.glb.bytes, read by the game itself (no glTF package)
            // Both chest meshes store the lid upright about its centre. Lay it
            // over the box and move its pivot to the rear edge before fitting.
            if (g != null && (file == "deniz_sandigi" || file == "muhurlu_sandik"))
            {
                var lid = Find(g.transform, "kapak_mentese");
                if (lid != null && lid.parent != null)
                {
                    var hinge = new GameObject("ChestHinge").transform;
                    hinge.SetParent(lid.parent, false);
                    hinge.localPosition = lid.localPosition - Vector3.forward * .25f;
                    lid.SetParent(hinge, false);
                    lid.localPosition = Vector3.forward * .25f;
                    lid.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }
            }
            Cache[file] = g;
            if (g == null) Debug.LogWarning("[Undertow] model not found: " + file + " (old look kept)");
            return g;
        }

        /// <summary>Between chapters: drops every loaded model (see <see cref="GlbLoader.UnloadAll"/>).</summary>
        public static void UnloadAll()
        {
            Cache.Clear();
            GlbLoader.UnloadAll();
        }

        // ------------------------------------------------------------------ public placement API
        /// <summary>
        /// A static model fitted into a box of <paramref name="fitSize"/> metres (uniform scale; an axis given as 0 is
        /// not limited; all zero = the model's own size) with its bottom centre on <paramref name="pos"/>, facing
        /// <paramref name="rot"/> * +Z. One BoxCollider round it when <paramref name="collider"/>. Null when missing.
        /// </summary>
        public static GameObject Place(string model, Transform parent, Vector3 pos, Quaternion rot, Vector3 fitSize, bool collider = true)
            => PlaceCore(model, parent, pos, rot, fitSize, collider, null);

        /// <summary><see cref="Place"/> keeping only the model nodes whose names start with one of <paramref name="only"/> (comma list).</summary>
        static GameObject PlaceCore(string model, Transform parent, Vector3 pos, Quaternion rot, Vector3 fitSize, bool collider, string only)
        {
            var src = Load(model);
            if (src == null) return null;
            GameObject root = null;
            try
            {
                root = new GameObject("Model_" + model);
                root.transform.SetParent(parent, false);
                root.transform.SetPositionAndRotation(pos, rot);
                var inst = Object.Instantiate(src, root.transform);
                inst.name = model;
                Strip(inst);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                if (only != null) KeepOnly(inst, only);
                // every renderer still switched on (works under an inactive parent too)
                var rs = new List<Renderer>();
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) if (r.enabled) rs.Add(r);
                if (rs.Count == 0 || !LocalBounds(root.transform, rs, null, out var nb)) { Object.Destroy(root); return null; }
                float k = 1f;
                bool any = false;
                float best = float.MaxValue;
                for (int a = 0; a < 3; a++)
                {
                    if (fitSize[a] <= 0f || nb.size[a] < 1e-4f) continue;
                    best = Mathf.Min(best, fitSize[a] / nb.size[a]);
                    any = true;
                }
                if (any) k = best;
                inst.transform.localScale = Vector3.one * k;
                inst.transform.localPosition = new Vector3(-nb.center.x * k, -nb.min.y * k, -nb.center.z * k);
                Shadows(rs);
                if (collider)
                {
                    var bc = root.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0f, nb.size.y * k * 0.5f, 0f);
                    bc.size = nb.size * k;
                }
                return root;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Undertow] model " + model + " not placed: " + ex.Message);
                if (root != null) Object.Destroy(root);   // no half-built model left in the world
                return null;
            }
        }

        /// <summary>
        /// Drop-in for DressUtil.Bake: the model fitted into <paramref name="fitSize"/> at pos/rot when it exists,
        /// otherwise the code prop baked as before. The collider is <paramref name="col"/> (as DressUtil.Bake) either way.
        /// </summary>
        public static void PlaceOrBake(string model, World w, string chunk, PropMesh fallback, Vector3 pos, Quaternion rot, Vector3 fitSize, Vector3? col = null)
        {
            var go = w != null ? Place(model, w.Root, pos, rot, fitSize, false) : null;
            if (go == null)
            {
                if (w != null && fallback != null) fallback.BakeInto(w.Kit, chunk, pos, rot);
            }
            if (w != null && col.HasValue)
            {
                var c = col.Value;
                w.Kit.Collider(pos + rot * new Vector3(0, c.y * 0.5f, 0), c, rot);
            }
        }

        /// <summary>
        /// Puts <paramref name="model"/> over a spawned code object: fitted (uniform) into the bounds of its meshes,
        /// mounted on it (so it moves with it), the code meshes hidden. <paramref name="only"/>: comma list of model
        /// node prefixes to keep. Returns the model instance, or null (old look kept).
        /// </summary>
        public static GameObject DressObject(GameObject target, string model, string only = null, bool stretch = false, Vector3 rot = default)
        {
            if (target == null) return null;
            var fit = new Fit { File = model, Only = only, Axis = stretch ? FitAxis.Stretch : FitAxis.Max, Rot = rot };
            return Apply(target, fit, target.transform, null);
        }

        // ------------------------------------------------------------------ interactables
        /// <summary>Puts the new model(s) on an interactable prop built by <see cref="Interactable.Spawn"/>.</summary>
        public static void Dress(GameObject go, ItemDef it)
        {
            if (go == null || it == null || it.Prop == null) return;
            if (FreeProps.TryGetValue(it.Prop, out var free))
            {
                // the model stands on the floor under the item point
                var room = Game.Act != null && Game.Act.Act != null ? Game.Act.Act.Room(it.Room) : null;
                float floor = room != null ? room.FloorAt(it.Pos.X, it.Pos.Z) : go.transform.position.y - it.Height;
                var p = go.transform.position;
                var m = PlaceCore(free.File, go.transform, new Vector3(p.x, floor, p.z), go.transform.rotation, free.Size, false, free.Only);
                if (m != null && it.Prop == "welly") m.transform.rotation = go.transform.rotation * Quaternion.Euler(0f, 0f, 8f);   // fallen a little to one side
                return;
            }
            if (!PropModels.TryGetValue(it.Prop, out var fits)) return;
            var ia = go.GetComponent<Interactable>();
            foreach (var f in fits) Apply(go, f, go.transform, ia);
        }

        static GameObject Apply(GameObject go, Fit f, Transform propRoot, Interactable ia)
        {
            try
            {
                var src = Load(f.File);
                if (src == null) return null;
                Transform part = f.Part != null ? Find(go.transform, f.Part) : go.transform;
                if (part == null) return null;
                Transform mount = f.Mount != null ? Find(go.transform, f.Mount) : part;
                if (mount == null) mount = part;

                // the code meshes this model replaces
                var old = new List<Renderer>();
                foreach (var r in part.GetComponentsInChildren<MeshRenderer>(true))
                    if (!IsModel(r.transform) && !IsWriting(r.transform)) old.Add(r);
                if (old.Count == 0) return null;
                if (!LocalBounds(mount, old, null, out var ob)) return null;

                if (f.Do == Special.Tile) return Tile(src, f, mount, ob, old);

                var inst = Object.Instantiate(src, mount);
                inst.name = "model_" + f.File;
                Strip(inst);
                if (f.File == "cizim" && ia != null && ia.Item != null) KeepOneDrawing(inst, ia.Item.Id);
                if (f.Only != null) KeepOnly(inst, f.Only);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(f.Rot);
                inst.transform.localScale = Vector3.one;
                var nr = Visible(inst);
                // the brazier's flame card is not part of the bowl's size
                var skip = f.Do == Special.Fire && f.Node != null ? Find(inst.transform, f.Node) : null;
                if (nr.Count == 0 || !LocalBounds(mount, nr, skip, out var nb)) { Object.Destroy(inst); return null; }

                // scale (in mount space), then sit it where the old meshes were
                Vector3 kv;
                switch (f.Axis)
                {
                    case FitAxis.X: kv = Vector3.one * Ratio(ob.size.x, nb.size.x); break;
                    case FitAxis.Y: kv = Vector3.one * Ratio(ob.size.y, nb.size.y); break;
                    case FitAxis.Z: kv = Vector3.one * Ratio(ob.size.z, nb.size.z); break;
                    case FitAxis.Stretch:
                        kv = new Vector3(Ratio(ob.size.x, nb.size.x), Ratio(ob.size.y, nb.size.y), Ratio(ob.size.z, nb.size.z));
                        break;
                    default:
                        kv = Vector3.one * Ratio(Mathf.Max(ob.size.x, ob.size.y, ob.size.z), Mathf.Max(nb.size.x, nb.size.y, nb.size.z));
                        break;
                }
                if (f.Do == Special.Lever) kv = Vector3.one * Ratio(Mathf.Max(0.9f, ob.max.y - Ground(go.transform, mount)), nb.size.y);
                kv *= f.Grow;
                if (kv.x <= 0f || kv.y <= 0f || kv.z <= 0f || float.IsNaN(kv.x)) { Object.Destroy(inst); return null; }
                // the model's own axes (rotation is applied before scale): map the mount-space factors onto them
                var q = inst.transform.localRotation;
                var ax = q * Vector3.right; var ay = q * Vector3.up; var az = q * Vector3.forward;
                inst.transform.localScale = new Vector3(Dot(kv, ax), Dot(kv, ay), Dot(kv, az));
                var c = Vector3.Scale(nb.center, kv);
                float bottom = nb.min.y * kv.y;
                float floorY = f.Ground || f.Do == Special.Lever ? Ground(go.transform, mount) : ob.min.y;
                float y = f.Top ? ob.max.y - nb.max.y * kv.y : floorY - bottom;
                inst.transform.localPosition = new Vector3(ob.center.x - c.x, y, ob.center.z - c.z);
                // These two assets are authored in metres. Fit the palms to the nail, not the old bowsprit bounds.
                if (f.File == "pruva_figuru" || f.File == "cerrah_masasi")
                {
                    inst.transform.localScale = Vector3.one;
                    inst.transform.localPosition = Vector3.zero;
                }
                Shadows(nr);

                if (ia != null && (f.File == "deniz_sandigi" || f.File == "muhurlu_sandik"))
                    ia.Moving = Find(inst.transform, "ChestHinge");
                switch (f.Do)
                {
                    case Special.Dial: Dial(inst, go.transform, ia); break;
                    case Special.Fire: Fire(inst, f.Node, ia, old); break;
                    case Special.Lever: Lever(inst, f.Node, ia); break;
                }
                foreach (var r in old) r.enabled = false;
                return inst;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Undertow] model " + f.File + " skipped: " + ex.Message);
                return null;
            }
        }

        static float Dot(Vector3 k, Vector3 axis) => Mathf.Abs(axis.x) * k.x + Mathf.Abs(axis.y) * k.y + Mathf.Abs(axis.z) * k.z;
        static float Ratio(float a, float b) => b > 1e-4f ? a / b : 0f;

        /// <summary>The prop's floor (its root's origin) in mount space.</summary>
        static float Ground(Transform propRoot, Transform mount) => mount.InverseTransformPoint(propRoot.position).y;

        /// <summary>The big hatch lid as a grid of hatch panels (one 1.6 m model would be stretched four times).</summary>
        static GameObject Tile(GameObject src, Fit f, Transform mount, Bounds ob, List<Renderer> old)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(ob.size.x / 1.5f));
            int nz = Mathf.Max(1, Mathf.RoundToInt(ob.size.z / 1.5f));
            float cx = ob.size.x / nx, cz = ob.size.z / nz;
            var holder = new GameObject("model_" + f.File + "_grid");
            holder.transform.SetParent(mount, false);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var inst = Object.Instantiate(src, holder.transform);
                    Strip(inst);
                    inst.transform.localRotation = Quaternion.Euler(0f, (i + j) % 2 == 0 ? 0f : 90f, 0f);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localScale = Vector3.one;
                    var nr = Visible(inst);
                    if (!LocalBounds(mount, nr, null, out var nb)) { Object.Destroy(inst); continue; }
                    var k = new Vector3(Ratio(cx * 0.995f, nb.size.x), Ratio(ob.size.y, nb.size.y), Ratio(cz * 0.995f, nb.size.z));
                    if (k.x <= 0f || k.y <= 0f || k.z <= 0f) { Object.Destroy(inst); continue; }
                    var q = inst.transform.localRotation;
                    inst.transform.localScale = new Vector3(Dot(k, q * Vector3.right), Dot(k, q * Vector3.up), Dot(k, q * Vector3.forward));
                    var cell = new Vector3(ob.min.x + cx * (i + 0.5f), ob.min.y, ob.min.z + cz * (j + 0.5f));
                    var c = Vector3.Scale(nb.center, k);
                    inst.transform.localPosition = new Vector3(cell.x - c.x, cell.y - nb.min.y * k.y, cell.z - c.z);
                    Shadows(nr);
                }
            if (holder.transform.childCount == 0) { Object.Destroy(holder); return null; }
            foreach (var r in old) r.enabled = false;
            return holder;
        }

        /// <summary>
        /// The clock face: the model's own hands go onto the dial's moving hands. The code turns a hand with
        /// Euler(0,0,-angle), which seen from the front (+Z) runs anticlockwise; a mirror (scale -1 on X) round the
        /// hand transforms makes the same numbers run clockwise, so the hands read the time on the model's numerals.
        /// </summary>
        static void Dial(GameObject inst, Transform root, Interactable ia)
        {
            if (ia == null || ia.Moving == null) return;
            var mirror = new GameObject("handsMirror").transform;
            mirror.SetParent(root, false);
            mirror.localScale = new Vector3(-1f, 1f, 1f);
            HandOnto(inst, "akrep", ia.Moving, mirror);
            if (ia.Hand2 != null) HandOnto(inst, "yelkovan", ia.Hand2, mirror);
            // the code hands (now inside the mirror) stay hidden; only the model's hands show
            foreach (var r in ia.Moving.GetComponentsInChildren<MeshRenderer>(true)) if (!IsModel(r.transform)) r.enabled = false;
            if (ia.Hand2 != null) foreach (var r in ia.Hand2.GetComponentsInChildren<MeshRenderer>(true)) if (!IsModel(r.transform)) r.enabled = false;
        }

        static void HandOnto(GameObject inst, string node, Transform codeHand, Transform mirror)
        {
            var hand = Find(inst.transform, node);
            if (hand == null) return;
            hand.localRotation = Quaternion.identity;          // the hand as modelled points at 12
            var keepRot = codeHand.localRotation;
            codeHand.SetParent(mirror, false);
            codeHand.localRotation = keepRot;
            var fix = new GameObject("unmirror").transform;
            fix.SetParent(codeHand, false);
            fix.localScale = new Vector3(-1f, 1f, 1f);
            hand.SetParent(fix, true);
        }

        /// <summary>The brazier: the model's flame lives on the fire object the game switches on and off.</summary>
        static void Fire(GameObject inst, string node, Interactable ia, List<Renderer> old)
        {
            var flame = Find(inst.transform, node);
            if (flame == null) return;
            if (ia != null && ia.Moving != null)
            {
                flame.SetParent(ia.Moving, true);
                // the code flame cones go; the model's flame card shows instead (the ember disc too)
                foreach (var r in ia.Moving.GetComponentsInChildren<MeshRenderer>(true)) if (!IsModel(r.transform)) r.enabled = false;
            }
            else flame.gameObject.SetActive(false);
        }

        /// <summary>The lever: the model's arm goes on the moving arm, which is moved to the model's hinge.</summary>
        static void Lever(GameObject inst, string node, Interactable ia)
        {
            var arm = Find(inst.transform, node);
            if (arm == null || ia == null || ia.Moving == null) return;
            foreach (var r in ia.Moving.GetComponentsInChildren<MeshRenderer>(true)) if (!IsModel(r.transform)) r.enabled = false;
            var pivot = ia.Moving;
            var rot = pivot.localRotation;
            pivot.position = arm.position;                     // the arm's own origin is its hinge
            pivot.localRotation = rot;
            arm.SetParent(pivot, true);
        }

        // ------------------------------------------------------------------ helpers
        static void Strip(GameObject inst)
        {
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) Object.Destroy(l);
        }

        static void Shadows(List<Renderer> rs)
        {
            foreach (var r in rs)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        static void Shadows(Renderer[] rs)
        {
            foreach (var r in rs)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        static List<Renderer> Visible(GameObject inst)
        {
            var res = new List<Renderer>();
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && r.gameObject.activeInHierarchy) res.Add(r);
            return res;
        }

        static bool IsModel(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("model_")) return true;
            return false;
        }

        /// <summary>Words printed on a prop (Writing) are never hidden.</summary>
        static bool IsWriting(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("writing_") || t.GetComponent<Writing>() != null) return true;
            return false;
        }

        internal static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var r = Find(root.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        static void KeepOnly(GameObject inst, string prefixes)
        {
            var keep = prefixes.Split(',');
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                bool ok = false;
                var t = r.transform;
                foreach (var k in keep)
                    if (t.name.StartsWith(k) || (t.parent != null && t.parent != inst.transform && t.parent.name.StartsWith(k))) ok = true;
                if (!ok) r.enabled = false;
            }
        }

        /// <summary>Box of the renderers' meshes in <paramref name="space"/> (exact for rotated parts, unlike world AABBs).</summary>
        static bool LocalBounds(Transform space, IList<Renderer> rs, Transform skip, out Bounds b)
        {
            b = new Bounds();
            bool any = false;
            var toSpace = space.worldToLocalMatrix;
            foreach (var r in rs)
            {
                if (r == null || (skip != null && r.transform.IsChildOf(skip))) continue;
                Bounds mb;
                if (r is SkinnedMeshRenderer smr)
                {
                    if (smr.sharedMesh == null) continue;
                    mb = smr.sharedMesh.bounds;
                }
                else
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    mb = mf.sharedMesh.bounds;
                }
                var m = toSpace * r.transform.localToWorldMatrix;
                var c = mb.center; var e = mb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return any;
        }

        static void KeepOneDrawing(GameObject inst, string id)
        {
            int n = 0;
            foreach (char ch in id) if (ch >= '0' && ch <= '9') n = n * 10 + (ch - '0');
            int keep = 1 + Mathf.Abs(n + (id.Length * 7)) % 6;
            string want = "cizim_" + keep;
            Transform kept = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("cizim_") || t.name.Length > 7) continue;
                if (t.name == want) kept = t;
                else t.gameObject.SetActive(false);
            }
            // place the kept sheet at the model origin so the fit uses only it
            if (kept != null) kept.localPosition = new Vector3(0f, kept.localPosition.y, 0f);
        }

        // ------------------------------------------------------------------ characters
        /// <summary>
        /// Skinned character from a model, arms lowered out of the bind (A) pose. World-space aiming, so it does
        /// not depend on how the importer oriented the bone axes. Returns null when the model is missing.
        /// Height = soles to crown in metres. (Story characters: use CharacterStage.Spawn.)
        /// </summary>
        public static GameObject Character(string file, Transform parent, float height)
        {
            var src = Load(file);
            if (src == null) return null;
            var inst = Object.Instantiate(src, parent);
            inst.name = file;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            Strip(inst);
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0 && LocalBounds(inst.transform, rs, null, out var b) && b.size.y > 0.01f)
            {
                float scale=height/b.size.y;
                inst.transform.localScale = Vector3.one * scale;
                inst.transform.localPosition = Vector3.down * (b.min.y * scale);
            }
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            LowerArm(inst.transform, "upperarm01.L", "lowerarm01.L");
            LowerArm(inst.transform, "upperarm01.R", "lowerarm01.R");
            return inst;
        }

        static void LowerArm(Transform root, string upper, string lower)
        {
            var u = Find(root, upper);
            var l = u != null ? Find(u, lower) : null;
            if (u == null || l == null) return;
            var cur = (l.position - u.position).normalized;
            // hanging down, slightly away from the body
            var outward = root.InverseTransformPoint(u.position);
            outward.y = 0f; outward.z = 0f;
            outward = outward.sqrMagnitude > 1e-8f ? root.TransformDirection(outward.normalized) : Vector3.zero;
            var want = (-root.up + outward * 0.18f).normalized;
            u.rotation = Quaternion.FromToRotation(cur, want) * u.rotation;
        }
    }
}
