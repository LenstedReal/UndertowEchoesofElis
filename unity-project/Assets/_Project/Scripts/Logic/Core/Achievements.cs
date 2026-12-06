using System;
using System.Collections.Generic;
using System.Linq;

namespace Undertow.Logic
{
    public sealed class AchievementDef
    {
        public readonly string Id;
        public readonly bool Hidden;     // description hidden until unlocked
        public string TitleKey => "ach." + Id + ".title";
        public string DescKey => "ach." + Id + ".desc";

        public AchievementDef(string id, bool hidden = false)
        {
            Id = id;
            Hidden = hidden;
        }
    }

    /// <summary>
    /// Local achievements, mirrored to Steam by SteamService with the same ids as Steam API names.
    /// The profile is global: it survives new games and slot deletion.
    /// </summary>
    public sealed class AchievementProfile
    {
        public static readonly AchievementDef[] All =
        {
            new AchievementDef("lullaby_bells"),
            new AchievementDef("starboard_ring"),
            new AchievementDef("act1"),
            new AchievementDef("carving"),
            new AchievementDef("follow_echo"),
            new AchievementDef("follow_mimic", true),
            new AchievementDef("act2"),
            new AchievementDef("three_clocks"),
            new AchievementDef("family_tree"),
            new AchievementDef("answered"),
            new AchievementDef("silent", true),
            new AchievementDef("act3"),
            new AchievementDef("beam"),
            new AchievementDef("braziers"),
            new AchievementDef("cassette"),
            new AchievementDef("act4"),
            new AchievementDef("ending_answer", true),
            new AchievementDef("ending_surface", true),
            new AchievementDef("ending_undertow", true),
            new AchievementDef("four_drawings"),
            new AchievementDef("all_drawings"),
            new AchievementDef("all_notes"),
            new AchievementDef("listener"),
            new AchievementDef("steady"),
            new AchievementDef("never_dark"),
            new AchievementDef("brink", true),
            new AchievementDef("photographer"),
            new AchievementDef("isabel", true),
            // 2.0 story (Steam API names are these same ids: docs/steam/README.md)
            new AchievementDef("prologue"),
            new AchievementDef("radio_all"),
            new AchievementDef("hid_keeper"),
            new AchievementDef("daniel", true),
            new AchievementDef("forgave_tamsin", true),
            new AchievementDef("boot", true),
            new AchievementDef("all_clippings"),
            new AchievementDef("never_caught"),
            new AchievementDef("swift"),
        };

        public const int ListenerCount = 25;
        /// <summary>Mum's radio calls in the whole story (RadioRig.Calls). "radio_all" needs every one, over any number of playthroughs.</summary>
        public const int RadioCallCount = 10;
        /// <summary>Newspaper clippings in bottles (1998, 2004, 2013, 2022). "all_clippings" needs every one, over any number of playthroughs.</summary>
        public const int ClippingCount = 4;
        /// <summary>"swift": finish the story in less play time than this (seconds).</summary>
        public const double SwiftSeconds = 3 * 3600;

        public static AchievementDef Find(string id) => All.FirstOrDefault(a => a.Id == id);

        readonly HashSet<string> _unlocked = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<int> EndingsSeen = new HashSet<int>();
        /// <summary>Radio call keys heard in any playthrough (e.g. "radio.a1_1").</summary>
        public readonly HashSet<string> RadioHeard = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Newspaper clipping ids found in any playthrough.</summary>
        public readonly HashSet<string> Clippings = new HashSet<string>(StringComparer.Ordinal);
        public bool FinishedOnce;
        public int HighestActReached = 1;

        public bool IsUnlocked(string id) => _unlocked.Contains(id);
        public int UnlockedCount => _unlocked.Count;
        public IEnumerable<string> Unlocked => _unlocked;

        /// <summary>Returns true only the first time (so the toast shows once).</summary>
        public bool Unlock(string id)
        {
            if (Find(id) == null) return false;
            return _unlocked.Add(id);
        }

        public string Encode()
        {
            var d = new Dictionary<string, object>
            {
                ["unlocked"] = _unlocked.OrderBy(x => x, StringComparer.Ordinal).Cast<object>().ToList(),
                ["endings"] = EndingsSeen.OrderBy(x => x).Select(x => (object)x).ToList(),
                ["finished"] = FinishedOnce,
                ["highestAct"] = HighestActReached,
                ["radio"] = RadioHeard.OrderBy(x => x, StringComparer.Ordinal).Cast<object>().ToList(),
                ["clippings"] = Clippings.OrderBy(x => x, StringComparer.Ordinal).Cast<object>().ToList(),
            };
            return MiniJson.Serialize(d, true);
        }

        /// <summary>Like <see cref="Decode"/>, but false when the text is not a profile at all (a corrupt file), so the caller can try the backup.</summary>
        public static bool TryDecode(string json, out AchievementProfile profile)
        {
            profile = null;
            if (string.IsNullOrWhiteSpace(json) || !MiniJson.TryParse(json, out var root) || MiniJson.Obj(root) == null) return false;
            profile = Decode(json);
            return true;
        }

        public static AchievementProfile Decode(string json)
        {
            var p = new AchievementProfile();
            if (string.IsNullOrEmpty(json) || !MiniJson.TryParse(json, out var root)) return p;
            var d = MiniJson.Obj(root);
            if (d == null) return p;
            var list = MiniJson.Arr(d.TryGetValue("unlocked", out var u) ? u : null);
            if (list != null) foreach (var x in list) if (x is string s) p.Unlock(s);
            var ends = MiniJson.Arr(d.TryGetValue("endings", out var e) ? e : null);
            if (ends != null) foreach (var x in ends) if (x is double n) p.EndingsSeen.Add((int)n);
            p.FinishedOnce = MiniJson.Bool(d, "finished");
            p.HighestActReached = MathX.Clamp(MiniJson.Int(d, "highestAct", 1), 1, 4);
            var radio = MiniJson.Arr(d.TryGetValue("radio", out var ro) ? ro : null);
            if (radio != null) foreach (var x in radio) if (x is string s && s.Length > 0) p.RadioHeard.Add(s);
            var clips = MiniJson.Arr(d.TryGetValue("clippings", out var co) ? co : null);
            if (clips != null) foreach (var x in clips) if (x is string s && s.Length > 0) p.Clippings.Add(s);
            return p;
        }
    }
}
