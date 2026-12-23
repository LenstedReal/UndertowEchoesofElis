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

        // splashes where drops hit open floor near the player (pooled quads, one mesh)
        const int SplashCap = 40;
        const int GridN = 16;           // cached floor cells around the player (wrapping index), Cell metres each
        const float Cell = 0.9f;
        QuadPool _splashes;
        Material _splashMat;
        GameObject _splashGo;
        readonly Vector3[] _spPos = new Vector3[SplashCap];
        readonly float[] _spAge = new float[SplashCap];
        readonly float[] _spLife = new float[SplashCap];
        readonly float[] _spSize = new float[SplashCap];
        int _spNext;
        float _spAcc;
        bool _spDirty;
        readonly int[] _gx = new int[GridN * GridN];
        readonly int[] _gz = new int[GridN * GridN];
        readonly byte[] _gState = new byte[GridN * GridN];     // 0 unknown, 1 open floor, 2 nothing to hit
        readonly RoomDef[] _gRoom = new RoomDef[GridN * GridN];

        // rings on the puddles
        const int RippleCap = 48;
        QuadPool _ripples;
        Material _rippleMat;
        GameObject _rippleGo;
        Vector3[] _pdC;                 // puddle centre on the water surface
        float[] _pdR;                   // radius a ring may use around the centre
        float[] _pdT;                   // time to the next ring
        int _pdCount;
        Bounds _pdBounds;
        readonly Vector3[] _rpPos = new Vector3[RippleCap];
        readonly float[] _rpAge = new float[RippleCap];
        readonly float[] _rpLife = new float[RippleCap];
        readonly float[] _rpSize = new float[RippleCap];
        int _rpNext;
        bool _rpDirty;
        bool _fxOn = true;

        /// <summary>Adds the weather to a freshly built act world (WorldBuilder).</summary>
        public static Rain Attach(World w)
        {
            if (w == null || w.Root == null || w.Act == null) return null;
            var go = new GameObject("Rain");
            go.transform.SetParent(w.Root, false);
            var r = go.AddComponent<Rain>();
            r._world = w;
            r._storm = w.Act.Id <= 3;
            if (r._storm)
            {
                r.BuildShells();
                r.BuildFx();
            }
            return r;
        }

        // ------------------------------------------------------------------ build
        void BuildShells()
        {
            // 2.0: the 1.0 rain was three textured cylinders around the eye. They blinded the view, left a dry
            // "umbrella" around the player and showed through roofs. The rain is now real particles that fall
            // from above and die on the first thing they hit (roof, deck, wall), so it never rains indoors.
            BuildParticles();
        }

        ParticleSystem _ps;
        ParticleSystem.EmissionModule _emit;
        static Texture2D _dropTex;
        const float RainRate = 5200f;   // drops per second at full storm, around a 26 x 26 m patch

        static Texture2D DropTexture()
        {
            if (_dropTex != null) return _dropTex;
            const int w = 8, h = 64;
            _dropTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "RainDrop", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                    float fy = Mathf.Sin((y + 0.5f) / h * Mathf.PI);
                    byte a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(fx * fx * fy));
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            _dropTex.SetPixels32(px);
            _dropTex.Apply(false, true);
            return _dropTex;
        }

        void BuildParticles()
        {
            var go = new GameObject("RainParticles");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1.5f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.017f);
            main.maxParticles = 10000;
            main.gravityModifier = 0f;
            var vel = _ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.9f, -0.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-13f, -10.5f);
            vel.z = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            var shape = _ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 0.5f, 26f);
            _emit = _ps.emission;
            _emit.enabled = true;
            _emit.rateOverTime = 0f;
            var col = _ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.collidesWith = PlayerRig.LosMask;
            col.lifetimeLoss = 1f;
            col.radiusScale = 0.5f;
            col.enableDynamicColliders = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f;
            r.lengthScale = 1f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var mat = MatLib.Instance("rain");
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, DropTexture());
            mat.SetColor(BaseColorId, new Color(RainTint.r, RainTint.g, RainTint.b, 0.55f));
            r.sharedMaterial = mat;
        }

        void SetParticles(float rate, Vector3 eye)
        {
            if (_ps == null) return;
            _ps.transform.position = eye + new Vector3(0.6f, 9f, -0.8f);
            _emit.rateOverTime = rate;
            if (rate > 1f) { if (!_ps.isPlaying) _ps.Play(); }
            else if (_ps.isPlaying) _ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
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
                SetParticles(0f, Vector3.zero);
                SetFx(false);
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
                SetParticles(0f, act.Player.transform.position);
                if (!Game.Paused) DripTick(act, dt);
                return;
            }

            if (!_puddlesDone) TryPuddles(act, dt);

            // visuals: fade with the room, follow the eye
            float gust = MaritimeWeather.Gust(Time.time);
            float target = _open ? .57f + .43f * gust : 0f;
            _fade = Mathf.MoveTowards(_fade, target, udt * (target > _fade ? 0.8f : 1.1f));
            var cam = act.Player.Cam;
            int pq = Game.Settings != null ? Game.Settings.Quality : 3;
            SetParticles(RainRate * _fade * (pq < 2 ? 0.5f : 1f), cam != null ? cam.transform.position : act.Player.transform.position);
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
                    l.Offset += dt * l.Speed * (.89f + .18f * gust) / l.TileH;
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

            // splashes on the open floor around the player, rings on the puddles
            SetFx(true);
            int quality = Game.Settings != null ? Game.Settings.Quality : 3;
            var feet = act.Player.transform.position;
            SplashTick(feet, cam, dt, quality);
            RippleTick(feet, dt, quality);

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
            var centres = new List<Vector3>(MaxPuddles);
            var radii = new List<float>(MaxPuddles);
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
                    var centre = new Vector3(x, y + 0.014f, z);
                    radii.Add(AddPuddle(verts, uvs, tris, centre, rad, rng));
                    centres.Add(centre);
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
            _pdCount = centres.Count;
            _pdC = centres.ToArray();
            _pdR = radii.ToArray();
            _pdT = new float[_pdCount];
            for (int i = 0; i < _pdCount; i++) _pdT[i] = Random.Range(0f, 0.6f);
            _pdBounds = _puddleMesh.bounds;
            _pdBounds.Expand(new Vector3(1f, 0.5f, 1f));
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
        /// <returns>The radius around the centre that stays inside the blob (room for ripples).</returns>
        static float AddPuddle(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 c, float rad, System.Random rng)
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
            // the wobble never pulls the rim in by more than 32 %
            return rad * Mathf.Min(sx, sz) * 0.68f;
        }

        // ------------------------------------------------------------------ splashes and ripples
        void BuildFx()
        {
            _splashes = new QuadPool("RainSplashes", SplashCap);
            _splashMat = FxMaterial(RainTex.Splash(), new Color(0.72f, 0.76f, 0.8f, 0.85f));
            _splashGo = FxObject("RainSplashes", _splashes.Mesh, _splashMat, 0);
            _ripples = new QuadPool("RainRipples", RippleCap);
            _rippleMat = FxMaterial(RainTex.Ripple(), new Color(0.78f, 0.82f, 0.85f, 0.7f));
            // drawn after the puddles they lie on (HDRP sorts transparents by priority first)
            _rippleGo = FxObject("RainRipples", _ripples.Mesh, _rippleMat, 1);
        }

        static Material FxMaterial(Texture2D tex, Color tint)
        {
            var m = MatLib.Instance("rain");
            if (tex != null && m.HasProperty(BaseMapId)) m.SetTexture(BaseMapId, tex);
            m.SetColor(BaseColorId, tint);
            return m;
        }

        GameObject FxObject(string name, Mesh mesh, Material mat, int priority)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            // the quads are written in world space
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.allowOcclusionWhenDynamic = false;
            mr.rendererPriority = priority;
            return go;
        }

        void SetFx(bool on)
        {
            if (_fxOn == on) return;
            _fxOn = on;
            if (_splashGo != null) _splashGo.SetActive(on);
            if (_rippleGo != null) _rippleGo.SetActive(on);
        }

        /// <summary>
        /// Drops landing on open floor in front of the player, as many as the rain is strong (none at very low
        /// quality, a few at low). Spots come from a cached grid of downward rays: only floor of an outdoor room
        /// with nothing overhead and no water, so never indoors, under a roof or on the sea.
        /// </summary>
        void SplashTick(Vector3 feet, Camera cam, float dt, int quality)
        {
            // paused: nothing moves, nothing to upload
            if (_splashes == null || dt <= 0f) return;
            float rate = quality >= 2 ? 70f : (quality == 1 ? 20f : 0f);
            if (cam != null && rate > 0f && _fade > 0.01f && dt > 0f)
            {
                _spAcc += rate * _fade * dt;
                var fwd = cam.transform.forward;
                float yaw = Mathf.Atan2(fwd.x, fwd.z);
                int guard = 0;
                while (_spAcc >= 1f && guard++ < 8)
                {
                    _spAcc -= 1f;
                    SpawnSplash(feet, yaw);
                }
                if (_spAcc > 4f) _spAcc = 0f;
            }
            var right = cam != null ? cam.transform.right : Vector3.right;
            right.y = 0f;
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            else right.Normalize();
            var normal = cam != null ? -cam.transform.forward : Vector3.up;
            bool any = false;
            for (int i = 0; i < SplashCap; i++)
            {
                if (_spLife[i] <= 0f) continue;
                _spAge[i] += dt;
                if (_spAge[i] >= _spLife[i])
                {
                    _spLife[i] = 0f;
                    _splashes.Hide(i);
                    any = true;
                    continue;
                }
                int frame = (int)(_spAge[i] / _spLife[i] * RainTex.Frames);
                float s = _spSize[i];
                var p = _spPos[i];
                var hw = right * (s * 0.5f);
                var up = new Vector3(0f, s * 0.8f, 0f);
                _splashes.Set(i, p - hw, p - hw + up, p + hw + up, p + hw, normal, RainTex.FrameRect(frame, 64));
                any = true;
            }
            if (any || _spDirty)
            {
                _spDirty = any;
                _splashes.Upload(new Bounds(feet, new Vector3(20f, 9f, 20f)));
            }
        }

        void SpawnSplash(Vector3 feet, float yaw)
        {
            float a = yaw + Random.Range(-1.2f, 1.2f);
            float d = Random.Range(1.2f, 7.5f);
            float x = feet.x + Mathf.Sin(a) * d, z = feet.z + Mathf.Cos(a) * d;
            int cx = Mathf.FloorToInt(x / Cell), cz = Mathf.FloorToInt(z / Cell);
            int idx = (((cx % GridN) + GridN) % GridN) * GridN + ((cz % GridN) + GridN) % GridN;
            if (_gState[idx] == 0 || _gx[idx] != cx || _gz[idx] != cz) ProbeCell(idx, cx, cz, feet.y);
            if (_gState[idx] != 1) return;
            var room = _gRoom[idx];
            float px = (cx + Random.Range(0.15f, 0.85f)) * Cell, pz = (cz + Random.Range(0.15f, 0.85f)) * Cell;
            if (room == null || !room.Rect.Contains(px, pz)) return;
            float y = room.FloorAt(px, pz);
            if (y < feet.y - 2.5f || y > feet.y + 1.5f) return;
            int i = _spNext;
            _spNext = (_spNext + 1) % SplashCap;
            _spPos[i] = new Vector3(px, y + 0.004f, pz);
            _spAge[i] = 0f;
            _spLife[i] = Random.Range(0.16f, 0.26f);
            _spSize[i] = Random.Range(0.08f, 0.15f);
        }

        /// <summary>One downward ray from high above a cell's middle: open outdoor floor, or nothing.</summary>
        void ProbeCell(int idx, int cx, int cz, float feetY)
        {
            _gx[idx] = cx;
            _gz[idx] = cz;
            _gState[idx] = 2;
            _gRoom[idx] = null;
            float x = (cx + 0.5f) * Cell, z = (cz + 0.5f) * Cell;
            if (!Physics.Raycast(new Vector3(x, feetY + 25f, z), Vector3.down, out var hit, 40f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore)) return;
            if (hit.normal.y < 0.8f) return;
            var room = _world.RoomAt(hit.point);
            if (room == null || !room.Outdoor || room.Ceil || !float.IsNaN(room.Water)) return;
            if (Mathf.Abs(hit.point.y - room.FloorAt(x, z)) > 0.12f) return;
            _gState[idx] = 1;
            _gRoom[idx] = room;
        }

        /// <summary>Rings spreading on the puddles near the player (medium quality and up).</summary>
        void RippleTick(Vector3 feet, float dt, int quality)
        {
            if (_ripples == null || _pdCount == 0 || dt <= 0f) return;
            if (quality >= 2)
            {
                for (int p = 0; p < _pdCount; p++)
                {
                    var c = _pdC[p];
                    if ((c - feet).sqrMagnitude > 28f * 28f) continue;
                    _pdT[p] -= dt;
                    if (_pdT[p] > 0f) continue;
                    _pdT[p] = Random.Range(0.15f, 0.55f);
                    float maxR = Mathf.Min(0.22f, _pdR[p] * 0.8f);
                    if (maxR < 0.06f) continue;
                    float size = Random.Range(0.06f, maxR);
                    var off = Random.insideUnitCircle * Mathf.Max(0f, _pdR[p] - size);
                    int i = _rpNext;
                    _rpNext = (_rpNext + 1) % RippleCap;
                    _rpPos[i] = new Vector3(c.x + off.x, c.y + 0.004f, c.z + off.y);
                    _rpAge[i] = 0f;
                    _rpLife[i] = Random.Range(0.7f, 1.1f);
                    _rpSize[i] = size;
                }
            }
            bool any = false;
            for (int i = 0; i < RippleCap; i++)
            {
                if (_rpLife[i] <= 0f) continue;
                _rpAge[i] += dt;
                if (_rpAge[i] >= _rpLife[i])
                {
                    _rpLife[i] = 0f;
                    _ripples.Hide(i);
                    any = true;
                    continue;
                }
                int frame = (int)(_rpAge[i] / _rpLife[i] * RainTex.Frames);
                // the ring ends at 92 % of the quad's half width
                float h = _rpSize[i] / 0.92f;
                var p = _rpPos[i];
                _ripples.Set(i, new Vector3(p.x - h, p.y, p.z - h), new Vector3(p.x - h, p.y, p.z + h),
                    new Vector3(p.x + h, p.y, p.z + h), new Vector3(p.x + h, p.y, p.z - h), Vector3.up, RainTex.FrameRect(frame, 64));
                any = true;
            }
            if (any || _rpDirty)
            {
                _rpDirty = any;
                _ripples.Upload(_pdBounds);
            }
        }

        void OnDestroy()
        {
            if (_splashMat != null) Destroy(_splashMat);
            if (_rippleMat != null) Destroy(_rippleMat);
            if (_splashes != null && _splashes.Mesh != null) Destroy(_splashes.Mesh);
            if (_ripples != null && _ripples.Mesh != null) Destroy(_ripples.Mesh);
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
            if (_ps != null)
            {
                var pr = _ps.GetComponent<ParticleSystemRenderer>();
                if (pr != null && pr.sharedMaterial != null) Destroy(pr.sharedMaterial);
            }
        }
    }
}
