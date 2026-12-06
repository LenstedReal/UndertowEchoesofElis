using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Undertow.Logic
{
    /// <summary>Summary shown in the load menu without restoring the whole state.</summary>
    public sealed class SaveSummary
    {
        public int Slot;
        public int Act;
        public string Checkpoint;
        public double PlaySeconds;
        public string SavedUtc;   // ISO 8601
        public int Drawings;
        public bool Valid;
        /// <summary>Save layout version the file was written with (before migration).</summary>
        public int Version;
    }

    /// <summary>
    /// GameState &lt;-&gt; JSON. Unknown keys are ignored, missing keys keep defaults, so old saves load.
    /// Every file carries "version" (<see cref="FormatVersion"/>); older files pass through <see cref="Migrate"/> when read.
    /// </summary>
    public static class SaveCodec
    {
        public const string Magic = "undertow-save";

        /// <summary>
        /// Save layout. 1-3: 0.x and 1.x (and 2.0 development builds). 4: 2.0.0, whose chapters were rebuilt
        /// for the new story, so a position saved in an older layout may now be inside a wall.
        /// </summary>
        public const int FormatVersion = 4;

        /// <summary>Set on a state that was migrated from an older layout; the game shows a short note once and clears it.</summary>
        public const string MigratedFlag = "save:migrated_2_0";

        public static string Encode(GameState s, int slot, DateTime utcNow)
        {
            var d = new Dictionary<string, object>
            {
                ["magic"] = Magic,
                ["version"] = FormatVersion,
                ["slot"] = slot,
                ["savedUtc"] = utcNow.ToString("o", CultureInfo.InvariantCulture),
                ["act"] = s.Act,
                ["checkpoint"] = s.Checkpoint ?? "start",
                ["flags"] = s.Flags.OrderBy(x => x, StringComparer.Ordinal).Cast<object>().ToList(),
                ["notes"] = s.NotesRead.Cast<object>().ToList(),
                ["drawings"] = s.Drawings.Select(x => (object)x).ToList(),
                ["ints"] = s.Ints.ToDictionary(kv => kv.Key, kv => (object)kv.Value),
                ["oil"] = (double)s.Oil,
                ["sanity"] = (double)s.Sanity,
                ["lantern"] = s.LanternLit,
                ["playSeconds"] = s.PlaySeconds,
                ["act2Path"] = (int)s.Act2Path,
                ["answered"] = s.Answered,
                ["altar"] = (int)s.Altar,
                ["ending"] = (int)s.Ending,
                ["stats"] = new Dictionary<string, object>
                {
                    ["listens"] = s.Listens,
                    ["examines"] = s.Examines,
                    ["bells"] = s.BellsRung,
                    ["runOuts"] = s.OilRunOuts,
                    ["worstTier"] = s.WorstTier,
                    ["actWorstTier"] = s.ActWorstTier,
                    ["actRunOuts"] = s.ActOilRunOuts,
                    ["braziers"] = s.BraziersLit,
                },
            };
            return MiniJson.Serialize(d, true);
        }

        public static bool TryDecode(string json, out GameState state, out SaveSummary summary)
        {
            state = null;
            summary = new SaveSummary();
            if (string.IsNullOrWhiteSpace(json)) return false;
            if (!MiniJson.TryParse(json, out var root)) return false;
            var d = MiniJson.Obj(root);
            if (d == null || MiniJson.Str(d, "magic") != Magic) return false;
            var s = new GameState
            {
                Act = MathX.Clamp(MiniJson.Int(d, "act", 1), 1, 5),
                Checkpoint = MiniJson.Str(d, "checkpoint", "start"),
                Oil = MathX.Clamp(MiniJson.Float(d, "oil", Balance.StartOil), 0f, Balance.OilMax),
                Sanity = MathX.Clamp(MiniJson.Float(d, "sanity", Balance.SanityStart), 0f, Balance.SanityMax),
                LanternLit = MiniJson.Bool(d, "lantern", true),
                PlaySeconds = Math.Max(0, MiniJson.Num(d, "playSeconds", 0)),
                Act2Path = (EchoPath)MathX.Clamp(MiniJson.Int(d, "act2Path", 0), 0, 2),
                Answered = MathX.Clamp(MiniJson.Int(d, "answered", -1), -1, 1),
                Altar = (AltarChoice)MathX.Clamp(MiniJson.Int(d, "altar", 0), 0, 2),
                Ending = (EndingId)MathX.Clamp(MiniJson.Int(d, "ending", 0), 0, 3),
            };
            var flags = MiniJson.Arr(d.TryGetValue("flags", out var fo) ? fo : null);
            if (flags != null) foreach (var f in flags) if (f is string fs) s.Flags.Add(fs);
            var notes = MiniJson.Arr(d.TryGetValue("notes", out var no) ? no : null);
            if (notes != null) foreach (var n in notes) if (n is string ns) s.MarkNote(ns);
            var draws = MiniJson.Arr(d.TryGetValue("drawings", out var dr) ? dr : null);
            if (draws != null) foreach (var x in draws) if (x is double dx) s.AddDrawing((int)dx);
            var ints = MiniJson.Obj(d.TryGetValue("ints", out var io) ? io : null);
            if (ints != null) foreach (var kv in ints) if (kv.Value is double iv) s.Ints[kv.Key] = (int)iv;
            var st = MiniJson.Obj(d.TryGetValue("stats", out var so) ? so : null);
            if (st != null)
            {
                s.Listens = MiniJson.Int(st, "listens");
                s.Examines = MiniJson.Int(st, "examines");
                s.BellsRung = MiniJson.Int(st, "bells");
                s.OilRunOuts = MiniJson.Int(st, "runOuts");
                s.WorstTier = MiniJson.Int(st, "worstTier");
                s.ActWorstTier = MiniJson.Int(st, "actWorstTier");
                s.ActOilRunOuts = MiniJson.Int(st, "actRunOuts");
                s.BraziersLit = MiniJson.Int(st, "braziers");
            }
            int version = MiniJson.Int(d, "version", 1);
            Migrate(s, version);
            summary.Version = version;
            summary.Slot = MiniJson.Int(d, "slot", 0);
            summary.Act = s.Act;
            summary.Checkpoint = s.Checkpoint;
            summary.PlaySeconds = s.PlaySeconds;
            summary.SavedUtc = MiniJson.Str(d, "savedUtc", "");
            summary.Drawings = s.DrawingCount;
            summary.Valid = true;
            state = s;
            return true;
        }

        /// <summary>
        /// Brings a state read from an older file up to <see cref="FormatVersion"/>. Returns true when anything changed.
        /// Before 4 (2.0.0): the chapter the save was in starts again from its beginning. Its own progress (flags, dials,
        /// the checkpoint position) is dropped; everything from earlier chapters, drawings, notes, radio calls, play time
        /// and stats is kept, and every flag a chapter start needs is made sure of (as when picked from the chapter menu).
        /// </summary>
        public static bool Migrate(GameState s, int fromVersion)
        {
            if (s == null) return false;
            bool changed = false;
            if (fromVersion < 4 && s.Act >= 1 && s.Act <= 4)
            {
                string own = "a" + s.Act + "_";
                string ownExact = "a" + s.Act;
                s.Flags.RemoveWhere(f => f.StartsWith(own, StringComparison.Ordinal) || f.Contains(":" + own) || f.EndsWith(":" + ownExact, StringComparison.Ordinal));
                foreach (var k in s.Ints.Keys.ToList())
                    if (k.StartsWith("cp.", StringComparison.Ordinal) || k.Contains(":" + own) || k.EndsWith(":" + ownExact, StringComparison.Ordinal) || k.StartsWith(own, StringComparison.Ordinal))
                        s.Ints.Remove(k);
                var start = ContentDb.ChapterStartState(s.Act);
                foreach (var f in start.Flags) s.Set(f);
                if (s.Act >= 3 && s.Act2Path == EchoPath.None) s.Act2Path = start.Act2Path;
                if (s.Act >= 4 && s.Answered < 0) s.Answered = start.Answered;
                s.Checkpoint = "start";
                s.ActWorstTier = 0;
                s.ActOilRunOuts = 0;
                if (s.Oil < Balance.StartOil * 0.5f) s.Oil = Balance.StartOil * 0.5f;
                s.Set(MigratedFlag);
                changed = true;
            }
            s.Version = FormatVersion;
            return changed;
        }

        public static string FormatPlayTime(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return t.TotalHours >= 1
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds)
                : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", t.Minutes, t.Seconds);
        }
    }
}
