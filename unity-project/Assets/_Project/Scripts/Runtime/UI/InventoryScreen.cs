using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: what Elis carries, in a grid (the lantern and Mum's radio, keepsakes and things taken, the papers, the
    /// drawings). The chosen thing turns in a small light of its own on the right: the real model, rendered by a
    /// camera on a stage far below the world into a texture (as ChapterIntro's spear drop). Drag / right stick turns
    /// it, the wheel / triggers bring it closer, Interact reads the paper again. Pauses the game like the journal.
    /// Everything shown comes from the save itself ("used:" flags, notes read, drawings found), so it is never lost.
    /// </summary>
    public sealed class InventoryScreen : UIScreen
    {
        enum Cat { Tool = 0, Keepsake = 1, Paper = 2, Drawing = 3 }

        sealed class Entry
        {
            public string Title, Body, Model, Prop;
            public ItemDef Item;
            public int Drawing;
            public Cat Cat;
            public bool Readable => Item != null && (Item.HasText);
        }

        const int Columns = 4;
        const float CellW = 196f, CellH = 150f, Gap = 14f;
        const int StageLayer = 31;
        static readonly Vector3 StagePos = new Vector3(0f, -1500f, 0f);

        // prop -> model file (mirrors ModelLib's table, plus the carried things it does not dress)
        static readonly Dictionary<string, string> Models = new Dictionary<string, string>
        {
            { "map", "harita" }, { "sealedletter", "mektup" }, { "bunknote", "not_kagidi" }, { "childnote", "not_kagidi" },
            { "counternote", "not_kagidi" }, { "pact", "mektup" }, { "pocketwatch", "cep_saati" }, { "wristwatch", "kol_saati" },
            { "locket", "kolye" }, { "doll", "bez_bebek" }, { "lens", "mercek" }, { "nail", "civi" }, { "hook", "kanca" },
            { "lantern", "fener" }, { "radio", "el_telsizi" }, { "handradio", "el_telsizi" }, { "veramusicbox", "muzik_kutusu" },
            { "welly", "lastik_cizme" }, { "logbook", "seyir_defteri" }, { "ledger", "seyir_defteri" },
            { "taperecorder", "kasetcalar" }, { "clipbottle", "sise_kupur" }, { "familytree", "soy_agaci" },
            { "chest", "deniz_sandigi" }, { "nameboard", "ad_levhasi" },
        };

        readonly List<Entry> _entries = new List<Entry>();
        readonly List<Image> _cells = new List<Image>();
        int _sel;
        float _opened;
        RectTransform _content, _viewport;
        RawImage _view;
        Text _title, _body, _hint, _count;
        // stage
        GameObject _stage;
        Transform _pivot, _holder;
        Camera _cam;
        RenderTexture _rt;
        float _yaw = 25f, _pitch = 12f, _zoom = 1f, _idle;
        bool _dragging;
        readonly List<string> _calls = new List<string>();
        int _callIndex;
        AudioSource _playback;
        AudioClip _playbackClip;
        bool HasSound(Entry e) => e != null && ((e.Prop == "radio" && _calls.Count > 0) || e.Prop == "veramusicbox");
        void Silence()
        {
            if (_playback != null && _playback.clip == _playbackClip) Game.Audio.Stop(_playback,.1f);
            _playback = null;
            _playbackClip = null;
        }

        void Listen(Entry e)
        {
            Silence();
            bool box = e.Prop == "veramusicbox";
            string clip = "mb_lullaby_echo";
            if (!box)
            {
                string key = _calls[_callIndex];
                _body.text = (_callIndex+1) + " / " + _calls.Count + "   ·   " + Game.Loc[key];
                _callIndex = (_callIndex+1) % _calls.Count;
                clip = RadioRig.Recording(key);
                Game.Audio.Play2D("sfx_radio_click",Bus.Ui,.4f);
            }
            else _body.text = Game.Loc["caption.musicbox"] + "\n" + e.Body;
            _playback = Game.Audio.Play2D(clip, box ? Bus.Music : Bus.Voice, box ? .64f : 1f);
            if (_playback != null)
            {
                _playbackClip = _playback.clip;
                _playback.ignoreListenerPause = true;
            }
        }

        public override bool ShowCursor => true;

        public override void Build(RectTransform root)
        {
            Root = root;
            _opened = Time.unscaledTime;
            Collect();
            var bg = UIKit.Image(root, "Bg", new Color(0.015f, 0.017f, 0.02f, 0.94f));
            UIKit.Stretch((RectTransform)bg.transform);
            var title = UIKit.Label(root, "Title", Game.Loc["ui.inv.title"], 46, FontRole.Title, TextAnchor.MiddleLeft, UIKit.Ink);
            UIKit.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -50), new Vector2(900, 70));
            var rule = UIKit.Image(root, "Rule", UIKit.Accent);
            UIKit.Anchor((RectTransform)rule.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -122), new Vector2(860, 2));

            // grid (left), scrolled by hand so the pad's selection always stays in view
            _viewport = UIKit.Rect(root, "Viewport");
            UIKit.Anchor(_viewport, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -150), new Vector2(Columns * (CellW + Gap), 760));
            _viewport.gameObject.AddComponent<RectMask2D>();
            _content = UIKit.Rect(_viewport, "Content");
            _content.anchorMin = new Vector2(0, 1);
            _content.anchorMax = new Vector2(0, 1);
            _content.pivot = new Vector2(0, 1);
            _content.anchoredPosition = Vector2.zero;
            _cells.Clear();
            for (int i = 0; i < _entries.Count; i++) BuildCell(i);
            _count = UIKit.Label(root, "Count", Game.Loc.F("ui.inv.count", _entries.Count), 22, FontRole.Ui, TextAnchor.MiddleLeft, UIKit.Faint);
            UIKit.Anchor((RectTransform)_count.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 110), new Vector2(800, 36));

            // inspect view (right)
            var frame = UIKit.Image(root, "ViewFrame", new Color(1f, 1f, 1f, 0.06f));
            UIKit.Anchor((RectTransform)frame.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-100, -60), new Vector2(760, 560));
            var viewRt = UIKit.Rect(frame.transform, "View");
            UIKit.Stretch(viewRt, 2, 2, 2, 2);
            _view = viewRt.gameObject.AddComponent<RawImage>();
            _view.raycastTarget = false;
            var vig = UIKit.Image(viewRt, "Vignette", new Color(0f, 0f, 0f, 0.55f), UIKit.Vignette);
            UIKit.Stretch((RectTransform)vig.transform, -60, -60, -60, -60);
            _title = UIKit.Label(root, "ItemTitle", "", 36, FontRole.Title, TextAnchor.UpperLeft, UIKit.Accent);
            UIKit.Anchor((RectTransform)_title.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-100, -640), new Vector2(760, 54));
            _body = UIKit.Label(root, "ItemBody", "", 24, FontRole.Document, TextAnchor.UpperLeft, UIKit.Dim);
            _body.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Anchor((RectTransform)_body.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-100, -700), new Vector2(760, 240));
            _hint = UIKit.Label(root, "Hint", "", 22, FontRole.Ui, TextAnchor.LowerRight, UIKit.Faint);
            UIKit.Anchor((RectTransform)_hint.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-60, 40), new Vector2(1500, 40));
            UIKit.Anchor(UIKit.TextButton(root, "Back", "<  " + Game.Loc["ui.back"], 26, OnBack), new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 28), new Vector2(240, 58));

            BuildStage();
            _sel = Mathf.Clamp(_sel, 0, Mathf.Max(0, _entries.Count - 1));
            Select(_sel, true);
            Game.Audio.Play2D("sfx_paper", Bus.Ui, 0.35f, 1.2f);
        }

        // ------------------------------------------------------------------ what is carried
        void Collect()
        {
            _entries.Clear();
            var rt = Game.Act;
            var st = rt != null ? rt.State : null;
            var loc = Game.Loc;
            int oil = rt != null ? Mathf.RoundToInt(rt.Session.Lantern.Oil / Balance.OilMax * 100f) : 0;
            _entries.Add(new Entry { Title = loc["ui.inv.lantern"], Body = loc.F("ui.inv.lantern.body", oil), Model = "fener", Prop = "lantern", Cat = Cat.Tool });
            // Mum's radio: from the moment it is taken off Vera's boat (Act I's first minutes) to the end
            bool radio = st == null || (rt.Act != null && rt.Act.Id > 1) || st.Has("a1_radio") || st.Has("used:a1_radio");
            if (radio) _entries.Add(new Entry { Title = loc["ui.inv.radio"], Body = loc["ui.inv.radio.body"], Model = "el_telsizi", Prop = "radio", Cat = Cat.Tool });
            if (st == null) return;
            _calls.Clear();
            _calls.AddRange(RadioRig.Heard(st));
            var items = ContentDb.Acts.SelectMany(a => a.Items).ToList();
            foreach (var it in items)
            {
                if (it.Id == "a1_radio") continue; // represented by the working radio above
                bool have;
                Cat cat;
                switch (it.Kind)
                {
                    case ItemKind.Pickup: have = st.Has("used:" + it.Id); cat = Cat.Keepsake; break;
                    case ItemKind.Examine: have = Interactable.IsTakeable(it) && st.NotesRead.Contains(it.Id); cat = Cat.Keepsake; break;
                    case ItemKind.Note: have = (Interactable.IsTakeable(it) || it.Prop=="logbook" || it.Prop=="ledger" || it.Prop=="clipbottle") && st.NotesRead.Contains(it.Id); cat = it.Prop == "wristwatch" ? Cat.Keepsake : Cat.Paper; break;
                    case ItemKind.Tape: have = st.NotesRead.Contains(it.Id); cat = Cat.Keepsake; break;
                    case ItemKind.Drawing: have = st.Drawings.Contains(it.Drawing); cat = Cat.Drawing; break;
                    default: continue;
                }
                if (!have || it.Prop == "handradio") continue;   // the radio is already there, with the lantern
                var e = new Entry { Item = it, Prop = it.Prop, Cat = cat, Drawing = it.Kind == ItemKind.Drawing ? it.Drawing : 0 };
                e.Title = it.Kind == ItemKind.Drawing && loc.Has("drawing." + it.Drawing) ? loc["drawing." + it.Drawing] : (loc.Has(it.TitleKey) ? loc[it.TitleKey] : it.Id);
                e.Body = loc.Has(it.BodyKey) ? loc[it.BodyKey] : "";
                if (it.Prop != null) Models.TryGetValue(it.Prop, out e.Model);
                _entries.Add(e);
            }
            // tools first, then keepsakes, papers, drawings (each in story order)
            var sorted = _entries.Select((e, i) => (e, i)).OrderBy(x => (int)x.e.Cat).ThenBy(x => x.i).Select(x => x.e).ToList();
            _entries.Clear();
            _entries.AddRange(sorted);
        }

        void BuildCell(int i)
        {
            var e = _entries[i];
            int col = i % Columns, row = i / Columns;
            var cell = UIKit.Image(_content, "Cell" + i, new Color(1f, 1f, 1f, 0.05f));
            var crt = (RectTransform)cell.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0, 1);
            crt.pivot = new Vector2(0, 1);
            crt.anchoredPosition = new Vector2(col * (CellW + Gap), -row * (CellH + Gap));
            crt.sizeDelta = new Vector2(CellW, CellH);
            cell.raycastTarget = true;
            var pic = UIKit.Rect(crt, "Pic");
            UIKit.Anchor(pic, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(CellW - 70, CellH - 64));
            Texture tex = null;
            if (e.Cat == Cat.Drawing) tex = Resources.Load<Texture2D>("Undertow/Textures/drawing" + e.Drawing + "_a");
            else if (e.Cat == Cat.Paper) tex = Resources.Load<Texture2D>("Undertow/Textures/paper_a");
            if (tex != null)
            {
                var raw = pic.gameObject.AddComponent<RawImage>();
                raw.texture = tex;
                raw.raycastTarget = false;
                if (e.Cat == Cat.Paper) raw.color = new Color(0.9f, 0.86f, 0.76f, 0.9f);
            }
            else
            {
                var glow = UIKit.Image(pic, "Glow", e.Cat == Cat.Tool ? new Color(1f, 0.57f, 0.15f, 0.55f) : new Color(0.75f, 0.85f, 0.9f, 0.45f), UIKit.Soft);
                UIKit.Stretch((RectTransform)glow.transform, 22, 0, 22, 0);
            }
            var name = UIKit.Label(crt, "Name", e.Title, 19, FontRole.Ui, TextAnchor.MiddleCenter, UIKit.Ink);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Anchor((RectTransform)name.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 6), new Vector2(CellW - 12, 46));
            int k = i;
            var b = cell.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() =>
            {
                // the pad's A and Enter are handled in Tick; a Submit on a cell the EventSystem happened to select
                // would otherwise jump to that cell or open the note twice
                if (!UIKit.PointerClick()) return;
                if (k == _sel && (_entries[k].Readable || HasSound(_entries[k]))) Read();
                else Select(k, false);
            });
            _cells.Add(cell);
        }

        void Select(int i, bool first)
        {
            if (_entries.Count == 0) return;
            i = Mathf.Clamp(i, 0, _entries.Count - 1);
            if (i != _sel && !first) UIKit.PlayMove();
            Silence();
            _sel = i;
            for (int c = 0; c < _cells.Count; c++)
                _cells[c].color = c == _sel ? new Color(1f, 0.57f, 0.15f, 0.22f) : new Color(1f, 1f, 1f, 0.05f);
            var e = _entries[_sel];
            _title.text = e.Title;
            _body.text = e.Body ?? "";
            // keep the chosen row in view
            int row = _sel / Columns;
            float top = row * (CellH + Gap), view = _viewport.rect.height > 1f ? _viewport.rect.height : 760f;
            var pos = _content.anchoredPosition;
            if (top < pos.y) pos.y = top;
            else if (top + CellH > pos.y + view) pos.y = top + CellH - view;
            _content.anchoredPosition = pos;
            Show(e);
            Hints();
        }

        void Hints()
        {
            var inp = Game.Input;
            bool pad = inp.UsingGamepad;
            var e = _entries.Count > 0 ? _entries[_sel] : null;
            string s = (pad ? "[R]" : Game.Loc["ui.inv.drag"]) + "  " + Game.Loc["ui.inv.turn"] + "      " +
                       (pad ? "[LT] [RT]" : "[" + Game.Loc["ui.inv.wheel"] + "]") + "  " + Game.Loc["ui.inv.zoom"];
            if (HasSound(e)) s += "      " + (pad ? "[X]" : "[F]") + "  " + Game.Loc["ui.input.listen"];
            if (e != null && e.Readable) s += "      " + (pad ? "[A]" : "[E]") + "  " + Game.Loc["ui.inv.read"];
            if (!pad) s += "      " + inp.Tag(inp.Journal) + "  " + Game.Loc["ui.journal"];
            s += "      " + (pad ? "[B]" : "[Esc]") + "  " + Game.Loc["ui.close"];
            _hint.text = s;
        }

        void Read()
        {
            if (Game.UI.Top != this || _entries.Count == 0) return;   // never two readers for one press
            var e = _entries[_sel];
            if (!e.Readable) { if (HasSound(e)) Listen(e); return; }
            Silence();
            UIKit.PlayConfirm();
            Game.UI.Push(new NoteReader(e.Item, 0));
        }

        // ------------------------------------------------------------------ the little stage
        // The reader and inventory share the model stage, camera and controls.
        public static InventoryScreen Inspect(RectTransform root,ItemDef item,float paperWidth)
        {
            if(item.Prop==null || !Models.TryGetValue(item.Prop,out string model)) return null;
            var preview=new InventoryScreen();
            var holder=UIKit.Rect(root,"Inspect");
            float width=Mathf.Min(540f,(1920f-paperWidth)*.65f);
            UIKit.Anchor(holder,new Vector2(.5f,.5f),new Vector2(.5f,.5f),
                new Vector2(paperWidth*.5f+26,10),new Vector2(width,width*.75f));
            try
            {
                preview._view=holder.gameObject.AddComponent<RawImage>();
                preview.BuildStage();
                preview._stage.transform.position += Vector3.right * 30f;
                preview.Show(new Entry { Item=item,Model=model,Prop=item.Prop,Cat=Cat.Keepsake });
                var hint=UIKit.Label(holder,"Turn",Game.Loc["ui.rotate_relic"]+"   /   "+
                    (Game.Input.UsingGamepad?"RS":"↔"),23,FontRole.Ui,TextAnchor.MiddleCenter,UIKit.Ink);
                UIKit.Anchor(hint.rectTransform,new Vector2(.5f,0),new Vector2(.5f,1),new Vector2(0,-14),new Vector2(width,46));
                return preview;
            }
            catch(System.Exception e)
            {
                Debug.LogWarning("Object inspection: "+e.Message);
                preview.OnHide();
                Object.Destroy(holder.gameObject);
                return null;
            }
        }

        public void TurnPreview()
        {
            if(!_pivot || !_cam) return;
            float dt=Time.unscaledDeltaTime;
            var pad=Gamepad.current;
            var mouse=Mouse.current;
            Vector2 turn=mouse==null ? Vector2.zero : mouse.delta.ReadValue()*.25f;
            if(pad!=null) turn+=pad.rightStick.ReadValue()*dt*135f;
            if(turn.sqrMagnitude>.0001f) _idle=0; else _idle+=dt;
            _yaw-=turn.x;
            _pitch=Mathf.Clamp(_pitch+turn.y,-85f,85f);
            if(_idle>1.8f) _yaw+=dt*11;
            _pivot.localRotation=Quaternion.Slerp(_pivot.localRotation,Quaternion.Euler(_pitch,_yaw,0),1-Mathf.Exp(-15f*dt));
            float wheel=mouse==null?0:mouse.scroll.ReadValue().y;
            if(Mathf.Abs(wheel)>.1f) _zoom=Mathf.Clamp(_zoom-Mathf.Sign(wheel)*.07f,.58f,1.4f);
            if (pad!=null) _zoom=Mathf.Clamp(_zoom-(pad.rightTrigger.ReadValue()-pad.leftTrigger.ReadValue())*.85f*dt,.55f,1.4f);
            if((Keyboard.current!=null && Keyboard.current.rKey.wasPressedThisFrame) || (pad!=null && pad.buttonNorth.wasPressedThisFrame))
            { _zoom=1; _yaw=25; _pitch=12; _idle=0; }
            _cam.transform.localPosition=new Vector3(0,.03f,1.05f*_zoom);
        }

        void BuildStage()
        {
            _stage = new GameObject("InventoryStage");
            _stage.transform.position = StagePos;
            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(_stage.transform, false);
            var camGo = new GameObject("InventoryCam");
            camGo.transform.SetParent(_stage.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.03f, 1.05f);
            camGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.03f, -1.05f));
            _cam = camGo.AddComponent<Camera>();
            _cam.fieldOfView = 30f;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 8f;
            _cam.cullingMask = 1 << StageLayer;
            var hd = camGo.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.035f, 0.03f, 0.028f, 1f);
            _rt = new RenderTexture(1024, 768, 24, RenderTextureFormat.DefaultHDR) { name = "inventory_view" };
            _cam.targetTexture = _rt;
            _view.texture = _rt;
            // a warm key like the lantern, a cold rim like the moon, a little fill
            LightKit.Spot("Key", _stage.transform, new Vector3(-0.7f, 0.9f, 1.0f), Quaternion.LookRotation(new Vector3(0.7f, -0.9f, -1.0f)), LightKit.Lantern, 900f, 5f, 50f, false, false, 0f);
            LightKit.Point("Rim", _stage.transform, new Vector3(0.8f, 0.5f, -0.8f), LightKit.Moon, 520f, 4f, false, false, 0f);
            LightKit.Point("Fill", _stage.transform, new Vector3(0.6f, -0.2f, 1.2f), LightKit.Candle, 160f, 4f, false, false, 0f);
        }

        void Show(Entry e)
        {
            if (_pivot == null) return;
            if (_holder != null) Object.Destroy(_holder.gameObject);
            _holder = new GameObject("Item").transform;
            _holder.SetParent(_pivot, false);
            _pivot.localRotation = Quaternion.identity;
            GameObject inst = null;
            if (e.Model != null)
            {
                var src = ModelLib.Load(e.Model);
                if (src != null)
                {
                    inst = Object.Instantiate(src, _holder);
                    if (e.Model == "cizim") inst = null;
                }
            }
            if (inst == null) inst = Fallback(e).Spawn("item", _holder, Vector3.zero, Quaternion.identity, false);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = StageLayer;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            // flat things (papers, a map) are stood up to face the eye
            if (b.size.y < 0.25f * Mathf.Max(b.size.x, b.size.z)) inst.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float k = max > 1e-4f ? 0.44f / max : 1f;
            inst.transform.localScale *= k;
            b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            inst.transform.position += _pivot.position - b.center;
            foreach (var r in rs) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = true; }
            _yaw = e.Cat == Cat.Drawing || e.Cat == Cat.Paper ? 0f : 25f;
            _pitch = e.Cat == Cat.Drawing || e.Cat == Cat.Paper ? 0f : 12f;
            _zoom = 1f;
            _idle = 0f;
        }

        /// <summary>The thing built in code when no model file is there (also the drawings: the real sheet).</summary>
        static PropMesh Fallback(Entry e)
        {
            if (e.Cat == Cat.Drawing) return Props.Pinned("drawing" + Mathf.Clamp(e.Drawing, 1, 6), 0.3f, 0.4f);
            switch (e.Prop)
            {
                case "hook": return Props.Hook();
                case "nail": return Props.Nail();
                case "locket": return Props.Locket();
                case "pocketwatch":
                case "wristwatch": return Props.PocketWatch(true);
                case "doll": return Props.Doll();
                case "lantern": return Props.HangingLantern(false);
                case "map": return Props.Paper("parchment", 0.42f, 0.32f);
                case "chest":
                {
                    // the prism from the sea chest
                    var p = new PropMesh();
                    p["glass"].Cylinder(Vector3.zero, Quaternion.identity, 0.16f, 0.05f, 0.05f, 3);
                    p["brass"].Cylinder(new Vector3(0f, -0.01f, 0f), Quaternion.identity, 0.012f, 0.058f, 0.058f, 3);
                    return p;
                }
                case "radio":
                {
                    var p = new PropMesh();
                    p["darkmetal"].Box(new Vector3(0f, 0.09f, 0f), new Vector3(0.065f, 0.18f, 0.04f), Quaternion.identity);
                    p["black"].Cylinder(new Vector3(0.018f, 0.18f, 0f), Quaternion.identity, 0.16f, 0.005f, 0.003f, 6);
                    p["iron"].Box(new Vector3(0f, 0.12f, 0.021f), new Vector3(0.045f, 0.05f, 0.004f), Quaternion.identity);
                    return p;
                }
                default: return Props.Paper("paper", 0.21f, 0.28f);
            }
        }

        // ------------------------------------------------------------------ input
        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            var k = Keyboard.current;
            var g = Gamepad.current;
            var m = Mouse.current;
            bool fresh = Time.unscaledTime - _opened < 0.2f;
            if (!fresh)
            {
                if (Game.Input.PressedRaw(Game.Input.Inventory, true)) { OnBack(); return; }
                if (Game.Input.PressedRaw(Game.Input.Journal, true))
                {
                    UIKit.PlayMove();
                    Game.UI.Pop(this);
                    Game.UI.Push(new JournalScreen(1));
                    return;
                }
            }
            // an empty bag has nothing to move through, but the keys above must still close it
            if (_entries.Count == 0) return;
            if (!fresh && HasSound(_entries[_sel]) &&
                ((k != null && k.fKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame)))
            {
                Listen(_entries[_sel]);
                return;
            }
            // move in the grid
            int dx = 0, dy = 0;
            if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) dx = -1;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) dx = 1;
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) dy = -1;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) dy = 1;
            }
            if (g != null)
            {
                if (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame) dx = -1;
                if (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame) dx = 1;
                if (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame) dy = -1;
                if (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame) dy = 1;
            }
            if (dx != 0 || dy != 0)
            {
                int n = _sel + dx + dy * Columns;
                if (n >= 0 && n < _entries.Count) Select(n, false);
            }
            if (!fresh && ((k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame))) Read();
            if ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) { _yaw = 25f; _pitch = 12f; _zoom = 1f; }

            // turn and zoom
            Vector2 turn = Vector2.zero;
            if (m != null)
            {
                var mp = m.position.ReadValue();
                bool overView = mp.x > Screen.width * 0.5f;
                if (m.leftButton.wasPressedThisFrame && overView) _dragging = true;
                if (!m.leftButton.isPressed) _dragging = false;
                if (_dragging || m.rightButton.isPressed) turn += m.delta.ReadValue() * 0.35f;
                float wheel = m.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f) _zoom = Mathf.Clamp(_zoom - Mathf.Sign(wheel) * 0.08f, 0.45f, 1.5f);
            }
            if (g != null)
            {
                var rs = g.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.02f) turn += rs * 160f * dt * new Vector2(1f, -1f);
                float z = g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue();
                _zoom = Mathf.Clamp(_zoom - z * 0.9f * dt, 0.45f, 1.5f);
            }
            if (turn.sqrMagnitude > 0.0001f) _idle = 0f;
            else _idle += dt;
            _yaw -= turn.x;
            _pitch = Mathf.Clamp(_pitch + turn.y, -80f, 80f);
            if (_idle > 3f) _yaw += dt * 12f;   // left alone, it turns slowly in the light
            if (_pivot != null) _pivot.localRotation = Quaternion.Slerp(_pivot.localRotation, Quaternion.Euler(_pitch, _yaw, 0f), Mathf.Clamp01(dt * 14f));
            if (_cam != null) _cam.transform.localPosition = new Vector3(0f, 0.03f, 1.05f * _zoom);
        }

        public override void OnHide()
        {
            Silence();
            if (_cam != null) _cam.targetTexture = null;
            if (_stage != null) Object.Destroy(_stage);
            _stage = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            _rt = null;
        }

        public override void OnShow()
        {
            base.OnShow();
            // back from the note reader: the stage is still there; after a full close it is built again
            if (_stage == null && Root != null && _view != null)
            {
                BuildStage();
                if (_entries.Count > 0) Show(_entries[_sel]);
            }
        }
    }
}
