using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Undertow
{
    // Read-only pages. Replaying an unlocked epilogue cannot award an achievement or touch a save.
    public sealed class ArchivePages : UIScreen
    {
        readonly string ending;
        string[] pages;
        Text heading, copy, count;
        int page;
        public override bool PausesGame => false;
        public ArchivePages(string key=null) { ending=key; }
        public override void Build(RectTransform root)
        {
            Root=root;
            if(ending==null)
            {
                string language=Game.Loc.Language.Code=="tr"?"tr":"en";
                var file=Resources.Load<TextAsset>("Undertow/notices_"+language);
                pages=file ? file.text.Replace("\r","").Split(new[]{"\n---\n"},System.StringSplitOptions.RemoveEmptyEntries) :
                    new[]{Game.Loc["ui.notices"]+"\nTHIRD_PARTY_NOTICES.md"};
            }
            else
            {
                pages=new string[5];
                for(int i=0;i<5;i++) pages[i]=Game.Loc[ending+".title"]+"\n"+Game.Loc[ending+"."+(i+1)];
            }
            var art=BootCinema.Load(ending==null?"boot_coast":"boot_letter");
            if(art) BootCinema.Cover(root,"Record",art);
            UIKit.Stretch(UIKit.Image(root,"Ink",new Color(.003f,.017f,.022f,.84f)).rectTransform);
            heading=BootPages.Ink(root,"",.10f,.73f,.8f,.14f,64,FontRole.Title,UIKit.Ink);
            copy=BootPages.Ink(root,"",.10f,.23f,.76f,.47f,ending==null?30:42,
                FontRole.Document,UIKit.Ink,TextAnchor.UpperLeft);
            count=BootPages.Ink(root,"",.43f,.085f,.14f,.09f,27,FontRole.Ui,BootPages.Brass,TextAnchor.MiddleCenter);
            void Button(string label,float x,System.Action click)
            {
                var r=UIKit.TextButton(root,"Page",label,28,click);
                UIKit.Anchor(r,new Vector2(x,.13f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(240,70));
            }
            Button(Game.Loc["ui.back"],.16f,OnBack);
            Button("‹",.35f,()=>Move(-1));
            Button("›",.65f,()=>Move(1));
            Move(0);
        }
        void Move(int direction)
        {
            page=(page+pages.Length+direction)%pages.Length;
            var text=pages[page].Split(new[]{'\n'},2);
            heading.text=text[0];
            copy.text=text.Length>1 ? text[1] : "";
            count.text=(page+1)+"   /   "+pages.Length;
        }
        public override void Tick()
        {
            var k=Keyboard.current;
            var p=Gamepad.current;
            if((k!=null && k.leftArrowKey.wasPressedThisFrame) || (p!=null && p.dpad.left.wasPressedThisFrame)) Move(-1);
            if((k!=null && k.rightArrowKey.wasPressedThisFrame) || (p!=null && p.dpad.right.wasPressedThisFrame)) Move(1);
        }
    }
}
