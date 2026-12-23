using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Three save slots, each one playthrough that autosaves at checkpoints, plus one chapter snapshot per act
    /// (chapter select) and the global achievement profile.
    ///
    /// Steam Cloud friendly (Auto-Cloud, see docs/steam/README.md):
    /// - everything lives under persistentDataPath (the folder never changes between versions);
    /// - writes are atomic: the new text goes to "x.tmp" and is flushed to disk, then swapped in, and the previous
    ///   good copy is kept as "x.bak". A crash or power cut at any moment leaves a readable file;
    /// - reading tolerates damage: the main file, then a finished ".tmp", then the ".bak" are tried in that order,
    ///   and a damaged main file is moved aside to ".corrupt" so it can never push the good backup out;
    /// - every save carries a format version (<see cref="SaveCodec.FormatVersion"/>); older saves are read like any other.
    /// </summary>
    public sealed class SaveService
    {
        public const int SlotCount = 3;

        public string Root => Path.Combine(Application.persistentDataPath, "Saves");
        public string SettingsPath => Path.Combine(Application.persistentDataPath, "settings.json");
        public string BindingsPath => Path.Combine(Application.persistentDataPath, "bindings.json");
        public string ProfilePath => Path.Combine(Root, "profile.json");
        public string SnapshotPath(int act) => Path.Combine(Root, "chapter" + act + ".json");
        string SlotPath(int slot) => Path.Combine(Root, "slot" + slot + ".json");

        public int ActiveSlot = -1;

        static bool ValidSave(string text) => SaveCodec.TryDecode(text, out _, out _);
        static bool ValidProfile(string text) => AchievementProfile.TryDecode(text, out _);

        public bool Save(int slot, GameState state)
        {
            if (slot < 0 || slot >= SlotCount || state == null) return false;
            return WriteAtomic(SlotPath(slot), SaveCodec.Encode(state, slot, DateTime.UtcNow), ValidSave);
        }

        public bool Load(int slot, out GameState state)
        {
            state = null;
            if (slot < 0 || slot >= SlotCount) return false;
            return TryReadSave(SlotPath(slot), out state, out _);
        }

        public SaveSummary Summary(int slot)
        {
            if (slot >= 0 && slot < SlotCount && TryReadSave(SlotPath(slot), out _, out var sum))
            {
                sum.Slot = slot;
                return sum;
            }
            return new SaveSummary { Slot = slot, Valid = false };
        }

        public bool HasAnySave()
        {
            for (int i = 0; i < SlotCount; i++) if (Summary(i).Valid) return true;
            return false;
        }

        /// <summary>Slot with the newest save (for Continue), or -1. Uses the time written inside the file, not the file date (Steam Cloud rewrites those).</summary>
        public int MostRecentSlot()
        {
            int best = -1;
            DateTime bestTime = DateTime.MinValue;
            for (int i = 0; i < SlotCount; i++)
            {
                var s = Summary(i);
                if (!s.Valid) continue;
                DateTime.TryParse(s.SavedUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var t);
                if (best < 0 || t > bestTime)
                {
                    best = i;
                    bestTime = t;
                }
            }
            return best;
        }

        public int FirstFreeSlot()
        {
            for (int i = 0; i < SlotCount; i++) if (!Summary(i).Valid) return i;
            return -1;
        }

        public void Delete(int slot)
        {
            if (slot < 0 || slot >= SlotCount) return;
            var p = SlotPath(slot);
            foreach (var f in new[] { p, p + ".bak", p + ".tmp", p + ".corrupt" })
            {
                try
                {
                    if (File.Exists(f)) File.Delete(f);
                }
                catch (Exception e)
                {
                    Game.Warn("delete failed: " + e.Message);
                }
            }
        }

        // ---------------------------------------------------------------- chapter snapshots
        /// <summary>The state an act starts with, saved the first time a playthrough reaches it (chapter select).</summary>
        public void SaveChapterSnapshot(int act, GameState state)
        {
            if (state == null || act < 1 || act > 4 || state.Act != act) return;
            var s = state.Clone();
            s.Checkpoint = "start";
            WriteAtomic(SnapshotPath(act), SaveCodec.Encode(s, -1, DateTime.UtcNow), ValidSave);
        }

        public GameState ChapterSnapshot(int act)
        {
            if (act < 1 || act > 4) return null;
            return TryReadSave(SnapshotPath(act), out var s, out _, act) ? s : null;
        }

        /// <summary>Act 1 is always open; a later act opens once a playthrough has reached it (its snapshot exists).</summary>
        public bool ChapterUnlocked(int act)
        {
            if (act == 1) return true;
            return ChapterSnapshot(act) != null;
        }

        // ---------------------------------------------------------------- profile
        public AchievementProfile LoadProfile()
        {
            foreach (var path in Candidates(ProfilePath))
            {
                var text = ReadText(path);
                if (text == null) continue;
                if (AchievementProfile.TryDecode(text, out var p)) return p;
                Game.Warn("profile unreadable: " + path);
            }
            return new AchievementProfile();
        }

        public void SaveProfile(AchievementProfile p)
        {
            if (p != null) WriteAtomic(ProfilePath, p.Encode(), ValidProfile);
        }

        // ---------------------------------------------------------------- reading
        /// <summary>The main file, a finished temp file (a crash between writing and swapping), then the backup.</summary>
        static IEnumerable<string> Candidates(string path)
        {
            yield return path;
            yield return path + ".tmp";
            yield return path + ".bak";
        }

        static bool TryReadSave(string path, out GameState state, out SaveSummary summary, int requiredAct = 0)
        {
            state = null;
            summary = null;
            bool first = true;
            foreach (var p in Candidates(path))
            {
                var text = ReadText(p);
                bool isMain = first;
                first = false;
                if (text == null) continue;
                if (SaveCodec.TryDecode(text, out state, out summary) &&
                    (requiredAct == 0 || state.Act == requiredAct)) return true;
                Game.Warn("save unreadable, trying the next copy: " + p);
                if (isMain) Quarantine(p);
            }
            state = null;
            summary = null;
            return false;
        }

        /// <summary>Text of a file, or null if it is missing or cannot be read (locked, permissions, disk error).</summary>
        static string ReadText(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var r = new StreamReader(fs, Encoding.UTF8, true))
                    return r.ReadToEnd();
            }
            catch (Exception e)
            {
                Game.Warn($"read {path} failed: {e.Message}");
                return null;
            }
        }

        /// <summary>Moves a damaged main file aside, keeping the newest damaged copy for a bug report.</summary>
        static void Quarantine(string path)
        {
            try
            {
                string bad = path + ".corrupt";
                if (File.Exists(bad)) File.Delete(bad);
                File.Move(path, bad);
            }
            catch (Exception e)
            {
                Game.Warn($"could not move aside {path}: {e.Message}");
            }
        }

        // ---------------------------------------------------------------- writing
        /// <summary>
        /// Writes <paramref name="text"/> to <paramref name="path"/> so that a crash at any moment leaves either the old or
        /// the new file whole. The old file becomes "path.bak" only if <paramref name="isValid"/> accepts it (a damaged file
        /// never replaces a good backup). Returns false (and logs) if the disk refused.
        /// </summary>
        public static bool WriteAtomic(string path, string text, Func<string, bool> isValid = null)
        {
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            try
            {
                // Never truncate a recoverable temporary copy with an invalid payload.
                if (isValid != null && !isValid(text)) return false;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = new UTF8Encoding(false).GetBytes(text ?? "");
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);   // on the disk before the swap, not only in the OS cache
                }

                if (!File.Exists(path))
                {
                    File.Move(tmp, path);
                    return true;
                }

                // A cloud client may have the file locked. Keep both previous copies intact.
                string current = isValid != null ? ReadText(path) : null;
                if (isValid != null && current == null) return false;
                bool keepOld = isValid == null || isValid(current);
                if (!keepOld)
                {
                    // the current file is damaged: keep the backup we have, set the damaged file aside
                    Quarantine(path);
                    if (File.Exists(path)) return false;
                    File.Move(tmp, path);
                    return true;
                }

                try
                {
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Replace(tmp, path, bak, true);
                }
                catch (Exception replaceError) when (replaceError is PlatformNotSupportedException || replaceError is IOException || replaceError is UnauthorizedAccessException)
                {
                    // some file systems (network drives, some sync tools) refuse Replace: do it in two moves
                    if (!File.Exists(tmp)) throw;
                    if (File.Exists(path))
                    {
                        if (File.Exists(bak)) File.Delete(bak);
                        File.Move(path, bak);
                    }
                    File.Move(tmp, path);
                }
                return true;
            }
            catch (Exception e)
            {
                Game.Warn($"write {path} failed: {e.Message}");
                return false;
            }
        }
    }

    /// <summary>A store's achievement system (Steam). The local profile always works without one.</summary>
    public interface IPlatformAchievements
    {
        bool Available { get; }
        void Unlock(string id);
    }

    /// <summary>
    /// Local achievements (the profile, global over all slots) mirrored to the platform (Steam) with the same ids.
    /// Unlock ids are listed in <see cref="AchievementProfile.All"/>; docs/steam/README.md says where each is unlocked.
    /// </summary>
    public sealed class AchievementService
    {
        /// <summary>Run marker: this playthrough has been seen in Act I (it was not begun from the chapter menu at a later act).</summary>
        public const string FullRunFlag = "run:from_act1";
        /// <summary>Times the Keeper (or the diver) caught Elis in this playthrough (GameState.Ints).</summary>
        public const string CaughtKey = "stat:caught";
        /// <summary>Item flags that start with this are newspaper clippings ("clip_1998", "clip_2004", ...).</summary>
        public const string ClippingFlagPrefix = "clip_";
        const string RadioFlagPrefix = "radio:";

        readonly SaveService _saves;
        public AchievementProfile Profile { get; private set; }
        public IPlatformAchievements Platform;
        public event Action<AchievementDef> Unlocked;

        float _scan;
        GameState _lastRun;

        public AchievementService(SaveService saves)
        {
            _saves = saves;
            Profile = saves.LoadProfile();
        }

        public void Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || !Profile.Unlock(id)) return;
            _saves.SaveProfile(Profile);
            var def = AchievementProfile.Find(id);
            if (Platform != null && Platform.Available) Platform.Unlock(id);
            if (def != null) Unlocked?.Invoke(def);
            // the last act's last choice: the story is over, judge the whole playthrough
            if (id == "act4" || id.StartsWith("ending_", StringComparison.Ordinal)) CheckRunEnd(CurrentRun);
        }

        public void UnlockAll(IEnumerable<string> ids)
        {
            if (ids == null) return;
            foreach (var id in ids) Unlock(id);
        }

        public void MarkActReached(int act)
        {
            if (act <= Profile.HighestActReached) return;
            Profile.HighestActReached = Mathf.Clamp(act, 1, 4);
            _saves.SaveProfile(Profile);
        }

        public void MarkEnding(EndingId e)
        {
            Profile.EndingsSeen.Add((int)e);
            Profile.FinishedOnce = true;
            _saves.SaveProfile(Profile);
            CheckRunEnd(CurrentRun);
        }

        public void Save() => _saves.SaveProfile(Profile);

        // ---------------------------------------------------------------- 2.0 story hooks (called by gameplay code)
        /// <summary>Mum's radio call <paramref name="key"/> (e.g. "radio.a1_1") was heard. RadioRig's "radio:" save flags are also picked up on their own.</summary>
        public void NoteRadioCall(string key)
        {
            if (string.IsNullOrEmpty(key) || !Profile.RadioHeard.Add(key)) return;
            _saves.SaveProfile(Profile);
            if (Profile.RadioHeard.Count >= AchievementProfile.RadioCallCount) Unlock("radio_all");
        }

        /// <summary>A newspaper clipping was found (any id, e.g. "1998"). Items whose flag starts with "clip_" are picked up on their own.</summary>
        public void NoteClipping(string id)
        {
            if (string.IsNullOrEmpty(id) || !Profile.Clippings.Add(id)) return;
            _saves.SaveProfile(Profile);
            if (Profile.Clippings.Count >= AchievementProfile.ClippingCount) Unlock("all_clippings");
        }

        /// <summary>
        /// Elis was caught (Keeper or diver). Call before the checkpoint reload: the count is written into the slot on
        /// disk too, because the reload reads the slot back and would otherwise forget it.
        /// </summary>
        public void NoteCaught()
        {
            var act = Game.Act;
            if (act == null) return;
            Bump(act.State);
            if (act.CheckpointState != null && !ReferenceEquals(act.CheckpointState, act.State)) Bump(act.CheckpointState);
            int slot = _saves.ActiveSlot;
            if (slot >= 0 && _saves.Load(slot, out var onDisk))
            {
                Bump(onDisk);
                _saves.Save(slot, onDisk);
            }
        }

        static void Bump(GameState s)
        {
            if (s != null) s.SetInt(CaughtKey, s.GetInt(CaughtKey) + 1);
        }

        /// <summary>Elis stayed hidden while the Keeper passed close by.</summary>
        public void NoteHidFromKeeper() => Unlock("hid_keeper");

        GameState CurrentRun => Game.Act != null ? Game.Act.State : _lastRun;

        /// <summary>Achievements judged on a finished playthrough.</summary>
        void CheckRunEnd(GameState s)
        {
            if (s == null || !s.Has(FullRunFlag)) return;
            if (s.GetInt(CaughtKey) == 0) Unlock("never_caught");
            if (s.PlaySeconds > 60 && s.PlaySeconds < AchievementProfile.SwiftSeconds) Unlock("swift");
        }

        /// <summary>Once a second: notices radio calls and clippings in the running act's save flags, marks full runs.</summary>
        public void Tick(float dt)
        {
            var act = Game.Act;
            if (act == null || act.State == null) return;
            _lastRun = act.State;
            _scan -= dt;
            if (_scan > 0f) return;
            _scan = 1f;
            var s = act.State;
            if (s.Act == 1) s.Set(FullRunFlag);
            List<string> radio = null, clips = null;
            foreach (var f in s.Flags)
            {
                if (f.StartsWith(RadioFlagPrefix, StringComparison.Ordinal))
                {
                    var key = f.Substring(RadioFlagPrefix.Length);
                    if (!Profile.RadioHeard.Contains(key)) (radio ?? (radio = new List<string>())).Add(key);
                }
                else if (f.StartsWith(ClippingFlagPrefix, StringComparison.Ordinal))
                {
                    var id = f.Substring(ClippingFlagPrefix.Length);
                    if (!Profile.Clippings.Contains(id)) (clips ?? (clips = new List<string>())).Add(id);
                }
            }
            if (radio != null) foreach (var k in radio) NoteRadioCall(k);
            if (clips != null) foreach (var c in clips) NoteClipping(c);
        }

        /// <summary>Steam had achievements this profile lacks (another PC, a lost profile): take them over without toasts.</summary>
        public int MergeFromPlatform(IEnumerable<string> ids)
        {
            int n = 0;
            if (ids != null) foreach (var id in ids) if (Profile.Unlock(id)) n++;
            if (n > 0) _saves.SaveProfile(Profile);
            return n;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Testing only: forgets every local achievement and clears them on Steam too.</summary>
        public void ResetAllForTesting()
        {
            foreach (var a in AchievementProfile.All) SteamService.Clear(a.Id);
            Profile = new AchievementProfile();
            _saves.SaveProfile(Profile);
        }
#endif
    }
}
