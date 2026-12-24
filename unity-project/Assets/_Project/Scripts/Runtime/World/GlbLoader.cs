using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: reads the game's own models (Resources/Undertow/Models/&lt;name&gt;.glb.bytes, binary glTF 2.0) at runtime,
    /// without any package. The glTFast package made Unity Build Automation's player build fail, so the models are
    /// kept as plain bytes and built here into a hidden template that <see cref="ModelLib"/> instantiates.
    ///
    /// Supported (everything the game's own tools write): one scene; nodes with name, translation, rotation, scale,
    /// children, mesh and skin; triangle primitives with POSITION, NORMAL, TEXCOORD_0, JOINTS_0 (u8/u16) and
    /// WEIGHTS_0; u16/u32 indices; skins with inverse bind matrices; materials with base colour (factor and
    /// texture), normal texture, metallic/roughness factors, emissive factor, alphaMode OPAQUE/MASK/BLEND and
    /// doubleSided; embedded PNG/JPEG images.
    ///
    /// Conventions match the glTFast importer the game was written against: glTF is right-handed, Unity left-handed,
    /// so X is mirrored (x → -x, rotations (x, -y, -z, w), triangle winding reversed) and V is flipped; +Y stays up
    /// and +Z stays the model's front. The template's root is named after the file; each glTF node becomes a
    /// GameObject of the same name, with its renderer (one sub-mesh per primitive) on that node.
    /// Any failure returns null: callers keep their old look.
    /// </summary>
    public static class GlbLoader
    {
        static Transform _templates;
        /// <summary>Every mesh, material and texture the loader made: freed together by <see cref="UnloadAll"/>.</summary>
        static readonly List<UnityEngine.Object> s_owned = new List<UnityEngine.Object>();

        /// <summary>
        /// Frees every model template and everything it owns. Called between chapters, after the old scene is gone and
        /// before the next is built: a chapter then holds only its own models, so a small graphics card (or 4 GB of
        /// memory) is not still carrying the three chapters before it.
        /// </summary>
        public static void UnloadAll()
        {
            if (_templates != null)
                for (int i = _templates.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_templates.GetChild(i).gameObject);
            foreach (var o in s_owned) if (o != null) UnityEngine.Object.Destroy(o);
            s_owned.Clear();
        }

        /// <summary>A hidden, never-rendered parent: templates live under it and are copied with Instantiate.</summary>
        static Transform Templates
        {
            get
            {
                if (_templates != null) return _templates;
                var go = new GameObject("ModelTemplates");
                go.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(go);
                _templates = go.transform;
                return _templates;
            }
        }

        /// <summary>Loads Resources/Undertow/Models/&lt;file&gt;.glb(.bytes) and returns its template, or null.</summary>
        public static GameObject Load(string file)
        {
            TextAsset asset = null;
            try
            {
                asset = Resources.Load<TextAsset>("Undertow/Models/" + file + ".glb");
                if (asset == null) return null;
                var go = Build(file, asset.bytes);
                if (go != null) go.transform.SetParent(Templates, false);
                return go;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Undertow] model " + file + " could not be read: " + e.Message);
                return null;
            }
            finally
            {
                if (asset != null) Resources.UnloadAsset(asset);
            }
        }

        // ------------------------------------------------------------------ parsing
        sealed class Doc
        {
            public Dictionary<string, object> Json;
            public byte[] Bin;
            public int BinStart;
            public List<object> Nodes, Meshes, Accessors, Views, Materials, Textures, Images, Skins;
            public readonly Dictionary<int, Texture2D> TexCache = new Dictionary<int, Texture2D>();
            public readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        }

        static GameObject Build(string file, byte[] b)
        {
            if (b == null || b.Length < 20 || BitConverter.ToUInt32(b, 0) != 0x46546C67) throw new Exception("not a GLB");
            int jsonLen = (int)BitConverter.ToUInt32(b, 12);
            if (BitConverter.ToUInt32(b, 16) != 0x4E4F534A) throw new Exception("first chunk is not JSON");
            var json = MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(b, 20, jsonLen)));
            if (json == null) throw new Exception("bad JSON");
            var d = new Doc { Json = json, Bin = b };
            int binHeader = 20 + jsonLen;
            if (binHeader + 8 <= b.Length && BitConverter.ToUInt32(b, binHeader + 4) == 0x004E4942) d.BinStart = binHeader + 8;
            else d.BinStart = -1;
            d.Nodes = MiniJson.Arr(Get(json, "nodes")) ?? new List<object>();
            d.Meshes = MiniJson.Arr(Get(json, "meshes")) ?? new List<object>();
            d.Accessors = MiniJson.Arr(Get(json, "accessors")) ?? new List<object>();
            d.Views = MiniJson.Arr(Get(json, "bufferViews")) ?? new List<object>();
            d.Materials = MiniJson.Arr(Get(json, "materials")) ?? new List<object>();
            d.Textures = MiniJson.Arr(Get(json, "textures")) ?? new List<object>();
            d.Images = MiniJson.Arr(Get(json, "images")) ?? new List<object>();
            d.Skins = MiniJson.Arr(Get(json, "skins")) ?? new List<object>();

            var root = new GameObject(file);
            root.transform.SetParent(Templates, false);
            // every node first (bones must exist before skinned meshes are built)
            var nodeObjs = new Transform[d.Nodes.Count];
            for (int i = 0; i < d.Nodes.Count; i++)
            {
                var n = MiniJson.Obj(d.Nodes[i]);
                var go = new GameObject(MiniJson.Str(n, "name", "node" + i));
                nodeObjs[i] = go.transform;
            }
            var hasParent = new bool[d.Nodes.Count];
            for (int i = 0; i < d.Nodes.Count; i++)
            {
                var kids = MiniJson.Arr(Get(MiniJson.Obj(d.Nodes[i]), "children"));
                if (kids == null) continue;
                foreach (var k in kids)
                {
                    int c = ToInt(k);
                    if (c < 0 || c >= nodeObjs.Length) continue;
                    nodeObjs[c].SetParent(nodeObjs[i], false);
                    hasParent[c] = true;
                }
            }
            var scenes = MiniJson.Arr(Get(json, "scenes"));
            var sceneRoots = scenes != null && scenes.Count > 0 ? MiniJson.Arr(Get(MiniJson.Obj(scenes[MiniJson.Int(json, "scene", 0)]), "nodes")) : null;
            if (sceneRoots != null) foreach (var r in sceneRoots) { int k = ToInt(r); if (k >= 0 && k < nodeObjs.Length) nodeObjs[k].SetParent(root.transform, false); }
            for (int i = 0; i < nodeObjs.Length; i++) if (!hasParent[i] && nodeObjs[i].parent == null) nodeObjs[i].SetParent(root.transform, false);
            for (int i = 0; i < d.Nodes.Count; i++) ApplyTransform(MiniJson.Obj(d.Nodes[i]), nodeObjs[i]);
            for (int i = 0; i < d.Nodes.Count; i++)
            {
                var n = MiniJson.Obj(d.Nodes[i]);
                int mesh = MiniJson.Int(n, "mesh", -1);
                if (mesh < 0 || mesh >= d.Meshes.Count) continue;
                int skin = MiniJson.Int(n, "skin", -1);
                BuildMesh(d, mesh, skin, nodeObjs, nodeObjs[i].gameObject);
            }
            return root;
        }

        static object Get(Dictionary<string, object> d, string key) => d != null && d.TryGetValue(key, out var v) ? v : null;
        static int ToInt(object o) => o is double x ? (int)Math.Round(x) : -1;
        static float ToFloat(object o, float fallback = 0f) => o is double x ? (float)x : fallback;

        static float[] Floats(Dictionary<string, object> d, string key)
        {
            var a = MiniJson.Arr(Get(d, key));
            if (a == null) return null;
            var f = new float[a.Count];
            for (int i = 0; i < a.Count; i++) f[i] = ToFloat(a[i]);
            return f;
        }

        static void ApplyTransform(Dictionary<string, object> n, Transform t)
        {
            var m = Floats(n, "matrix");
            if (m != null && m.Length == 16)
            {
                // column-major glTF matrix → position, rotation, scale (no shear in the game's files)
                var mat = new Matrix4x4();
                for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) mat[r, c] = m[c * 4 + r];
                mat = Mirror(mat);
                t.localPosition = mat.GetColumn(3);
                t.localRotation = mat.rotation;
                t.localScale = mat.lossyScale;
                return;
            }
            var p = Floats(n, "translation");
            if (p != null && p.Length == 3) t.localPosition = new Vector3(-p[0], p[1], p[2]);
            var q = Floats(n, "rotation");
            if (q != null && q.Length == 4) t.localRotation = new Quaternion(q[0], -q[1], -q[2], q[3]);
            var s = Floats(n, "scale");
            if (s != null && s.Length == 3) t.localScale = new Vector3(s[0], s[1], s[2]);
        }

        /// <summary>S·M·S with S = diag(-1, 1, 1, 1): a glTF matrix in Unity's mirrored space.</summary>
        static Matrix4x4 Mirror(Matrix4x4 m)
        {
            var s = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
            return s * m * s;
        }

        // ------------------------------------------------------------------ accessors
        struct Acc { public int Offset, Count, Comp, CompType, Stride; }

        static Acc Accessor(Doc d, int index)
        {
            var a = MiniJson.Obj(d.Accessors[index]);
            var v = MiniJson.Obj(d.Views[MiniJson.Int(a, "bufferView", 0)]);
            if (MiniJson.Int(v, "buffer", 0) != 0 || d.BinStart < 0) throw new Exception("external buffers are not supported");
            int comp;
            switch (MiniJson.Str(a, "type", "SCALAR"))
            {
                case "VEC2": comp = 2; break;
                case "VEC3": comp = 3; break;
                case "VEC4": comp = 4; break;
                case "MAT4": comp = 16; break;
                default: comp = 1; break;
            }
            int ctype = MiniJson.Int(a, "componentType", 5126);
            int size = ctype == 5121 || ctype == 5120 ? 1 : (ctype == 5123 || ctype == 5122 ? 2 : 4);
            int stride = MiniJson.Int(v, "byteStride", 0);
            if (stride <= 0) stride = size * comp;
            return new Acc
            {
                Offset = d.BinStart + MiniJson.Int(v, "byteOffset", 0) + MiniJson.Int(a, "byteOffset", 0),
                Count = MiniJson.Int(a, "count", 0),
                Comp = comp,
                CompType = ctype,
                Stride = stride,
            };
        }

        static float ReadFloat(byte[] b, int at, int ctype)
        {
            switch (ctype)
            {
                case 5126: return BitConverter.ToSingle(b, at);
                case 5121: return b[at] / 255f;
                case 5123: return BitConverter.ToUInt16(b, at) / 65535f;
                default: return BitConverter.ToSingle(b, at);
            }
        }

        static int ReadInt(byte[] b, int at, int ctype)
        {
            switch (ctype)
            {
                case 5121: return b[at];
                case 5123: return BitConverter.ToUInt16(b, at);
                case 5125: return (int)BitConverter.ToUInt32(b, at);
                default: return (int)BitConverter.ToUInt32(b, at);
            }
        }

        static int CompSize(int ctype) => ctype == 5121 || ctype == 5120 ? 1 : (ctype == 5123 || ctype == 5122 ? 2 : 4);

        static Vector3[] Vec3(Doc d, int index, bool mirror)
        {
            var a = Accessor(d, index);
            var r = new Vector3[a.Count];
            int cs = CompSize(a.CompType);
            for (int i = 0; i < a.Count; i++)
            {
                int at = a.Offset + i * a.Stride;
                float x = ReadFloat(d.Bin, at, a.CompType), y = ReadFloat(d.Bin, at + cs, a.CompType), z = ReadFloat(d.Bin, at + 2 * cs, a.CompType);
                r[i] = new Vector3(mirror ? -x : x, y, z);
            }
            return r;
        }

        static Vector2[] Uv(Doc d, int index)
        {
            var a = Accessor(d, index);
            var r = new Vector2[a.Count];
            int cs = CompSize(a.CompType);
            for (int i = 0; i < a.Count; i++)
            {
                int at = a.Offset + i * a.Stride;
                r[i] = new Vector2(ReadFloat(d.Bin, at, a.CompType), 1f - ReadFloat(d.Bin, at + cs, a.CompType));
            }
            return r;
        }

        static int[] Ints(Doc d, int index)
        {
            var a = Accessor(d, index);
            var r = new int[a.Count * a.Comp];
            int cs = CompSize(a.CompType);
            for (int i = 0; i < a.Count; i++)
                for (int c = 0; c < a.Comp; c++)
                    r[i * a.Comp + c] = ReadInt(d.Bin, a.Offset + i * a.Stride + c * cs, a.CompType);
            return r;
        }

        static float[] FloatsOf(Doc d, int index)
        {
            var a = Accessor(d, index);
            var r = new float[a.Count * a.Comp];
            int cs = CompSize(a.CompType);
            for (int i = 0; i < a.Count; i++)
                for (int c = 0; c < a.Comp; c++)
                    r[i * a.Comp + c] = ReadFloat(d.Bin, a.Offset + i * a.Stride + c * cs, a.CompType);
            return r;
        }

        // ------------------------------------------------------------------ meshes
        static void BuildMesh(Doc d, int meshIndex, int skinIndex, Transform[] nodes, GameObject host)
        {
            var gm = MiniJson.Obj(d.Meshes[meshIndex]);
            var prims = MiniJson.Arr(Get(gm, "primitives"));
            if (prims == null || prims.Count == 0) return;
            var pos = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var bw = new List<BoneWeight>();
            var subs = new List<int[]>();
            var mats = new List<Material>();
            bool skinned = skinIndex >= 0 && skinIndex < d.Skins.Count;
            foreach (var po in prims)
            {
                var p = MiniJson.Obj(po);
                if (MiniJson.Int(p, "mode", 4) != 4) continue;
                var at = MiniJson.Obj(Get(p, "attributes"));
                int ip = MiniJson.Int(at, "POSITION", -1);
                if (ip < 0) continue;
                int baseV = pos.Count;
                var v = Vec3(d, ip, true);
                pos.AddRange(v);
                int inn = MiniJson.Int(at, "NORMAL", -1);
                if (inn >= 0) nrm.AddRange(Vec3(d, inn, true)); else for (int i = 0; i < v.Length; i++) nrm.Add(Vector3.up);
                int iuv = MiniJson.Int(at, "TEXCOORD_0", -1);
                if (iuv >= 0) uv.AddRange(Uv(d, iuv)); else for (int i = 0; i < v.Length; i++) uv.Add(Vector2.zero);
                if (skinned)
                {
                    int ij = MiniJson.Int(at, "JOINTS_0", -1), iw = MiniJson.Int(at, "WEIGHTS_0", -1);
                    int[] j = ij >= 0 ? Ints(d, ij) : null;
                    float[] w = iw >= 0 ? FloatsOf(d, iw) : null;
                    for (int i = 0; i < v.Length; i++)
                    {
                        var b = new BoneWeight();
                        if (j != null && w != null && j.Length >= i * 4 + 4 && w.Length >= i * 4 + 4)
                        {
                            float s = w[i * 4] + w[i * 4 + 1] + w[i * 4 + 2] + w[i * 4 + 3];
                            if (s <= 0f) s = 1f;
                            b.boneIndex0 = j[i * 4]; b.weight0 = w[i * 4] / s;
                            b.boneIndex1 = j[i * 4 + 1]; b.weight1 = w[i * 4 + 1] / s;
                            b.boneIndex2 = j[i * 4 + 2]; b.weight2 = w[i * 4 + 2] / s;
                            b.boneIndex3 = j[i * 4 + 3]; b.weight3 = w[i * 4 + 3] / s;
                        }
                        else b.weight0 = 1f;
                        bw.Add(b);
                    }
                }
                int ii = MiniJson.Int(p, "indices", -1);
                int[] idx;
                if (ii >= 0) idx = Ints(d, ii);
                else { idx = new int[v.Length]; for (int i = 0; i < idx.Length; i++) idx[i] = i; }
                // mirrored X: reverse the winding so faces still point outwards
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int a0 = idx[i] + baseV, a1 = idx[i + 1] + baseV, a2 = idx[i + 2] + baseV;
                    idx[i] = a0; idx[i + 1] = a2; idx[i + 2] = a1;
                }
                subs.Add(idx);
                mats.Add(MaterialFor(d, MiniJson.Int(p, "material", -1)));
            }
            if (subs.Count == 0) return;

            var mesh = new Mesh { name = MiniJson.Str(gm, "name", host.name) };
            s_owned.Add(mesh);
            if (pos.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            if (!skinned)
            {
                host.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = host.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats.ToArray();
                return;
            }

            var skin = MiniJson.Obj(d.Skins[skinIndex]);
            var joints = MiniJson.Arr(Get(skin, "joints")) ?? new List<object>();
            var bones = new Transform[joints.Count];
            for (int i = 0; i < joints.Count; i++)
            {
                int k = ToInt(joints[i]);
                bones[i] = k >= 0 && k < nodes.Length ? nodes[k] : host.transform;
            }
            var binds = new Matrix4x4[bones.Length];
            int ibm = MiniJson.Int(skin, "inverseBindMatrices", -1);
            float[] m = ibm >= 0 ? FloatsOf(d, ibm) : null;
            for (int i = 0; i < bones.Length; i++)
            {
                if (m != null && m.Length >= i * 16 + 16)
                {
                    var g = new Matrix4x4();
                    for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) g[r, c] = m[i * 16 + c * 4 + r];
                    binds[i] = Mirror(g);
                }
                else binds[i] = bones[i].worldToLocalMatrix * host.transform.localToWorldMatrix;
            }
            mesh.boneWeights = bw.ToArray();
            mesh.bindposes = binds;
            var smr = host.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            int skel = MiniJson.Int(skin, "skeleton", -1);
            smr.rootBone = skel >= 0 && skel < nodes.Length ? nodes[skel] : (bones.Length > 0 ? bones[0] : host.transform);
            smr.sharedMaterials = mats.ToArray();
            smr.updateWhenOffscreen = true;
        }

        // ------------------------------------------------------------------ materials
        /// <summary>
        /// An HDRP material copied from one of the baked library materials (so every shader variant it needs is in
        /// the build: opaque, double-sided, alpha-clipped, transparent) with the model's colour and textures.
        /// </summary>
        static Material MaterialFor(Doc d, int index)
        {
            string key = index.ToString();
            if (d.MatCache.TryGetValue(key, out var cached)) return cached;
            var gm = index >= 0 && index < d.Materials.Count ? MiniJson.Obj(d.Materials[index]) : null;
            string alpha = MiniJson.Str(gm, "alphaMode", "OPAQUE");
            bool doubleSided = MiniJson.Bool(gm, "doubleSided", false);
            string template = alpha == "BLEND" ? "glass" : (alpha == "MASK" ? "model_cutout" : (doubleSided ? "model_twosided" : "model_opaque"));
            var m = new Material(MatLib.Get(template)) { name = MiniJson.Str(gm, "name", "material" + index) };
            s_owned.Add(m);

            var pbr = MiniJson.Obj(Get(gm, "pbrMetallicRoughness"));
            var f = Floats(pbr, "baseColorFactor");
            var col = f != null && f.Length == 4 ? new Color(f[0], f[1], f[2], f[3]) : Color.white;
            if (m.HasProperty("_BaseColor"))
            {
                var g = new Color(col.r, col.g, col.b).gamma;   // glTF factors are linear, material colours are sRGB
                g.a = col.a;
                m.SetColor("_BaseColor", g);
            }
            float metal = MiniJson.Float(pbr, "metallicFactor", 1f);
            float rough = MiniJson.Float(pbr, "roughnessFactor", 1f);
            var packed = Texture(d, MiniJson.Obj(Get(pbr, "metallicRoughnessTexture")), true, true);
            if (packed != null && m.HasProperty("_MaskMap"))
            {
                m.SetTexture("_MaskMap", packed);
                m.SetFloat("_SmoothnessRemapMin", 1f - Mathf.Clamp01(rough));
                m.SetFloat("_SmoothnessRemapMax", 1f);
                if (m.HasProperty("_MetallicRemapMax")) m.SetFloat("_MetallicRemapMax", Mathf.Clamp01(metal));
            }
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", Mathf.Clamp01(metal));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Clamp01(1f - rough));

            var baseTex = Texture(d, MiniJson.Obj(Get(pbr, "baseColorTexture")), false);
            if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", baseTex);
            var nrmTex = Texture(d, MiniJson.Obj(Get(gm, "normalTexture")), true);
            if (m.HasProperty("_NormalMap"))
            {
                m.SetTexture("_NormalMap", nrmTex);
                if (m.HasProperty("_NormalScale")) m.SetFloat("_NormalScale", 1f);
            }
            if (alpha == "MASK" && m.HasProperty("_AlphaCutoff")) m.SetFloat("_AlphaCutoff", MiniJson.Float(gm, "alphaCutoff", 0.5f));
            var e = Floats(gm, "emissiveFactor");
            if (e != null && e.Length == 3 && (e[0] + e[1] + e[2]) > 0f) MatLib.SetEmission(m, new Color(e[0], e[1], e[2]), 40f);
            else MatLib.SetEmission(m, Color.black, 0f);
            HDMaterial.ValidateMaterial(m);
            d.MatCache[key] = m;
            return m;
        }

        static Texture2D Texture(Doc d, Dictionary<string, object> info, bool linear, bool mask = false)
        {
            if (info == null) return null;
            int ti = MiniJson.Int(info, "index", -1);
            if (ti < 0 || ti >= d.Textures.Count) return null;
            int src = MiniJson.Int(MiniJson.Obj(d.Textures[ti]), "source", -1);
            if (src < 0 || src >= d.Images.Count) return null;
            int key = src * 3 + (mask ? 2 : linear ? 1 : 0);
            if (d.TexCache.TryGetValue(key, out var cached)) return cached;
            var im = MiniJson.Obj(d.Images[src]);
            int bvi = MiniJson.Int(im, "bufferView", -1);
            if (bvi < 0 || bvi >= d.Views.Count || d.BinStart < 0) return null;
            var bv = MiniJson.Obj(d.Views[bvi]);
            int off = d.BinStart + MiniJson.Int(bv, "byteOffset", 0), len = MiniJson.Int(bv, "byteLength", 0);
            if (len <= 0 || off + len > d.Bin.Length) return null;
            var bytes = new byte[len];
            Buffer.BlockCopy(d.Bin, off, bytes, 0, len);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear) { name = "glb_" + src };
            s_owned.Add(tex);
            if (!ImageConversion.LoadImage(tex, bytes, false))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }
            if (mask)
            {
                // glTF B = metallic, G = roughness. HDRP R = metallic, G = AO,
                // B = detail mask, A = smoothness. JPEG sources have no alpha.
                var pixels = tex.GetPixels32();
                for (int i = 0; i < pixels.Length; ++i)
                {
                    Color32 p = pixels[i];
                    pixels[i] = new Color32(p.b, 255, 255, (byte)(255 - p.g));
                }
                if (tex.format != TextureFormat.RGBA32)
                    tex.Reinitialize(tex.width, tex.height, TextureFormat.RGBA32, true);
                tex.SetPixels32(pixels);
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;   // oblique chart and facade details, subject to quality settings
            tex.Apply(true, true);   // mip maps, then free the CPU copy
            d.TexCache[key] = tex;
            return tex;
        }
    }
}
