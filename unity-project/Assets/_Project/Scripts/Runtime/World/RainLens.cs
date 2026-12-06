using UnityEngine;
using UnityEngine.UI;

namespace Undertow
{
    /// <summary>
    /// 2.0: rain on the eye. Out in the open in the storm of Acts I-III (nothing overhead: the room is open and a ray
    /// straight up hits nothing), drops land on the view - more when Elis looks up into the rain or runs into it.
    /// Most cling as beads; some grow heavy and run down, leaving a wet trail. Step under a roof and they all run
    /// off and are gone in a second. A plain UI overlay (generated textures, RainTex.LensDrop / LensTrail) on its
    /// own canvas under the HUD: no shader or post effect involved. Settings: Game.Settings.CameraRainDrops.
    /// </summary>
    public sealed class RainLens : MonoBehaviour
    {
        const int Cap = 56;
        const float RefW = 1920f, RefH = 1080f;

        sealed class Drop
        {
            public RectTransform Rt, TrailRt;
            public RawImage Img, Trail;
            public bool Live, Sliding;
            public float Size, Age, Life, Speed, SlideIn, TrailLen, Alpha, Wobble;
            public Vector2 Pos;
        }

        static RainLens _inst;
        readonly Drop[] _drops = new Drop[Cap];
        Canvas _canvas;
        CanvasGroup _group;
        ActRuntime _act;
        float _acc, _coverT, _wipe;
        bool _covered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_inst != null) return;
            var go = new GameObject("RainLens");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<RainLens>();
            _inst.Build();
        }

        void Build()
        {
            gameObject.layer = 5;
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            var drop = RainTex.LensDrop();
            var trail = RainTex.LensTrail();
            for (int i = 0; i < Cap; i++)
            {
                var d = new Drop();
                d.TrailRt = UIKit.Rect(transform, "Trail" + i);
                d.TrailRt.anchorMin = d.TrailRt.anchorMax = new Vector2(0.5f, 0.5f);
                d.TrailRt.pivot = new Vector2(0.5f, 0f);
                d.Trail = d.TrailRt.gameObject.AddComponent<RawImage>();
                d.Trail.texture = trail;
                d.Trail.raycastTarget = false;
                d.Rt = UIKit.Rect(transform, "Drop" + i);
                d.Rt.anchorMin = d.Rt.anchorMax = new Vector2(0.5f, 0.5f);
                d.Img = d.Rt.gameObject.AddComponent<RawImage>();
                d.Img.texture = drop;
                d.Img.raycastTarget = false;
                d.Rt.gameObject.SetActive(false);
                d.TrailRt.gameObject.SetActive(false);
                _drops[i] = d;
            }
        }

        void Update()
        {
            var act = Game.Act;
            if (act != _act) { _act = act; Clear(); }
            bool photo = Game.UI != null && Game.UI.Top is PhotoMode;
            bool on = Game.Settings != null && Game.Settings.CameraRainDrops;
            _group.alpha = photo ? 0f : 1f;
            if (act == null || act.Player == null || !on) { Clear(); return; }
            float dt = Time.deltaTime;          // frozen while paused
            if (dt <= 0f) return;

            var p = act.Player;
            var room = act.Room;
            bool storm = act.Act != null && act.Act.Id <= 3;
            bool open = storm && room != null && room.Outdoor && !room.Ceil && !p.Hidden && !Game.UI.Cinematic;
            // something overhead (an awning, a gallery, the hull)? checked a few times a second
            _coverT -= dt;
            if (_coverT <= 0f && open)
            {
                _coverT = 0.25f;
                _covered = Physics.Raycast(p.EyePos + Vector3.up * 0.2f, Vector3.up, 30f, PlayerRig.LosMask, QueryTriggerInteraction.Ignore);
            }
            bool exposed = open && !_covered;
            _wipe = exposed ? 0f : _wipe + dt;

            if (exposed)
            {
                // looking up into the rain fills the view; looking down, only a few find it
                float up = Mathf.Clamp01(p.Forward.y * 1.6f + 0.35f);
                float rate = (3f + 20f * up) * (p.Sprinting ? 1.35f : 1f);
                _acc += rate * dt;
                while (_acc >= 1f) { _acc -= 1f; Spawn(up); }
            }
            else _acc = 0f;

            for (int i = 0; i < Cap; i++)
            {
                var d = _drops[i];
                if (!d.Live) continue;
                d.Age += dt;
                if (!exposed)
                {
                    // under a roof: everything runs off and dries
                    d.Sliding = true;
                    d.Speed = Mathf.Max(d.Speed, 380f + d.Size * 6f);
                    d.Alpha -= dt * 1.1f;
                }
                else if (!d.Sliding && d.Age > d.SlideIn)
                {
                    d.Sliding = true;
                    d.Speed = Random.Range(60f, 220f) * (d.Size / 30f);
                }
                if (d.Sliding)
                {
                    d.Pos.y -= d.Speed * dt;
                    d.Pos.x += Mathf.Sin(d.Age * 7f + d.Wobble) * 9f * dt;
                    d.TrailLen = Mathf.Min(d.TrailLen + d.Speed * dt * 0.6f, 60f + d.Size * 4f);
                    d.Speed = Mathf.Min(d.Speed + 40f * dt, 900f);
                }
                if (exposed && d.Age > d.Life) d.Alpha -= dt * 0.8f;   // old beads dry out
                if (d.Alpha <= 0f || d.Pos.y < -RefH * 0.5f - 80f) { Kill(d); continue; }
                d.Rt.anchoredPosition = d.Pos;
                d.Img.color = new Color(1f, 1f, 1f, Mathf.Clamp01(d.Alpha));
                if (d.Sliding)
                {
                    if (!d.TrailRt.gameObject.activeSelf) d.TrailRt.gameObject.SetActive(true);
                    d.TrailRt.anchoredPosition = d.Pos + new Vector2(0f, d.Size * 0.2f);
                    d.TrailRt.sizeDelta = new Vector2(d.Size * 0.45f, d.TrailLen);
                    d.Trail.color = new Color(1f, 1f, 1f, Mathf.Clamp01(d.Alpha) * 0.8f);
                }
            }
        }

        void Spawn(float up)
        {
            Drop d = null;
            for (int i = 0; i < Cap; i++) if (!_drops[i].Live) { d = _drops[i]; break; }
            if (d == null) return;
            d.Live = true;
            d.Sliding = false;
            d.Age = 0f;
            d.Size = Random.Range(10f, 26f) + Random.value * Random.value * 34f;
            d.Life = Random.Range(3f, 7f);
            d.SlideIn = d.Size > 32f ? Random.Range(0.2f, 1.5f) : Random.Range(2f, 9f);
            d.TrailLen = 0f;
            d.Speed = 0f;
            d.Alpha = Random.Range(0.6f, 0.95f);
            d.Wobble = Random.value * 6f;
            // looking up, the drops land all over; ahead, mostly in the upper half
            float yMin = Mathf.Lerp(-0.1f, -0.5f, up) * RefH;
            d.Pos = new Vector2(Random.Range(-0.5f, 0.5f) * RefW * 1.05f, Random.Range(yMin, 0.5f * RefH));
            d.Rt.sizeDelta = new Vector2(d.Size, d.Size * Random.Range(0.92f, 1.12f));
            d.Rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-12f, 12f));
            d.Rt.gameObject.SetActive(true);
            d.TrailRt.gameObject.SetActive(false);
        }

        static void Kill(Drop d)
        {
            d.Live = false;
            d.Rt.gameObject.SetActive(false);
            d.TrailRt.gameObject.SetActive(false);
        }

        void Clear()
        {
            _acc = 0f;
            foreach (var d in _drops) if (d != null && d.Live) Kill(d);
        }
    }
}
