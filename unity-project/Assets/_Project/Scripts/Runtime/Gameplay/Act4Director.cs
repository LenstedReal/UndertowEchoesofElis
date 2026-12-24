using System.Collections;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Act IV story moments (2.0): the masked diver catches Elis when she lifts the lens and turns out to be Callum, who
    /// then follows her; the mirror chain swings every mirror back; after the altar wakes, the last chase up the Tide
    /// Stair to the sea door; at the Threshold the Keeper (Hester) holds Callum until Elis chooses. Attached by
    /// Act4Dressing to the world root, so it lives and dies with the act. Works from a loaded checkpoint as well.
    /// </summary>
    public sealed class Act4Director : MonoBehaviour
    {
        World _w;
        GameObject _callum;      // the follower
        GameObject _hester, _held;
        bool _busy, _chaseTried;
        float _chaseRetry;

        static readonly ChasePlan TideChase = new ChasePlan
        {
            Id = "a4_tide", Act = 4, TriggerRoom = "a4_tide1", WhenFlag = "a4_altar", UnlessFlag = "a4_door",
            SpawnRoom = "a4_altar", SpawnU = 0.5f, SpawnV = 0.5f, SafeRoom = "a4_seadoor", MaxSeconds = 40f, Big = true, Delay = 1f,
        };

        public static Act4Director Attach(World w, GameState state)
        {
            var go = new GameObject("Act4Director");
            go.transform.SetParent(w.Root, false);
            var d = go.AddComponent<Act4Director>();
            d._w = w;
            w.On("a4_lens", rt => { if (!rt.State.Has("a4_caught")) d.StartCoroutine(d.Caught(rt)); });
            w.On("a4_mreset", rt => d.ResetMirrors(rt));
            w.On("a4_door", rt => d.StartCoroutine(d.AtThreshold(rt)));
            w.On("a4_end", rt => d.Chosen(rt));
            w.On("a4_hester", rt => d.ShrineLook(rt));
            // a loaded checkpoint: put the people back where the story left them
            if (state.Has("a4_door") && !state.Has("a4_end")) d.StageHold(false);
            else if (state.Has("a4_caught")) d._spawnFollowerOnStart = true;
            else if (state.Has("a4_lens")) d._catchOnStart = true;      // saved at the lens, before the diver came
            return d;
        }

        bool _spawnFollowerOnStart, _catchOnStart;

        // the runtime may not exist yet while the world is being built: the loaded-state work waits for it
        void LateStartup(ActRuntime rt)
        {
            if (_spawnFollowerOnStart) { _spawnFollowerOnStart = false; SpawnFollower(rt); }
            if (_catchOnStart) { _catchOnStart = false; StartCoroutine(Caught(rt)); }
        }

        // ------------------------------------------------------------------ the lens: Callum
        IEnumerator Caught(ActRuntime rt)
        {
            if (_busy || rt == null) yield break;
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            while (Game.UI.Cinematic || rt.Finishing) yield return null;
            rt.BeginMoment();
            var p = rt.Player;
            // behind her, between her and the way she came: the masked diver
            var back = -new Vector3(Mathf.Sin(p.Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(p.Yaw * Mathf.Deg2Rad));
            var spot = p.Feet + back * 1.5f;
            var room = _w.RoomAt(spot + Vector3.up * 0.3f) ?? _w.Act.Room("a4_gal");
            spot.y = room != null ? room.FloorAt(spot.x, spot.z) : p.Feet.y;
            float faceYaw = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg;
            Game.Audio.PlayAt("sfx_undertow_breath", spot + Vector3.up * 1.6f, Bus.Effects, 0.9f, 0.8f, 1f, 15f);
            Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 0.8f);
            var diver = Act4Kit.Actor("karakter_callum_maskeli", _w.Root, spot, faceYaw);
            p.Shake(0.35f, 0.6f);
            rt.World.Atmos.Flash(0.3f);
            yield return p.LookAt(spot + Vector3.up * 1.55f, 0.5f, false);
            Act4Kit.Reach(diver, "R", p.EyePos - Vector3.up * 0.3f);
            yield return new WaitForSeconds(Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_caught", spot + Vector3.up * 1.6f));
            // his helmet camera, held up to her: in the green picture there is weed on her face
            yield return CameraFlash();
            yield return new WaitForSeconds(Act4Kit.Say(VoiceKind.Adrian, "voice.a4_elis_who"));
            // the mask comes off
            Game.Audio.PlayAt("sfx_pickup", spot + Vector3.up * 1.6f, Bus.Effects, 0.7f);
            if (diver != null) Destroy(diver);
            var face = Act4Kit.Actor("karakter_callum_dalgic", _w.Root, spot, faceYaw);
            yield return p.LookAt(spot + Vector3.up * 1.68f, 0.65f, false);
            yield return new WaitForSeconds(0.4f);
            yield return Moments.Portrait(p, Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_name", spot + Vector3.up * 1.6f));
            yield return new WaitForSeconds(Act4Kit.Say(VoiceKind.Adrian, "voice.a4_elis_baby"));
            yield return new WaitForSeconds(Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_years", spot + Vector3.up * 1.6f));
            if (face != null) Destroy(face);
            rt.EndMoment();
            rt.RaiseFlag("a4_caught");
            SpawnFollower(rt, spot, faceYaw);
            _busy = false;
        }

        RectTransform _cameraOverlay;

        void OnDestroy()
        {
            if (_cameraOverlay != null) Destroy(_cameraOverlay.gameObject);
        }

        IEnumerator CameraFlash()
        {
            var layer = UIKit.Stretch(UIKit.Rect(Game.UI.OverlayLayer, "Act4Cam"));
            _cameraOverlay = layer;
            var fade = layer.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            layer.SetAsLastSibling();
            var tint = UIKit.Image(layer, "Green", new Color(0.1f, 0.9f, 0.25f, 0.3f));
            UIKit.Stretch((RectTransform)tint.transform);
            var rec = UIKit.Label(layer, "Rec", "● REC   14.10.2026", 30, FontRole.Ui, TextAnchor.UpperLeft, new Color(0.75f, 1f, 0.75f, 0.95f));
            UIKit.Anchor((RectTransform)rec.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -50), new Vector2(900, 50));
            Game.Audio.Play2D("sfx_radio_static", Bus.Effects, 0.3f);
            Act4Kit.Caption("caption.a4_moss", 3.5f);
            float hold = Mathf.Max(3.2f, Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_cam"));
            for (float e = 0f; e < hold; e += Time.deltaTime)
            {
                if (layer == null) yield break;
                fade.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(e, hold - e) / 0.22f);
                if (Game.Settings != null && Game.Settings.ReduceFlashes)
                {
                    rec.enabled = true;
                    yield return null;
                    continue;
                }
                tint.color = new Color(0.1f, 0.9f, 0.25f, 0.26f + 0.06f * Mathf.PerlinNoise(e * 18f, 0f));
                rec.enabled = (int)(e * 2f) % 2 == 0;
                yield return null;
            }
            Game.Audio.Play2D("sfx_radio_click", Bus.Effects, 0.6f);
            _cameraOverlay = null;
            Destroy(layer.gameObject);
        }

        void SpawnFollower(ActRuntime rt, Vector3? at = null, float yaw = 0f)
        {
            if (_callum != null || rt == null || rt.Player == null) return;
            if (rt.State.Has("a4_door")) return;
            var p = at ?? rt.Player.Feet - rt.Player.transform.forward * 2f;
            _callum = Act4Kit.Actor("karakter_callum_dalgic", _w.Root, p, yaw);
        }

        void Update()
        {
            var rt = Game.Act;
            if (rt == null || rt.Player == null || _w == null || rt.World != _w) return;
            LateStartup(rt);
            Follow(rt);
            TryTideChase(rt);
        }

        // Callum keeps a couple of metres behind her, on the floor of whatever room he is in
        void Follow(ActRuntime rt)
        {
            if (_callum == null) return;
            var p = rt.Player;
            var t = _callum.transform;
            var fwd = p.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            var want = p.Feet - fwd.normalized * 2.2f + p.transform.right * 0.6f;
            var d = want - t.position; d.y = 0f;
            float dist = d.magnitude;
            Vector3 next = t.position;
            if (dist > 14f) next = want;                                             // lost round a corner: he catches up out of sight
            else if (dist > 0.3f) next += d / dist * Mathf.Min(dist, Mathf.Lerp(1.2f, 4.4f, Mathf.InverseLerp(0.5f, 6f, dist)) * deltaTimeSafe());
            var room = _w.RoomAt(new Vector3(next.x, t.position.y + 0.3f, next.z)) ?? _w.RoomAt(new Vector3(next.x, p.Feet.y + 0.3f, next.z));
            if (room == null) return;
            next.y = room.FloorAt(next.x, next.z);
            Vector3 shoulder = Vector3.up * 0.94f;
            if (Physics.Linecast(t.position + shoulder, next + shoulder, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;
            t.position = next;
            var look = p.Feet - t.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4f);
        }

        static float deltaTimeSafe() => Mathf.Min(Time.deltaTime, 0.1f);

        // ------------------------------------------------------------------ the last chase: altar → Tide Stair → sea door
        // >>> FINAL CHASE: KeeperAI.BeginScriptedChase(TideChase) is triggered HERE, once the altar has woken (a4_altar)
        //     and Elis is on the Tide Stair (a4_tide1) or in the cistern (a4_tide2); it ends at the sea door (a4_seadoor).
        //     KeeperAI sets "chase:a4_tide" when she survives it; caught = reload from the a4_altar checkpoint, and it runs again.
        void TryTideChase(ActRuntime rt)
        {
            var s = rt.State;
            if (KeeperAI.ScriptedChase) { _chaseTried = true; return; }
            if (_chaseTried) { _chaseTried = false; _chaseRetry = Time.time + 8f; }   // the last one ended (caught or lost): a pause before another
            if (!s.Has("a4_altar") || s.Has("a4_door") || s.Has("chase:a4_tide")) return;
            if (rt.Room == null || (rt.Room.Id != "a4_tide1" && rt.Room.Id != "a4_tide2")) return;
            if (rt.Finishing || Game.UI.Cinematic || HideSpot.Current != null || rt.Player.InputLocked) return;
            if (Time.time < _chaseRetry) return;
            _chaseRetry = Time.time + 1.2f;
            if (!KeeperAI.BeginScriptedChase(TideChase)) return;
            _chaseTried = true;
            rt.Quake();
            Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_run");
            Act4Kit.Caption("caption.a4_collapse", 3f);
        }

        // ------------------------------------------------------------------ the mirror chain
        void ResetMirrors(ActRuntime rt)
        {
            if (rt.State.Has("a4_lens")) return;      // the beam is held by the lens now; the chain no longer moves them
            foreach (var it in _w.Act.Items)
            {
                if (it.Kind != ItemKind.Mirror) continue;
                rt.State.SetInt("mirror:" + it.Id, 0);
                if (_w.Items.TryGetValue(it.Id, out var ia) && ia != null) ia.Sync(rt.Session);
            }
            for (int k = 1; k <= 4; k++) rt.State.Clear("a4_m" + k);
            rt.State.Clear("a4_mreset");             // the chain can be pulled again
            rt.RaiseFlagEvent("turn:a4_m1");          // the beams go out
            Game.Audio.PlayAt("sfx_lever", rt.Player.Feet + Vector3.up, Bus.Effects, 0.9f);
            Game.Audio.PlayAt("sfx_mirror_turn", new Vector3(10f, 2f, 40f), Bus.Effects, 0.9f, 0.8f, 3f, 40f);
            Game.UI.Hud.Message(Game.Loc["msg.a4_mreset"], 4f);
        }

        // ------------------------------------------------------------------ Hester's alcove
        void ShrineLook(ActRuntime rt)
        {
            // one of the drowned children the Keeper kept: a girl in a lace nightgown standing by the stone bed,
            // gone when you blink (her own character, never Elis; a relief, so she stands and turns to the viewer)
            var c = new Vector3(Act4Content.ShrinePos.X - 0.9f, -0.8f, Act4Content.ShrinePos.Z + 1.6f);
            var girl = Act4Kit.Actor("karakter_kiz", _w.Root, c, -90f, StagePose.Stand, StageMode.Fleeting);
            if (girl != null) Destroy(girl, 2.5f);
        }

        // ------------------------------------------------------------------ the Threshold
        IEnumerator AtThreshold(ActRuntime rt)
        {
            if (_callum != null) { Destroy(_callum); _callum = null; }
            StageHold(true);
            yield return new WaitForSeconds(1.6f);
            while (Game.UI.Cinematic || rt.Finishing) yield return null;
            var hp = new Vector3(Act4Content.HesterHold.X, Act4Content.GateFloor + 1.5f, Act4Content.HesterHold.Z);
            yield return new WaitForSeconds(Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_held", hp));
            yield return new WaitForSeconds(Act4Kit.Say(VoiceKind.Mimic, "voice.a4_hester_rule", hp + Vector3.up * 0.4f));
            Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_go", hp);
        }

        void StageHold(bool announce)
        {
            if (_hester != null) return;
            var h = new Vector3(Act4Content.HesterHold.X, Act4Content.GateFloor, Act4Content.HesterHold.Z);
            // Callum in front, facing the gate; Hester behind him, her arms round his chest
            _held = Act4Kit.Actor("karakter_callum_dalgic", _w.Root, h + new Vector3(0.15f, 0f, -0.32f), 154f, StagePose.Stand, StageMode.Still, 0f, true);
            _hester = Act4Kit.Actor("karakter_hester_keeper", _w.Root, h, 154f, StagePose.Stand, StageMode.Still, 0f, true);
            if (_hester != null && _held != null) Act4Kit.ArmsAround(_hester, _held.transform.position + Vector3.up * 1.25f, 0.22f);
            if (_held != null && _hester != null) Act4Kit.Reach(_held, "L", _held.transform.position + _held.transform.forward * 0.8f + Vector3.up * 1.1f);
            if (announce) Game.Audio.PlayAt("sfx_undertow_breath", h + Vector3.up * 1.6f, Bus.Effects, 1f, 0.7f, 2f, 25f);
        }

        void Chosen(ActRuntime rt)
        {
            if (rt.State.Altar == AltarChoice.Echo)
            {
                // the box changes hands: she lets him go
                if (_hester != null) _hester.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
                if (_held != null) _held.transform.position += new Vector3(0.8f, 0f, -0.6f);
            }
            else if (rt.State.Altar == AltarChoice.Mimic && rt.Player != null)
            {
                // she runs for the light alone; behind her Callum shouts her name
                Act4Kit.Say(VoiceKind.Callum, "voice.a4_callum_elis");
            }
        }
    }
}
