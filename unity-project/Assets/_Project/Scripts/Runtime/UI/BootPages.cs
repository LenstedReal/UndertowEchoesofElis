using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The typed pages of the opening: the content warning, the photosensitivity notice and the developer's note.
    /// Letters on black that write themselves out like an old typewriter, on unscaled time and above the fade:
    /// a key strike for a letter, a breath after a full stop, a longer one between paragraphs.
    /// A press finishes the page that is being typed; once it stands, a press turns it. Left alone it turns by itself.
    /// </summary>
    public static class BootPages
    {
        public sealed class Block
        {
            public string Text;
            public int Size = 30;
            public FontRole Role = FontRole.Typewriter;
            public Color Color = UIKit.Ink;
            public float Cps = 30f;          // letters per second
            public float Pause = 0.5f;       // silence after the block
            public float Space;              // room above the block, in reference pixels
            public bool Rule;                // a short accent rule under the block (headings)
        }

        const string Hidden = "<color=#00000000>";
        const float RuleWidth = 96f;

        public static Block Heading(string text) =>
            new Block { Text = text, Size = 44, Role = FontRole.Title, Color = UIKit.Accent, Cps = 14f, Pause = 0.55f, Rule = true };

        public static Block Para(string text, float space = 26f, float cps = 30f, float pause = 0.5f) =>
            new Block { Text = text, Space = space, Cps = cps, Pause = pause };

        public static Block Note(string text, float space = 40f) =>
            new Block { Text = text, Size = 26, Color = UIKit.Dim, Space = space, Cps = 24f, Pause = 0.4f };

        static float Dt() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        /// <summary>
        /// Builds one page in the middle of <paramref name="content"/>, fades it in, types it (or shows it at once when
        /// <paramref name="typed"/> is false), holds it for <paramref name="hold"/> seconds and fades it out again.
        /// <paramref name="hint"/>, if given, appears at the bottom once the page stands.
        /// </summary>
        public static IEnumerator Show(RectTransform content, CanvasGroup group, IList<Block> blocks, float hold, bool typed = true, string hint = null, float width = 1320f)
        {
            var stack = UIKit.Rect(content, "Page");
            stack.anchorMin = stack.anchorMax = new Vector2(0.5f, 0.5f);
            stack.pivot = new Vector2(0.5f, 0.5f);
            stack.anchoredPosition = new Vector2(0f, 14f);
            stack.sizeDelta = new Vector2(width, 0f);
            var column = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = stack.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            int count = blocks.Count;
            var texts = new Text[count];
            var rules = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                var b = blocks[i];
                if (b.Space > 0f) Spacer(stack, b.Space);
                // the whole text is laid out from the start (the unwritten part is transparent), so nothing jumps while it types
                var t = UIKit.Label(stack, "Block" + i, typed ? Hidden + b.Text + "</color>" : b.Text, b.Size, b.Role, TextAnchor.UpperCenter, b.Color);
                t.lineSpacing = 1.24f;
                texts[i] = t;
                if (b.Rule)
                {
                    var row = Spacer(stack, 34f);
                    var rule = UIKit.Image(row, "Rule", UIKit.Accent);
                    rules[i] = UIKit.Anchor((RectTransform)rule.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(typed ? 0f : RuleWidth, 2f));
                }
            }
            Text hintText = null;
            if (!string.IsNullOrEmpty(hint))
            {
                hintText = UIKit.Label(content, "Hint", hint, 22, FontRole.Ui, TextAnchor.MiddleCenter, new Color(UIKit.Faint.r, UIKit.Faint.g, UIKit.Faint.b, 0f));
                UIKit.Anchor((RectTransform)hintText.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(1200f, 40f));
            }

            for (float e = 0f; e < 0.7f; e += Dt())
            {
                group.alpha = e / 0.7f;
                yield return null;
            }
            group.alpha = 1f;

            bool finish = !typed;
            float since = 0f;
            float nextKey = 0f;
            // Chinese, Japanese and Korean say as much with far fewer characters: write them slower
            float pace = Game.Loc != null && Game.Loc.Language != null && Game.Loc.Language.Cjk ? 0.42f : 1f;
            for (int i = 0; i < count && !finish; i++)
            {
                var b = blocks[i];
                string full = b.Text ?? "";
                float shown = 0f;
                float wait = 0f;
                int last = 0;
                while (last < full.Length)
                {
                    float dt = Dt();
                    since += dt;
                    if (since > 0.35f && BootSequence.AnyPressed()) { finish = true; break; }
                    if (wait > 0f) wait -= dt;
                    else
                    {
                        shown += b.Cps * pace * dt;
                        int n = Mathf.Min(full.Length, Mathf.FloorToInt(shown));
                        if (n > last)
                        {
                            for (int c = last; c < n; c++)
                            {
                                char ch = full[c];
                                if (!char.IsWhiteSpace(ch) && Time.unscaledTime >= nextKey)
                                {
                                    Key();
                                    nextKey = Time.unscaledTime + 0.055f;
                                }
                                // a slow frame must not swallow the breath after a full stop: stop on it
                                float p = PauseAfter(ch, c + 1 < full.Length ? full[c + 1] : '\n');
                                if (p > 0f)
                                {
                                    wait = p;
                                    n = c + 1;
                                    shown = n;
                                    break;
                                }
                            }
                            last = n;
                            texts[i].text = Reveal(full, n);
                            if (rules[i] != null) rules[i].sizeDelta = new Vector2(RuleWidth * n / Mathf.Max(1, full.Length), 2f);
                        }
                    }
                    yield return null;
                }
                if (finish) break;
                texts[i].text = full;
                for (float e = 0f; e < b.Pause; e += Dt())
                {
                    if (BootSequence.AnyPressed()) { finish = true; break; }
                    yield return null;
                }
            }

            // typed to the end, or cut short: the whole page stands
            for (int i = 0; i < count; i++)
            {
                texts[i].text = blocks[i].Text ?? "";
                if (rules[i] != null) rules[i].sizeDelta = new Vector2(RuleWidth, 2f);
            }
            yield return null;   // the press that finished the page does not also turn it
            for (float e = 0f; e < hold; e += Dt())
            {
                if (hintText != null)
                {
                    var c = hintText.color;
                    c.a = Mathf.Clamp01((e - 0.6f) / 0.8f) * 0.8f;
                    hintText.color = c;
                }
                if (e > 0.3f && BootSequence.AnyPressed()) break;
                yield return null;
            }
            float from = group.alpha;
            for (float e = 0f; e < 0.8f; e += Dt())
            {
                group.alpha = from * (1f - e / 0.8f);
                yield return null;
            }
            group.alpha = 0f;
            Object.Destroy(stack.gameObject);
            if (hintText != null) Object.Destroy(hintText.gameObject);
            yield return null;
        }

        static RectTransform Spacer(RectTransform parent, float height)
        {
            var rt = UIKit.Rect(parent, "Space");
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return rt;
        }

        /// <summary>The first n characters as written, the rest transparent (so the lines keep their place).</summary>
        static string Reveal(string full, int n)
        {
            if (n <= 0) return Hidden + full + "</color>";
            // keep a surrogate pair whole
            if (n < full.Length && char.IsHighSurrogate(full[n - 1])) n++;
            if (n >= full.Length) return full;
            return full.Substring(0, n) + Hidden + full.Substring(n) + "</color>";
        }

        static float PauseAfter(char c, char next)
        {
            switch (c)
            {
                case '.':
                case '!':
                case '?':
                case '…':   // …
                case '。':   // 。
                case '！':   // ！
                case '？':   // ？
                    return next == '.' ? 0.16f : 0.36f;
                case ',':
                case ';':
                case ':':
                case '、':   // 、
                case '，':   // ，
                    return 0.14f;
                case '\n':
                    return 0.22f;
                default:
                    return 0f;
            }
        }

        static void Key()
        {
            Game.Audio?.Play2D("sfx_type_" + Random.Range(1, 4), Bus.Ui, 0.2f, Random.Range(0.94f, 1.07f));
        }
    }
}
