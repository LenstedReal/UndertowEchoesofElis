using NUnit.Framework;
using Undertow.Logic;

namespace Undertow.Tests
{
    public class MemoryAlbumTests
    {
        [Test]
        public void ReturningTheBootRestoresBothFootsteps()
        {
            var s = new GameState();
            Assert.IsFalse(MemoryAlbum.BareRightFoot(s));
            s.Set("a1_boot");
            Assert.IsTrue(MemoryAlbum.BareRightFoot(s));
            s.BeginAct(4);
            MemoryAlbum.Discover(s,"a4_boot");
            Assert.IsTrue(MemoryAlbum.BareRightFoot(s));
            s.Set("a4_boot");
            Assert.IsFalse(MemoryAlbum.BareRightFoot(s));
        }

        [Test]
        public void EchoAndDrawingSurviveReloadWithoutDuplicateAward()
        {
            var s = new GameState();
            s.BeginAct(3);
            s.AddDrawing(4);
            Assert.IsTrue(MemoryAlbum.Knows(s,"a3_drawing4"));
            Assert.IsFalse(MemoryAlbum.Knows(s,"a4_drawing6"));
            Assert.IsTrue(MemoryAlbum.Discover(s,"a3_house_watch"));
            Assert.IsTrue(SaveCodec.TryDecode(SaveCodec.Encode(s,0,System.DateTime.UtcNow),out var restored,out _));
            Assert.IsFalse(MemoryAlbum.Discover(restored,"a3_house_watch"));
            Assert.AreEqual("sfx_clock_chime", MemoryAlbum.LastSound(restored));
        }
    }
}
