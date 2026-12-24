using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Undertow
{
    // One-sided gallery mirror. The reflection camera is always normal to the glass.
    // Its asymmetric frustum runs through the actual edges of the frame.
    public sealed class GalleryMirror : MonoBehaviour
    {
        const int AvatarLayer=30;
        const float Width=.89f, Height=1.68f;
        Camera lens,viewer;
        RenderTexture frame;
        GameObject avatar;
        Renderer glass;
        Material silver;
        bool wasVisible;
        Vector3 normal;

        public static void Mount(Transform parent, Vector3 foot, Vector3 outward)
        {
            var node=new GameObject("Gallery reflection");
            node.transform.SetParent(parent,false);
            node.transform.SetPositionAndRotation(foot+Vector3.up*1.27f,Quaternion.LookRotation(outward));
            node.AddComponent<GalleryMirror>().normal=outward;
        }

        void Start()
        {
            try
            {
                var surface=GameObject.CreatePrimitive(PrimitiveType.Quad);
                surface.transform.SetParent(transform,false);
                surface.transform.localRotation=Quaternion.Euler(0,180,0);
                surface.transform.localScale=new Vector3(Width,Height,1);
                surface.GetComponent<Collider>().enabled=false;
                glass=surface.GetComponent<Renderer>();
                glass.enabled=false;
                glass.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                int h=Game.Settings.Quality>=3?1024:512;
                frame=new RenderTexture(h/2,h,24,RenderTextureFormat.ARGB32);
                if(!frame.Create()) throw new System.InvalidOperationException("Mirror texture");
                silver=new Material(Shader.Find("HDRP/Unlit"));
                silver.SetTexture("_UnlitColorMap",frame);
                silver.SetTextureScale("_UnlitColorMap",new Vector2(-1,1));
                silver.SetTextureOffset("_UnlitColorMap",new Vector2(1,0));
                silver.SetColor("_UnlitColor",new Color(.66f,.78f,.73f));
                HDMaterial.ValidateMaterial(silver);
                glass.sharedMaterial=silver;
                var eye=new GameObject("Silver");
                eye.transform.SetParent(transform,false);
                lens=eye.AddComponent<Camera>();
                lens.enabled=false;
                lens.useOcclusionCulling=false;
                lens.depth=-4;
                lens.targetTexture=frame;
                var hd=eye.AddComponent<HDAdditionalCameraData>();
                hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
                hd.backgroundColorHDR=new Color(.012f,.021f,.026f);
            }
            catch(System.Exception e) { Game.Warn("Mirror: "+e.Message); enabled=false; }
        }

        void LateUpdate()
        {
            if (Game.Paused) { if (lens) lens.enabled = false; return; }
            var player=Game.Act?.Player;
            bool active=player!=null && player.Cam!=null && !player.Hidden;
            Vector3 offset=active ? player.Cam.transform.position-transform.position : Vector3.zero;
            float d=Vector3.Dot(offset,normal);
            active=active && d>.17f && offset.sqrMagnitude<64f &&
                Vector3.Dot(player.Cam.transform.forward,-offset.normalized)>.30f;
            glass.enabled=lens.enabled=active;
            if(!active) { if(avatar) avatar.SetActive(false); return; }
            if(viewer!=player.Cam)
            {
                Restore();
                viewer=player.Cam;
                wasVisible=(viewer.cullingMask & (1<<AvatarLayer))!=0;
                viewer.cullingMask &= ~(1<<AvatarLayer);
            }
            if(!avatar)
            {
                avatar=CharacterStage.Spawn("karakter_elis",transform,player.transform.position,0);
                foreach(var tr in avatar.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer=AvatarLayer;
                foreach(var r in avatar.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var motion=avatar.GetComponent<CastMotion>();
                if(motion) motion.Walk=true;
            }
            avatar.SetActive(true);
            var forward=Vector3.ProjectOnPlane(viewer.transform.forward,Vector3.up);
            if(forward.sqrMagnitude<.001f) forward=-normal;
            avatar.transform.SetPositionAndRotation(player.transform.position,Quaternion.LookRotation(forward));
            var gait=avatar.GetComponent<CastMotion>();
            if(gait) gait.Crouch=player.Crouching;
            lens.transform.position=viewer.transform.position-2*d*normal;
            float x=-Vector3.Dot(offset,transform.right), y=-offset.y;
            float near=d+.025f, k=near/d;
            lens.nearClipPlane=near;
            lens.farClipPlane=32;
            lens.projectionMatrix=Matrix4x4.Frustum((x-Width*.5f)*k,(x+Width*.5f)*k,
                (y-Height*.5f)*k,(y+Height*.5f)*k,near,32);
        }

        void Restore()
        {
            if(viewer && wasVisible) viewer.cullingMask |= 1<<AvatarLayer;
        }

        void OnDestroy()
        {
            Restore();
            if(lens) lens.targetTexture=null;
            if(frame) { frame.Release(); Destroy(frame); }
            if(silver) Destroy(silver);
        }
    }
}
