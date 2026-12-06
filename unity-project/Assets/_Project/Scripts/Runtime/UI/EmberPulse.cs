using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undertow
{
    /// <summary>2.0: the red PLAY button glows like a coal, brightens and beats once when the pointer is on it.</summary>
    public sealed class EmberPulse : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        Image _img;
        Color _base;
        bool _over;
        float _t, _beat;
        Outline _glow;

        void Awake()
        {
            _img = GetComponent<Image>();
            if (_img != null) _base = _img.color;
            _glow = gameObject.AddComponent<Outline>();
            _glow.effectDistance = new Vector2(3f, -3f);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _over = true;
            _beat = 1f;
            if (Game.Audio != null) Game.Audio.Play2D("sfx_heartbeat", Bus.Ui, 0.6f);
        }

        public void OnPointerExit(PointerEventData e) => _over = false;

        void Update()
        {
            if (_img == null) return;
            _t += Time.unscaledDeltaTime;
            _beat = Mathf.Max(0f, _beat - Time.unscaledDeltaTime * 3f);
            float ember = 0.82f + 0.18f * Mathf.Sin(_t * 2.1f) * Mathf.Sin(_t * 0.7f + 1f);
            float k = (_over ? 1.25f : 1f) * ember + _beat * 0.35f;
            _img.color = new Color(Mathf.Clamp01(_base.r * k), _base.g * k, _base.b * k, _base.a);
            _glow.effectColor = new Color(1f, 0.35f, 0.1f, (_over ? 0.75f : 0.35f) * ember + _beat * 0.3f);
            float s = 1f + (_over ? 0.04f : 0f) + _beat * 0.05f;
            transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(s, s, 1f), Time.unscaledDeltaTime * 12f);
        }
    }
}
