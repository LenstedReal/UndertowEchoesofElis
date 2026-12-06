using UnityEngine;
using UnityEngine.Rendering;

namespace Undertow
{
    /// <summary>
    /// The rain's textures, made in code once and kept for the whole session (no import settings involved):
    /// white with a real alpha channel, so the opacity never depends on how a file was imported.
    /// Streaks: a tileable sheet. Splash and ripple: 4x4 flipbooks (frame 0 bottom-left, row by row).
    /// </summary>
    public static class RainTex
    {
        static Texture2D _streaks, _splash, _ripple;

        public const int Frames = 16;

        public static Texture2D Streaks()
        {
            if (_streaks == null) _streaks = MakeStreaks(512, 9177);
            return _streaks;
        }

        public static Texture2D Splash()
        {
            if (_splash == null) _splash = MakeSplash(64, 4021);
            return _splash;
        }

        public static Texture2D Ripple()
        {
            if (_ripple == null) _ripple = MakeRipple(64);
            return _ripple;
        }

        /// <summary>UV rectangle (x, y, width, height) of a flipbook frame, inset half a texel against bleeding.</summary>
        public static Vector4 FrameRect(int frame, int cell)
        {
            frame = Mathf.Clamp(frame, 0, Frames - 1);
            float inset = 0.5f / (cell * 4f);
            float x = (frame & 3) * 0.25f + inset;
            float y = (frame >> 2) * 0.25f + inset;
            return new Vector4(x, y, 0.25f - 2f * inset, 0.25f - 2f * inset);
        }

        static Texture2D Finish(string name, int w, int h, float[] alpha, TextureWrapMode wrap)
        {
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                float a = alpha[i];
                byte b = (byte)(a <= 0f ? 0 : a >= 1f ? 255 : (int)(a * 255f + 0.5f));
                px[i] = new Color32(255, 255, 255, b);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name };
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.hideFlags = HideFlags.DontUnloadUnusedAsset;
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>Thin falling streaks, soft heads and long tails, wrapping in both directions.</summary>
        static Texture2D MakeStreaks(int size, int seed)
        {
            var rng = new System.Random(seed);
            var acc = new float[size * size];
            int count = 560;
            for (int s = 0; s < count; s++)
            {
                bool near = rng.NextDouble() < 0.12;
                int length = (int)(near ? Range(rng, 70f, 160f) : Range(rng, 25f, 90f));
                float sigma = near ? Range(rng, 0.6f, 0.95f) : Range(rng, 0.35f, 0.6f);
                float bright = near ? Range(rng, 0.55f, 0.95f) : Range(rng, 0.18f, 0.55f);
                float cx = Range(rng, 0f, size);
                int y0 = rng.Next(size);
                int half = Mathf.CeilToInt(sigma * 3f);
                int baseCol = Mathf.FloorToInt(cx);
                for (int dx = -half; dx <= half; dx++)
                {
                    int col = baseCol + dx;
                    float dist = (col + 0.5f) - cx;
                    float wgt = Mathf.Exp(-0.5f * (dist / sigma) * (dist / sigma));
                    if (wgt < 0.01f) continue;
                    int c = ((col % size) + size) % size;
                    for (int k = 0; k < length; k++)
                    {
                        float t = k / (float)(length - 1);
                        float along = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.6f) * (0.55f + 0.45f * t);
                        int row = (y0 + k) % size;
                        acc[row * size + c] += bright * wgt * along;
                    }
                }
            }
            for (int i = 0; i < acc.Length; i++)
            {
                float v = 1f - Mathf.Exp(-acc[i] * 1.15f);
                acc[i] = Mathf.Clamp01((v - 0.02f) / 0.98f);
            }
            return Finish("RainStreaks (generated)", size, size, acc, TextureWrapMode.Repeat);
        }

        /// <summary>A drop hitting the floor, seen from the side: a low crown and droplets thrown up and out, fading.</summary>
        static Texture2D MakeSplash(int cell, int seed)
        {
            var rng = new System.Random(seed);
            int size = cell * 4;
            var acc = new float[size * size];
            const int drops = 8;
            var ang = new float[drops];
            var spd = new float[drops];
            for (int d = 0; d < drops; d++)
            {
                ang[d] = Mathf.Lerp(-1.15f, 1.15f, (d + Range(rng, 0.2f, 0.8f)) / drops);
                spd[d] = Range(rng, 0.85f, 1.35f);
            }
            for (int f = 0; f < Frames; f++)
            {
                float t = (f + 0.5f) / Frames;
                int ox = (f & 3) * cell, oy = (f >> 2) * cell;
                float fade = Mathf.Pow(1f - t, 1.4f);
                // the crown: a flat ring opening at the foot
                if (t < 0.45f)
                {
                    float r = 0.12f + 0.75f * t;
                    float k = 1f - t / 0.45f;
                    for (int a = 0; a < 40; a++)
                    {
                        float th = a / 40f * Mathf.PI * 2f;
                        float x = Mathf.Cos(th) * r;
                        float y = 0.05f + 0.06f * Mathf.Sin(th) + 0.18f * k * (1f - Mathf.Abs(Mathf.Cos(th)));
                        Dot(acc, size, ox, oy, cell, x, y, 1.1f, 0.35f * k);
                    }
                }
                // droplets on short arcs
                for (int d = 0; d < drops; d++)
                {
                    float vx = Mathf.Sin(ang[d]) * spd[d];
                    float vy = Mathf.Cos(ang[d]) * spd[d] * 1.2f;
                    for (int tr = 0; tr < 3; tr++)
                    {
                        float tt = Mathf.Max(0f, t - tr * 0.025f);
                        float x = vx * tt * 0.9f;
                        float y = 0.04f + vy * tt - 2.6f * tt * tt;
                        if (y < 0.02f) continue;
                        Dot(acc, size, ox, oy, cell, x, y, tr == 0 ? 1.4f : 1.0f, fade * (tr == 0 ? 0.9f : 0.4f));
                    }
                }
            }
            for (int i = 0; i < acc.Length; i++) acc[i] = Mathf.Clamp01(acc[i]);
            return Finish("RainSplash (generated)", size, size, acc, TextureWrapMode.Clamp);
        }

        /// <summary>A ring spreading on still water: grows, thins and fades, with a weaker ring inside.</summary>
        static Texture2D MakeRipple(int cell)
        {
            int size = cell * 4;
            var acc = new float[size * size];
            float half = cell * 0.5f;
            for (int f = 0; f < Frames; f++)
            {
                float t = (f + 0.5f) / Frames;
                int ox = (f & 3) * cell, oy = (f >> 2) * cell;
                float radius = 0.12f + 0.8f * t;
                float width = 0.045f + 0.05f * t;
                float a = Mathf.Pow(1f - t, 1.3f) * Mathf.Min(1f, t * 8f);
                for (int y = 1; y < cell - 1; y++)
                {
                    for (int x = 1; x < cell - 1; x++)
                    {
                        float dx = (x + 0.5f - half) / half, dy = (y + 0.5f - half) / half;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > 0.97f) continue;
                        float outer = (d - radius) / width;
                        float inner = (d - radius * 0.62f) / width;
                        float v = a * (Mathf.Exp(-outer * outer) + 0.45f * Mathf.Exp(-inner * inner));
                        acc[(oy + y) * size + ox + x] = Mathf.Clamp01(v);
                    }
                }
            }
            return Finish("RainRipple (generated)", size, size, acc, TextureWrapMode.Clamp);
        }

        /// <summary>A soft dot in a flipbook cell; x in -1..1 across, y in 0..1 up from the foot.</summary>
        static void Dot(float[] acc, int size, int ox, int oy, int cell, float x, float y, float radiusPx, float value)
        {
            if (value <= 0f) return;
            float px = ox + cell * 0.5f + x * cell * 0.44f;
            float py = oy + 2f + y * (cell - 6f);
            int r = Mathf.CeilToInt(radiusPx * 2f);
            for (int yy = (int)py - r; yy <= (int)py + r; yy++)
            {
                if (yy < oy + 1 || yy >= oy + cell - 1) continue;
                for (int xx = (int)px - r; xx <= (int)px + r; xx++)
                {
                    if (xx < ox + 1 || xx >= ox + cell - 1) continue;
                    float ddx = xx + 0.5f - px, ddy = yy + 0.5f - py;
                    float w = Mathf.Exp(-(ddx * ddx + ddy * ddy) / (radiusPx * radiusPx));
                    acc[yy * size + xx] += value * w;
                }
            }
        }

        static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ------------------------------------------------------------------ 2.0: drops on the camera (RainLens)
        static Texture2D _lensDrop, _lensTrail;

        /// <summary>
        /// A water bead on glass: a clear body, the sky's light gathered in a bright crescent at its foot (a drop is
        /// a little lens and turns the picture upside down), a dark rim above and one sharp glint.
        /// </summary>
        public static Texture2D LensDrop()
        {
            if (_lensDrop != null) return _lensDrop;
            const int n = 64;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;     // v up
                    // slightly heavier at the bottom, like a hanging drop
                    float vv = v < 0f ? v * 0.9f : v * 1.08f;
                    float r = Mathf.Sqrt(u * u + vv * vv);
                    if (r >= 1f) { px[y * n + x] = new Color32(0, 0, 0, 0); continue; }
                    float edge = Mathf.SmoothStep(1f, 0.82f, r);                        // soft outline
                    float rim = Mathf.Clamp01((r - 0.62f) / 0.38f) * Mathf.Clamp01(v * 1.4f + 0.4f);   // dark upper rim
                    float crescent = Mathf.Clamp01(1f - Mathf.Abs(r - 0.7f) / 0.2f) * Mathf.Clamp01(-v * 1.6f);   // light below
                    float glint = Mathf.Exp(-((u + 0.32f) * (u + 0.32f) + (v - 0.4f) * (v - 0.4f)) / 0.012f);
                    float lum = 0.55f + 0.45f * crescent + 0.6f * glint - 0.45f * rim;
                    float a = edge * (0.18f + 0.32f * rim + 0.4f * crescent + 0.7f * glint);
                    byte c = (byte)(255 * Mathf.Clamp01(lum));
                    px[y * n + x] = new Color32((byte)(c * 0.92f), (byte)(c * 0.96f), c, (byte)(255 * Mathf.Clamp01(a)));
                }
            _lensDrop = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "lens_drop", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
            _lensDrop.SetPixels32(px);
            _lensDrop.Apply(true, true);
            return _lensDrop;
        }

        /// <summary>The wet trail a sliding drop leaves: a thin, uneven streak fading upwards.</summary>
        public static Texture2D LensTrail()
        {
            if (_lensTrail != null) return _lensTrail;
            const int w = 16, h = 128;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = (y + 0.5f) / h;                       // 0 bottom (the drop) .. 1 top
                    float wob = Mathf.Sin(v * 19f) * 0.08f + Mathf.Sin(v * 47f) * 0.04f;
                    float u = (x + 0.5f) / w * 2f - 1f - wob;
                    float width = Mathf.Lerp(0.55f, 0.2f, v);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(u) / width) * Mathf.Pow(1f - v, 1.4f) * 0.55f;
                    float lum = 0.7f + 0.3f * Mathf.Clamp01(-u);
                    byte c = (byte)(255 * lum);
                    px[y * w + x] = new Color32(c, c, c, (byte)(255 * a));
                }
            _lensTrail = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "lens_trail", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
            _lensTrail.SetPixels32(px);
            _lensTrail.Apply(true, true);
            return _lensTrail;
        }
    }

    /// <summary>
    /// A fixed pool of quads in one dynamic mesh (one draw call). Hidden quads collapse to a point.
    /// Arrays are made once; Upload copies them to the mesh without allocating.
    /// </summary>
    public sealed class QuadPool
    {
        public readonly Mesh Mesh;
        public readonly int Capacity;
        readonly Vector3[] _v;
        readonly Vector3[] _n;
        readonly Vector2[] _uv;

        public QuadPool(string name, int capacity)
        {
            Capacity = capacity;
            _v = new Vector3[capacity * 4];
            _n = new Vector3[capacity * 4];
            _uv = new Vector2[capacity * 4];
            for (int i = 0; i < _n.Length; i++) _n[i] = Vector3.up;
            var tris = new int[capacity * 6];
            for (int i = 0; i < capacity; i++)
            {
                int v = i * 4, t = i * 6;
                // corners: 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right (clockwise seen from the front)
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            Mesh = new Mesh { name = name };
            Mesh.MarkDynamic();
            Mesh.SetVertices(_v);
            Mesh.SetNormals(_n);
            Mesh.SetUVs(0, _uv);
            Mesh.SetTriangles(tris, 0);
        }

        public void Set(int i, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, Vector3 normal, Vector4 uvRect)
        {
            int v = i * 4;
            _v[v] = bl; _v[v + 1] = tl; _v[v + 2] = tr; _v[v + 3] = br;
            _n[v] = normal; _n[v + 1] = normal; _n[v + 2] = normal; _n[v + 3] = normal;
            float u0 = uvRect.x, v0 = uvRect.y, u1 = uvRect.x + uvRect.z, v1 = uvRect.y + uvRect.w;
            _uv[v] = new Vector2(u0, v0);
            _uv[v + 1] = new Vector2(u0, v1);
            _uv[v + 2] = new Vector2(u1, v1);
            _uv[v + 3] = new Vector2(u1, v0);
        }

        public void Hide(int i)
        {
            int v = i * 4;
            _v[v] = Vector3.zero; _v[v + 1] = Vector3.zero; _v[v + 2] = Vector3.zero; _v[v + 3] = Vector3.zero;
        }

        public void Upload(Bounds bounds)
        {
            Mesh.SetVertices(_v, 0, _v.Length, MeshUpdateFlags.DontRecalculateBounds);
            Mesh.SetNormals(_n);
            Mesh.SetUVs(0, _uv);
            Mesh.bounds = bounds;
        }
    }
}
