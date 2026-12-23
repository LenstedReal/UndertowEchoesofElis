using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// The three endings (2.0), each a short staged scene with subtitles, then the end credits and the menu.
    /// Answer = Homecoming: Callum brings Elis, still eight, out of the fog; Vera, seventy, holds her on the shore.
    /// Surface = Sister: Elis stays so Callum can go; he wakes in his boat at dawn and Mum's message plays.
    /// Undertow = Keeper: Elis ran alone; the fog keeps her, and years later her voice calls another child.
    /// </summary>
    public sealed class EndingsDirector : MonoBehaviour
    {
        Camera _camera;
        HDAdditionalCameraData _camData;

        void ApplyCameraSettings() => Gfx.ApplyCamera(_camera, _camData);

        void OnDestroy()
        {
            if (Game.Settings != null) Game.Settings.Changed -= ApplyCameraSettings;
        }

        GameState _s;
        Transform _cam;
        Atmos _atmos;
        Transform _kids;
        Transform _portrait;
        int _line;
        float _shotStart;
        float _t0;

        public static void Create(GameState s)
        {
            var go = new GameObject("[Ending]");
            var d = go.AddComponent<EndingsDirector>();
            d._s = s;
            d._t0 = Time.time;
            d.Build();
            d.StartCoroutine(d.Play());
        }

        EndingId Ending => _s.Ending == EndingId.None ? Endings.Resolve(_s) : _s.Ending;

        void Build()
        {
            var e = Ending;
            var camGo = new GameObject("EndingCamera");
            camGo.transform.SetParent(transform, false);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            cam.fieldOfView = 40f;
            var hd = camGo.AddComponent<HDAdditionalCameraData>();
            _camera = cam;
            _camData = hd;
            Gfx.ApplyCamera(cam, hd);
            Game.Settings.Changed += ApplyCameraSettings;
            Game.Audio.BindListener(camGo.AddComponent<AudioListener>());
            _cam = camGo.transform;
            bool dawn = e != EndingId.Undertow;
            _atmos = Atmos.Create(transform, new AtmosPreset
            {
                FogDistance = dawn ? 45f : 16f,
                FogTint = dawn ? new Color(0.62f, 0.6f, 0.58f) : new Color(0.24f, 0.3f, 0.33f),
                FogAlbedo = dawn ? new Color(0.9f, 0.84f, 0.78f) : new Color(0.55f, 0.62f, 0.66f),
                SkyTop = dawn ? new Color(0.25f, 0.34f, 0.45f) : new Color(0.02f, 0.03f, 0.05f),
                SkyMid = dawn ? new Color(0.85f, 0.66f, 0.52f) : new Color(0.06f, 0.08f, 0.1f),
                SkyBottom = dawn ? new Color(0.95f, 0.8f, 0.66f) : new Color(0.09f, 0.1f, 0.12f),
                SkyExposure = dawn ? 6.5f : 1.4f,
                Exposure = dawn ? 7.5f : 2.0f,
                Saturation = dawn ? -12f : -25f,
                Contrast = 10f,
                Bloom = dawn ? 0.4f : 0.25f,
                Vignette = 0.35f,
            });
            var sun = LightKit.Directional(dawn ? "Sun" : "Moon", transform, dawn ? Quaternion.Euler(8f, 70f, 0f) : Quaternion.Euler(28f, 200f, 0f), dawn ? new Color(1f, 0.78f, 0.58f) : LightKit.Moon, dawn ? 600f : 2.2f, true);
            var sea = WaterSurface.CreateSea(transform, new Vector3(0, 0, 40f), 400f, -0.2f, 70);
            sea.Swell = dawn ? 0.08f : 0.18f;
            // the shore
            var sand = new MeshBuilder { TexScale = 3f };
            sand.Grid(new Vector3(-60f, 0, -40f), new Vector2(120f, 40f), 40, 16, (x, z) => 0.35f - z * 0.022f + Mathf.Sin(x * 0.3f) * 0.03f, 3f);
            Kit.Object("shore", transform, Vector3.zero, Quaternion.identity, sand, "sand");
            switch (e)
            {
                case EndingId.Answer:
                {
                    // Homecoming: the old pier at first light. Callum's boat is tied up at the end where he brought her in
                    // out of the fog; Vera, seventy, on her knees on the boards with Elis in her arms; her stick where it
                    // fell; Callum, still in his drysuit, a few steps back
                    const float deck = 0.55f;
                    var pier = new PropMesh();
                    var planks = pier["wood"];
                    for (float z = 0f; z < 18f; z += 0.32f)
                        planks.Box(new Vector3(Mathf.Sin(z * 7.3f) * 0.015f, deck - 0.04f, z + 0.15f), new Vector3(2.4f, 0.07f, 0.28f));
                    var posts = pier["wood_dark"];
                    for (float z = 0f; z <= 18f; z += 3f)
                        for (int side = -1; side <= 1; side += 2)
                            posts.Cylinder(new Vector3(side * 1.25f, -1.6f, z), Quaternion.identity, 2.5f + deck, 0.13f, 0.12f, 8);
                    posts.Box(new Vector3(-1.25f, deck + 0.05f, 9f), new Vector3(0.12f, 0.1f, 18f));
                    posts.Box(new Vector3(1.25f, deck + 0.05f, 9f), new Vector3(0.12f, 0.1f, 18f));
                    pier["rope"].Cylinder(new Vector3(1.25f, deck + 0.1f, 16.5f), Quaternion.Euler(0f, 0f, -70f), 1.4f, 0.025f, 0.025f, 6);
                    pier.Spawn("pier", transform, new Vector3(-4f, 0f, -24f), Quaternion.identity);
                    Props.Rowboat().Spawn("callum_boat", transform, new Vector3(-1.4f, -0.2f, -8.2f), Quaternion.Euler(0f, 8f, 0f));
                    _kids = new GameObject("Homecoming").transform;
                    _kids.SetParent(transform, false);
                    _kids.position = new Vector3(-4f, deck, -11.5f);
                    var vera = Act4Kit.Actor("karakter_vera_yasli", _kids, _kids.position + new Vector3(0f, 0f, -0.3f), 0f, StagePose.Kneel);
                    var elis = Act4Kit.Actor("karakter_elis", _kids, _kids.position + new Vector3(0f, 0f, 0.18f), 180f);
                    if (vera) _portrait = vera.transform;
                    if (vera != null) Act4Kit.ArmsAround(vera, _kids.position + new Vector3(0f, 0.85f, 0.12f), 0.2f);
                    if (elis != null) Act4Kit.ArmsAround(elis, _kids.position + new Vector3(0f, 0.95f, -0.22f), 0.16f);
                    Act4Kit.Actor("karakter_callum_dalgic", _kids, _kids.position + new Vector3(0.75f, 0f, 2.0f), 200f);
                    var stick = new PropMesh();
                    stick["wood_dark"].Cylinder(Vector3.zero, Quaternion.Euler(0f, 0f, 90f), 0.9f, 0.014f, 0.012f, 6);
                    stick.Spawn("stick", _kids, new Vector3(0.6f, 0.02f, -0.9f), Quaternion.Euler(0f, 30f, 0f));
                    var wall = new PropMesh();
                    wall["stone"].Box(new Vector3(0f, 0.9f, 0f), new Vector3(30f, 1.8f, 1.6f));
                    wall.Spawn("harbour_wall", transform, new Vector3(-4f, -0.2f, -25f), Quaternion.identity);
                    LightKit.Point("dawn_fill", transform, _kids.position + new Vector3(-1.5f, 1.6f, -2.5f), new Color(1f, 0.8f, 0.62f), 900f, 9f, false, false, 0.6f, 0.6f);
                    break;
                }
                case EndingId.Surface:
                {
                    // Sister: the salvage boat at dawn, Callum alone in it with the silent box; far out on the water,
                    // where the fog is thinning, a small girl stands and watches him go
                    var boat = Props.Rowboat().Spawn("boat", transform, new Vector3(0, -0.2f, 6f), Quaternion.Euler(0, 20, 0));
                    Props.MusicBox(10f, true).Spawn("box", boat.transform, new Vector3(0.05f, 0.39f, -0.5f), Quaternion.Euler(0, 170, 0));
                    Act4Kit.Actor("karakter_callum_dalgic", boat.transform, boat.transform.TransformPoint(new Vector3(0f, 0.2f, 0.6f)), 200f, StagePose.Sit);
                    _portrait = Act4Kit.Actor("karakter_elis", transform, new Vector3(-7f, -0.15f, 26f), 164f)?.transform;
                    break;
                }
                default:
                {
                    // Keeper: night, another coast. A girl who never grows up stands in the shallows with weed in her hair,
                    // and on the beach behind her a tent with a lamp inside, where a child is asleep
                    var tent = new PropMesh();
                    var c = tent["cloth_blue"];
                    c.Quad(new Vector3(-1.1f, 0, -1.2f), new Vector3(-1.1f, 0, 1.2f), new Vector3(0, 1.3f, 1.2f), new Vector3(0, 1.3f, -1.2f));
                    c.Quad(new Vector3(1.1f, 0, 1.2f), new Vector3(1.1f, 0, -1.2f), new Vector3(0, 1.3f, -1.2f), new Vector3(0, 1.3f, 1.2f));
                    c.Quad(new Vector3(-1.1f, 0, 1.2f), new Vector3(-1.1f, 0, -1.2f), new Vector3(0, 1.3f, -1.2f), new Vector3(0, 1.3f, 1.2f));
                    c.Quad(new Vector3(1.1f, 0, -1.2f), new Vector3(1.1f, 0, 1.2f), new Vector3(0, 1.3f, 1.2f), new Vector3(0, 1.3f, -1.2f));
                    tent.Spawn("tent", transform, new Vector3(3f, -0.05f, -22f), Quaternion.Euler(0, -25, 0));
                    LightKit.Point("tent_lamp", transform, new Vector3(3f, 0.45f, -22f), LightKit.Lantern, 160f, 5f, false, false, 1.2f, 0.1f);
                    var keeper = Act4Kit.Actor("karakter_elis", transform, new Vector3(1.5f, -0.22f, -16f), -42f, StagePose.Stand, StageMode.Still);
                    if (keeper) _portrait = keeper.transform;
                    if (keeper != null)
                    {
                        float h = CharacterStage.DefaultHeight("karakter_elis");
                        Act4Kit.Moss(keeper.transform, new Vector3(0f, h * 0.9f, 0f), h, 31);
                    }
                    LightKit.Point("keeper_glow", transform, new Vector3(1.5f, 0.8f, -15.6f), LightKit.Sea, 120f, 4f, false, false, 0.8f, 0.3f);
                    break;
                }
            }
        }

        IEnumerator Play()
        {
            var e = Ending;
            string key = "ending." + Endings.Key(e);
            Game.UI.InGame = false;
            Game.UI.Cinematic = true;
            Game.UI.RefreshMode();
            Cursor.visible = false;
            Game.Audio.SetAmbience(e == EndingId.Undertow ? "amb_menu" : "amb_shore", 3f);
            Game.Achievements.MarkEnding(e);
            Game.Achievements.Unlock("ending_" + Endings.Key(e));
            yield return Game.UI.Fade(0f, 3f);
            switch (e)
            {
                case EndingId.Answer: Game.Audio.PlayMusic("mus_ending_answer", 4f, 0.8f, false); break;
                case EndingId.Surface: Game.Audio.PlayMusic("mus_ending_surface", 4f, 0.7f, false); break;
                default: Game.Audio.PlayMusic("mus_ending_undertow", 4f, 0.8f, false); break;
            }
            // five lines, one camera move
            for (int i = 1; i <= 5; i++)
            {
                _line = i;
                _shotStart = Time.time;
                string line = key + "." + i;
                if (!Game.Loc.Has(line)) continue;
                var who = e == EndingId.Undertow && i >= 4 ? VoiceKind.Adrian : (e == EndingId.Surface && i >= 3 && i <= 4 ? VoiceKind.Ruth : (e == EndingId.Answer && i == 4 ? VoiceKind.Callum : VoiceKind.Whisper));
                if (e == EndingId.Surface && i == 3) Game.Audio.Play2D("sfx_answering_machine", Bus.Effects, 0.9f);
                // the recording in the chosen language, if there is one; a long line holds the shot until it has been said
                string clip = ActRuntime.VoiceClipId("vo_" + line.Replace(".", "_"));
                var rec = clip != null ? Game.Audio.Clip(clip) : null;
                float hold = rec != null ? Mathf.Max(6.2f, rec.length + 0.9f) : 6.2f;
                if (rec != null) Game.Audio.Play2D(clip, Bus.Voice, 1f);
                Game.UI.Subtitles.Say(who, Game.Loc[line], hold - 0.7f);
                yield return new WaitForSeconds(hold);
            }
            string memory = MemoryAlbum.LastSound(_s);
            if (memory != null) Game.Audio.Play2D(memory, Bus.Effects, .23f, .87f);
            // the title of the ending, quietly, then out
            var title = UIKit.Label(Game.UI.OverlayLayer, "EndingTitle", Game.Loc[key + ".title"], 64, FontRole.Title, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Anchor((RectTransform)title.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 100));
            var group = title.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < 6f; t += Time.deltaTime)
            {
                group.alpha = t < 1.5f ? t / 1.5f : (t > 4.5f ? (6f - t) / 1.5f : 1f);
                yield return null;
            }
            Destroy(title.gameObject);
            yield return Game.UI.Fade(1f, 2.5f);
            Game.UI.Cinematic = false;
            bool done = false;
            Game.UI.Push(new CreditsScreen(true, () => done = true));
            Game.UI.SetFade(0f);
            while (!done) yield return null;
            Game.Audio.StopMusic(2f);
            Game.Flow.ToMenu();
        }

        void Update()
        {
            // seconds since this ending began: Time.time counts from the start of the program, and after a
            // long session the slow camera drifts below would have carried it hundreds of metres away
            float t = Time.time - _t0;
            var e = Ending;
            if (_portrait && ((_line == 3 && e == EndingId.Answer) ||
                (_line == 5 && e == EndingId.Surface) || (_line >= 4 && e == EndingId.Undertow)))
            {
                float k = Mathf.SmoothStep(0, 1, (Time.time - _shotStart) / 6f);
                Vector3 face = _portrait.position + Vector3.up * (e == EndingId.Answer ? 1.01f : 1.17f);
                Vector3 axis = e == EndingId.Answer ? new Vector3(-0.8f, 0.1f, 0.62f) : _portrait.forward;
                float distance = _line == 5 && e == EndingId.Undertow ? 0.82f : 1.65f;
                _cam.position = face + axis * (distance - 0.27f*k);
                _cam.LookAt(face);
                return;
            }
            if (e == EndingId.Answer && _kids != null)
            {
                // from the sea end of the pier, a slow push in on the two of them holding on, Callum at the edge of the frame
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 40f));
                _cam.position = _kids.position + Vector3.Lerp(new Vector3(-3.4f, 1.35f, 4.2f), new Vector3(-1.7f, 1.05f, 2.1f), k);
                _cam.LookAt(_kids.position + new Vector3(0.2f, 0.7f, -0.1f));
            }
            else if (e == EndingId.Surface)
            {
                // the silent box first, then up past Callum to the fog, where she stands on the water and watches him go
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 8f) / 22f));
                _cam.position = new Vector3(0.4f + Mathf.Sin(t * 0.3f) * 0.05f, 1.1f + Mathf.Sin(t * 0.5f) * 0.03f + k * 0.3f, 4.6f - k * 1.2f);
                _cam.LookAt(Vector3.Lerp(new Vector3(0.1f, 0.2f, 5.6f), new Vector3(-7f, 0.6f, 26f), k));
            }
            else
            {
                _cam.position = new Vector3(-4f, 0.9f + Mathf.Sin(t * 0.4f) * 0.08f, -12f - t * 0.03f);
                _cam.LookAt(new Vector3(3f, 0.4f, -22f));
            }
        }
    }
}
