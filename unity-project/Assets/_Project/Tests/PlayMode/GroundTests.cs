using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Undertow.Logic;

namespace Undertow.Tests
{
    public class GroundTests
    {
        [Test]
        public void TakingLocketDoesNotRemoveTheCoilOnReload()
        {
            var root = new GameObject("LocketFixture");
            try
            {
                var act = ContentDb.Act(1);
                var w = new World { Act = act, Root = root.transform, Kit = new Kit(root.transform, 17) };
                var item = act.Item("a1_locket");
                var go = ItemFactory.Spawn(w, item, root.transform);
                var coil = root.transform.Find("coil");
                Assert.IsNotNull(coil);
                Assert.IsNull(go.transform.Find("coil"));
                var state = ContentDb.ChapterStartState(1);
                var session = new ActSession(act, state);
                session.Interact(item.Id);
                go.GetComponent<Interactable>().Sync(session);
                Assert.IsFalse(go.activeSelf);
                Assert.IsTrue(coil.gameObject.activeInHierarchy);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void MapRestsAboveItsSupport()
        {
            var root = new GameObject("MapFixture");
            try
            {
                var act = ContentDb.Act(2);
                var w = new World { Act = act, Root = root.transform, Kit = new Kit(root.transform, 17) };
                var item = act.Item("a2_map");
                var go = ItemFactory.Spawn(w, item, root.transform);
                float bottom = float.PositiveInfinity;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                    if (r.enabled) bottom = Mathf.Min(bottom, r.bounds.min.y);
                float gap = bottom - (w.ItemPoint(item).y - 0.01f);
                Assert.That(gap, Is.InRange(0.001f, 0.01f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void WallFacesMatchTheirRooms(int chapter)
        {
            var mesh = new MeshBuilder();
            foreach (var wall in LevelCompiler.Compile(ContentDb.Act(chapter)).Walls)
            {
                var a = new Vector3(wall.A.X, 0, wall.A.Z);
                var b = new Vector3(wall.B.X, 0, wall.B.Z);
                var n = new Vector3(wall.Normal.X, 0, wall.Normal.Z);
                if (wall.Length < .01f) continue;
                int start = mesh.N.Count;
                GeometryBuilder.Slab(mesh, a, b, n, 0, 0, 2, 2, .2f, wall.Kind == EdgeKind.Partition);
                Assert.Greater(Vector3.Dot(mesh.N[start], n), .99f, wall.Room.Id);
                Assert.Less(Vector3.Dot(mesh.N[start + 4], n), -.99f, wall.Room.Id);
                Assert.Greater(mesh.N[start + 8].y, .99f, wall.Room.Id);
            }
        }

        [UnityTest]
        public IEnumerator ControllersStayOnTheDeck()
        {
            for (int id=1; id<=4; ++id)
            {
                var act=ContentDb.Act(id);
                var root=new GameObject("GroundTest");
                try
                {
                    var kit=new Kit(root.transform,42);
                    var level=LevelCompiler.Compile(act);
                    GeometryBuilder.Build(kit,level,new LevelStyle());
                    var go=new GameObject("Probe");
                    go.transform.SetParent(root.transform,false);
                    var spawn=act.Spawn;
                    var y=LevelValidator.FloorY(act,spawn);
                    go.transform.position=new Vector3(spawn.X,y+0.08f,spawn.Z);
                    var controller=go.AddComponent<CharacterController>();
                    controller.radius=Balance.PlayerRadius;
                    controller.height=Balance.PlayerHeight;
                    controller.center=Vector3.up * (controller.height*0.5f);
                    controller.skinWidth=0.03f;
                    Physics.SyncTransforms();
                    yield return null;
                    controller.Move(Vector3.down*0.3f);
                    Assert.IsTrue(controller.isGrounded,act.SceneName);
                    Assert.Less(Mathf.Abs(go.transform.position.y-y),0.08f);
                }
                finally { Object.Destroy(root); }
                yield return null;
            }
        }
    }
}
