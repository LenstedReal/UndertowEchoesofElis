using System;
using System.IO;
using NUnit.Framework;
using Undertow.Logic;

namespace Undertow.Tests
{
    public class RecoveryTests
    {
        [TestCase("{}")]
        [TestCase("{\"magic\":\"undertow-save\"}")]
        [TestCase("{\"magic\":\"undertow-save\",\"act\":0}")]
        [TestCase("{\"magic\":\"undertow-save\",\"act\":2.5}")]
        [TestCase("{\"magic\":\"undertow-save\",\"act\":6}")]
        [TestCase("{\"magic\":\"undertow-save\",\"act\":1,\"playSeconds\":1e50}")]
        public void UnusableSlotsAreNotOfferedAsContinue(string json)
        {
            Assert.IsFalse(SaveCodec.TryDecode(json, out _, out _));
        }

        [Test]
        public void TimeLabelsStayInsideTimeSpan()
        {
            Assert.AreEqual("--:--", SaveCodec.FormatPlayTime(double.PositiveInfinity));
            Assert.AreEqual("--:--", SaveCodec.FormatPlayTime(double.NaN));
            Assert.AreEqual("1:01:01", SaveCodec.FormatPlayTime(3661));
        }

        [Test]
        public void InvalidWriteCannotReplaceARecoverableTemporaryFile()
        {
            WithTempPath(path =>
            {
                File.WriteAllText(path + ".tmp", "complete");
                Assert.IsFalse(SaveService.WriteAtomic(path, "bad", text => text == "complete"));
                Assert.AreEqual("complete", File.ReadAllText(path + ".tmp"));
                Assert.IsFalse(File.Exists(path));
            });
        }

        [Test]
        public void PreferencesRoundTripAndRecover()
        {
            WithTempPath(path =>
            {
                var options = GameSettings.Load(path);
                Assert.AreEqual(4, options.Quality);
                Assert.IsFalse(options.CaptureActPhotos);
                options.ApplyPreset(1);
                options.ReduceFlashes = true;
                options.ShowVersion = false;
                options.CaptureActPhotos = true;
                options.LanternHeight = .85f;
                options.Music = .47f;
                options.Save(path);
                options.ApplyPreset(3);
                options.Save(path);
                Assert.AreEqual(3, GameSettings.Load(path).Quality);
                File.WriteAllText(path, "{");
                var previous = GameSettings.Load(path);
                Assert.AreEqual(1, previous.Quality);
                Assert.IsTrue(previous.ReduceFlashes && previous.CaptureActPhotos);
                Assert.IsFalse(previous.ShowVersion);
                Assert.AreEqual(.85f, previous.LanternHeight, .0001f);
                Assert.AreEqual(.47f, previous.Music, .0001f);
            });
        }

        [Test]
        public void BadDisplayDimensionsFallBackToDesktop()
        {
            WithTempPath(path =>
            {
                File.WriteAllText(path, "{\"resW\":900000,\"resH\":720}");
                var options = GameSettings.Load(path);
                Assert.AreEqual(0, options.ResolutionWidth);
                Assert.AreEqual(0, options.ResolutionHeight);
            });
        }

        static void WithTempPath(Action<string> run)
        {
            string dir = Path.Combine(Path.GetTempPath(), "undertow-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try { run(Path.Combine(dir, "test.json")); }
            finally { Directory.Delete(dir, true); }
        }
    }
}
