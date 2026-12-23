using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: The Keeper (Hester Merrow). The thing 1.0 never had: something that hunts you.
    ///
    /// Rhythm (tension, release, tension): after a quiet stretch she is suddenly *somewhere behind you*,
    /// always on ground you have just walked (so she can never spawn inside a wall or the sea).
    ///  - Stalk:  she walks your trail, whistling the music-box lullaby, wet steps on the boards.
    ///  - Hear:   sprinting is loud (14 m), walking 7 m, crouching 2.5 m. Metal and water carry further, a rug
    ///            or sand less. She goes to the sound. A gasp from a hiding place carries 7.5 m.
    ///  - See:    a lit lantern can be seen from 16 m; in the dark she sees 6 m - and only ahead of her
    ///            (a 140 degree cone; anything within 2.4 m she feels whichever way she faces).
    ///  - Chase:  she runs a little slower than your sprint (and wades slower too). Break line of sight,
    ///            kill the light, crouch and stay still, or hide: she loses you.
    ///  - Hide:   crouching + lantern out + not moving = invisible beyond 1.6 m. In a hiding place she did not
    ///            see you climb into, you are lost to her: she may come and listen; breathing within arm's
    ///            reach gives you away (hold your breath). A hiding place she saw you enter is searched:
    ///            she drags you out.
    ///  - Safe:   she never enters a lit safe zone (braziers, lamps). Light is protection.
    ///  - Caught: four ways (face to face, from behind, under the water, dragged out of hiding); the screen
    ///            tears to black, back to the last checkpoint.
    ///  - Scripted chases (HideSpotPlan): she bursts in on cue, music, doors slam, until you reach the safe room.
    /// Also here: Kopuş (sanity 0). Elis folds up, two cold hands close her eyes, back to the checkpoint.
    /// Never during cinematics, endings, menus, the first minutes of an act or while paused.
    /// </summary>
    public sealed class KeeperAI : MonoBehaviour
    {
        enum Mode { Dormant, Stalk, Investigate, Chase, Search, Leave }

        const float FirstDelay = 240f;            // calm first minutes of every act
        const float StalkSpeed = 1.45f;
        const float ChaseSpeed = 3.75f;           // player sprint is 4.3
        const float BigChaseSpeed = 3.9f;         // Act IV's long run: still slower than Elis
        const float WadeSlow = 0.74f;             // knee-deep water slows her as it slows you
        const float CatchDist = 1.05f;
        const float SeeLit = 16f, SeeDark = 6f, SeeHidden = 1.6f;
        const float FovCos = 0.34f;               // ~140 degree cone ahead of her
        const float CloseSense = 2.4f;            // this close she knows you are there whichever way she faces
        const float HearSprint = 14f, HearWalk = 7f, HearCrouch = 2.5f;
        const float LoseAfter = 6f;               // seconds without seeing you before the chase breaks
        const float HuntLength = 95f;             // longest a hunt lasts before she melts back into the fog
        const float SearchReach = 0.95f;          // she stands this close to a hiding place to listen

        static KeeperAI _inst;
        ActRuntime _act;
        float _actTime, _cooldown, _modeTime, _lostFor, _stepDistance, _whistleT, _breathT;
        float _pace;
        int _lastStep;
        Mode _mode = Mode.Dormant;
        GameObject _body;
        CharacterController _cc;
        Vector3 _goal, _lastKnown;
        bool _dying;
        AudioSource _whistle;
        AudioClip _whistleClip;
        readonly List<Vector3> _trail = new List<Vector3>(512);
        float _trailT;

        // hiding
        HideSpot _search;
        bool _searchKnows;
        float _searchT, _lingerT;
        bool _rattled;
        float _noiseT, _noiseR;
        Vector3 _noisePos;

        // scripted chase
        ChasePlan _plan;
        bool _scripted;
        float _chaseT, _quakeT;
        AudioSource _music, _pant;
        AudioClip _musicClip, _pantClip;

        public static bool Hunting => _inst != null && _inst._mode == Mode.Chase;
        /// <summary>A catch or a collapse is playing: it owns the player until the reload.</summary>
        public static bool Dying => _inst != null && _inst._dying;
        public static bool Present => _inst != null && _inst._body != null;
        public static bool ScriptedChase => _inst != null && _inst._scripted;
        public static Vector3? Position => _inst != null && _inst._body != null ? _inst._body.transform.position : (Vector3?)null;
        /// <summary>0 nobody near .. 1 she is right there (breathing, heartbeat, the hiding view).</summary>
        public static float Threat01 { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_inst != null) return;
            var go = new GameObject("KeeperAI");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<KeeperAI>();
        }

        void Update()
        {
            var act = Game.Act;
            if (act != _act) Reset(act);
            if (act == null || act.Player == null || act.World == null || _dying) { Threat01 = 0f; return; }
            // a rescue from the dark is moving Elis back to the last light: she waits, she never catches a fading child
            if (Game.Paused || act.Finishing || Game.UI.Cinematic || Game.Flow.Busy || act.Rescuing)
            {
                if (_music != null && Game.Paused) _music.mute = true;
                return;
            }
            if (_music != null) _music.mute = false;

            float dt = Time.deltaTime;
            _actTime += dt;
            _noiseT -= dt;
            Trail(act, dt);
            CollapseCheck(act);
            if (_dying) return;

            switch (_mode)
            {
                case Mode.Dormant:
                    _cooldown -= dt;
                    Threat01 = 0f;
                    // never while the Creature is frightening her: the two never share a scene
                    if (_actTime > FirstDelay && _cooldown <= 0f && !InSafe(act, act.Player.Feet) && HideSpot.Current == null && !JumpScare.Running) TrySpawn(act);
                    break;
                default:
                    Hunt(act, dt);
                    break;
            }
        }

        // ------------------------------------------------------------------ public hooks
        /// <summary>True when she has Elis in sight this very moment (or lost her less than half a second ago in a chase).</summary>
        public static bool SeesPlayerNow()
        {
            var k = _inst;
            if (k == null || k._body == null || k._act == null || k._act.Player == null) return false;
            if (k._mode == Mode.Leave || k._mode == Mode.Dormant) return false;
            var me = k._body.transform.position;
            float dist = Vector3.Distance(me, k._act.Player.Feet);
            if (k._mode == Mode.Chase && k._lostFor < 0.5f) return dist < SeeLit;
            return k.Sees(k._act, me, dist, true);
        }

        /// <summary>A loud sound (a gasp, something knocked over): she hears it within radius metres.</summary>
        public static void Noise(Vector3 pos, float radius)
        {
            if (_inst == null) return;
            _inst._noisePos = pos;
            _inst._noiseR = radius;
            _inst._noiseT = 0.5f;
        }

        public static void OnPlayerHid(HideSpot s)
        {
            var k = _inst;
            if (k == null || k._body == null) return;
            if (s.SeenEntering && (k._mode == Mode.Chase || k._mode == Mode.Investigate || k._mode == Mode.Stalk)) k.BeginSearch(s, true);
            else if (k._mode == Mode.Chase)
            {
                // she had you a moment ago and now you are gone: she goes to where she last saw you and listens
                k._mode = Mode.Investigate;
                k._modeTime = 0f;
                k._goal = k._lastKnown;
                k._lingerT = Random.Range(4.5f, 7.5f);
                if (k._scripted) k.EndScripted(false, true);
            }
        }

        public static void OnPlayerLeft(HideSpot s)
        {
            var k = _inst;
            if (k == null) return;
            if (k._search == s)
            {
                k._search = null;
                if (k._mode == Mode.Search) { k._mode = Mode.Investigate; k._modeTime = 0f; k._goal = s.Front; k._lingerT = 2f; }
            }
        }

        /// <summary>
        /// Starts a scripted chase: she appears at the plan's spot (or on the trail behind Elis) already running.
        /// Returns false when there is nowhere fair to put her yet (the caller tries again a moment later).
        /// </summary>
        public static bool BeginScriptedChase(ChasePlan plan)
        {
            var k = _inst;
            var act = Game.Act;
            if (k == null || act == null || act.Player == null || k._dying || plan == null) return false;
            if (HideSpot.Current != null || k._scripted || JumpScare.Running || act.Rescuing) return false;
            var p = act.Player;
            Vector3 at = Vector3.zero;
            bool found = false;
            if (plan.SpawnRoom != null)
            {
                var r = act.Act.Room(plan.SpawnRoom);
                if (r != null)
                {
                    float x = r.Rect.X + r.Rect.W * Mathf.Clamp01(plan.SpawnU), z = r.Rect.Z + r.Rect.D * Mathf.Clamp01(plan.SpawnV);
                    var c = new Vector3(x, r.FloorAt(x, z), z);
                    float d = Vector3.Distance(c, p.Feet);
                    if (d > 7f && d < 34f && HideSpotPlan.Walkable(act, c) && !InSafe(act, c)) { at = c; found = true; }
                }
            }
            if (!found)
            {
                for (int i = k._trail.Count - 1; i >= 0; i--)
                {
                    var t = k._trail[i];
                    float d = Vector3.Distance(t, p.Feet);
                    if (d < 9f) continue;
                    if (d > 17f) break;
                    if (InSafe(act, t)) continue;
                    at = t; found = true;
                    break;
                }
            }
            if (!found) return false;
            k.Despawn();
            k.Spawn(act, at);
            k._plan = plan;
            k._scripted = true;
            k._chaseT = 0f;
            k._quakeT = 3f;
            k.StartChase(act, true);
            return true;
        }

        // ------------------------------------------------------------------ setup
        void Reset(ActRuntime act)
        {
            StopAllCoroutines();
            EndScriptedAudio(0.3f);
            _scripted = false;
            _plan = null;
            Despawn();
            _act = act;
            _actTime = 0f;
            _cooldown = Random.Range(60f, 140f);
            _trail.Clear();
            _dying = false;
            _zeroFor = 0f;
            _mode = Mode.Dormant;
            Threat01 = 0f;
        }

        void Trail(ActRuntime act, float dt)
        {
            _trailT -= dt;
            if (_trailT > 0f) return;
            _trailT = 0.35f;
            var f = act.Player.Feet;
            if (!act.Player.Grounded) return;
            if (_trail.Count == 0 || (_trail[_trail.Count - 1] - f).sqrMagnitude > 0.5f * 0.5f)
            {
                _trail.Add(f);
                if (_trail.Count > 480) _trail.RemoveAt(0);
            }
        }

        void TrySpawn(ActRuntime act)
        {
            // a trail point 16..28 m back along your path, out of your view
            var p = act.Player;
            for (int i = _trail.Count - 1; i >= 0; i--)
            {
                var t = _trail[i];
                float d = Vector3.Distance(t, p.Feet);
                if (d < 16f) continue;
                if (d > 28f) break;
                var dir = (t - p.Feet).normalized;
                if (Vector3.Dot(p.Forward, dir) > 0.1f) continue;
                if (InSafe(act, t)) continue;
                Spawn(act, t);
                // a tell, so a fair player always knows: one drip of the lullaby, far behind
                Game.Audio.PlayAt("sfx_sting_low", t + Vector3.up * 1.6f, Bus.Effects, 0.45f, 0.9f, 2f, 30f);
                return;
            }
            _cooldown = 20f;   // nowhere good yet: try again soon
        }

        void Spawn(ActRuntime act, Vector3 at)
        {
            _body = new GameObject("Keeper");
            _body.layer = 2;   // Ignore Raycast: never blocks interaction or her own sight checks
            _body.transform.position = at + Vector3.up * 0.05f;
            var look = act.Player.Feet - at; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) _body.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            var spec = new FigureSpec { Height = 2.15f, Build = 0.82f, Female = true, LongHair = true, Clothes = FigureClothes.Nightgown, Pose = FigurePose.HeadBowed, HeadPitch = 14f };
            spec.All("silhouette");
            // the real model (Hester, veiled, seaweed) when it is there; the old silhouette otherwise
            var fig = ModelLib.Character("karakter_hester_keeper", _body.transform, 2.2f)
                      ?? HumanFigure.Build(spec).Spawn("figure", _body.transform, Vector3.zero, Quaternion.identity, true);
            foreach (var t in fig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            foreach (var c in fig.GetComponentsInChildren<Collider>(true)) Destroy(c);
            _body.AddComponent<CastMotion>().Walk = true;
            _cc = _body.AddComponent<CharacterController>();
            _cc.height = 2.1f;
            _cc.radius = 0.32f;
            _cc.center = new Vector3(0, 1.05f, 0);
            _cc.stepOffset = 0.4f;
            _cc.slopeLimit = 50f;
            // the furniture made solid in 2.0.0 and the low beams are the player's obstacles, not hers
            foreach (var c in SolidPass.Colliders) if (c != null) Physics.IgnoreCollision(_cc, c, true);
            // doors open for her (SwingDoor); she never snags on a leaf that is still swinging
            foreach (var d in FindObjectsByType<SwingDoor>(FindObjectsSortMode.None))
                foreach (var c in d.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(_cc, c, true);
            _mode = Mode.Stalk;
            _modeTime = 0f;
            _lostFor = 0f;
            _goal = act.Player.Feet;
            _lastKnown = _goal;
            _whistleT = 0f;
            _stepDistance = _pace = 0f;
            _breathT = 3f;
            _search = null;
            _lingerT = 0f;
        }

        void Despawn()
        {
            StopWhistle(1.2f);
            if (_body != null) Destroy(_body);
            _body = null;
            _cc = null;
            _search = null;
            _mode = Mode.Dormant;
            Threat01 = 0f;
        }

        // ------------------------------------------------------------------ hunting
        void Hunt(ActRuntime act, float dt)
        {
            if (_body == null)
            {
                if (_scripted) EndScripted(false, true);
                _mode = Mode.Dormant;
                return;
            }
            _modeTime += dt;
            var p = act.Player;
            var me = _body.transform.position;
            float dist = Vector3.Distance(me, p.Feet);
            Threat01 = _mode == Mode.Leave ? Mathf.Clamp01(1f - dist / 10f) * 0.5f : Mathf.Clamp01(1f - (dist - 1.5f) / 12.5f);

            var hide = HideSpot.Current;
            bool hidden = hide != null;
            bool sees = !hidden && Sees(act, me, dist, false);
            bool hears = !hidden && Hears(act, dist);
            bool breath = hidden && dist < HideSpot.BreathHeardRadius(act) + 0.6f;
            bool noise = _noiseT > 0f && Vector3.Distance(me, _noisePos) < _noiseR;
            bool safe = InSafe(act, p.Feet);
            if (sees) _lastKnown = p.Feet;

            // seeing her costs sanity (only when she is truly in view)
            if (dist < 15f && Visible(act, me)) act.Session.Sanity.Apply(-1.6f * dt);

            if (_scripted) ScriptedTick(act, dt, me, dist, sees);
            if (_body == null || _dying) return;

            switch (_mode)
            {
                case Mode.Stalk:
                case Mode.Investigate:
                    if (sees && !safe) { StartChase(act, false); break; }
                    if (hidden && (breath || noise)) { BeginSearch(hide, breath); break; }
                    if (noise) { _goal = _noisePos; _mode = Mode.Investigate; _lingerT = Random.Range(3f, 5f); }
                    else if (hears) { _goal = p.Feet; _mode = Mode.Investigate; }
                    else if (_mode == Mode.Stalk) _goal = hidden ? hide.Front : p.Feet;
                    // she walks your trail to where you went in, stops, and listens
                    if (hidden && _mode == Mode.Stalk && Vector3.Distance(me, hide.Front) < 1.3f) BeginSearch(hide, false);
                    if (_lingerT > 0f && Flat(me, _goal) < 1.1f)
                    {
                        _lingerT -= dt;
                        TurnSlowly(dt);
                        if (_lingerT <= 0f) Leave();
                    }
                    if (_modeTime > HuntLength || safe && dist < 10f) Leave();
                    break;
                case Mode.Chase:
                    if (sees) { _lostFor = 0f; _goal = p.Feet; }
                    else _lostFor += dt;
                    if (hidden)
                    {
                        if (hide.SeenEntering) BeginSearch(hide, true);
                        else OnPlayerHid(hide);
                        break;
                    }
                    if (_lostFor > LoseAfter || safe)
                    {
                        if (_scripted) EndScripted(safe, true);
                        Leave();
                        break;
                    }
                    // Let the first warning pass before contact can trigger a death.
                    if (_modeTime > .55f && dist < CatchDist && !safe && !hidden &&
                        !act.Player.InputLocked && !JumpScare.Running &&
                        Clear(me + Vector3.up * 1.35f, act.Player.EyePos)) { StartCoroutine(CaughtCo(act, false)); return; }
                    break;
                case Mode.Search:
                    SearchTick(act, dt, me, breath || noise);
                    if (_dying) return;
                    break;
                case Mode.Leave:
                    if (_modeTime > 5f) { Despawn(); _cooldown = Random.Range(150f, 260f); return; }
                    break;
            }

            Move(act, dt, me);
            Sounds(act, dt, me, dist);
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        void TurnSlowly(float dt)
        {
            if (_body == null) return;
            _body.transform.Rotate(0f, Mathf.Sin(_modeTime * 0.9f) * 50f * dt, 0f);
        }

        void BeginSearch(HideSpot s, bool knows)
        {
            if (s == null) return;
            if (_search == s && _mode == Mode.Search) { _searchKnows |= knows; return; }
            _search = s;
            _searchKnows = knows;
            _searchT = 0f;
            _rattled = false;
            _mode = Mode.Search;
            _modeTime = 0f;
            _goal = s.Front;
            StopWhistle(0.4f);
        }

        void SearchTick(ActRuntime act, float dt, Vector3 me, bool heard)
        {
            var s = _search;
            if (s == null || HideSpot.Current != s)
            {
                // she came out: if Elis is in view the chase is on again
                _search = null;
                _mode = Mode.Investigate;
                _modeTime = 0f;
                _lingerT = 2f;
                return;
            }
            _goal = s.Front;
            if (heard) _searchKnows = true;
            if (Flat(me, s.Front) > SearchReach)
            {
                if (_modeTime > 25f) Leave();
                return;
            }
            // at the hiding place: she stands, faces it, listens
            _searchT += dt;
            var face = s.transform.position - me; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) _body.transform.rotation = Quaternion.Slerp(_body.transform.rotation, Quaternion.LookRotation(face.normalized), dt * 4f);
            if (!_rattled && _searchT > 0.9f && (_searchKnows || Random.value < 0.5f))
            {
                _rattled = true;
                s.Rattle();
                act.Player.Shake(0.12f, 0.5f);
            }
            if (_searchKnows && _searchT > 1.8f) { StartCoroutine(CaughtCo(act, true)); return; }
            if (!_searchKnows && _searchT > 4.2f)
            {
                // nothing: she moves on, still whistling under her breath
                _search = null;
                Leave();
            }
        }

        void StartChase(ActRuntime act, bool scripted)
        {
            _mode = Mode.Chase;
            _modeTime = 0f;
            _lingerT = 0f;
            _lostFor = 0f;
            _search = null;
            _goal = act.Player.Feet;
            _lastKnown = _goal;
            StoryMoments.KeeperScare();   // her face, once per act
            act.Player.Shake(scripted ? 0.45f : 0.25f, scripted ? 0.8f : 0.5f);
            StopWhistle(0.2f);
            if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.keeper_chase"], 2.5f);
            if (scripted)
            {
                Game.Audio.Play2D("sfx_chase_sting", Bus.Music, 1f);
                _music = Game.Audio.Play2D("mus_chase", Bus.Music, 0.85f);
                if (_music != null) { _music.loop = true; _musicClip = _music.clip; }
                _pant = Game.Audio.Play2D("sfx_elis_pant", Bus.Effects, 0.35f);
                if (_pant != null) { _pant.loop = true; _pantClip = _pant.clip; }
                if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.chase_music"], 2.5f);
                // the doors around her slam one after another
                SwingDoor.SlamNear(_body.transform.position, 14f, 3);
            }
        }

        void ScriptedTick(ActRuntime act, float dt, Vector3 me, float dist, bool sees)
        {
            _chaseT += dt;
            // Elis's panting follows how hard she runs
            if (Own(_pant, _pantClip)) Game.Audio.SetVolume(_pant, act.Player.Sprinting ? 0.6f : 0.35f);
            // Act IV: the temple comes down around the run
            if (_plan != null && _plan.Big)
            {
                _quakeT -= dt;
                if (_quakeT <= 0f)
                {
                    _quakeT = Random.Range(5.5f, 8.5f);
                    act.Quake();
                }
            }
            // reached the safe room: she stops at its threshold
            var room = act.Room;
            if (_plan != null && _plan.SafeRoom != null && room != null && room.Id == _plan.SafeRoom)
            {
                EndScripted(true, true);
                Leave();
                return;
            }
            // never longer than the plan allows: she gives up when she has lost sight of you a while
            if (_plan != null && _chaseT > _plan.MaxSeconds && (!sees || _chaseT > _plan.MaxSeconds + 8f))
            {
                EndScripted(false, true);
                Leave();
            }
        }

        /// <summary>The chase is over (escaped, lost or given up): the flag keeps it from coming back.</summary>
        void EndScripted(bool escaped, bool survived)
        {
            if (!_scripted) return;
            _scripted = false;
            var act = _act;
            if (survived && act != null && _plan != null)
            {
                act.State.Set("chase:" + _plan.Id);
                act.Session.SyncToState();
            }
            EndScriptedAudio(escaped ? 2.5f : 3.5f);
            if (survived && act != null && act.Player != null)
            {
                Game.Audio.Play2D("sfx_elis_gasp", Bus.Effects, 0.55f, 1.05f);
                if (escaped && _body != null)
                {
                    // the door behind Elis slams; then the Keeper's fists on it, three times, and quiet
                    var door = SwingDoor.SlamBetween(act.Player.Feet, _body.transform.position, 7f);
                    StartCoroutine(Pound(door != null ? door.transform.position + Vector3.up * 1.2f : _body.transform.position + Vector3.up * 1.4f));
                }
            }
            ChaseDirector.Finished(_plan, survived);
            _plan = null;
        }

        void EndScriptedAudio(float fade)
        {
            if (Game.Audio == null) return;
            if (Own(_music, _musicClip)) Game.Audio.Stop(_music, fade);
            if (Own(_pant, _pantClip)) Game.Audio.Stop(_pant, fade * 0.6f);
            _music = null;
            _pant = null;
        }

        IEnumerator Pound(Vector3 at)
        {
            yield return new WaitForSeconds(0.7f);
            for (int i = 0; i < 3; i++)
            {
                Game.Audio.PlayAt("sfx_door_bang", at, Bus.Effects, 1f - i * 0.15f, Random.Range(0.9f, 1.0f), 2f, 25f);
                if (_act != null && _act.Player != null) _act.Player.Shake(0.12f, 0.25f);
                if (i == 0 && Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.door_bang"], 2.5f, at);
                yield return new WaitForSeconds(Random.Range(0.55f, 0.8f));
            }
        }

        /// <summary>The pooled source still plays our clip (pooled sources are reused for other sounds).</summary>
        static bool Own(AudioSource s, AudioClip c) => s != null && c != null && s.clip == c && s.isPlaying;

        void StopWhistle(float fade)
        {
            if (Own(_whistle, _whistleClip) && Game.Audio != null) Game.Audio.Stop(_whistle, fade);
            _whistle = null;
            _whistleClip = null;
        }

        void Leave()
        {
            if (_scripted) EndScripted(false, true);   // lost her, or gave up: the run is over all the same
            // she came close and went away again without finding the hiding child
            if (HideSpot.Current != null && _body != null && _act != null && _act.Player != null && _mode != Mode.Leave &&
                Vector3.Distance(_body.transform.position, _act.Player.Feet) < 4.5f)
                Game.Achievements?.NoteHidFromKeeper();
            _mode = Mode.Leave;
            _modeTime = 0f;
            _search = null;
            _lingerT = 0f;
            // walk away from the player, back into the fog
            if (_body != null && _act != null) _goal = _body.transform.position + (_body.transform.position - _act.Player.Feet).normalized * 12f;
        }

        void Move(ActRuntime act, float dt, Vector3 me)
        {
            if (_cc == null) return;
            float speed = _mode == Mode.Chase ? (_plan != null && _plan.Big ? BigChaseSpeed : ChaseSpeed) : StalkSpeed;
            if (_mode == Mode.Search) speed = _searchKnows ? 2.2f : StalkSpeed;
            speed *= Mathf.Lerp(1f, WadeSlow, Mathf.InverseLerp(.12f, .5f, act.WaterDepthAt(me)));
            Vector3 target = _goal;
            // no line to the goal: follow the player's own footsteps (always walkable)
            if (_mode != Mode.Leave && !Clear(me + Vector3.up * 1.2f, target + Vector3.up * 1.2f))
                target = NextTrailPoint(me);
            var dir = target - me;
            dir.y = 0f;
            float len = dir.magnitude;
            bool standing = (_mode == Mode.Search && _search != null && Flat(me, _search.Front) <= SearchReach) || (_lingerT > 0f && Flat(me, _goal) < 1.1f);
            if (len > 0.05f && !standing)
            {
                dir /= len;
                // Bleed speed into sharp turns. Never increase speed to close a gap.
                _body.transform.rotation = Quaternion.RotateTowards(_body.transform.rotation,
                    Quaternion.LookRotation(dir, Vector3.up), dt * (_mode == Mode.Chase ? 360f : 210f));
                float facing = Mathf.Clamp01(Vector3.Dot(_body.transform.forward, dir));
                _pace = Mathf.MoveTowards(_pace, speed * Mathf.Lerp(.2f,1f,facing), dt * 8f);
                _cc.Move(dir * Mathf.Min(_pace * dt, len) + Vector3.down * 4f * dt);
            }
            else
            {
                _pace = 0f;
                _cc.Move(Vector3.down * 4f * dt);
            }
            // never stand in a safe light
            if (InSafe(act, _body.transform.position) && _mode != Mode.Leave) Leave();
        }

        Vector3 NextTrailPoint(Vector3 me)
        {
            if (_trail.Count == 0) return _goal;
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < _trail.Count; i++)
            {
                float d = (_trail[i] - me).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            int next = Mathf.Min(_trail.Count - 1, best + 1);
            // skip ahead while the line stays clear
            while (next + 1 < _trail.Count && Clear(me + Vector3.up * 1.2f, _trail[next + 1] + Vector3.up * 1.2f) && (_trail[next + 1] - me).sqrMagnitude < 64f) next++;
            return _trail[next];
        }

        // ------------------------------------------------------------------ senses
        static bool Hidden(ActRuntime act) => HideSpot.Current != null || act.Player.Crouching && !act.Session.Lantern.Lit && act.Player.Speed < 0.5f;

        bool Sees(ActRuntime act, Vector3 me, float dist, bool strict)
        {
            if (HideSpot.Current != null && !strict) return false;
            float range = Hidden(act) && HideSpot.Current == null ? SeeHidden : (act.Session.Lantern.Lit ? SeeLit : SeeDark);
            if (dist > range) return false;
            // she sees ahead of her; up close she knows anyway
            if (dist > CloseSense && _body != null && _mode != Mode.Chase)
            {
                var to = act.Player.EyePos - (me + Vector3.up * 1.9f);
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f && Vector3.Dot(_body.transform.forward, to.normalized) < FovCos) return false;
            }
            return Clear(me + Vector3.up * 1.9f, act.Player.EyePos);
        }

        bool Hears(ActRuntime act, float dist)
        {
            var p = act.Player;
            if (!p.Grounded || p.Speed < 0.3f) return RadioRig.On && dist < 9f;
            float range = p.Sprinting ? HearSprint : (p.Crouching ? HearCrouch : HearWalk);
            // what she listens to is the floor: metal rings, water splashes, a rug and sand swallow the step
            var room = act.Room;
            if (p.Wading) range *= 1.4f;
            else if (room != null)
            {
                switch (room.Surface)
                {
                    case Surface.Metal: range *= 1.3f; break;
                    case Surface.Shallow: range *= 1.15f; break;
                    case Surface.Rug: range *= 0.7f; break;
                    case Surface.Sand: range *= 0.8f; break;
                }
            }
            if (RadioRig.On) range = Mathf.Max(range, 9f);   // the hiss gives you away
            return dist < range;
        }

        static bool Visible(ActRuntime act, Vector3 me)
        {
            var cam = act.Player.Cam;
            if (cam == null) return false;
            var v = cam.WorldToViewportPoint(me + Vector3.up * 1.3f);
            if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) return false;
            return Clear(act.Player.EyePos, me + Vector3.up * 1.5f);
        }

        static bool Clear(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            if (!Physics.Raycast(a, d / len, out var hit, len, PlayerRig.LosMask, QueryTriggerInteraction.Ignore))
                return true;
            // The player's capsule radius exceeds the former 20 cm end margin.
            // Accept hitting the actual target, never a thin wall in front of it.
            var p = Game.Act?.Player;
            return p != null && hit.collider == p.Body &&
                (b - p.Feet).sqrMagnitude < 2.56f;
        }

        static bool InSafe(ActRuntime act, Vector3 p)
        {
            foreach (var z in act.World.LightZones)
                if (z.Safe && z.IsActive && (z.Pos - p).sqrMagnitude < z.Radius * z.Radius) return true;
            return false;
        }

        // ------------------------------------------------------------------ sound
        void Sounds(ActRuntime act, float dt, Vector3 me, float dist)
        {
            // Distance actually covered, not desired speed. Pushing against a
            // closed passage and turning in place no longer play running sounds.
            Vector3 contact = _body.transform.position;
            float moved = Flat(contact, me);
            if (moved < 1f && _cc != null && _cc.isGrounded) _stepDistance += moved;
            float stride = CastMotion.StepLength(1.13f, _pace);
            if (_stepDistance >= stride)
            {
                _stepDistance %= stride;
                string surface = PlayerRig.FloorSound(act,contact,act.WaterDepthAt(contact));
                int n = Random.Range(1,5);
                if (n == _lastStep) n = n%4+1;
                _lastStep = n;
                float volume = _mode == Mode.Chase ? .9f : .55f;
                if (surface == "rug" || surface == "sand") volume *= .74f;
                Game.Audio.PlayAt("step_"+surface+"_"+n, contact + Vector3.up*.05f, Bus.Effects,
                    volume, Random.Range(.75f,.85f), 1.5f, 26f);
                if (_mode == Mode.Chase && dist < 7f)
                    act.Player.Shake(.05f * (1f - dist / 7f), .15f);
            }
            if (_mode == Mode.Stalk || _mode == Mode.Investigate)
            {
                // she whistles the music-box lullaby while she walks your path
                _whistleT -= dt;
                if (_whistleT <= 0f && !Own(_whistle, _whistleClip))
                {
                    _whistleT = Random.Range(14f, 22f);
                    _whistle = Game.Audio.PlayAt("mb_lullaby_mimic", me + Vector3.up * 1.7f, Bus.Effects, 0.42f, 0.86f, 2f, 32f);
                    _whistleClip = _whistle != null ? _whistle.clip : null;
                    if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.keeper_whistle"], 3f, me);
                }
                // only move the source while it still plays her tune (finished sources are reused for other sounds)
                if (Own(_whistle, _whistleClip)) _whistle.transform.position = me + Vector3.up * 1.7f;
                else { _whistle = null; _whistleClip = null; }
            }
            _breathT -= dt;
            if (_breathT <= 0f && dist < 9f)
            {
                _breathT = _mode == Mode.Search ? Random.Range(2f, 3.2f) : Random.Range(4f, 7f);
                Game.Audio.PlayAt("sfx_undertow_breath", me + Vector3.up * 1.8f, Bus.Effects, 0.7f, 0.7f, 1f, 12f);
                if (_mode == Mode.Search && Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.keeper_listens"], 2.5f, me);
            }
        }

        // ------------------------------------------------------------------ caught / collapse
        /// <summary>
        /// False once the act or the player a death sequence started with is gone (return to menu, act change, a load):
        /// the sequence then stops without touching them. The player it locked went with its act, so nothing stays locked.
        /// </summary>
        bool StillThere(ActRuntime act, PlayerRig p)
        {
            if (act != null && Game.Act == act && p != null && act.Session != null) return true;
            _dying = false;
            return false;
        }

        IEnumerator CaughtCo(ActRuntime act, bool dragged)
        {
            _dying = true;
            var p = act.Player;
            p.Lock();
            StopWhistle(0.1f);
            if (_scripted) EndScripted(false, false);
            EndScriptedAudio(0.4f);
            Game.Audio.Play2D("sfx_sting_low", Bus.Effects, 1f, 0.7f);
            var me = _body != null ? _body.transform.position : p.Feet - p.Forward;
            if (dragged && HideSpot.Current != null)
            {
                // the doors fly open, a cold hand, out onto the floor
                var spot = HideSpot.Current;
                spot.ThrowOpen();
                Game.Audio.Play2D("sfx_undertow_pull", Bus.Effects, 1f, 1.1f);
                p.Shake(1.2f, 0.8f);
                yield return new WaitForSeconds(0.25f);
                if (!StillThere(act, p)) yield break;
                spot.Release(act);
                if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.dragged_out"], 2.5f);
                yield return p.LookAt(me + Vector3.up * 1.95f, 0.22f, false);
                yield return new WaitForSeconds(0.35f);
            }
            else
            {
                var to = me - p.Feet; to.y = 0f;
                bool behind = to.sqrMagnitude > 0.01f && Vector3.Dot(p.Forward, to.normalized) < -0.35f;
                if (p.Wading)
                {
                    // under the water: pulled down, the light above going green and away
                    Game.Audio.Play2D("sfx_sea_enter", Bus.Effects, 0.9f, 0.85f);
                    p.Shake(0.8f, 1.2f);
                    yield return p.LookAt(p.EyePos + Vector3.up * 3f + p.Forward * 0.5f, 0.5f, false);
                    if (!StillThere(act, p)) yield break;
                    p.Sink(0.7f, 0.9f);
                    yield return new WaitForSeconds(0.5f);
                }
                else if (behind)
                {
                    // from behind: a hand on the shoulder, yanked round and down
                    Game.Audio.Play2D("sfx_undertow_pull", Bus.Effects, 1f, 0.9f);
                    p.Shake(1.4f, 0.7f);
                    yield return p.LookAt(me + Vector3.up * 1.6f, 0.18f, false);
                    if (!StillThere(act, p)) yield break;
                    if (_body != null) _body.transform.position = p.Feet + p.Forward * 0.65f;
                    p.Sink(0.35f, 0.35f);
                    yield return new WaitForSeconds(0.35f);
                }
                else
                {
                    // face to face: she turns you to her
                    p.Shake(1.1f, 0.9f);
                    yield return p.LookAt(me + Vector3.up * 1.95f, 0.35f, false);
                    if (!StillThere(act, p)) yield break;
                    if (_body != null) _body.transform.position = p.Feet + (p.Forward * 0.75f);   // she is right there
                    yield return new WaitForSeconds(0.45f);
                }
            }
            if (!StillThere(act, p)) yield break;
            Game.Audio.Play2D("sfx_undertow_breath", Bus.Effects, 1f, 0.6f);
            yield return Game.UI.Fade(1f, 0.25f);
            Despawn();
            HideSpot.ForceClear();
            if (!StillThere(act, p)) yield break;
            Game.Achievements?.NoteCaught();   // counted into the slot before the reload reads it back
            yield return new WaitForSeconds(0.9f);
            if (!StillThere(act, p)) yield break;
            act.Session.Sanity.Set(Mathf.Max(act.Session.Sanity.Value, 50f));
            p.Sink(0f, 0f);
            p.Unlock();
            _dying = false;
            Game.Flow.ReloadCheckpoint();
        }

        float _zeroFor, _warnT;
        void CollapseCheck(ActRuntime act)
        {
            if (act.Session.Sanity.Value > 0.5f) { _zeroFor = 0f; return; }
            // 8 seconds of warning at zero: heartbeat and whispers, time to find light or wind the music box
            _zeroFor += Time.deltaTime;
            _warnT -= Time.deltaTime;
            if (_warnT <= 0f)
            {
                _warnT = 1.1f;
                Game.Audio.Play2D("sfx_heartbeat", Bus.Effects, Mathf.Lerp(0.5f, 1f, _zeroFor / 8f), 1f + _zeroFor * 0.04f);
            }
            if (_zeroFor < 8f) return;
            _zeroFor = 0f;
            StartCoroutine(CollapseCo(act));
        }

        /// <summary>Kopuş: the mind gives out. Elis sinks down, two cold hands close her eyes.</summary>
        IEnumerator CollapseCo(ActRuntime act)
        {
            _dying = true;
            var p = act.Player;
            p.Lock();
            if (_scripted) EndScripted(false, false);
            EndScriptedAudio(0.5f);
            Despawn();
            if (HideSpot.Current != null) HideSpot.Current.Release(act);
            Game.Audio.Play2D("sfx_heartbeat", Bus.Effects, 1f, 0.8f);
            if (Game.Settings.SoundCaptions) Game.UI.Subtitles.Caption(Game.Loc["caption.collapse"], 3.5f);
            p.Shake(0.5f, 2.2f);
            p.Sink(0.55f, 1.8f);   // to her knees
            yield return p.LookAt(p.Feet + p.Forward * 0.6f, 1.6f, false);   // she looks down, folding up
            if (!StillThere(act, p)) yield break;
            Game.Audio.PlayAt("sfx_whisper_" + Random.Range(1, 4), p.EyePos - p.Forward * 0.3f, Bus.Effects, 0.9f, 0.85f, 0.3f, 4f);
            yield return Game.UI.Fade(1f, 1.4f);   // the hands close her eyes
            yield return new WaitForSeconds(1.2f);
            if (!StillThere(act, p)) yield break;
            act.Session.Sanity.Set(55f);
            p.Sink(0f, 0f);
            p.Unlock();
            _dying = false;
            Game.Flow.ReloadCheckpoint();
        }
    }
}
