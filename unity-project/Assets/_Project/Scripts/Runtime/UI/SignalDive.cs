using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace Undertow
{
    // Offscreen camera: the helmet overlay, subtitles and skip controls are shared
    // with the illustrated fallback. No second listener or gameplay camera moves.
    public sealed class SignalDive : MonoBehaviour
    {
        Camera lens;
        RenderTexture frame;
        Transform child, diver, launch;
        WaterSurface sea;
        RawImage feed;
        Vector2 look;
        Transform beam;
        Vector3 origin;

        public static SignalDive Create(RectTransform parent)
        {
            var stage = new GameObject("Signal - wreck");
            var dive = stage.AddComponent<SignalDive>();
            try
            {
                dive.Build(parent);
                return dive;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Signal fallback: " + e.Message);
                Destroy(stage);
                return null;
            }
        }

        void Build(RectTransform parent)
        {
            origin = transform.position = new Vector3(0, 0, -800);
            var cameraObject = new GameObject("Helmet");
            cameraObject.transform.SetParent(transform, false);
            lens = cameraObject.AddComponent<Camera>();
            Gfx.ApplyCamera(lens, cameraObject.AddComponent<HDAdditionalCameraData>());
            lens.nearClipPlane = 0.045f;
            lens.farClipPlane = 70f;
            lens.depth = -5;
            frame = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            if (!frame.Create()) throw new System.InvalidOperationException("Helmet buffer");
            lens.targetTexture = frame;
            var wreck = ModelLib.Place("batik_govde", transform, origin + new Vector3(-3, -2, 8),
                Quaternion.Euler(4, 63, -9), new Vector3(19, 10, 23), false);
            if (!wreck) throw new System.InvalidOperationException("Missing hull");
            for (int i = 0; i < 11; ++i)
            {
                float side = (i % 2 == 0 ? -1 : 1);
                Props.Barrel(0.86f, 0.32f).Spawn("Salvage", transform,
                    new Vector3(side * (1.8f + i % 3), -0.32f, -i * 1.7f),
                    Quaternion.Euler(12*i, 24*i, 78));
            }
            var deck = new Kit(transform, 317);
            for (int i = 0; i < 65; ++i)
                deck.Box("wreck", "deck", new Vector3(0,-0.09f,3f-i*0.35f),
                    new Vector3(6.2f,0.16f,0.341f),Quaternion.Euler(0,0,Mathf.Sin(i)*0.65f));
            deck.Finish();
            child = CharacterStage.Spawn("karakter_elis", transform, origin, 0f, StagePose.Stand, StageMode.Still).transform;
            LightKit.Point("Wreck", transform, new Vector3(-2, 4, 1), LightKit.Sea, 3400, 15);
            LightKit.Point("Lantern", child, new Vector3(0.27f, 0.78f, 0.16f), LightKit.Lantern, 65, 2.7f);
            beam = LightKit.Spot("Diver", transform, Vector3.zero, Quaternion.identity, LightKit.Sea,
                2900f, 26f, 54f).transform;
            // Keep the sea in world coordinates, as WaterSurface animates absolute height.
            sea=WaterSurface.CreateSea(transform,origin+new Vector3(0,0,-23),70,8f,48);
            sea.Swell=.15f;
            launch=new GameObject("Rescue platform").transform;
            launch.SetParent(transform,false);
            launch.position=origin+new Vector3(0,8.68f,-24);
            var boat=ModelLib.Place("kurtarma_gemisi",launch,launch.position+new Vector3(0,-1.3f,-4.9f),
                Quaternion.identity,new Vector3(6,6,10),false);
            var step=new Kit(launch,317);
            step.Box("platform","deck",new Vector3(0,-.08f,-.9f),new Vector3(2.8f,.16f,2f),Quaternion.identity,false);
            step.Finish();
            diver=CharacterStage.Spawn("karakter_callum_dalgic",transform,launch.position,0).transform;
            LightKit.Point("Deck lamp",launch,new Vector3(1.3f,2.5f,.9f),LightKit.Lantern,770,6);
            LightKit.Point("Moon",launch,new Vector3(-3,3.5f,-1),LightKit.Moon,2500,14);
            Tick(0,58);
            var image = UIKit.Stretch(UIKit.Rect(parent,"Live dive")).gameObject.AddComponent<RawImage>();
            feed=image;
            image.texture = frame;
            image.color = new Color(0.52f,1,0.84f);
            image.raycastTarget = false;
            image.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            image.GetComponent<AspectRatioFitter>().aspectRatio = 16f/9f;
        }

        public void Tick(float t, float turn)
        {
            bool topside=t<3.4f;
            if(feed) feed.color=topside ? Color.white : new Color(.52f,1,.84f);
            launch.gameObject.SetActive(topside);
            diver.gameObject.SetActive(topside);
            sea.gameObject.SetActive(topside);
            if(topside)
            {
                float run=Mathf.Clamp01((t-1.1f)/1.7f);
                float air=Mathf.Max(0,t-2.8f);
                float lean=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-2.45f)/.5f));
                launch.position=origin+new Vector3(0,8.68f+.06f*Mathf.Sin(2*t),-24);
                var feet=launch.position+new Vector3(0,1.72f*air-4.905f*air*air-.055f*lean,-1.5f+1.55f*run+2.5f*air);
                diver.SetPositionAndRotation(feet,Quaternion.Euler(7*lean+10*air,0,0));
                lens.transform.position=origin+new Vector3(3.3f-.5f*run,10.1f-.5f*run,-21.8f);
                lens.transform.LookAt(feet+Vector3.up*.93f);
                lens.fieldOfView=48;
                child.gameObject.SetActive(false);
                beam.gameObject.SetActive(false);
                return;
            }
            beam.gameObject.SetActive(true);
            float k = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4,turn,t));
            float close = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(turn-5f,turn+0.5f,t));
            var position = origin + new Vector3(0.18f*Mathf.Sin(t*0.51f),
                1.18f + 6f*(1-k)*(1-k) + 0.046f*Mathf.Sin(t*1.5f), -23f+20.2f*k+1.55f*close);
            lens.transform.position = position;
            lens.transform.LookAt(origin + new Vector3(-1.6f*(1-k),1.12f,0));
            Vector2 delta=Vector2.zero;
            var mouse=UnityEngine.InputSystem.Mouse.current;
            var pad=UnityEngine.InputSystem.Gamepad.current;
            if(mouse!=null) delta+=mouse.delta.ReadValue()*(.055f*Game.Settings.MouseSensitivity);
            if(pad!=null) delta+=pad.rightStick.ReadValue()*Time.unscaledDeltaTime*58*Game.Settings.PadSensitivity;
            if(Game.Settings.InvertY) delta.y=-delta.y;
            look=Vector2.ClampMagnitude(look+delta,17f);
            if(delta.sqrMagnitude<.0001f) look=Vector2.MoveTowards(look,Vector2.zero,Time.unscaledDeltaTime*8);
            lens.transform.Rotate(-look.y*(1-close),look.x*(1-close),0,Space.Self);
            lens.fieldOfView = Mathf.Lerp(67,36,close);
            beam.SetPositionAndRotation(position, lens.transform.rotation);
            child.gameObject.SetActive(t>48f);
            child.position = origin + Vector3.forward * (1-Mathf.InverseLerp(48,55,t))*2;
            child.rotation = Quaternion.Euler(0,Mathf.SmoothStep(0,176,Mathf.InverseLerp(turn-0.52f,turn+0.32f,t)),0);
        }

        void OnDestroy()
        {
            if (lens) lens.targetTexture = null;
            if (frame) { frame.Release(); Destroy(frame); }
        }
    }
}
