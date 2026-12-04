using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The storm of Acts I-III. Outdoors: rain streaks drawn on a few open shells around the camera whose
    /// streak sheet scrolls down (three shells at different distances and speeds, one at very low / low
    /// quality), slanted by a fixed wind; they fade in and out with the room, so nothing pops at a door.
    /// A few dark puddles lie on the open decks and cobbles. The rain is heard in full outside and muffled
    /// through the walls inside. Act IV (the flooded temple) has no rain, only drips now and then.
    /// Reads Game.Act every frame and does nothing while another act (or none, as in the menu) is running.
    /// </summary>
    public sealed class Rain : MonoBehaviour
    {
        sealed class Layer
        {
            public GameObject Go;
            public MeshRenderer Renderer;
            public Material Mat;
            public Mesh Mesh;
            public float TileH;      // metres of fall per texture repeat
            public float Speed;      // metres per second
            public float Alpha;      // opacity at full rain
            public float Offset;     // 0..1 scroll of the sheet
            public bool Full;        // only at medium quality and up
            public float LastAlpha = -1f;
        }

        const string TexPath = "Undertow/Effects/rain_a";
        const string ClipOut = "amb_rain";
        const string ClipIn = "amb_rain_in";
        const float VolOut = 0.65f;
        const float VolIn = 0.5f;
        const int MaxPuddles = 14;
        static readonly string[] Drips = { "sfx_drip_1", "sfx_drip_2", "sfx_drip_3" };
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseColorMap");
        static readonly Color RainTint = new Color(0.62f, 0.66f, 0.7f, 1f);
        // wind across the port, in the XZ plane (normalised below), and how much the drops lean (metres sideways per metre down)
        static readonly Vector2 Wind = new Vector2(0.8f, 0.6f);
        const float Lean = 0.14f;

        World _world;
        bool _storm;
        Transform _shell;
        Layer[] _layers;
        AudioSource _srcOut, _srcIn;
        float _fade;            // visuals 0 dry .. 1 raining
        float _out, _in;        // audio levels 0..1
        bool _outdoor;          // heard in full
        bool _open;             // seen: outdoors and nothing overhead
        bool _audioStarted;
        int _quality = -1;
        bool _shellOn;
        bool _puddlesDone;
        float _readyT;
        float _dripT = 4f;
        GameObject _puddleGo;
        Mesh _puddleMesh;

        /// <summary>Adds the weather to a freshly built act world (WorldBuilder).</summary>
        public static Rain Attach(World w)
        {
            if (w == null || w.Root == null || w.Act == null) return null;
            var go = new GameObject("Rain");
            go.transform.SetParent(w.Root, false);
            var r = go.AddComponent<Rain>();
            r._world = w;
            r._storm = w.Act.Id <= 3;
            if (r._storm) r.BuildShells();
            return r;
        }

        // ------------------------------------------------------------------ build
        void BuildShells()
        {
            var tex = Resources.Load<Texture2D>(TexPath);
            if (tex == null)
            {
                Game.Warn("rain: missing texture " + TexPath);
                return;
            }
            var shellGo = new GameObject("RainShell");
            _shell = shellGo.transform;
            _shell.SetParent(transform, false);
            _layers = new[]
            {
                MakeLayer(tex, "RainNear", 2.2f, 1.6f, 3.2f, 7.5f, 0.42f, true),
                MakeLayer(tex, "RainMid", 4.6f, 2.2f, 4.2f, 6.5f, 0.36f, false),
                MakeLayer(tex, "RainFar", 8.5f, 3.0f, 5.5f, 5.5f, 0.26f, true),
            };
            shellGo.SetActive(false);
        }

        Layer MakeLayer(Texture2D tex, string name, float radius, float tileW, float tileH, float speed, float alpha, bool full)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_shell, false);
            var mesh = ShellMesh(radius, tileW, tileH);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = MatLib.Instance("rain");
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, tex);
            mat.SetColor(BaseColorId, new Color(RainTint.r, RainTint.g, RainTint.b, 0f));
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.allowOcclusionWhenDynamic = false;
            return new Layer
            {
                Go = go, Renderer = mr, Mat = mat, Mesh = mesh, TileH = tileH, Speed = speed, Alpha = alpha, Full = full,
                Offset = Random.value,
            };
        }

        /// <summary>
        /// An open shell around the eye: a cylinder from far below to above the head that closes into a
        /// narrow top (looking up, the streaks run into the sky instead of ending at a rim). Faces inwards,
        /// UVs in metres (u around, v up along the surface) with the wind lean sheared into u.
        /// </summary>
        static Mesh ShellMesh(float radius, float tileW, float tileH)
        {
            // (height relative to the eye, radius factor)
            float[] ringY = { -9f, -2f, 3f, 8f, 12f, 15f };
            float[] ringR = { 1f, 1f, 1f, 1f, 0.55f, 0.12f };
            const int seg = 28;
            int cols = seg + 1;
            int rings = ringY.Length;
            var verts = new Vector3[rings * cols];
            var norms = new Vector3[rings * cols];
            var uvs = new Vector2[rings * cols];
            float uTiles = Mathf.Max(1f, Mathf.Round(2f * Mathf.PI * radius / tileW));
            var wind = Wind.normalized;
            float vAcc = 0f;
            for (int i = 0; i < rings; i++)
            {
                if (i > 0)
                {
                    float dy = ringY[i] - ringY[i - 1];
                    float dr = (ringR[i] - ringR[i - 1]) * radius;
                    vAcc += Mathf.Sqrt(dy * dy + dr * dr) / tileH;
                }
                float r = ringR[i] * radius;
                for (int j = 0; j < cols; j++)
                {
                    float a = j / (float)seg * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    // tangent of the circle at this column: the wind's share along it is how far the streaks lean here
                    float along = -s * wind.x + c * wind.y;
                    float shear = Lean * along * tileH / tileW;
                    int k = i * cols + j;
                    verts[k] = new Vector3(c * r, ringY[i], s * r);
                    norms[k] = new Vector3(-c, 0f, -s);
                    uvs[k] = new Vector2(j / (float)seg * uTiles + shear * vAcc, vAcc);
                }
            }
            var tris = new int[(rings - 1) * seg * 6];
            int t = 0;
            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < seg; j++)
                {
                    int br = i * cols + j, bl = br + 1, tr = br + cols, tl = tr + 1;
                    // clockwise as seen from the centre
                    tris[t++] = bl; tris[t++] = tl; tris[t++] = tr;
                    tris[t++] = bl; tris[t++] = tr; tris[t++] = br;
                }
            }
            var m = new Mesh { name = "RainShell" };
            m.vertices = verts;
            m.normals = norms;
            m.uv = uvs;
            m.triangles = tris;
            m.bounds = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(radius * 2f + 1f, 26f, radius * 2f + 1f));
            return m;
        }

        // ------------------------------------------------------------------ frame
        void LateUpdate()
        {
            var act = Game.Act;
            bool live = act != null && act.World == _world && act.Player != null;
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;
            if (!live)
            {
                SetShell(false);
                FadeLoops(0f, 0f, udt * 0.8f);
                return;
            }
            if (act.Room != null)
            {
                _outdoor = act.Room.Outdoor;
                _open = act.Room.Outdoor && !act.Room.Ceil;
            }

            if (!_storm)
            {
                if (!Game.Paused) DripTick(act, dt);
                return;
            }

            if (!_puddlesDone) TryPuddles(act, dt);

            // visuals: fade with the room, follow the eye
            float target = _open ? 1f : 0f;
            _fade = Mathf.MoveTowards(_fade, target, udt * (target > _fade ? 0.8f : 1.1f));
            var cam = act.Player.Cam;
            bool show = _layers != null && cam != null && _fade > 0.002f;
            SetShell(show);
            if (show)
            {
                _shell.position = cam.transform.position;
                int q = Game.Settings != null ? Game.Settings.Quality : 3;
                if (q != _quality)
                {
                    _quality = q;
                    for (int i = 0; i < _layers.Length; i++) _layers[i].Go.SetActive(!_layers[i].Full || q >= 2);
                }
                bool single = q < 2;
                for (int i = 0; i < _layers.Length; i++)
                {
                    var l = _layers[i];
                    if (l.Full && single) continue;
                    l.Offset += dt * l.Speed / l.TileH;
                    l.Offset -= Mathf.Floor(l.Offset);
                    l.Mat.SetTextureOffset(BaseMapId, new Vector2(0f, l.Offset));
                    float a = (single ? 0.42f : l.Alpha) * _fade;
                    if (Mathf.Abs(a - l.LastAlpha) > 0.001f)
                    {
                        l.LastAlpha = a;
                        l.Mat.SetColor(BaseColorId, new Color(RainTint.r, RainTint.g, RainTint.b, a));
                    }
                }
            }

            // sound: the open rain outside, the muffled one through the walls
            EnsureLoops();
            FadeLoops(_outdoor ? 1f : 0f, _outdoor ? 0f : 1f, udt * 0.6f);
        }

        void FadeLoops(float outTarget, float inTarget, float step)
        {
            _out = Mathf.MoveTowards(_out, outTarget, step);
            _in = Mathf.MoveTowards(_in, inTarget, step);
            float bus = Game.Audio != null ? Game.Audio.AmbienceGain : 0f;
            if (_srcOut != null) _srcOut.volume = VolOut * _out * bus;
            if (_srcIn != null) _srcIn.volume = VolIn * _in * bus;
        }

        void SetShell(bool on)
        {
            if (_shell == null || _shellOn == on) return;
            _shellOn = on;
            _shell.gameObject.SetActive(on);
        }

        void EnsureLoops()
        {
            if (_audioStarted || Game.Audio == null) return;
            _audioStarted = true;
            _srcOut = MakeLoop(ClipOut);
            _srcIn = MakeLoop(ClipIn);
        }

        AudioSource MakeLoop(string id)
        {
            var clip = Game.Audio.Clip(id);
            if (clip == null) return null;
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = 40;
            s.volume = 0f;
            s.time = Random.Range(0f, Mathf.Max(0f, clip.length - 0.5f));
            s.Play();
            return s;
        }

        /// <summary>Act IV: no rain, only water dripping somewhere close in the dark now and then.</summary>
        void DripTick(ActRuntime act, float dt)
        {
            if (dt <= 0f || Game.Audio == null) return;
            _dripT -= dt;
            if (_dripT > 0f) return;
            _dripT = Random.Range(2.5f, 7.5f);
            var feet = act.Player.transform.position;
            var p = feet + new Vector3(Random.Range(-7f, 7f), Random.Range(1.5f, 4f), Random.Range(-7f, 7f));
            Game.Audio.PlayAt(Drips[Random.Range(0, Drips.Length)], p, Bus.Ambience, Random.Range(0.25f, 0.5f), Random.Range(0.9f, 1.12f), 1.5f, 18f);
        }

        // ------------------------------------------------------------------ puddles
        /// <summary>Once the act is running (colliders in place), lays a few puddles on open, flat, empty floor.</summary>
        void TryPuddles(ActRuntime act, float dt)
        {
            // the colliders exist from the build on; wait for a second of running game so physics has them all
            if (act.Room == null || dt <= 0f) return;
            _readyT += dt;
            if (_readyT < 1f) return;
            _puddlesDone = true;
            try
            {
                BuildPuddles();
            }
            catch (System.Exception e)
            {
                Game.Warn("rain: puddles skipped: " + e.Message);
            }
        }

        void BuildPuddles()
        {
            var rooms = _world.Act.Rooms;
            if (rooms == null) return;
            var rng = new System.Random(_world.Act.Id * 7703 + 11);
            var verts = new List<Vector3>(MaxPuddles * 24);
            var uvs = new List<Vector2>(MaxPuddles * 24);
            var tris = new List<int>(MaxPuddles * 66);
            int placed = 0;
            foreach (var room in rooms)
            {
                if (placed >= MaxPuddles) break;
                if (room == null || !room.Outdoor || room.IsRamp || !float.IsNaN(room.Water)) continue;
                if (room.Surface != Surface.Wood && room.Surface != Surface.WetWood && room.Surface != Surface.Stone) continue;
                float area = room.Rect.W * room.Rect.D;
                int want = Mathf.Clamp(Mathf.RoundToInt(area / 45f), 1, 3);
                int got = 0;
                for (int attempt = 0; attempt < want * 10 && got < want && placed < MaxPuddles; attempt++)
                {
                    float rad = 0.4f + (float)rng.NextDouble() * 0.55f;
                    float margin = rad + 0.7f;
                    if (room.Rect.W < margin * 2f || room.Rect.D < margin * 2f) break;
                    float x = room.Rect.X + margin + (float)rng.NextDouble() * (room.Rect.W - 2f * margin);
                    float z = room.Rect.Z + margin + (float)rng.NextDouble() * (room.Rect.D - 2f * margin);
                    if (!SpotFree(room, x, z, rad, out float y)) continue;
                    AddPuddle(verts, uvs, tris, new Vector3(x, y + 0.014f, z), rad, rng);
                    got++;
                    placed++;
                }
            }
            if (placed == 0) return;
            _puddleMesh = new Mesh { name = "Puddles" };
            _puddleMesh.SetVertices(verts);
            _puddleMesh.SetUVs(0, uvs);
            _puddleMesh.SetTriangles(tris, 0);
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            _puddleMesh.normals = normals;
            _puddleMesh.RecalculateBounds();
            _puddleMesh.RecalculateTangents();
            _puddleGo = new GameObject("Puddles");
            _puddleGo.transform.SetParent(transform, false);
            _puddleGo.transform.position = Vector3.zero;
            _puddleGo.AddComponent<MeshFilter>().sharedMesh = _puddleMesh;
            var mr = _puddleGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MatLib.Get("water_shallow");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        /// <summary>
        /// Open, flat floor of this room with nothing standing on it, away from openings, items and blockers.
        /// <paramref name="y"/> gets the floor height found under the spot.
        /// </summary>
        bool SpotFree(RoomDef room, float x, float z, float rad, out float y)
        {
            y = room.FloorAt(x, z);
            var level = _world.Level;
            if (level != null)
            {
                foreach (var o in level.Openings)
                {
                    if (o == null) continue;
                    float reach = o.Width * 0.5f + rad + 1.2f;
                    if (Sq(o.Center.X - x) + Sq(o.Center.Z - z) < reach * reach) return false;
                }
            }
            foreach (var ia in _world.Items.Values)
            {
                if (ia == null) continue;
                var p = ia.transform.position;
                float reach = rad + 1.5f;
                if (Sq(p.x - x) + Sq(p.z - z) < reach * reach) return false;
            }
            foreach (var b in _world.Blockers.Values)
            {
                if (b == null) continue;
                var p = b.transform.position;
                float reach = rad + 1.8f;
                if (Sq(p.x - x) + Sq(p.z - z) < reach * reach) return false;
            }
            // solid, flat floor at the expected height under the middle and around the rim
            float top = float.MinValue, bottom = float.MaxValue;
            for (int i = 0; i <= 6; i++)
            {
                float px = x, pz = z;
                if (i > 0)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    px += Mathf.Cos(a) * rad * 1.1f;
                    pz += Mathf.Sin(a) * rad * 1.1f;
                }
                if (_world.RoomAt(new Vector3(px, y + 0.1f, pz)) != room) return false;
                if (!Physics.Raycast(new Vector3(px, y + 0.6f, pz), Vector3.down, out var hit, 1.2f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) return false;
                if (hit.normal.y < 0.985f || Mathf.Abs(hit.point.y - y) > 0.06f) return false;
                top = Mathf.Max(top, hit.point.y);
                bottom = Mathf.Min(bottom, hit.point.y);
            }
            if (top - bottom > 0.012f) return false;
            y = top;
            // nothing standing there (crates, rails, rubble, the player)
            if (Physics.CheckBox(new Vector3(x, y + 0.4f, z), new Vector3(rad + 0.15f, 0.3f, rad + 0.15f), Quaternion.identity, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        static float Sq(float v) => v * v;

        /// <summary>A soft irregular blob (a fan of triangles), UVs in world metres for the water sheet.</summary>
        static void AddPuddle(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 c, float rad, System.Random rng)
        {
            const int n = 22;
            float sx = 0.75f + (float)rng.NextDouble() * 0.5f;
            float sz = 1.9f - sx;
            float rot = (float)rng.NextDouble() * Mathf.PI;
            float p1 = (float)rng.NextDouble() * 6.283f, p2 = (float)rng.NextDouble() * 6.283f, p3 = (float)rng.NextDouble() * 6.283f;
            float cr = Mathf.Cos(rot), srt = Mathf.Sin(rot);
            int start = verts.Count;
            verts.Add(c);
            uvs.Add(new Vector2(c.x * 0.35f, c.z * 0.35f));
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float wobble = 1f + 0.16f * Mathf.Sin(2f * a + p1) + 0.1f * Mathf.Sin(3f * a + p2) + 0.06f * Mathf.Sin(5f * a + p3);
                float lx = Mathf.Cos(a) * rad * sx * wobble;
                float lz = Mathf.Sin(a) * rad * sz * wobble;
                var p = new Vector3(c.x + lx * cr - lz * srt, c.y, c.z + lx * srt + lz * cr);
                verts.Add(p);
                uvs.Add(new Vector2(p.x * 0.35f, p.z * 0.35f));
            }
            for (int i = 0; i < n; i++)
            {
                int cur = start + 1 + i;
                int next = start + 1 + (i + 1) % n;
                // clockwise seen from above
                tris.Add(start);
                tris.Add(next);
                tris.Add(cur);
            }
        }

        void OnDestroy()
        {
            if (_layers != null)
            {
                foreach (var l in _layers)
                {
                    if (l == null) continue;
                    if (l.Mat != null) Destroy(l.Mat);
                    if (l.Mesh != null) Destroy(l.Mesh);
                }
            }
            if (_puddleMesh != null) Destroy(_puddleMesh);
        }
    }
}
