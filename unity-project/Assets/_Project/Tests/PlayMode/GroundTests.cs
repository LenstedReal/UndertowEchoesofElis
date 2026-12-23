using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Undertow.Logic;

namespace Undertow.Tests
{
    public class GroundTests
    {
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
