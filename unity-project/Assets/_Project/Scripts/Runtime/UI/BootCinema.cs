using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Undertow
{
    /// <summary>
    /// 2.0: the pieces of the cinematic boot and the living main menu, all drawn by the UI over the
    /// studio's own key art (Resources/Undertow/UI): a full-screen picture that always covers the screen,
    /// a slow camera move over it, underwater light rays, drifting particles, rising bubbles and a
    /// flickering lantern glow. Everything runs on unscaled time so it also works while the game is paused.
    /// </summary>
    public static class BootCinema
    {
        static readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();

        public static Texture2D Load(string name)
        {
            if (Tex.TryGetValue(name, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("Undertow/UI/" + name);
            Tex[name] = t;
            return t;
        }

        /// <summary>A picture that fills the screen at its own aspect (cropping the edges, never stretching).</summary>
        public static RawImage Cover(RectTransform parent, string name, Texture2D tex)
        {
            var holder = UIKit.Stretch(UIKit.Rect(parent, name + "Frame"));
            holder.gameObject.AddComponent<RectMask2D>();
            var rt = UIKit.Rect(holder, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            var fit = rt.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = tex != null && tex.height > 0 ? tex.width / (float)tex.height : 16f / 9f;
            return img;
        }

        /// <summary>Normalised rectangle of the picture (0..1, origin bottom left) as a child of the picture.</summary>
        public static RectTransform Area(RectTransform picture, string name, float x0, float y0, float x1, float y1)
        {
            var rt = UIKit.Rect(picture, name);
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Same, in the pixel coordinates of the source image (origin top left), for a w x h picture.</summary>
        public static RectTransform AreaPx(RectTransform picture, string name, float w, float h, float px0, float py0, float px1, float py1)
            => Area(picture, name, px0 / w, 1f - py1 / h, px1 / w, 1f - py0 / h);
    }

    /// <summary>Slow push-in and drift over a picture (a "camera" move), with an optional view rectangle.</summary>
    public sealed class KenBurns : MonoBehaviour
    {
        public Rect From = new Rect(0, 0, 1, 1), To = new Rect(0, 0, 1, 1);   // uvRect of the RawImage
        public float Seconds = 5f;
        public float Shake;                                                  // 0 still .. 1 trembling
        RawImage _img;
        float _t;

        void Awake() => _img = GetComponent<RawImage>();

        public void Restart() => _t = 0f;

        void Update()
        {
            if (_img == null) return;
            _t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / Mathf.Max(0.01f, Seconds)));
            var r = new Rect(Mathf.Lerp(From.x, To.x, k), Mathf.Lerp(From.y, To.y, k), Mathf.Lerp(From.width, To.width, k), Mathf.Lerp(From.height, To.height, k));
            if (Shake > 0f)
            {
                float s = Shake * 0.0025f;
                r.x += (Mathf.PerlinNoise(_t * 7f, 0.3f) - 0.5f) * s;
                r.y += (Mathf.PerlinNoise(0.7f, _t * 7f) - 0.5f) * s;
            }
            _img.uvRect = r;
        }
    }

    /// <summary>Underwater light rays: soft beams that sway and breathe from the surface.</summary>
    public sealed class LightRays : MonoBehaviour
    {
        readonly List<(RectTransform rt, Image img, float phase, float speed, float baseX)> _rays = new List<(RectTransform, Image, float, float, float)>();
        float _t;

        public static LightRays Add(RectTransform parent, int count, float x0, float x1, float strength = 0.22f)
        {
            var go = UIKit.Stretch(UIKit.Rect(parent, "LightRays"));
            var lr = go.gameObject.AddComponent<LightRays>();
            var tex = BootCinema.Load("ray");
            if (tex == null) return lr;
            var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 1f));
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i + 0.5f) / count) + Random.Range(-0.03f, 0.03f);
                var rt = UIKit.Rect(go, "Ray" + i);
                rt.anchorMin = rt.anchorMax = new Vector2(x, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(Random.Range(120f, 260f), Random.Range(700f, 1100f));
                rt.localRotation = Quaternion.Euler(0, 0, Random.Range(-14f, 14f));
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = spr;
                img.raycastTarget = false;
                img.color = new Color(0.62f, 0.86f, 0.9f, strength);
                lr._rays.Add((rt, img, Random.Range(0f, 6.3f), Random.Range(0.25f, 0.6f), x));
            }
            return lr;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            foreach (var r in _rays)
            {
                float a = 0.55f + 0.45f * Mathf.Sin(_t * r.speed + r.phase);
                var c = r.img.color;
                c.a = Mathf.Lerp(0.04f, 0.26f, a * a);
                r.img.color = c;
                r.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * r.speed * 0.6f + r.phase) * 6f);
            }
        }
    }

    /// <summary>Drifting specks of silt and rising bubbles, wrapped around the screen.</summary>
    public sealed class UiDrift : MonoBehaviour
    {
        struct P { public RectTransform Rt; public Image Img; public Vector2 Pos, Vel; public float Size, Phase; public bool Bubble; }
        readonly List<P> _p = new List<P>();
        RectTransform _area;
        float _t;

        public static UiDrift Add(RectTransform parent, int specks, int bubbles, Color tint)
        {
            var area = UIKit.Stretch(UIKit.Rect(parent, "Drift"));
            var d = area.gameObject.AddComponent<UiDrift>();
            d._area = area;
            var dot = BootCinema.Load("dot");
            var bub = BootCinema.Load("bubble");
            for (int i = 0; i < specks + bubbles; i++)
            {
                bool bubble = i >= specks;
                var tex = bubble ? bub : dot;
                if (tex == null) continue;
                var rt = UIKit.Rect(area, bubble ? "Bubble" : "Speck");
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                img.raycastTarget = false;
                img.color = bubble ? new Color(0.8f, 0.95f, 1f, 0.55f) : new Color(tint.r, tint.g, tint.b, Random.Range(0.15f, 0.5f));
                var p = new P
                {
                    Rt = rt, Img = img, Bubble = bubble, Phase = Random.Range(0f, 6.3f),
                    Pos = new Vector2(Random.value, Random.value),
                    Vel = bubble ? new Vector2(0f, Random.Range(0.05f, 0.11f)) : new Vector2(Random.Range(-0.006f, 0.006f), Random.Range(-0.004f, 0.008f)),
                    Size = bubble ? Random.Range(6f, 16f) : Random.Range(2f, 7f),
                };
                rt.sizeDelta = Vector2.one * p.Size;
                d._p.Add(p);
            }
            return d;
        }

        void Update()
        {
            if (_area == null) return;
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            var size = _area.rect.size;
            for (int i = 0; i < _p.Count; i++)
            {
                var p = _p[i];
                p.Pos += p.Vel * dt;
                if (p.Bubble) p.Pos.x += Mathf.Sin(_t * 3f + p.Phase) * 0.0006f;
                else p.Pos += new Vector2(Mathf.Sin(_t * 0.4f + p.Phase), Mathf.Cos(_t * 0.3f + p.Phase)) * 0.0012f * dt * 60f * 0.1f;
                if (p.Pos.y > 1.05f) { p.Pos.y = -0.05f; p.Pos.x = Random.value; }
                if (p.Pos.y < -0.05f) p.Pos.y = 1.05f;
                if (p.Pos.x > 1.05f) p.Pos.x = -0.05f;
                if (p.Pos.x < -0.05f) p.Pos.x = 1.05f;
                p.Rt.anchoredPosition = new Vector2(p.Pos.x * size.x, p.Pos.y * size.y);
                _p[i] = p;
            }
        }
    }

    /// <summary>A warm glow over the lantern in the key art that flickers like a real flame.</summary>
    public sealed class UiFlicker : MonoBehaviour
    {
        Image _img;
        float _t, _base;

        public static UiFlicker Add(RectTransform parent, Vector2 anchor, float size, float strength = 0.55f)
        {
            var rt = UIKit.Rect(parent, "LanternGlow");
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = Vector2.one * size;
            var img = rt.gameObject.AddComponent<Image>();
            var tex = BootCinema.Load("dot");
            if (tex != null) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            img.raycastTarget = false;
            img.color = new Color(1f, 0.72f, 0.32f, strength);
            var f = rt.gameObject.AddComponent<UiFlicker>();
            f._img = img;
            f._base = strength;
            return f;
        }

        void Update()
        {
            if (_img == null) return;
            _t += Time.unscaledDeltaTime;
            float n = Mathf.PerlinNoise(_t * 9f, 0.5f) * 0.6f + Mathf.PerlinNoise(_t * 23f, 2f) * 0.4f;
            var c = _img.color;
            c.a = _base * (0.55f + 0.6f * n);
            _img.color = c;
            transform.localScale = Vector3.one * (0.9f + 0.2f * n);
        }
    }
}
