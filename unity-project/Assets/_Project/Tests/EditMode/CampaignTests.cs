using NUnit.Framework;
using Undertow.Logic;

namespace Undertow.Tests
{
    public class CampaignTests
    {
        static GameState Reload(GameState state)
        {
            Assert.IsTrue(SaveCodec.TryDecode(SaveCodec.Encode(state, 0, System.DateTime.UtcNow), out var copy, out _));
            return copy;
        }

        [TestCase(1, "a1_crate_a", "slot:", -1)]
        [TestCase(2, "a2_crate", "slot:", int.MaxValue)]
        [TestCase(3, "a3_c1", "dial:", 99)]
        [TestCase(4, "a4_m1", "mirror:", -5)]
        public void DamagedPuzzleIndexCannotBreakSceneLoad(int chapter, string id, string prefix, int bad)
        {
            var act = ContentDb.Act(chapter);
            var item = act.Item(id);
            var state = ContentDb.ChapterStartState(chapter);
            state.SetInt(prefix + id, bad);
            state.SetInt("cp.yaw", 4200);
            var session = new ActSession(act, Reload(state));
            Assert.AreEqual(0, session.State.GetInt(prefix + id));
            Assert.AreEqual(4200, session.State.GetInt("cp.yaw"));
            if (item.Kind == ItemKind.Crate) Assert.AreEqual(0, session.CrateSlot(item));
            if (item.Kind == ItemKind.Clock) Assert.AreEqual(0, session.DialValue(item));
            if (item.Kind == ItemKind.Mirror) Assert.AreEqual(0, session.MirrorTurns(item));

            state.Set(ActSession.Puzzles[item.Puzzle].Flag);
            var solved = new ActSession(act, Reload(state));
            int target = item.Kind == ItemKind.Crate ? item.Goal : item.Answer;
            Assert.AreEqual(target, solved.State.GetInt(prefix + id));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void EveryItemSurvivesAnIsolatedInteractionAndReload(int chapter)
        {
            var act = ContentDb.Act(chapter);
            foreach (var item in act.Items)
            {
                var state = ContentDb.ChapterStartState(chapter);
                if (item.Need != null) foreach (var need in item.Need) state.Set(need);
                var session = new ActSession(act, state);
                var result = session.Interact(item.Id);
                Assert.AreNotEqual(Outcome.None, result.Outcome, item.Id);
                Assert.AreNotEqual(Outcome.NeedMissing, result.Outcome, item.Id);
                var loaded = new ActSession(act, Reload(state));
                Assert.AreEqual(session.IsConsumed(item), loaded.IsConsumed(item), item.Id);
                Assert.AreEqual(session.IsInteractable(item), loaded.IsInteractable(item), item.Id);
                Assert.AreEqual(session.BeamPrefix, loaded.BeamPrefix, item.Id);
                if (item.Kind == ItemKind.Crate) Assert.AreEqual(session.CrateSlot(item), loaded.CrateSlot(item), item.Id);
                if (item.Kind == ItemKind.Clock) Assert.AreEqual(session.DialValue(item), loaded.DialValue(item), item.Id);
                if (item.Kind == ItemKind.Mirror) Assert.AreEqual(session.MirrorTurns(item), loaded.MirrorTurns(item), item.Id);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void StoryObjectsHaveUniqueIdsAndValidRooms(int chapter)
        {
            var act = ContentDb.Act(chapter);
            var ids = new System.Collections.Generic.HashSet<string>();
            var misplaced = new System.Collections.Generic.List<string>();
            foreach (var item in act.Items)
            {
                Assert.IsTrue(ids.Add(item.Id), item.Id);
                var room = act.Room(item.Room);
                Assert.IsNotNull(room, item.Id);
                if (!room.Rect.Contains(item.Pos)) misplaced.Add(item.Id);
            }
            Assert.IsEmpty(misplaced, string.Join(", ", misplaced));
        }

        [Test]
        public void LocketIsTakenOnlyOnceAcrossReload()
        {
            var act = ContentDb.Act(1);
            var state = ContentDb.ChapterStartState(1);
            var session = new ActSession(act, state);
            Assert.AreEqual(Outcome.Examine, session.Interact("a1_locket").Outcome);
            Assert.IsTrue(state.Has("a1_locket"));
            Assert.IsTrue(SaveCodec.TryDecode(SaveCodec.Encode(state,0,System.DateTime.UtcNow),out var copy,out _));
            Assert.IsTrue(copy.NotesRead.Contains("a1_locket"));
            Assert.AreEqual(Outcome.AlreadyDone, new ActSession(act,copy).Interact("a1_locket").Outcome);
        }

        [Test]
        public void RoutesSurviveSaveBoundaries()
        {
            foreach (bool echo in new[]{false,true})
            foreach (bool answer in new[]{false,true})
            foreach (bool forgive in new[]{false,true})
            foreach (bool give in new[]{false,true})
            {
                var state = ContentDb.ChapterStartState(1);
                for (int i=1; i<=4; i++)
                {
                    state.BeginAct(i);
                    if (i==4 && forgive) state.Set("a3_forgave");
                    var act = ContentDb.Act(i);
                    var result = Walkthrough.Run(act,state,new Walkthrough.Options
                        { Act2FollowEcho=echo, Act3Answer=answer, AltarEcho=give });
                    Assert.IsTrue(result.Ok, result.ToString());
                    Assert.IsTrue(state.Has(act.EndFlag));
                    string save = SaveCodec.Encode(state,0,System.DateTime.UtcNow);
                    Assert.IsTrue(SaveCodec.TryDecode(save,out state,out _));
                }
                Assert.AreEqual(!give ? EndingId.Undertow :
                    forgive && state.DrawingCount>=4 ? EndingId.Answer : EndingId.Surface, state.Ending);
            }
        }

        [Test]
        public void EveryOutcomeSurvivesReload()
        {
            foreach (bool answered in new[]{false,true})
            foreach (bool forgive in new[]{false,true})
            foreach (int count in new[]{0,3,4,6})
            foreach (bool give in new[]{false,true})
            {
                var state=ContentDb.ChapterStartState(4);
                state.Answered = answered ? 1 : 0;
                state.Set("a4_door");
                if (forgive) state.Set("a3_forgave");
                for(int i=1;i<=count;i++) state.AddDrawing(i);
                var session=new ActSession(ContentDb.Act(4),state);
                session.Interact(give ? "a4_choice_echo" : "a4_choice_mimic");
                var expected=!give ? EndingId.Undertow :
                    forgive && count>=4 ? EndingId.Answer : EndingId.Surface;
                Assert.AreEqual(expected,state.Ending);
                Assert.IsTrue(SaveCodec.TryDecode(SaveCodec.Encode(state,0,System.DateTime.UtcNow),out var copy,out _));
                Assert.AreEqual(expected,copy.Ending);
            }
        }

        [Test]
        public void TerrainMeetsEveryLanding()
        {
            for(int i=1;i<=4;i++)
            foreach(var f in LevelCompiler.Compile(ContentDb.Act(i)).Floors)
            foreach(var mat in new[]{"deck","deck_dry","sand","mud","cobble","temple_floor"})
            {
                Assert.AreEqual(0f,GroundRelief.Sample(f,mat,0,f.Rect.D*.5f));
                Assert.AreEqual(0f,GroundRelief.Sample(f,mat,f.Rect.W*.5f,f.Rect.D));
                for (int n=1;n<=10;n++)
                    Assert.LessOrEqual(System.Math.Abs(GroundRelief.Sample(f,mat,f.Rect.W*n/11,f.Rect.D*n/11)),GroundRelief.Height(mat));
            }
        }

        [Test]
        public void VeraAndMusicBox()
        {
            var act=ContentDb.Act(1);
            Assert.AreEqual(-4.5f, LevelValidator.FloorY(act,act.Spawn));
            var state=ContentDb.ChapterStartState(1);
            state.Set("a1_crates");
            state.Set("a1_locket");
            var session=new ActSession(act,state);
            Assert.AreEqual(Outcome.NeedMissing,session.Interact("a1_exit").Outcome);
            session.Interact("a1_musicbox");
            Assert.AreEqual(Outcome.Exit,session.Interact("a1_exit").Outcome);
        }
    }
}
