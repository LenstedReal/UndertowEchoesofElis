using UnityEngine;

namespace Undertow
{
    /// <summary>
    /// 2.0: a flag that really flies. Replaces the stiff cloth of a flag-on-a-pole model with a cloth mesh that waves
    /// in the sea wind: fixed at the hoist, travelling waves towards the fly, gusts, a little droop. The texture is
    /// drawn to the official proportions (Resources/Undertow/UI/ensign_tr.png for the Turkish flag on the galleon).
    /// Only animates while it is on screen.
    /// </summary>
    public sealed class EnsignWave : MonoBehaviour
    {
        const int Nx = 28, Ny = 18;

        Mesh _mesh;
        Vector3[] _v;
        MeshRenderer _r;
        float _len, _h, _seed;

        /// <summary>
        /// Builds the waving cloth on a flag model (the pole is the model's origin). <paramref name="flyYaw"/> is the way
        /// the cloth streams (0 = +Z). Returns null (and leaves the model untouched) if the texture is missing.
        /// </summary>
        public static EnsignWave Attach(GameObject flagModel, float flyYaw, string texture)
        {
            var tex = string.IsNullOrEmpty(texture) ? null : Resources.Load<Texture2D>("Undertow/UI/" + texture);
            if (flagModel == null) return null;

            // the model's own cloth gives height and top; it is hidden once the waving one is up
            Renderer cloth = null;
            foreach (var r in flagModel.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("kumas") || (r.transform.parent != null && r.transform.parent.name.Contains("kumas"))) { cloth = r; break; }
            if (!tex && cloth && cloth.sharedMaterial && cloth.sharedMaterial.HasProperty("_BaseColorMap"))
                tex = cloth.sharedMaterial.GetTexture("_BaseColorMap") as Texture2D;
            if (!tex || !cloth) return null;
            var pole = flagModel.transform.position;
            foreach (var r in flagModel.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("direk")) { pole=r.bounds.center; break; }
            float h, top;
            if (cloth != null)
            {
                h = Mathf.Max(0.3f, cloth.bounds.size.y);
                top = cloth.bounds.max.y;
                cloth.enabled = false;
            }
            else
            {
                h = 0.9f * flagModel.transform.lossyScale.y;
                top = pole.y + 3.0f * flagModel.transform.lossyScale.y;
            }

            var go = new GameObject("EnsignWave");
            go.transform.SetParent(flagModel.transform, true);
            var fly = Quaternion.Euler(0f, flyYaw, 0f) * Vector3.forward;
            go.transform.position = new Vector3(pole.x, top, pole.z) + fly * 0.04f;
            // +X (the cloth's length) onto the fly direction as a pure yaw: right -> (sin yaw, 0, cos yaw).
            // FromToRotation gave the same turn except at yaw 270, where its axis is arbitrary and the flag could roll over.
            go.transform.rotation = Quaternion.Euler(0f, flyYaw - 90f, 0f);
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, flagModel.transform.lossyScale.x),
                                                  1f / Mathf.Max(0.001f, flagModel.transform.lossyScale.y),
                                                  1f / Mathf.Max(0.001f, flagModel.transform.lossyScale.z));

            var w = go.AddComponent<EnsignWave>();
            w._h = h;
            w._len = h * tex.width / Mathf.Max(1f,tex.height);
            w._seed = Random.value * 10f;
            w.Build(tex);
            return w;
        }

        void Build(Texture2D tex)
        {
            _v = new Vector3[Nx * Ny];
            var uv = new Vector2[Nx * Ny];
            var tri = new int[(Nx - 1) * (Ny - 1) * 6];
            int t = 0;
            for (int j = 0; j < Ny; j++)
                for (int i = 0; i < Nx; i++)
                {
                    float u = i / (float)(Nx - 1), v = j / (float)(Ny - 1);
                    _v[j * Nx + i] = new Vector3(u * _len, -v * _h, 0f);
                    uv[j * Nx + i] = new Vector2(u, 1f - v);
                    if (i < Nx - 1 && j < Ny - 1)
                    {
                        int a = j * Nx + i;
                        tri[t++] = a; tri[t++] = a + 1; tri[t++] = a + Nx;
                        tri[t++] = a + 1; tri[t++] = a + Nx + 1; tri[t++] = a + Nx;
                    }
                }
            _mesh = new Mesh { name = "ensign" };
            _mesh.MarkDynamic();
            _mesh.vertices = _v;
            _mesh.uv = uv;
            _mesh.triangles = tri;
            _mesh.RecalculateNormals();
            _mesh.RecalculateTangents();
            _mesh.bounds = new Bounds(new Vector3(_len * 0.5f, -_h * 0.5f, 0f), new Vector3(_len * 1.2f, _h * 1.4f, _len * 0.8f));
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _r = gameObject.AddComponent<MeshRenderer>();
            var m = MatLib.Instance("cloth_red");          // double-sided fabric with a weave normal map
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", tex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.22f);
            _r.sharedMaterial = m;
            Animate(0f);
        }

        void Update()
        {
            if (_r == null || !_r.isVisible) return;
            Animate(Time.time + _seed);
        }

        void Animate(float time)
        {
            float gust = .55f + .66f * MaritimeWeather.Gust(Time.time);
            for (int j = 0; j < Ny; j++)
                for (int i = 0; i < Nx; i++)
                {
                    float u = i / (float)(Nx - 1), v = j / (float)(Ny - 1);
                    float amp = 0.17f * _h * Mathf.Pow(u, 1.15f) * gust;
                    float ph = u * 8.2f - time * 5.5f + .45f * Mathf.Sin(time*.9f) + v * 0.9f;
                    float z = amp * Mathf.Sin(ph) + 0.33f * amp * Mathf.Sin(u * 17f - time * 9.1f + v * 2.1f);
                    // Conserve the length of each cloth strip. The free edge shortens in projection only.
                    float x=0f;
                    float y=-v*_h-.06f*_h*u*u*(1.6f-gust);
                    if(i>0)
                    {
                        var last=_v[j*Nx+i-1];
                        float segment=_len/(Nx-1);
                        float dz=Mathf.Clamp(z-last.z,-.88f*segment,.88f*segment);
                        z=last.z+dz;
                        float dy=y-last.y;
                        x=last.x+Mathf.Sqrt(Mathf.Max(0,segment*segment-dz*dz-dy*dy));
                    }
                    _v[j * Nx + i] = new Vector3(x, y, z);
                }
            _mesh.vertices = _v;
            _mesh.RecalculateNormals();
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_r != null && _r.sharedMaterial != null) Destroy(_r.sharedMaterial);
        }
    }
}
