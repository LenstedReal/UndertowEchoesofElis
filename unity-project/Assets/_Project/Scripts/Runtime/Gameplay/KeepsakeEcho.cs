using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Listen instead of taking an object immediately. A trace of the previous owner
    /// forms above it. A second, previously found clue changes what comes into focus.
    /// Neither the projection nor the reward consumes the physical item.
    /// </summary>
    public sealed class KeepsakeEcho : MonoBehaviour
    {
        sealed class Trace
        {
            public readonly string Model, Sound, Earlier, LinkedModel;
            public Trace(string model, string sound, string earlier = null, string linkedModel = null)
            {
                Model = model; Sound = sound; Earlier = earlier; LinkedModel = linkedModel;
            }
        }

        static readonly Dictionary<string, Trace> Traces = new Dictionary<string, Trace>
        {
            { "a1_drawing1", new Trace("vera_tekne", "sfx_oars") },
            { "a1_drawing2", new Trace("kalyon", "sfx_ship_bell") },
            { "a1_locket", new Trace("vera_tekne", "sfx_echo_reached", "a1_drawing1", "vera_tekne") },
            { "a2_dadlog", new Trace("kask_kamerasi", "sfx_sonar_ping", "a1_locket", "kolye") },
            { "a2_drawing3", new Trace("muzik_kutusu", "sfx_undertow_breath") },
            { "a3_house_watch", new Trace("kask_kamerasi", "sfx_clock_chime", "a2_dadlog", "seyir_defteri") },
            { "a3_drawing4", new Trace("fener", "sfx_lantern_on") },
            { "a3_drawing5", new Trace("bez_bebek", "mb_note_a1_4", "a2_ruth_letter", "mektup") },
            { "a4_boot", new Trace("vera_tekne", "sfx_oars", "a1_drawing2", "kalyon") },
            { "a4_drawing6", new Trace("liman_evi", "sfx_release", "a1_locket", "kolye") }
        };

        const float Hold = 1.65f;
        ActRuntime _act;
        Interactable _source;
        Trace _trace;
        GameObject _image;
        Light _lamp;
        Text _label;
        RectTransform _fill;
        float _time;
        bool _revealed, _linked;
        public static bool InAlbum(GameState state, string id)
            => Traces.ContainsKey(id) && MemoryAlbum.Knows(state, id);

        public static string Sound(string id) => Traces.TryGetValue(id, out var t) ? t.Sound : null;

        public static string Connection(GameState state, string id)
        {
            if (!Traces.TryGetValue(id, out var entry) || !MemoryAlbum.Knows(state, entry.Earlier))
                return null;
            return entry.Earlier;
        }

        public static void Attach(ActRuntime act)
        {
            act.gameObject.AddComponent<KeepsakeEcho>()._act = act;
        }

        // Evaluate after both the player's raycast and the act's toggled/held listen mode.
        void LateUpdate()
        {
            if (_act == null || Game.Act != _act || !_act.Started || Game.UI == null) return;
            if (Game.Paused) return;
            var p = _act.Player;
            if (p == null || p.InputLocked || p.Hidden || Game.UI.Cinematic || Game.UI.ScreenCount > 0 ||
                Game.Flow.Busy || _act.Finishing || KeeperAI.Hunting || KeeperAI.Dying || JumpScare.Running)
            {
                Clear();
                return;
            }
            var focus = p.Focus;
            if (focus != null && (focus.Gone || !focus.isActiveAndEnabled || focus.Item == null)) focus = null;
            if (focus != _source)
            {
                Clear();
                if (focus != null && Traces.TryGetValue(focus.Item.Id, out var entry))
                    Begin(focus, entry);
            }
            if (_source == null || _trace == null) return;
            if (!_act.Listening)
            {
                _time = 0f;
                if (_image != null) _image.SetActive(false);
                if (_lamp != null) _lamp.enabled = false;
                if (_revealed) { _label.gameObject.SetActive(false); return; }
                _fill.anchorMax = new Vector2(0, 1);
                return;
            }
            _time += Mathf.Min(Time.deltaTime, .09f);
            float fraction = Mathf.Clamp01(_time / Hold);
            _fill.anchorMax = new Vector2(fraction, 1f);
            if (_time > .18f && _image == null && _lamp == null) BuildImage();
            if (_time >= Hold && !_revealed) Remember();
            if (_lamp == null) return;
            var toEye = p.EyePos - _source.Point;
            float size = Mathf.Clamp01((toEye.magnitude - .25f) / .85f);
            var at = _source.Point + toEye.normalized * (.22f * size);
            float rise = Mathf.SmoothStep(0, 1, (_time - .18f) / (Hold - .18f));
            float end = 1 - Mathf.SmoothStep(0, 1, (_time - Hold - 2.8f) / .7f);
            _lamp.enabled = end > 0f;
            _lamp.transform.position = at + toEye.normalized * .17f + Vector3.up * .21f;
            LightKit.SetLumens(_lamp, 18f * rise * end * size);
            if (_image == null) return;
            _image.SetActive(end > 0f);
            var facing = Vector3.ProjectOnPlane(toEye, Vector3.up);
            float yaw = facing.sqrMagnitude > .001f ? Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg : 0f;
            float sway = Game.Settings.ReduceFlashes ? 0 : Mathf.Sin(_time * 1.7f);
            _image.transform.SetPositionAndRotation(at + Vector3.up * (size * rise * (.09f + .012f * sway)),
                Quaternion.Euler(0, yaw + 24 + 17 * sway, 2 * sway));
            _image.transform.localScale = Vector3.one * (size * rise * end);
        }

        void Begin(Interactable source, Trace trace)
        {
            _source = source;
            if (_act.State.Has("listened:" + source.Item.Id)) return;
            _trace = trace;
            _linked = Connection(_act.State, source.Item.Id) != null;
            if (_label == null)
            {
                _label = UIKit.Label(Game.UI.HudLayer, "Listen to keepsake", "", 23, FontRole.Ui,
                    TextAnchor.MiddleCenter, UIKit.Ink);
                _label.raycastTarget = false;
                _label.gameObject.AddComponent<Shadow>().effectColor = Color.black;
                UIKit.Anchor(_label.rectTransform, new Vector2(.5f,.5f), new Vector2(.5f,0),
                    new Vector2(0,46),new Vector2(1160,46));
                var track = UIKit.Image(_label.transform,"Time",new Color(1,1,1,.16f));
                UIKit.Anchor(track.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),Vector2.zero,new Vector2(166,2));
                _fill = UIKit.Stretch(UIKit.Image(track.transform,"Heard",new Color(.97f,.77f,.48f)).rectTransform);
            }
            _label.gameObject.SetActive(true);
            _fill.anchorMax = new Vector2(0,1);
            _label.text = Game.Input.Tag(Game.Input.Listen) + "   " + Game.Loc["ui.input.listen"];
        }

        void BuildImage()
        {
            _lamp = LightKit.Point("Memory", transform, Vector3.zero,
                _linked ? LightKit.Lantern : LightKit.Sea, 0, 1.05f, false, false, 0);
            string model = _linked ? _trace.LinkedModel : _trace.Model;
            _image = ModelLib.Place(model, transform, _source.Point, Quaternion.identity,
                new Vector3(.36f,.25f,.31f), false);
            if (_image == null) return;
            foreach (var c in _image.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in _image.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Remember()
        {
            _revealed = true;
            if (!MemoryAlbum.Discover(_act.State, _source.Item.Id)) return;
            // Keep the flag and the benefit in the same next normal checkpoint.
            _act.Session.Sanity.Apply(_linked ? 6 : 3);
            _act.Session.SyncToState();
            var it = _source.Item;
            string title = Game.Loc[it.Drawing > 0 ? "drawing." + it.Drawing : it.TitleKey];
            if (_linked)
            {
                string before = _trace.Earlier == "a1_drawing1" ? "drawing.1" :
                    _trace.Earlier == "a1_drawing2" ? "drawing.2" : "item." + _trace.Earlier + ".title";
                title = Game.Loc[before] + "   /   " + title;
            }
            _label.text = title;
            Game.Audio.PlayAt(_trace.Sound, _source.Point, Bus.Effects, .43f, .95f, 1, 6);
            Game.Input.Rumble(.12f,.08f,.15f);
        }

        void Clear()
        {
            if (_label != null && _label.gameObject.activeSelf) _label.gameObject.SetActive(false);
            if (_image != null) Destroy(_image);
            if (_lamp != null) Destroy(_lamp.gameObject);
            _image = null; _lamp = null;
            _time = 0f; _revealed = false; _trace = null; _source = null;
        }

        void OnDestroy()
        {
            // Stage objects are children of the act; HUD lives across scenes.
            if (_label != null) Destroy(_label.gameObject);
        }
    }
}
