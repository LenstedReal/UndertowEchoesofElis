using System;
using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    public enum FontRole { Ui, Title, Document, Hand, Typewriter }

    /// <summary>
    /// Runtime localisation: tables from Resources/Undertow/Loc/&lt;code&gt;.txt, English fallback per key,
    /// and the fonts each language needs (OFL fonts shipped in Resources, Windows system fonts for CJK).
    /// </summary>
    public sealed class Loc
    {
        public LocTable Table { get; private set; }
        public LanguageInfo Language { get; private set; }
        public event Action Changed;

        readonly Dictionary<FontRole, Font> _fonts = new Dictionary<FontRole, Font>();
        static Font _cjkCache;
        static string _cjkFor;

        public string this[string key] => Table != null ? Table.Get(key) : "#" + key;
        public string F(string key, params object[] args) => Table != null ? Table.Format(key, args) : "#" + key;
        public bool Has(string key) => Table != null && Table.TryGet(key, out _);

        /// <summary>Upper case for carved and painted lettering. Turkish keeps i → İ and ı → I.</summary>
        public string Upper(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? string.Empty;
            if (Language != null && Language.Code == "tr") s = s.Replace('i', '\u0130').Replace('\u0131', 'I');
            return s.ToUpperInvariant();
        }

        public static string SystemLanguageCode()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt-BR";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh-Hans";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                default: return "en";
            }
        }

        public void Load(string code)
        {
            var info = LocTable.Find(code) ?? LocTable.Find("en");
            var errors = new List<string>();
            var en = LocTable.Parse("en", ReadTable("en"), errors);
            LocTable t = en;
            if (info.Code != "en")
            {
                t = LocTable.Parse(info.Code, ReadTable(info.Code), errors);
                t.Fallback = en;
            }
            foreach (var e in errors) Game.Warn("loc: " + e);
            Table = t;
            Language = info;
            LoadFonts(info);
            Changed?.Invoke();
        }

        static string ReadTable(string code)
        {
            var ta = Resources.Load<TextAsset>("Undertow/Loc/" + code);
            if (ta == null)
            {
                Game.Warn("missing localisation table " + code);
                return string.Empty;
            }
            return ta.text;
        }

        void LoadFonts(LanguageInfo info)
        {
            _fonts.Clear();
            Font ui = Resources.Load<Font>("Undertow/Fonts/FiraSans-Regular");
            Font title = Resources.Load<Font>("Undertow/Fonts/CormorantGaramond-SemiBold");
            Font doc = Resources.Load<Font>("Undertow/Fonts/EBGaramond");
            Font hand = Resources.Load<Font>("Undertow/Fonts/Caveat");
            Font type = Resources.Load<Font>("Undertow/Fonts/IMFellEnglish");   // period type: 1724 notices and deeds
            if (info.Code == "ru") type = doc;   // IM Fell English has no Cyrillic glyphs
            Font fallback = ui ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (info.Cjk)
            {
                var cjk = CjkFont(info.Code);
                if (cjk != null)
                {
                    ui = cjk;
                    title = cjk;
                    doc = cjk;
                    hand = cjk;
                    type = cjk;
                }
            }
            _fonts[FontRole.Ui] = ui ?? fallback;
            _fonts[FontRole.Title] = title ?? fallback;
            _fonts[FontRole.Document] = doc ?? fallback;
            _fonts[FontRole.Hand] = hand ?? fallback;
            _fonts[FontRole.Typewriter] = type ?? doc ?? fallback;
        }

        static Font CjkFont(string code)
        {
            if (_cjkCache != null && _cjkFor == code) return _cjkCache;
            string[] names;
            switch (code)
            {
                case "ja": names = new[] { "Yu Gothic UI", "Yu Gothic", "Meiryo UI", "Meiryo", "MS Gothic", "Noto Sans CJK JP", "Noto Sans JP" }; break;
                case "ko": names = new[] { "Malgun Gothic", "Gulim", "Noto Sans CJK KR", "Noto Sans KR" }; break;
                default: names = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "DengXian", "Noto Sans CJK SC", "Noto Sans SC" }; break;
            }
            try
            {
                _cjkCache = Font.CreateDynamicFontFromOSFont(names, 32);
                _cjkFor = code;
            }
            catch (Exception e)
            {
                Game.Warn("CJK font unavailable: " + e.Message);
                _cjkCache = null;
            }
            return _cjkCache;
        }

        static readonly int[] PrewarmSizes = { 22, 24, 26, 30, 31, 34, 38 };
        string _prewarmedFor;

        /// <summary>
        /// Asks the dynamic fonts for the characters of the current language at the sizes the game writes in,
        /// so the glyph textures are built behind the loading card and not when the first note is opened.
        /// </summary>
        public void PrewarmFonts()
        {
            if (Table == null || Language == null || _prewarmedFor == Language.Code) return;
            _prewarmedFor = Language.Code;
            var set = new HashSet<char>();
            foreach (var key in Table.Keys)
                foreach (char c in Table.Get(key))
                    if (c > ' ') set.Add(c);
            for (char c = '!'; c <= '~'; c++) set.Add(c);
            if (set.Count == 0) return;
            var arr = new char[set.Count];
            set.CopyTo(arr);
            string chars = new string(arr);
            var seen = new HashSet<Font>();
            // CJK: thousands of glyphs per size, so only the two sizes notes and menus are written in
            int[] sizes = Language.Cjk ? new[] { 26, 31 } : PrewarmSizes;
            foreach (var f in _fonts.Values)
            {
                if (f == null || !seen.Add(f) || !f.dynamic) continue;
                try
                {
                    foreach (int size in sizes) f.RequestCharactersInTexture(chars, size, FontStyle.Normal);
                }
                catch (Exception e)
                {
                    Game.Warn("font prewarm: " + e.Message);
                }
            }
        }

        static Font _namesFont;

        /// <summary>
        /// A system font that can write the names of all ten languages on one screen (the language list):
        /// the game's own fonts have no Chinese, Japanese or Korean characters.
        /// </summary>
        public Font NamesFont()
        {
            if (_namesFont != null) return _namesFont;
            try
            {
                _namesFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Microsoft YaHei UI", "Microsoft YaHei", "Yu Gothic UI", "Malgun Gothic", "Arial Unicode MS", "Noto Sans CJK SC", "Arial" }, 32);
            }
            catch (Exception e)
            {
                Game.Warn("names font unavailable: " + e.Message);
            }
            if (_namesFont == null) _namesFont = FontFor(FontRole.Ui);
            return _namesFont;
        }

        public Font FontFor(FontRole role) => _fonts.TryGetValue(role, out var f) && f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>Speaker display name and colour for subtitles.</summary>
        public string SpeakerName(VoiceKind k)
        {
            switch (k)
            {
                case VoiceKind.Echo: return this["speaker.echo"];
                case VoiceKind.Mimic: return this["speaker.mimic"];
                case VoiceKind.Adrian: return this["speaker.adrian"];
                case VoiceKind.Thorne: return this["speaker.thorne"];
                case VoiceKind.Ruth: return this["speaker.ruth"];
                case VoiceKind.Choir: return this["speaker.choir"];
                case VoiceKind.Callum: return this["speaker.callum"];
                default: return this["speaker.whisper"];
            }
        }

        public static Color SpeakerColor(VoiceKind k)
        {
            switch (k)
            {
                case VoiceKind.Echo: return new Color(0.98f, 0.82f, 0.62f);
                case VoiceKind.Mimic: return new Color(0.66f, 0.84f, 0.92f);
                case VoiceKind.Adrian: return new Color(0.85f, 0.85f, 0.82f);
                case VoiceKind.Thorne: return new Color(0.82f, 0.74f, 0.6f);
                case VoiceKind.Ruth: return new Color(0.92f, 0.76f, 0.8f);
                case VoiceKind.Choir: return new Color(0.7f, 0.9f, 0.86f);
                case VoiceKind.Callum: return new Color(0.7f, 0.78f, 0.88f);
                default: return new Color(0.75f, 0.75f, 0.78f);
            }
        }
    }
}
