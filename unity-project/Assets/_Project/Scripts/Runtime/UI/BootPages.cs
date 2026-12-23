using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Undertow
{
    // A depth gauge ties the setup screens, first-run safety cards and letter together.
    public static class BootPages
    {
        public static readonly Color Brass = new Color(.85f,.71f,.48f);
        public static Text Ink(RectTransform root,string words,float x,float y,float w,float h,
            int size,FontRole role,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var box=BootCinema.Area(root,"Type",x,y,x+w,y+h);
            var text=UIKit.Label(box,"Ink",words,size,role,align,color);
            UIKit.Stretch(text.rectTransform);
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=12;
            text.resizeTextMaxSize=size;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            text.raycastTarget=false;
            return text;
        }

        public static void Ground(RectTransform root,int depth,string image,float shade)
        {
            var photo=BootCinema.Load(image);
            if(photo) BootCinema.Cover(root,"Sea",photo);
            UIKit.Stretch(UIKit.Image(root,"Deep",new Color(.005f,.025f,.037f,shade)).rectTransform);
            for(int i=0;i<=40;i++)
            {
                float y=.90f-i*.02f;
                float width=i%5==0?.014f:.005f;
                var tick=BootCinema.Area(root,"Mark",.048f-width,y,.048f,y+.0016f);
                UIKit.Stretch(UIKit.Image(tick,"Depth",i==depth?Brass:new Color(.68f,.79f,.76f,.36f)).rectTransform);
            }
            Ink(root,"U N D E R T O W     /     "+depth.ToString("00")+" M",.088f,.883f,.7f,.05f,21,FontRole.Ui,Brass);
        }

        public static IEnumerator Card(RectTransform root,CanvasGroup group,int depth,string heading,
            string body,string foot,bool toggle=false,bool auto=false)
        {
            var panel=UIKit.Stretch(UIKit.Rect(root,"Log"));
            Ground(panel,depth,depth>=20?"boot_letter":"boot_coast",depth>=20?.38f:.46f);
            Ink(panel,heading,.088f,.688f,.86f,.14f,66,FontRole.Title,UIKit.Ink);
            var line=BootCinema.Area(panel,"Rule",.088f,.655f,.255f,.657f);
            UIKit.Stretch(UIKit.Image(line,"Gold",Brass).rectTransform);
            Ink(panel,body,.09f,.296f,.79f,.32f,34,FontRole.Document,UIKit.Ink,TextAnchor.UpperLeft);
            Ink(panel,foot,.09f,.225f,.82f,.07f,26,FontRole.Ui,Brass);
            var option=Ink(panel,"",.09f,.135f,.82f,.07f,26,FontRole.Ui,UIKit.Ink);
            var hint=Ink(panel,Game.Loc["boot.press_any"],.09f,.046f,.82f,.055f,23,FontRole.Ui,UIKit.Dim);
            hint.enabled=!auto;
            float start=Time.unscaledTime;
            while(true)
            {
                float t=Time.unscaledTime-start;
                group.alpha=Mathf.SmoothStep(0f,1f,t/.45f);
                if(toggle)
                {
                    bool change=(Keyboard.current?.fKey.wasPressedThisFrame??false) ||
                        (Gamepad.current?.buttonNorth.wasPressedThisFrame??false);
                    if(t>.4f && change)
                    {
                        Game.Settings.ReduceFlashes=!Game.Settings.ReduceFlashes;
                        auto=false;
                        hint.enabled=true;
                        start=Time.unscaledTime-.45f;
                        yield return null;
                        continue;
                    }
                    option.text=(Game.Input.UsingGamepad?"[Y]  ":"[F]  ")+Game.Loc["ui.opt.reduce_flashes"]+
                        "    /    "+Game.Loc[Game.Settings.ReduceFlashes?"ui.on":"ui.off"];
                }
                if((t>.55f && BootSequence.AnyPressed()) || (auto && t>4.5f)) break;
                yield return null;
            }
            for(float t=0;t<.32f;t+=Time.unscaledDeltaTime)
            { group.alpha=1f-t/.32f; yield return null; }
            group.alpha=0;
            Object.Destroy(panel.gameObject);
        }
    }
}
