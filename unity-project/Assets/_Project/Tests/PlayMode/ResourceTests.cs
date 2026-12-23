using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Undertow.Tests
{
    // Uses the same Resources keys and loader as the game. Run from an empty test scene.
    public class ResourceTests
    {
        [Test]
        public void OpeningAndThunderAreInThePlayer()
        {
            foreach (var name in new[]{"studio_fog", "vera_fog", "boot_studio"})
                Assert.IsNotNull(Resources.Load<Texture2D>("Undertow/UI/" + name), name);
            Assert.IsNotNull(Resources.Load<Shader>("Undertow/StudioInk"));
            for (int i=1; i<=2; ++i)
            {
                var clip = Resources.Load<AudioClip>("Undertow/Audio/sfx_thunder_" + i);
                Assert.IsNotNull(clip);
                Assert.Greater(clip.length, 0f);
            }
        }

        [UnityTest]
        public IEnumerator AllStorySurfacesHaveBaseMaps()
        {
            var tested = new HashSet<string>();
            foreach (var def in MatLib.Defs)
            {
                if (string.IsNullOrEmpty(def.Tex) || !tested.Add(def.Tex)) continue;
                var request = Resources.LoadAsync<Texture2D>("Undertow/Textures/" + def.Tex + "_a");
                yield return request;
                Assert.IsNotNull(request.asset, def.Tex);
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator AllModelFilesCreateRenderableTemplates()
        {
            Assert.IsNull(Game.Act, "Run this test outside an active campaign.");
            const string suffix = ".glb.bytes";
            var folder = System.IO.Path.Combine(Application.dataPath, "_Project/Resources/Undertow/Models");
            var files = System.IO.Directory.GetFiles(folder, "*" + suffix);
            Assert.GreaterOrEqual(files.Length, 112);
            foreach (string path in files)
            {
                string file = System.IO.Path.GetFileName(path);
                string name = file.Substring(0, file.Length - suffix.Length);
                try
                {
                    var model = GlbLoader.Load(name);
                    Assert.IsNotNull(model, name);
                    var renderers = model.GetComponentsInChildren<Renderer>(true);
                    Assert.Greater(renderers.Length, 0, name);
                    foreach (var renderer in renderers)
                    {
                        Assert.IsNotEmpty(renderer.sharedMaterials, name);
                        foreach (var material in renderer.sharedMaterials)
                        {
                            Assert.IsNotNull(material, name);
                            Assert.IsNotNull(material.shader, name);
                            Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, name);
                        }
                    }
                }
                finally { ModelLib.UnloadAll(); }
                yield return null;
            }
        }
#endif
    }
}
