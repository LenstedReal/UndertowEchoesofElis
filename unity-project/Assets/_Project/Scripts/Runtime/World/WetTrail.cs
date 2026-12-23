using UnityEngine;
using UnityEngine.Rendering;

namespace Undertow
{
    /// <summary>
    /// After Elis loses a boot, a small bare print alternates with rubber chevrons.
    /// The dark marks dry out, unlike the pale luminous clues from other characters.
    /// No colliders or gameplay flags, and no new objects per step.
    /// </summary>
    public sealed class WetTrail : MonoBehaviour
    {
        const int Prints = 24, Waves = 8, Cell = 64;
        struct Step
        {
            public Vector3 Point, Across, Along, Normal;
            public float Start, Life;
            public bool Bare, Right;
            public WaterSurface Water;
            public int Frame;
        }

        // Use one dynamic mesh per effect. Both water effects reuse rain's generated atlases.
        sealed class Layer
        {
            public readonly QuadPool Pool;
            public readonly MeshRenderer Renderer;
            public readonly Material Material;

            public Layer(Transform parent, string name, int count, Texture2D texture, Color tint)
            {
                Pool = new QuadPool(name, count);
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                go.AddComponent<MeshFilter>().sharedMesh = Pool.Mesh;
                Material = MatLib.Instance("rain");
                Material.SetTexture("_BaseColorMap", texture);
                Material.SetColor("_BaseColor", tint);
                Renderer = go.AddComponent<MeshRenderer>();
                Renderer.sharedMaterial = Material;
                Renderer.rendererPriority = 2;
                Renderer.shadowCastingMode = ShadowCastingMode.Off;
                Renderer.receiveShadows = false;
                Renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                Renderer.enabled = false;
            }
        }

        readonly Step[] _prints = new Step[Prints], _waves = new Step[Waves];
        Layer _sole, _rings, _spray;
        Texture2D _atlas;
        int _printIndex, _waveIndex;
        float _wetUntil;

        public void Contact(World world, Vector3 contact, Vector3 forward, bool right, bool bare,
            bool landing, float depth, string surface)
        {
            var room = world.RoomAt(contact);
            if (room == null) return;
            float now = Time.time;
            if (surface == "wetwood" || surface == "sand" || depth > .015f ||
                (room.Outdoor && world.Act.Id < 4))
                _wetUntil = now + 6f;

            if (depth > .015f)
            {
                WaterSurface water = null;
                foreach (var layer in world.Waters)
                    if (layer && !layer.Sea && layer.Covers(contact) &&
                        (!water || layer.Level > water.Level)) water = layer;
                if (!water) return;
                var area = water.Area;
                float bank = Mathf.Min(Mathf.Min(contact.x-area.X, area.MaxX-contact.x),
                                       Mathf.Min(contact.z-area.Z, area.MaxZ-contact.z));
                if (bank < .09f) return;
                if (_rings == null)
                {
                    _rings = new Layer(transform, "Ankle ripples", Waves, RainTex.Ripple(),
                        new Color(.74f,.88f,.95f,.83f));
                    _spray = new Layer(transform, "Ankle spray", Waves, RainTex.Splash(),
                        new Color(.72f,.84f,.88f,.92f));
                }
                float width = Mathf.Min(bank, landing ? .78f : (bare ? .38f : .51f));
                _waves[_waveIndex] = new Step {
                    Point = contact, Along = Vector3.forward * width, Across = Vector3.right * width,
                    Water = water, Start = now, Life = landing ? 1.17f : .87f
                };
                _waveIndex = (_waveIndex + 1) % Waves;
                enabled = true;
                return;
            }

            if (now >= _wetUntil || surface == "rug") return;
            if (!Physics.Raycast(contact + Vector3.up*.16f, Vector3.down, out var hit, .39f,
                PlayerRig.LosMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .83f) return;
            // Avoid disconnected prints on stairs, props, boat edges and upper decks.
            if (Mathf.Abs(hit.point.y - room.FloorAt(contact.x,contact.z)) > .056f) return;
            Vector3 along = Vector3.ProjectOnPlane(forward, hit.normal).normalized;
            if (along.sqrMagnitude < .95f) return;
            Vector3 across = Vector3.Cross(hit.normal, along);
            float size = bare ? .107f : .121f;
            Vector3 toe = hit.point + along*size, heel = hit.point - along*size;
            if (!room.Rect.Contains(toe.x,toe.z) || !room.Rect.Contains(heel.x,heel.z)) return;
            if (_sole == null)
            {
                _atlas = MakeAtlas();
                _sole = new Layer(transform, "Drying footprints", Prints, _atlas,
                    new Color(.018f,.032f,.035f,.63f));
            }
            float lift = surface == "sand" ? .026f : (surface == "stone" ? .014f : .008f);
            _prints[_printIndex] = new Step {
                Point = hit.point + hit.normal*lift, Normal = hit.normal, Across = across * size,
                Along = along * size, Start = now, Life = 3f + (_wetUntil-now)*1.12f,
                Bare = bare, Right = right, Frame = -1
            };
            _printIndex = (_printIndex + 1) % Prints;
            enabled = true;
        }

        static void Stamp(Layer layer, int i, Vector3 p, Vector3 x, Vector3 z, Vector3 normal, Vector4 uv)
        {
            layer.Pool.Set(i, p-x-z, p-x+z, p+x+z, p+x-z, normal, uv);
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            var actor = Game.Act;
            if (actor == null || !actor.Player || actor.World == null || actor.World.Root != transform) return;
            var player = actor.Player;
            var bounds = new Bounds(player.Feet, Vector3.one * 4);
            bool dirty = false, prints = false, waves = false;
            float now = Time.time;
            for (int i = 0; i < Prints; ++i)
            {
                var s = _prints[i];
                if (s.Life <= 0) continue;
                float age = (now-s.Start)/s.Life;
                if (age >= 1f)
                {
                    _prints[i].Life = 0;
                    _sole.Pool.Hide(i);
                    dirty = true;
                    continue;
                }
                prints = true;
                bounds.Encapsulate(s.Point);
                int frame = Mathf.FloorToInt(8f*age);
                if (s.Frame == frame) continue;
                _prints[i].Frame = frame;
                var uv = RainTex.FrameRect(frame + (s.Bare ? 8 : 0), Cell);
                if (!s.Right) { uv.x += uv.z; uv.z = -uv.z; }
                Stamp(_sole, i, s.Point, s.Across, s.Along, s.Normal, uv);
                dirty = true;
            }
            if (_sole != null)
            {
                _sole.Renderer.enabled = prints;
                if (prints && dirty) { bounds.Expand(.6f); _sole.Pool.Upload(bounds); }
            }
            if (_rings != null)
            {
                Vector3 right = player.Cam ? player.Cam.transform.right : player.transform.right;
                right = Vector3.ProjectOnPlane(right,Vector3.up).normalized;
                var normal = Vector3.Cross(Vector3.up,right);
                for (int i=0;i<Waves;i++)
                {
                    var s = _waves[i];
                    if (s.Life <= 0) continue;
                    float t = (now-s.Start)/s.Life;
                    if (!s.Water || t >= 1f || s.Water.Level < s.Point.y-.05f)
                    {
                        _waves[i].Life = 0;
                        _rings.Pool.Hide(i);
                        _spray.Pool.Hide(i);
                        continue;
                    }
                    waves = true;
                    var p = s.Point;
                    p.y = s.Water.Level + .009f;
                    bounds.Encapsulate(p);
                    Stamp(_rings,i,p,s.Across,s.Along,Vector3.up,RainTex.FrameRect((int)(16*t),Cell));
                    if (t < .36f)
                    {
                        float scale = s.Across.x*.34f;
                        var rise = Vector3.up*scale*.64f;
                        Stamp(_spray,i,p+rise,right*scale,rise,normal,RainTex.FrameRect((int)(16*t/.36f),Cell));
                    }
                    else _spray.Pool.Hide(i);
                }
                _spray.Renderer.enabled = _rings.Renderer.enabled = waves;
                if (waves)
                {
                    bounds.Expand(2);
                    _rings.Pool.Upload(bounds);
                    _spray.Pool.Upload(bounds);
                }
            }
            enabled = prints || waves;
        }

        static float Oval(float x, float y, float a, float b, float w, float h)
        {
            float dx=(x-a)/w, dy=(y-b)/h;
            return Mathf.Clamp01((1f-dx*dx-dy*dy)*4f);
        }

        static Texture2D MakeAtlas()
        {
            // Rubber herringbone and a smaller bare sole with five distinct pressure pads.
            const int side = 4*Cell;
            var px = new Color32[side*side];
            var rng = new System.Random(1997);
            for (int v=0;v<Cell;v++)
            for (int u=0;u<Cell;u++)
            {
                float x = (u+.5f)/Cell*2f-1f, y = (v+.5f)/Cell*2f-1f;
                float grit = .66f+.34f*(float)rng.NextDouble();
                float boot = Mathf.Max(Oval(x,y,0,-.54f,.34f,.37f),Oval(x,y,0,.28f,.418f,.655f));
                if (Mathf.Repeat(y-.42f*Mathf.Abs(x),.17f)<.048f) boot *= .15f;
                float foot = Mathf.Max(Oval(x,y,.04f,-.58f,.24f,.31f),Oval(x,y,0,.31f,.39f,.29f));
                foot = Mathf.Max(foot,Oval(x,y,.21f,-.075f,.135f,.48f));
                for (int toe=0;toe<5;toe++)
                {
                    float r = .103f-toe*.012f;
                    foot = Mathf.Max(foot, Oval(x,y,-.27f+.184f*toe-.008f*toe*toe,.756f-.014f*toe*toe,r,1.2f*r));
                }
                for (int frame=0;frame<16;frame++)
                {
                    float opacity = (frame<8 ? boot : foot) * grit * (1f-(frame%8)/8f);
                    int index = (v+(frame/4)*Cell)*side + (frame%4)*Cell + u;
                    px[index] = new Color32(255,255,255,(byte)(255f*opacity));
                }
            }
            var tex = new Texture2D(side,side,TextureFormat.RGBA32,true) {
                name = "Wet tread", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            tex.SetPixels32(px);
            tex.Apply(true,true);
            return tex;
        }

        static void Release(Layer layer)
        {
            if (layer == null) return;
            Destroy(layer.Material);
            Destroy(layer.Pool.Mesh);
        }

        void OnDestroy()
        {
            Release(_sole);
            Release(_rings);
            Release(_spray);
            if (_atlas) Destroy(_atlas);
        }
    }
}
