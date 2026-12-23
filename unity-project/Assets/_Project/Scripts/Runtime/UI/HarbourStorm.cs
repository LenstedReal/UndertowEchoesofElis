using UnityEngine;
using UnityEngine.UI;

namespace Undertow
{
    /// <summary>Cloud-to-sea strikes. Keep the menu lettering and accessible light settings independent of the storm.</summary>
    public sealed class HarbourStorm : MonoBehaviour
    {
        CanvasGroup flash;
        RectTransform arc, cloud, reflection;
        Text caption;
        float next, strike = -10f, thunder = -1f, captionUntil, distance;
        int count;
        readonly System.Random random = new System.Random(317);
        float Range(float low,float high) => Mathf.Lerp(low,high,(float)random.NextDouble());

        public static void Mount(RectTransform image)
        {
            var root = UIKit.Stretch(UIKit.Rect(image,"Squall"));
            var storm = root.gameObject.AddComponent<HarbourStorm>();
            storm.flash = root.gameObject.AddComponent<CanvasGroup>();
            storm.flash.alpha = 0;
            storm.flash.blocksRaycasts = false;
            storm.cloud=UIKit.Image(root,"Cloud light",new Color(.71f,.84f,1,.68f),UIKit.Soft).rectTransform;
            storm.reflection=UIKit.Image(root,"Sea glint",new Color(.62f,.82f,1,.37f),UIKit.Soft).rectTransform;
            storm.arc=UIKit.Stretch(UIKit.Rect(root,"Lightning"));
            // The frame is fitted to the viewport even when the artwork overflows it.
            storm.caption=UIKit.Label(image.parent,"Thunder", "",24,FontRole.Ui,TextAnchor.MiddleRight,UIKit.Ink);
            UIKit.Anchor(storm.caption.rectTransform,new Vector2(1,0),new Vector2(1,0),new Vector2(-64,48),new Vector2(700,66));
            storm.next=Time.unscaledTime+3.5f;
        }

        void Branch(Vector2 p,int steps,float dy,float width,float drift)
        {
            var scale=arc.rect.size;
            for(int i=0;i<steps;i++)
            {
                var q=p+new Vector2(drift+Range(-.011f,.011f),-dy*Range(.55f,1.45f));
                Vector2 dir=Vector2.Scale(q-p,scale);
                var line=UIKit.Image(arc,"Arc",new Color(.84f,.93f,1f,.94f));
                UIKit.Anchor(line.rectTransform,p,new Vector2(0,.5f),Vector2.zero,new Vector2(dir.magnitude+1,width));
                line.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                if(steps>12 && i%10==6) Branch(q,9,dy*.6f,width*.48f,Range(-.008f,.008f));
                p=q;
            }
        }

        void Strike(float now)
        {
            strike=now;
            next=now+Range(14,30);
            distance=Range(.08f,1f);
            thunder=now+Mathf.Lerp(.78f,3.4f,distance);
            if(Game.Settings.ReduceFlashes) return;
            for(int i=arc.childCount-1;i>=0;--i) Destroy(arc.GetChild(i).gameObject);
            float x=Range(.54f,.91f);
            var centre=new Vector2(.5f,.5f);
            UIKit.Anchor(cloud,new Vector2(x,.8f),centre,Vector2.zero,Vector2.Scale(arc.rect.size,new Vector2(.95f,1.15f)));
            UIKit.Anchor(reflection,new Vector2(x,.305f),centre,Vector2.zero,Vector2.Scale(arc.rect.size,new Vector2(.31f,.11f)));
            Branch(new Vector2(x,1.01f),40,Range(.009f,.014f),Mathf.Lerp(2.6f,1.4f,distance),Range(-.002f,.002f));
        }

        void OnDisable()
        {
            if(flash) flash.alpha=0;
            if(caption) caption.enabled=false;
            thunder=-1f;
            strike=-10f;
        }

        void Update()
        {
            float now=Time.unscaledTime;
            if(!(Game.UI.Top is MainMenu))
            {
                flash.alpha=0;
                caption.enabled=false;
                thunder=-1f;
                strike=-10f;
                next=now+3.5f;
                return;
            }
            if(now>=next) Strike(now);
            float t=now-strike;
            flash.alpha=Game.Settings.ReduceFlashes || t>2f ? 0f :
                Mathf.SmoothStep(0,1,t/.08f)*Mathf.Exp(-4.4f*Mathf.Max(0,t-.08f))*(1-.28f*distance);
            if(thunder>0 && now>=thunder)
            {
                thunder=-1f;
                Game.Audio.Play2D(++count%2==0?"sfx_thunder_1":"sfx_thunder_2",Bus.Ambience,Mathf.Lerp(.69f,.43f,distance),Range(.91f,1.04f));
                caption.text=Game.Loc["caption.thunder"];
                captionUntil=now+2.6f;
            }
            caption.enabled=Game.Settings.SoundCaptions && now<captionUntil;
        }
    }
}
