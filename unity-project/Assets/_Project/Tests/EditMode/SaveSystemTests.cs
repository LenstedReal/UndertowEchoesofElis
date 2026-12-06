using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Undertow.Logic;

namespace Undertow.Tests
{
    /// <summary>2.0 save system: format version, migration of older saves, atomic writes, the achievement profile.</summary>
    [TestFixture]
    public class SaveSystemTests
    {
        static string OldSave(int version, int act)
        {
            var s = ContentDb.ChapterStartState(act);
            s.Set("a" + act + "_crates");
            s.Set("reset:a" + act + "_crates");
            s.Set("radio:radio.a1_1");
            s.SetInt("dial:a" + act + "_c1", 2);
            s.SetInt("fail:a" + act, 3);
            s.SetInt("cp.x", 1234);
            s.SetInt("cp.z", 5678);
            s.AddDrawing(2);
            s.Checkpoint = "a" + act + "_crates";
            s.PlaySeconds = 3600;
            var json = SaveCodec.Encode(s, 0, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            // what a 1.x build wrote: the same layout with its own version number
            return json.Replace("\"version\": " + SaveCodec.FormatVersion, "\"version\": " + version)
                       .Replace("\"version\":" + SaveCodec.FormatVersion, "\"version\":" + version);
        }

        [Test]
        public void NewSavesCarryTheFormatVersionAndAreNotMigrated()
        {
            var s = ContentDb.ChapterStartState(2);
            s.Set("a2_bells");
            s.SetInt("cp.x", 100);
            s.Checkpoint = "a2_bells";
            var json = SaveCodec.Encode(s, 1, DateTime.UtcNow);
            Assert.IsTrue(SaveCodec.TryDecode(json, out var back, out var sum));
            Assert.AreEqual(SaveCodec.FormatVersion, sum.Version);
            Assert.AreEqual("a2_bells", back.Checkpoint);
            Assert.IsTrue(back.Has("a2_bells"));
            Assert.AreEqual(100, back.GetInt("cp.x"));
            Assert.IsFalse(back.Has(SaveCodec.MigratedFlag));
        }

        [Test]
        public void SavesFromBefore2Point0RestartTheirChapterAndKeepTheRest()
        {
            Assert.IsTrue(SaveCodec.TryDecode(OldSave(3, 2), out var s, out var sum));
            Assert.AreEqual(3, sum.Version);
            Assert.AreEqual(2, s.Act);
            Assert.AreEqual("start", s.Checkpoint);
            Assert.IsFalse(s.Ints.ContainsKey("cp.x"), "the old position may be inside a 2.0 wall");
            Assert.IsFalse(s.Has("a2_crates"), "this chapter's own progress starts again");
            Assert.IsFalse(s.Has("reset:a2_crates"));
            Assert.IsFalse(s.Ints.ContainsKey("dial:a2_c1"));
            Assert.IsFalse(s.Ints.ContainsKey("fail:a2"));
            Assert.IsTrue(s.Has("a1_left"), "earlier chapters are kept");
            Assert.IsTrue(s.Has("radio:radio.a1_1"));
            Assert.AreEqual(1, s.DrawingCount);
            Assert.AreEqual(3600, s.PlaySeconds, 1e-6);
            Assert.IsTrue(s.Has(SaveCodec.MigratedFlag));
            Assert.AreEqual(SaveCodec.FormatVersion, s.Version);
        }

        [Test]
        public void SavesWithoutAVersionAreTreatedAsTheOldest()
        {
            var json = OldSave(3, 3).Replace("\"version\"", "\"oldversion\"");
            Assert.IsTrue(SaveCodec.TryDecode(json, out var s, out var sum));
            Assert.AreEqual(1, sum.Version);
            Assert.AreEqual("start", s.Checkpoint);
            Assert.IsTrue(s.Has("a2_left"), "a chapter start has what later chapters need");
            Assert.AreEqual(EchoPath.Echo, s.Act2Path);
        }

        [Test]
        public void AtomicWriteKeepsAGoodBackupAndSetsDamageAside()
        {
            string dir = Path.Combine(Path.GetTempPath(), "undertow_save_test_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "slot0.json");
            Func<string, bool> valid = t => t.StartsWith("{", StringComparison.Ordinal);
            try
            {
                Assert.IsTrue(SaveService.WriteAtomic(path, "{1}", valid));
                Assert.IsTrue(SaveService.WriteAtomic(path, "{2}", valid));
                Assert.AreEqual("{2}", File.ReadAllText(path));
                Assert.AreEqual("{1}", File.ReadAllText(path + ".bak"));
                Assert.IsFalse(File.Exists(path + ".tmp"));

                File.WriteAllText(path, "garbage");   // a damaged main file
                Assert.IsTrue(SaveService.WriteAtomic(path, "{3}", valid));
                Assert.AreEqual("{3}", File.ReadAllText(path));
                Assert.AreEqual("{1}", File.ReadAllText(path + ".bak"), "damage never replaces the good backup");
                Assert.AreEqual("garbage", File.ReadAllText(path + ".corrupt"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void ProfileKeepsRadioCallsAndClippingsAndRejectsGarbage()
        {
            var p = new AchievementProfile();
            p.RadioHeard.Add("radio.a1_1");
            p.Clippings.Add("1998");
            Assert.IsTrue(p.Unlock("prologue"));
            Assert.IsTrue(AchievementProfile.TryDecode(p.Encode(), out var back));
            Assert.IsTrue(back.RadioHeard.Contains("radio.a1_1"));
            Assert.IsTrue(back.Clippings.Contains("1998"));
            Assert.IsTrue(back.IsUnlocked("prologue"));
            Assert.IsFalse(AchievementProfile.TryDecode("{\"unlocked\": [", out _));
            Assert.IsFalse(AchievementProfile.TryDecode("", out _));
        }

        [Test]
        public void TheStoryAchievementsOf2Point0Exist()
        {
            foreach (var id in new[] { "prologue", "act1", "act2", "act3", "act4", "ending_answer", "ending_surface", "ending_undertow",
                                       "all_drawings", "radio_all", "hid_keeper", "never_caught", "daniel", "forgave_tamsin", "boot", "all_clippings", "swift" })
                Assert.IsNotNull(AchievementProfile.Find(id), id);
            // Steam API names: letters, digits and underscores only
            Assert.IsTrue(AchievementProfile.All.All(a => a.Id.All(c => char.IsLetterOrDigit(c) || c == '_')));
        }
    }
}
