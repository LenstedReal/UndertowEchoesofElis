using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>Base for list menus: a title, a column of entries, input hints at the bottom.</summary>
    public abstract class MenuScreen : UIScreen
    {
        protected RectTransform Column;
        protected Text TitleText, SubText;
        protected readonly List<Selectable> Items = new List<Selectable>();
        protected virtual float ColumnX => 150f;
        protected virtual float ColumnWidth => 760f;
        protected virtual bool Backdrop => true;

        protected void Frame(string title, string sub = null, float top = 170f)
        {
            Items.Clear();
            if (Backdrop)
            {
                var shade = UIKit.Image(Root, "Shade", new Color(0, 0, 0, 0.62f), UIKit.White);
                UIKit.FullHeight((RectTransform)shade.transform, 0f, 0f, ColumnX + ColumnWidth + 120f);
                var fade = UIKit.Image(Root, "ShadeEdge", new Color(0, 0, 0, 0.62f), UIKit.Soft);
                UIKit.FullHeight((RectTransform)fade.transform, 0.5f, ColumnX + ColumnWidth + 120f, 360f, 720f);
            }
            TitleText = UIKit.Label(Root, "Title", title, 64, FontRole.Title, TextAnchor.LowerLeft);
            UIKit.Anchor((RectTransform)TitleText.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ColumnX, -top + 90f), new Vector2(ColumnWidth + 200f, 90f));
            if (sub != null)
            {
                SubText = UIKit.Label(Root, "Sub", sub, 24, FontRole.Document, TextAnchor.UpperLeft, UIKit.Dim);
                UIKit.Anchor((RectTransform)SubText.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ColumnX + 4f, -top - 6f), new Vector2(ColumnWidth, 60f));
                SubText.fontStyle = FontStyle.Italic;
            }
            var line = UIKit.Image(Root, "Rule", UIKit.Line);
            UIKit.Anchor((RectTransform)line.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ColumnX, -top - (sub != null ? 64f : 20f)), new Vector2(ColumnWidth, 1f));
            Column = UIKit.Rect(Root, "Column");
            UIKit.Anchor(Column, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ColumnX, -top - (sub != null ? 84f : 40f)), new Vector2(ColumnWidth, 760f));
            UIKit.VList(Column, 4f);
            Hints(Root, null, OnBack);
        }

        /// <summary>Key hints at the bottom right; with <paramref name="back"/>, also a clickable Back for the mouse and touch.</summary>
        public static void Hints(RectTransform root, string extra = null, Action back = null)
        {
            bool pad = Game.Input.UsingGamepad;
            string ok = pad ? "[A]" : "[Enter]";
            string esc = pad ? "[B]" : "[Esc]";
            var t = UIKit.Label(root, "Hints", (extra != null ? extra + "      " : "") + ok + "  " + Game.Loc["ui.select"] + "      " + esc + "  " + Game.Loc["ui.back"], 22, FontRole.Ui, TextAnchor.LowerRight, UIKit.Faint);
            UIKit.Anchor((RectTransform)t.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-60, 40), new Vector2(1200, 40));
            if (back != null)
                UIKit.Anchor(UIKit.TextButton(root, "Back", "<  " + Game.Loc["ui.back"], 26, back), new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 28), new Vector2(240, 58));
        }

        protected MenuButton Button(string key, Action click, bool disabled = false, int size = 38)
        {
            var b = MenuButton.Create<MenuButton>(Column, Game.Loc[key], size, click, size + 22f);
            b.Disabled = disabled;
            b.Refresh();
            Items.Add(b);
            return b;
        }

        protected MenuButton ButtonText(string text, Action click, bool disabled = false, int size = 34)
        {
            var b = MenuButton.Create<MenuButton>(Column, text, size, click, size + 22f);
            b.Disabled = disabled;
            b.Refresh();
            Items.Add(b);
            return b;
        }

        protected void Finish()
        {
            UIKit.ChainVertical(Items);
            foreach (var s in Items)
            {
                if (s is MenuButton mb && mb.Disabled) continue;
                FirstSelected = s;
                break;
            }
        }
    }

    /// <summary>Vera at first light. Artwork and live controls use independent anchors.</summary>
    public sealed class MainMenu : MenuScreen
    {
        public override bool PausesGame => false;
        public override bool DimBackground => false;
        protected override bool Backdrop => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            Items.Clear();
            var sea = BootCinema.Load("vera_fog");
            if (sea) HarbourStorm.Mount(BootCinema.Cover(root, "Vera", sea).rectTransform);
            UiDrift.Add(root, 16, 0, new Color(0.68f,0.78f,0.76f));
            var group = BootCinema.Area(root, "Shore", .078f, .085f, .55f, .88f);
            void Caption(string text, float lo, float hi, int size, FontRole face, Color tint)
            {
                var slot = BootCinema.Area(group, "Lettering", 0,lo,1,hi);
                var label = UIKit.Label(slot, "Ink", text,size,face,TextAnchor.MiddleLeft,tint);
                UIKit.Stretch(label.rectTransform);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 13;
                label.resizeTextMaxSize = size;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var warm = new Color(0.89f,0.76f,0.54f);
            Caption("UNDERTOW", .802f, 1, 112, FontRole.Title, new Color(.95f,.94f,.88f));
            Caption("E C H O E S    O F    E L I S", .753f,.82f,26,FontRole.Title,warm);
            var rule = BootCinema.Area(group, "Tide",0,.69f,.32f,.692f);
            UIKit.Stretch(UIKit.Image(rule,"Gold",warm).rectTransform);
            bool hasSave = Game.Saves.HasAnySave();
            int index = 0;
            void Choice(string key, Action select)
            {
                float y = .614f - index++ * .078f;
                var row = BootCinema.Area(group, key, 0,y-.074f,.86f,y);
                var button = MenuButton.Create<HarbourButton>(row,Game.Loc[key],36,select);
                UIKit.Stretch(button.transform as RectTransform);
                button.GetComponent<LayoutElement>().ignoreLayout = true;
                button.Label.resizeTextForBestFit = true;
                button.Label.resizeTextMinSize = 16;
                button.Label.resizeTextMaxSize = 36;
                UIKit.Stretch(button.Label.rectTransform, 0,0,0,0);
                UIKit.Anchor(button.Marker.rectTransform,new Vector2(0,.5f),new Vector2(.5f,.5f),
                    new Vector2(-22,0),new Vector2(8,8));
                button.Marker.color = warm;
                button.Refresh();
                Items.Add(button);
            }
            if (hasSave) Choice("ui.continue", () => Game.Flow.Continue());
            Choice("ui.new_game", () => Game.UI.Push(new SlotSelect(SlotSelect.Mode.New)));
            if (hasSave) Choice("ui.load_game", () => Game.UI.Push(new SlotSelect(SlotSelect.Mode.Load)));
            Choice("ui.settings", () => Game.UI.Push(new SettingsScreen()));
            Choice("ui.extras", () => Game.UI.Push(new ExtrasScreen()));
            Choice("ui.credits", () => Game.UI.Push(new CreditsScreen(false)));
            Choice("ui.quit", () => Game.UI.Push(new ConfirmScreen(Game.Loc["ui.quit"], Game.Loc["ui.quit_confirm"], Quit, null)));
            Finish();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public override void OnBack() { }
    }

    public sealed class HarbourButton : MenuButton
    {
        public override void Refresh()
        {
            base.Refresh();
            if (Highlight) Highlight.enabled = false;
            if (Label) Label.color = Selected ? new Color(1f,.86f,.62f) : new Color(.85f,.87f,.83f);
        }
    }

    public sealed class SlotSelect : MenuScreen
    {
        public enum Mode { New, Load, Chapter }
        readonly Mode _mode;
        readonly int _chapter;

        public SlotSelect(Mode mode, int chapter = 1)
        {
            _mode = mode;
            _chapter = chapter;
        }

        public override bool PausesGame => false;

        public static string Describe(SaveSummary s)
        {
            if (!s.Valid) return Game.Loc["ui.slot_empty"];
            var act = ContentDb.Act(Mathf.Clamp(s.Act, 1, 4));
            string chapter = s.Act >= 5 ? Game.Loc["ui.slot_finished"] : (act != null ? Game.Loc[act.NameKey] : "");
            var t = TimeSpan.FromSeconds(s.PlaySeconds);
            string time = ((int)t.TotalHours).ToString("0") + ":" + t.Minutes.ToString("00");
            string when = "";
            if (DateTime.TryParse(s.SavedUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var dt))
                when = dt.ToLocalTime().ToString("yyyy-MM-dd  HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            return chapter + "   ·   " + time + "   ·   " + Game.Loc.F("ui.slot_drawings", s.Drawings) + "   ·   " + when;
        }

        public override void Build(RectTransform root)
        {
            Root = root;
            string title = _mode == Mode.Load ? Game.Loc["ui.load_game"] : (_mode == Mode.New ? Game.Loc["ui.new_game"] : Game.Loc["ui.chapters"]);
            Frame(title, Game.Loc[_mode == Mode.Load ? "ui.slot_pick_load" : "ui.slot_pick_new"]);
            for (int i = 0; i < SaveService.SlotCount; i++)
            {
                int slot = i;
                var s = Game.Saves.Summary(i);
                var b = ButtonText(Game.Loc.F("ui.slot", i + 1) + "\n<size=22><color=#8e8e8c>" + Describe(s) + "</color></size>", () => Pick(slot, s), _mode == Mode.Load && !s.Valid, 34);
                UIKit.Size(b, 96f);
            }
            if (_mode == Mode.Chapter) ButtonText(Game.Loc["ui.slot_nosave"], () => Game.Flow.StartChapter(_chapter, -1));
            if (_mode == Mode.Load)
            {
                var del = UIKit.Label(root, "DelHint", (Game.Input.UsingGamepad ? "[Y]" : "[Del]") + "  " + Game.Loc["ui.slot_delete"], 22, FontRole.Ui, TextAnchor.LowerLeft, UIKit.Faint);
                UIKit.Anchor((RectTransform)del.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(330, 40), new Vector2(600, 40));   // right of the Back button (60..300), clear of it in every language
            }
            Finish();
        }

        void Pick(int slot, SaveSummary s)
        {
            switch (_mode)
            {
                case Mode.Load:
                    if (s.Valid) Game.Flow.LoadSlot(slot);
                    break;
                case Mode.New:
                    if (s.Valid) Game.UI.Push(new ConfirmScreen(Game.Loc["ui.overwrite"], Game.Loc["ui.overwrite_body"], () => Game.Flow.NewGame(slot), null));
                    else Game.Flow.NewGame(slot);
                    break;
                case Mode.Chapter:
                    if (s.Valid) Game.UI.Push(new ConfirmScreen(Game.Loc["ui.overwrite"], Game.Loc["ui.overwrite_body"], () => Game.Flow.StartChapter(_chapter, slot), null));
                    else Game.Flow.StartChapter(_chapter, slot);
                    break;
            }
        }

        public override void Tick()
        {
            if (_mode != Mode.Load) return;
            bool del = (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.deleteKey.wasPressedThisFrame) ||
                       (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.buttonNorth.wasPressedThisFrame);
            if (!del) return;
            var cur = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
            int idx = cur != null ? Items.FindIndex(x => x.gameObject == cur) : -1;
            if (idx < 0 || idx >= SaveService.SlotCount || !Game.Saves.Summary(idx).Valid) return;
            Game.UI.Push(new ConfirmScreen(Game.Loc["ui.slot_delete"], Game.Loc.F("ui.slot_delete_body", idx + 1), () =>
            {
                Game.Saves.Delete(idx);
                Game.UI.Pop(Game.UI.Top);
                Game.UI.Replace(new MainMenu());
                Game.UI.Push(new SlotSelect(Mode.Load));
            }, null, true));
        }
    }

    // ------------------------------------------------------------------ chapters
    public sealed class ChapterSelect : MenuScreen
    {
        public override bool PausesGame => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            Frame(Game.Loc["ui.chapters"], Game.Loc["ui.chapters_sub"]);
            for (int a = 1; a <= 4; a++)
            {
                int act = a;
                bool open = Game.Saves.ChapterUnlocked(a) || Game.Achievements.Profile.HighestActReached >= a;
                var def = ContentDb.Act(a);
                string name = open ? Game.Loc[def.NameKey] : Game.Loc["ui.locked"];
                string line = open ? Game.Loc[def.LineKey] : "";
                var b = ButtonText(RomanAct(a) + "   " + name + (line.Length > 0 ? "\n<size=22><color=#8e8e8c>" + line + "</color></size>" : ""), () => Game.UI.Push(new SlotSelect(SlotSelect.Mode.Chapter, act)), !open, 34);
                UIKit.Size(b, 96f);
            }
            Finish();
        }

        public static string RomanAct(int a) => a == 1 ? "I" : (a == 2 ? "II" : (a == 3 ? "III" : "IV"));
    }

    // ------------------------------------------------------------------ extras
    public sealed class ExtrasScreen : MenuScreen
    {
        public override bool PausesGame => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            var p = Game.Achievements.Profile;
            Frame(Game.Loc["ui.extras"], Game.Loc.F("ui.extras_sub", p.UnlockedCount, AchievementProfile.All.Length));
            Button("ui.load_game", () => Game.UI.Push(new SlotSelect(SlotSelect.Mode.Load)), !Game.Saves.HasAnySave());
            Button("ui.chapters", () => Game.UI.Push(new ChapterSelect()));
            Button("ui.achievements", () => Game.UI.Push(new AchievementsScreen()));
            Button("ui.gallery", () => Game.UI.Push(new GalleryScreen()));
            Button("ui.endings", () => Game.UI.Push(new EndingsListScreen()));
            Button("ui.notices", () => Game.UI.Push(new ArchivePages()));
            if (p.FinishedOnce) Button("ui.musicbox", () =>
            {
                // the third version of the lullaby: the way Mum first sang it, the right words and a major ending
                Game.Audio.StopMusic(1.5f);
                Game.Audio.Play2D("mb_lullaby_isabel", Bus.Music, 0.95f);
                Game.UI.Subtitles.Caption(Game.Loc["caption.isabel"], 6f);
                Game.Achievements.Unlock("isabel");
            });
            Finish();
        }
    }

    public sealed class AchievementsScreen : MenuScreen
    {
        public override bool PausesGame => false;
        protected override float ColumnWidth => 1300f;

        public override void Build(RectTransform root)
        {
            Root = root;
            var p = Game.Achievements.Profile;
            Frame(Game.Loc["ui.achievements"], Game.Loc.F("ui.extras_sub", p.UnlockedCount, AchievementProfile.All.Length), 150f);
            var area = UIKit.Rect(Column, "Area");
            UIKit.Size(area.gameObject.AddComponent<LayoutElement>(), 760f);
            var content = UIKit.ScrollList(area, out var scroll, 6f);
            foreach (var a in AchievementProfile.All)
            {
                bool got = p.IsUnlocked(a.Id);
                string title = got || !a.Hidden ? Game.Loc[a.TitleKey] : Game.Loc["ui.hidden_achievement"];
                string desc = got || !a.Hidden ? Game.Loc[a.DescKey] : Game.Loc["ui.hidden_achievement_desc"];
                var b = MenuButton.Create<MenuButton>(content, title + "\n<size=21><color=#bbbbba>" + desc + "</color></size>", 30, null, 88f);
                UIKit.Stretch(b.Label.rectTransform,119,0,12,0);
                var emblem=UIKit.Rect(b.transform,"Medal");
                UIKit.Anchor(emblem,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(32,0),new Vector2(72,72));
                var icon=emblem.gameObject.AddComponent<RawImage>();
                icon.raycastTarget=false;
                var token=got?a.Id:(a.Hidden?"hidden":a.Id+"_locked");
                icon.texture=Resources.Load<Texture2D>("Undertow/UI/Achievements/"+token);
                icon.enabled=icon.texture!=null;
                b.Label.font = UIKit.F(FontRole.Ui);
                Items.Add(b);
            }
            Finish();
            // scroll the selected row into view
            foreach (var it in Items)
            {
                var mb = it as MenuButton;
                mb.OnClick = null;
            }
            _scroll = scroll;
        }

        ScrollRect _scroll;
        readonly ScrollFollow _follow = new ScrollFollow();

        public override void Tick() => _follow.Tick(_scroll, 10f);
    }

    /// <summary>Elis's drawings found in any save slot.</summary>
    public sealed class GalleryScreen : UIScreen
    {
        public override bool PausesGame => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            var bg = UIKit.Image(root, "Bg", new Color(0, 0, 0, 0.85f));
            UIKit.Stretch((RectTransform)bg.transform);
            var title = UIKit.Label(root, "Title", Game.Loc["ui.gallery"], 60, FontRole.Title, TextAnchor.MiddleCenter);
            UIKit.Anchor((RectTransform)title.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(1400, 90));
            var found = new HashSet<int>();
            for (int i = 0; i < SaveService.SlotCount; i++)
                if (Game.Saves.Load(i, out var s)) foreach (var d in s.Drawings) found.Add(d);
            if (Game.Act != null) foreach (var d in Game.Act.State.Drawings) found.Add(d);
            var grid = UIKit.Rect(root, "Grid");
            UIKit.Anchor(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1500, 760));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(440, 360);
            g.spacing = new Vector2(40, 30);
            g.childAlignment = TextAnchor.MiddleCenter;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            Selectable first = null;
            var items = new List<Selectable>();
            for (int i = 1; i <= 6; i++)
            {
                var cell = UIKit.Rect(grid, "Cell" + i);
                var frame = cell.gameObject.AddComponent<Image>();
                frame.color = new Color(1, 1, 1, 0.06f);
                var sel = cell.gameObject.AddComponent<Button>();
                var colors = sel.colors;
                colors.selectedColor = new Color(1f, 0.573f, 0.153f, 0.6f);
                colors.highlightedColor = new Color(1f, 0.573f, 0.153f, 0.35f);
                sel.colors = colors;
                items.Add(sel);
                if (first == null) first = sel;
                var picRt = UIKit.Rect(cell, "Pic");
                UIKit.Stretch(picRt, 14, 14, 14, 54);
                if (found.Contains(i))
                {
                    var tex = Resources.Load<Texture2D>("Undertow/Textures/drawing" + i + "_a");
                    var raw = picRt.gameObject.AddComponent<RawImage>();
                    raw.texture = tex;
                    raw.color = tex != null ? Color.white : new Color(0.3f, 0.3f, 0.3f);
                }
                else
                {
                    var q = UIKit.Label(picRt, "Q", "?", 120, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Faint);
                    UIKit.Stretch((RectTransform)q.transform);
                }
                var cap = UIKit.Label(cell, "Cap", found.Contains(i) ? Game.Loc["drawing." + i] : Game.Loc["ui.not_found"], 22, FontRole.Hand, TextAnchor.MiddleCenter, found.Contains(i) ? UIKit.Ink : UIKit.Faint);
                UIKit.Anchor((RectTransform)cap.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(420, 40));
            }
            FirstSelected = first;
            MenuScreen.Hints(root, null, OnBack);
        }
    }

    public sealed class EndingsListScreen : MenuScreen
    {
        public override bool PausesGame => false;

        public override void Build(RectTransform root)
        {
            Root = root;
            var p = Game.Achievements.Profile;
            Frame(Game.Loc["ui.endings"], Game.Loc.F("ui.endings_sub", p.EndingsSeen.Count, 3));
            foreach (var e in new[] { EndingId.Answer, EndingId.Surface, EndingId.Undertow })
            {
                bool seen = p.EndingsSeen.Contains((int)e);
                string key = "ending." + Endings.Key(e);
                var b = ButtonText((seen ? Game.Loc[key + ".title"] : "? ? ?") + "\n<size=22><color=#8e8e8c>" + (seen ? Game.Loc[key + ".line"] : Game.Loc["ui.ending_unseen"]) + "</color></size>", () => { if(seen) Game.UI.Push(new ArchivePages(key)); }, !seen, 34);
                UIKit.Size(b, 96f);
            }
            Finish();
        }
    }

    // ------------------------------------------------------------------ credits
    public sealed class CreditsScreen : UIScreen
    {
        readonly bool _endRoll;
        readonly Action _done;
        RectTransform _roll;
        float _y;
        float _height;

        public CreditsScreen(bool endRoll, Action done = null)
        {
            _endRoll = endRoll;
            _done = done;
        }

        public override bool PausesGame => false;
        public override bool ShowCursor => !_endRoll;

        public override void Build(RectTransform root)
        {
            Root = root;
            var bg = UIKit.Image(root, "Bg", new Color(0, 0, 0, _endRoll ? 1f : 0.88f));
            UIKit.Stretch((RectTransform)bg.transform);
            var view = UIKit.Rect(root, "View");
            UIKit.Stretch(view);
            view.gameObject.AddComponent<RectMask2D>();
            _roll = UIKit.Rect(view, "Roll");
            UIKit.Anchor(_roll, new Vector2(0.5f, 0), new Vector2(0.5f, 1), Vector2.zero, new Vector2(1400, 10));
            UIKit.VList(_roll, 10f, TextAnchor.UpperCenter);
            var fit = _roll.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            void Line(string text, int size, FontRole role, Color c, float gap = 0f)
            {
                var t = UIKit.Label(_roll, "L", text, size, role, TextAnchor.MiddleCenter, c);
                t.resizeTextForBestFit=true;
                t.resizeTextMinSize=16;
                t.resizeTextMaxSize=size;
                t.horizontalOverflow=HorizontalWrapMode.Wrap;
                UIKit.Size(t, size * 1.5f + gap);
            }
            Line("UNDERTOW", 96, FontRole.Title, UIKit.Ink, 20f);
            Line(Game.Loc["ui.subtitle"], 36, FontRole.Document, UIKit.Accent, 60f);
            foreach (var block in Game.Loc["credits.body"].Split('|'))
            {
                var parts = block.Split('~');
                Line(parts[0].Trim(), 26, FontRole.Ui, UIKit.Dim, 4f);
                for (int i = 1; i < parts.Length; i++) Line(parts[i].Trim(), 36, FontRole.Document, UIKit.Ink);
                Line(" ", 30, FontRole.Ui, UIKit.Ink, 30f);
            }
            Line("Reom  /  CC BY", 26, FontRole.Ui, UIKit.Dim);
            Line("ComplexAce  ·  Hope  /  CharMorph", 34, FontRole.Document, UIKit.Ink);
            Line("Adapted heads  ·  github.com/Upliner/CharMorph-db", 24, FontRole.Ui, UIKit.Dim, 40f);
            bool tr=Game.Loc.Language.Code=="tr";
            Line(tr?"YENİDEN YAPIM ARAÇLARI":"UPDATE TOOLCHAIN",26,FontRole.Ui,UIKit.Dim);
            Line("Blender  ·  Python  ·  NumPy  ·  SciPy  ·  Pillow",32,FontRole.Document,UIKit.Ink);
            Line(tr?"Kod ve görsellerde yapay zekâ desteği":"AI-assisted programming and artwork",29,FontRole.Document,UIKit.Ink);
            Line("OpenAI  ·  Codex  ·  ChatGPT",30,FontRole.Document,UIKit.Ink,32);
            Line(tr?"GÖRÜNTÜ VE ETKİLEŞİM":"RENDERING AND INTERACTION",26,FontRole.Ui,UIKit.Dim);
            Line("Unity 6.3  ·  HDRP 17.3.0  ·  Shader Graph 17.3.0",30,FontRole.Document,UIKit.Ink);
            Line("Unity Input System 1.11.2  ·  Unity UI 2.0.0",30,FontRole.Document,UIKit.Ink);
            Line("glTF 2.0  ·  Undertow GLB Loader",30,FontRole.Document,UIKit.Ink,32);
            Line(tr?"DOĞRULAMA":"VALIDATION TOOLS",26,FontRole.Ui,UIKit.Dim);
            Line("Unity Test Framework 1.4.5  ·  NUnit  ·  Roslyn  ·  FFmpeg",30,FontRole.Document,UIKit.Ink,32);
            Line("Unity and the Unity logo are trademarks of Unity Technologies.",23,FontRole.Ui,UIKit.Dim,48);
            Line(Game.Loc["credits.thanks"], 34, FontRole.Document, UIKit.Ink, 80f);
            Line("LenstedReal", 44, FontRole.Title, UIKit.Accent, 200f);
            _y = -60f;
            if (_endRoll) Game.Audio.PlayMusic("mus_credits", 2f, 0.9f, false);
        }

        public override void Tick()
        {
            float speed = 62f;
            bool fast = (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.isPressed) ||
                        (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.buttonSouth.isPressed) ||
                        (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed);
            _y += speed * (fast ? 4f : 1f) * Time.unscaledDeltaTime;
            _roll.anchoredPosition = new Vector2(0, _y);
            _height = _roll.rect.height;
            float view = Root != null ? Root.rect.height : 1080f;
            if (view < 100f) view = 1080f;
            if (_height > 20f && _y > _height + view) Close();
        }

        public override void OnBack() => Close();

        void Close()
        {
            if (Root == null) return;
            Game.UI.Pop(this);
            _done?.Invoke();
        }
    }

    // ------------------------------------------------------------------ error
    /// <summary>
    /// Shown when a chapter (or the menu) could not be built. Says so plainly, shows the reason in
    /// small print for a bug report, and offers a way out instead of leaving a black screen.
    /// </summary>
    public sealed class ErrorScreen : UIScreen
    {
        readonly string _reason;
        readonly bool _canGoToMenu;

        public ErrorScreen(Exception e, bool canGoToMenu)
        {
            string r = e == null ? "" : e.GetType().Name + ": " + e.Message;
            if (r.Length > 300) r = r.Substring(0, 300) + "…";
            _reason = r;
            _canGoToMenu = canGoToMenu;
        }

        public override bool PausesGame => true;

        public override void Build(RectTransform root)
        {
            Root = root;
            var dim = UIKit.Image(root, "Dim", new Color(0, 0, 0, 0.92f));
            UIKit.Stretch((RectTransform)dim.transform);
            var panel = UIKit.Image(root, "Panel", UIKit.PanelLight);
            UIKit.Anchor((RectTransform)panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 520));
            var t = UIKit.Label(panel.transform, "Title", Game.Loc["ui.error.title"], 46, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Accent);
            UIKit.Anchor((RectTransform)t.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1000, 70));
            var b = UIKit.Label(panel.transform, "Body", Game.Loc["ui.error.body"], 26, FontRole.Ui, TextAnchor.UpperCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(980, 120));
            var r = UIKit.Label(panel.transform, "Reason", _reason, 18, FontRole.Ui, TextAnchor.UpperCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)r.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(980, 110));
            var row = UIKit.Rect(panel.transform, "Row");
            UIKit.Anchor(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(_canGoToMenu ? 760 : 360, 70));
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 40;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childForceExpandWidth = true;
            h.childControlWidth = true;
            h.childControlHeight = true;
            var list = new List<Selectable>();
            if (_canGoToMenu)
            {
                var menu = MenuButton.Create<MenuButton>(row, Game.Loc["ui.main_menu"], 34, () => { Game.UI.Pop(this); Game.Flow.ToMenu(); }, 64f);
                menu.Label.alignment = TextAnchor.MiddleCenter;
                list.Add(menu);
            }
            var quit = MenuButton.Create<MenuButton>(row, Game.Loc["ui.quit"], 34, () => Application.Quit(), 64f);
            quit.Label.alignment = TextAnchor.MiddleCenter;
            list.Add(quit);
            UIKit.ChainHorizontal(list);
            FirstSelected = list[0];
        }

        // Esc must not drop the player onto an empty world
        public override void OnBack() { }
    }

    // ------------------------------------------------------------------ confirm
    public sealed class ConfirmScreen : UIScreen
    {
        readonly string _title, _body;
        readonly Action _yes, _no;
        readonly bool _danger;

        public ConfirmScreen(string title, string body, Action yes, Action no, bool danger = false)
        {
            _title = title; _body = body; _yes = yes; _no = no; _danger = danger;
        }

        public override bool PausesGame => true;

        public override void Build(RectTransform root)
        {
            Root = root;
            var dim = UIKit.Image(root, "Dim", new Color(0, 0, 0, 0.7f));
            UIKit.Stretch((RectTransform)dim.transform);
            var panel = UIKit.Image(root, "Panel", UIKit.PanelLight);
            UIKit.Anchor((RectTransform)panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 420));
            var t = UIKit.Label(panel.transform, "Title", _title, 46, FontRole.Title, TextAnchor.MiddleCenter, _danger ? UIKit.Accent : UIKit.Ink);
            UIKit.Anchor((RectTransform)t.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 70));
            var b = UIKit.Label(panel.transform, "Body", _body, 26, FontRole.Ui, TextAnchor.UpperCenter, UIKit.Dim);
            UIKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(860, 150));
            var row = UIKit.Rect(panel.transform, "Row");
            UIKit.Anchor(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(700, 70));
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 40;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childForceExpandWidth = true;
            h.childControlWidth = true;
            h.childControlHeight = true;
            var no = MenuButton.Create<MenuButton>(row, Game.Loc["ui.no"], 34, () => { Game.UI.Pop(this); _no?.Invoke(); }, 64f);
            var yes = MenuButton.Create<MenuButton>(row, Game.Loc["ui.yes"], 34, () => { Game.UI.Pop(this); _yes?.Invoke(); }, 64f);
            no.Label.alignment = TextAnchor.MiddleCenter;
            yes.Label.alignment = TextAnchor.MiddleCenter;
            UIKit.ChainHorizontal(new List<Selectable> { no, yes });
            FirstSelected = no;
        }

        public override void OnBack()
        {
            UIKit.PlayBack();
            Game.UI.Pop(this);
            _no?.Invoke();
        }
    }
}
