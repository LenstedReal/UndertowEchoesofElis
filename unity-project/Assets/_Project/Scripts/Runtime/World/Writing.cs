using UnityEngine;
using UnityEngine.Rendering;

namespace Undertow
{
    /// <summary>
    /// Lettering that is physically in the world, in the player's language: chalk on a bulkhead, words cut into
    /// a mast, a painted nameboard, an engraved plaque, a printed notice. What the reader shows after
    /// "Read" is written here first, where the player can see it before touching anything.
    ///
    /// The letters are textures made for every language (Resources/Undertow/Writing/w_&lt;id&gt;_&lt;lang&gt;): white on
    /// black, imported with the brightness as transparency, so only the strokes are drawn and the wall, mast
    /// or board underneath stays what it is. Printed sheets (p_&lt;id&gt;_&lt;lang&gt;) are ordinary opaque pictures.
    /// </summary>
    public sealed class Writing : MonoBehaviour
    {
        public string Id;
        public bool Sheet;          // an opaque printed sheet instead of strokes
        Material _mat;
        MeshRenderer _renderer;

        /// <summary>Flat lettering facing +Z of 'parent', centred on localPos.</summary>
        public static Writing Flat(Transform parent, string id, string ink, float width, float height, Vector3 localPos, Quaternion localRot, bool sheet = false)
        {
            var mb = new MeshBuilder();
            mb.FrontQuad(-width * 0.5f, width * 0.5f, -height * 0.5f, height * 0.5f, 0f, 0f);
            return Make(parent, id, ink, mb, localPos, localRot, sheet);
        }

        /// <summary>Lettering wrapped round a post (a mast) whose axis runs through localPos; the middle faces +Z.</summary>
        public static Writing Curved(Transform parent, string id, string ink, float radius, float width, float height, Vector3 localPos, Quaternion localRot)
        {
            var mb = new MeshBuilder();
            mb.FrontArc(radius, width, -height * 0.5f, height * 0.5f, 0.005f, 12);
            return Make(parent, id, ink, mb, localPos, localRot, false);
        }

        static Writing Make(Transform parent, string id, string ink, MeshBuilder mb, Vector3 localPos, Quaternion localRot, bool sheet)
        {
            var go = new GameObject("writing_" + id);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("writing_" + id);
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            var w = go.AddComponent<Writing>();
            w.Id = id;
            w.Sheet = sheet;
            w._renderer = mr;
            w._mat = MatLib.Instance(ink);
            mr.sharedMaterial = w._mat;
            w.Apply();
            Game.Loc.Changed += w.Apply;
            return w;
        }

        /// <summary>The texture for a piece of writing in a language, or null.</summary>
        public static Texture2D Load(string id, string language, bool sheet)
            => Resources.Load<Texture2D>("Undertow/Writing/" + (sheet ? "p_" : "w_") + id + "_" + language);

        void Apply()
        {
            if (_mat == null || _renderer == null) return;
            string lang = Game.Loc != null && Game.Loc.Language != null ? Game.Loc.Language.Code : "en";
            var tex = Load(Id, lang, Sheet);
            if (tex == null && lang != "en") tex = Load(Id, "en", Sheet);
            if (tex != null && _mat.HasProperty("_BaseColorMap")) _mat.SetTexture("_BaseColorMap", tex);
            // nothing to show is better than a blank white patch on the wall
            _renderer.enabled = tex != null;
            if (tex == null) Game.Warn("no writing texture for " + Id + " (" + lang + ")");
        }

        void OnDestroy()
        {
            if (Game.Loc != null) Game.Loc.Changed -= Apply;
            if (_mat != null) Destroy(_mat);
        }
    }
}
