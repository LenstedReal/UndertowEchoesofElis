using UnityEngine;
using UnityEngine.UI;

namespace Undertow
{
    // Sample the two original marks directly from the supplied 1672x941 artwork.
    public sealed class StudioScale : MonoBehaviour
    {
        public Vector2 Initial;
        void LateUpdate()
        {
            var p=transform.parent as RectTransform;
            if(p && p.rect.width>0) ((RectTransform)transform).sizeDelta=Initial*(p.rect.width/1920f);
        }
    }

    public sealed class StudioMark : MaskableGraphic
    {
        Texture2D source;
        bool engine;
        public override Texture mainTexture => source;
        public static void Place(RectTransform parent,Texture2D art,bool unity)
        {
            var r=UIKit.Rect(parent,unity?"Made with Unity":"LR");
            UIKit.Anchor(r,new Vector2(.25f,unity ? .118f : .675f),new Vector2(.5f,.5f),
                Vector2.zero,unity?new Vector2(431,105):new Vector2(168,182));
            var mark=r.gameObject.AddComponent<StudioMark>();
            r.gameObject.AddComponent<StudioScale>().Initial=r.sizeDelta;
            mark.source=art;
            mark.engine=unity;
            if(unity)
            {
                var shader=Resources.Load<Shader>("Undertow/StudioInk");
                if(shader) mark.material=new Material(shader);
            }
            mark.raycastTarget=false;
            mark.SetAllDirty();
        }

        protected override void OnDestroy()
        {
            if(engine && material && material.shader.name=="Undertow/StudioInk") Destroy(material);
            base.OnDestroy();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r=rectTransform.rect;
            if(engine)
            {
                // Feather only the dark margin outside the complete wordmark.
                float[] stops={0,.052f,.948f,1};
                float[] rows={0,.15f,.85f,1};
                for(int y=0;y<4;y++)
                for(int x=0;x<4;x++)
                {
                    float u=stops[x],v=rows[y];
                    var c=color;
                    if(x==0 || x==3 || y==0 || y==3) c.a=0;
                    vh.AddVert(new Vector3(r.x+u*r.width,r.y+v*r.height),c,
                        new Vector2((514+642*u)/1672f,1-(783-156*v)/941f));
                    int n=y*4+x;
                    if(x>0 && y>0) { vh.AddTriangle(n-5,n-1,n); vh.AddTriangle(n-5,n,n-4); }
                }
                return;
            }
            Vector2[] border={new Vector2(836,111),new Vector2(997,200),new Vector2(997,367),
                new Vector2(836,459),new Vector2(676,367),new Vector2(676,200)};
            foreach(var p in border)
                vh.AddVert(new Vector3((p.x-836)*r.width/321,(285-p.y)*r.height/348),color,
                    new Vector2(p.x/1672,1-p.y/941));
            for(int i=1;i<5;i++) vh.AddTriangle(0,i,i+1);
        }
    }
}
