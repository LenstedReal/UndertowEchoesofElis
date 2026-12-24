using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// First-person body: CharacterController movement, look, crouch, sprint, wading, head bob, FOV,
    /// footsteps, interaction focus, camera shake and cinematic look-at.
    /// </summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        public CharacterController Body;
        public Transform Head;
        public Transform Shaker;
        public Camera Cam;
        public HDAdditionalCameraData CamData;
        public AudioListener Listener;
        public LanternRig Lantern;
        public ActRuntime Rt;

        public const float StandHeight = Balance.PlayerHeight;
        public const float CrouchHeight = 0.95f;
        public const float StandEye = 1.2f;       // a child's eye line: the world is taller than you
        public const float CrouchEye = 0.78f;
        public const int LosMask = ~(1 << 2);

        float _yaw, _pitch;
        float _height = StandHeight, _eye = StandEye;
        float _beamHintCd;
        bool _crouch, _sprintLatched;
        Vector3 _vel;
        float _vy;
        float _stepAcc, _bobT, _bobAmp;
        bool _rightFoot;
        float _impact, _impactVelocity;
        // Gait phase and audio share the same distance accumulator. A change in
        // speed can shorten a step, but cannot create two contacts in one frame.
        float StepLength => (_crouch ? .45f : Sprinting ? .86f : .63f) * (Wading ? .88f : 1f);

        void ResetMotion()
        {
            _vel = Vector3.zero;
            _vy = Speed = _stepAcc = _bobAmp = _bobT = 0f;
            _impact = _impactVelocity = _jumpCooldown = _jumpBuffer = _groundGrace = 0f;
            _inJump = _rightFoot = Sprinting = _sprintLatched = false;
            _roll = _fovKick = _fovListen = _shakeAmp = _shakeUntil = 0f;
            if (Shaker != null) Shaker.localRotation = Quaternion.identity;
        }
        int _lastStep;
        float _jumpBuffer, _jumpCooldown, _groundGrace;
        bool _inJump;
        float _shakeAmp, _shakeUntil, _shakeSeed;
        float _fovKick, _fovListen;
        float _roll;
        int _lockCount;
        // 2.0: hiding (barrel, wardrobe, under a bunk ...): the body is parked, the look is held to the opening
        bool _hidden;
        float _hideEye = StandEye, _hideYaw0, _hideYawLimit = 180f, _hidePitchUp = -85f, _hidePitchDown = 85f;
        // a caught / collapsing child sinks: metres the eye drops, eased in over seconds
        float _sink, _sinkTarget, _sinkSpeed = 1f;
        Coroutine _look;
        int _lookGen;
        bool _lookLocked;

        public bool InputLocked => _lockCount > 0;
        public bool Sprinting { get; private set; }
        public bool Crouching => _crouch;
        public bool Wading { get; private set; }
        public bool Grounded => Body != null && Body.isGrounded;
        public float Speed { get; private set; }
        public Interactable Focus { get; private set; }
        public Vector3 Feet => transform.position;
        public Vector3 EyePos => Cam != null ? Cam.transform.position : transform.position + Vector3.up * _eye;
        public Vector3 Forward => Cam != null ? Cam.transform.forward : transform.forward;
        public float Yaw => _yaw;
        public float Pitch => _pitch;
        /// <summary>Inside a hiding place (HideSpot).</summary>
        public bool Hidden => _hidden;
        /// <summary>The hiding place in reach and in view (when no item is), or null.</summary>
        public HideSpot HideFocus { get; private set; }

        public static PlayerRig Create(ActRuntime rt, Vector3 feet, float yaw)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(rt.transform, false);
            go.transform.position = feet;
            var p = go.AddComponent<PlayerRig>();
            p.Rt = rt;
            p.Build(yaw);
            return p;
        }

        void Build(float yaw)
        {
            Body = gameObject.AddComponent<CharacterController>();
            Body.radius = Balance.PlayerRadius;
            Body.height = StandHeight;
            Body.center = new Vector3(0, StandHeight * 0.5f, 0);
            Body.stepOffset = Balance.StepHeight;
            Body.slopeLimit = 52f;
            Body.skinWidth = 0.03f;
            Body.minMoveDistance = 0f;

            Head = new GameObject("Head").transform;
            Head.SetParent(transform, false);
            Head.localPosition = new Vector3(0, StandEye, 0);
            Shaker = new GameObject("Shaker").transform;
            Shaker.SetParent(Head, false);
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(Shaker, false);
            camGo.tag = "MainCamera";
            Cam = camGo.AddComponent<Camera>();
            Cam.nearClipPlane = 0.04f;
            Cam.farClipPlane = 420f;
            CamData = camGo.AddComponent<HDAdditionalCameraData>();
            CamData.dithering = true;
            CamData.stopNaNs = true;
            // Default + Ignore Raycast: the interior volumes (ambient and fog per room) sit on layer 2
            // so they never block interaction rays; the default mask (layer 0 only) would skip them.
            CamData.volumeLayerMask = (1 << 0) | (1 << 2);
            Listener = camGo.AddComponent<AudioListener>();
            Game.Audio.BindListener(Listener);
            Lantern = LanternRig.Create(this);
            _yaw = yaw;
            _pitch = 0f;
            _shakeSeed = Random.value * 100f;
            ApplySettings();
            Game.Settings.Changed += ApplySettings;
            ApplyLook();
        }

        void OnDestroy()
        {
            if (Game.Settings != null) Game.Settings.Changed -= ApplySettings;
        }

        public void ApplySettings()
        {
            Gfx.ApplyCamera(Cam, CamData);
        }

        // ------------------------------------------------------------------ public controls
        public void Lock() => _lockCount++;
        public void Unlock() => _lockCount = Mathf.Max(0, _lockCount - 1);

        public void Teleport(Vector3 feet, float yaw, float pitch = 0f)
        {
            if (_hidden)
            {
                _hidden = false;
                HideSpot.ForceClear();
            }
            Body.enabled = false;
            transform.position = feet;
            Body.enabled = true;
            _yaw = yaw;
            _pitch = pitch;
            ResetMotion();
            ApplyLook();
        }

        public void Shake(float amount, float seconds)
        {
            float k = Game.Settings != null ? Game.Settings.CameraShake : 1f;
            if (k <= 0.001f) return;
            _shakeAmp = Mathf.Max(_shakeAmp, amount * k);
            _shakeUntil = Mathf.Max(_shakeUntil, Time.time + seconds);
            Game.Input.Rumble(0.25f * amount, 0.45f * amount, Mathf.Min(seconds, 0.6f));
        }

        /// <summary>Into a hiding place: the body is parked at feet, the eye drops to eye metres, the look stays within the opening.</summary>
        public void EnterHide(Vector3 feet, float yaw, float eye, float yawLimit, float pitchUp, float pitchDown)
        {
            _hidden = true;
            Body.enabled = false;
            transform.position = feet;
            _yaw = yaw;
            _hideYaw0 = yaw;
            _pitch = Mathf.Clamp(0f, pitchUp, pitchDown);
            _hideEye = eye;
            _eye = eye;
            _hideYawLimit = yawLimit;
            _hidePitchUp = pitchUp;
            _hidePitchDown = pitchDown;
            ResetMotion();
            Focus = null;
            HideFocus = null;
            ApplyLook();
        }

        /// <summary>Out of the hiding place, standing at feet (crouched if there is no room to stand).</summary>
        public void ExitHide(Vector3 feet, float yaw)
        {
            _hidden = false;
            transform.position = feet;
            _yaw = yaw;
            _pitch = 0f;
            ResetMotion();
            _height = CrouchHeight;
            Body.height = _height;
            Body.center = new Vector3(0, _height * 0.5f, 0);
            Body.enabled = true;
            _eye = CrouchEye;
            Head.localPosition = Vector3.up * _eye;
            _crouch = !CanStand() || _crouch;
            ApplyLook();
        }

        /// <summary>The eye drops by 'metres' over 'seconds' (caught, collapsing); 0 brings it back at once.</summary>
        public void Sink(float metres, float seconds)
        {
            _sinkTarget = Mathf.Max(0f, metres);
            if (seconds <= 0.001f) { _sink = _sinkTarget; _sinkSpeed = 100f; }
            else _sinkSpeed = Mathf.Max(0.05f, Mathf.Abs(_sinkTarget - _sink) / seconds);
        }

        /// <summary>Turns the view towards a point over 'seconds' (input is locked meanwhile when lockInput).</summary>
        public CustomYieldInstruction LookAt(Vector3 target, float seconds, bool lockInput = true)
        {
            if (_look != null)
            {
                // a newer look replaces the old one: release its input lock, and its waiter (below) moves on
                StopCoroutine(_look);
                _look = null;
                if (_lookLocked) { _lookLocked = false; Unlock(); }
            }
            int gen = ++_lookGen;
            _look = StartCoroutine(LookCo(target, seconds, lockInput));
            // Never yield on the Coroutine itself: a stopped coroutine would leave its waiter suspended forever.
            return new WaitWhile(() => _look != null && _lookGen == gen);
        }

        IEnumerator LookCo(Vector3 target, float seconds, bool lockInput)
        {
            if (lockInput) { Lock(); _lookLocked = true; }
            var dir = target - EyePos;
            float ty = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float tp = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
            float y0 = _yaw, p0 = _pitch;
            float dy = Mathf.DeltaAngle(y0, ty);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                _yaw = y0 + dy * k;
                _pitch = Mathf.Lerp(p0, tp, k);
                ApplyLook();
                yield return null;
            }
            _yaw = ty;
            _pitch = Mathf.Clamp(tp, -85f, 85f);
            ApplyLook();
            if (lockInput && _lookLocked) { _lookLocked = false; Unlock(); }
            _look = null;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (Rt == null || !Rt.Started || Game.Paused) return;
            float dt = Time.deltaTime;
            bool control = !InputLocked && Game.UI.ScreenCount == 0 && !Game.UI.Cinematic && !Game.Flow.Busy;
            if (control) LookInput(dt);
            Move(dt, control);
            UpdateFov(dt);
            Bob(dt);
            ShakeTick();
            ApplyLook();
            FindFocus();
        }

        void LookInput(float dt)
        {
            var s = Game.Settings;
            Vector2 d;
            var ctrl = Game.Input.Look.activeControl;
            bool stick = ctrl != null && ctrl.device is Gamepad;
            if (stick)
            {
                var v = Game.Input.Look.ReadValue<Vector2>();
                // response curve: fine aim near the centre, fast turns at full tilt
                float m = v.magnitude;
                if (m < 0.12f) v = Vector2.zero;
                else v = v / m * Mathf.Pow((m - 0.12f) / 0.88f, 1.6f);
                d = v * (165f * s.PadSensitivity * dt);
                d.y *= 0.75f;
            }
            else
            {
                var m = Mouse.current;
                d = m != null ? m.delta.ReadValue() * (0.075f * s.MouseSensitivity) : Vector2.zero;
            }
            if (Lantern != null && Rt.Listening) d *= 0.65f;
            if (_hidden) d *= 0.7f;   // small, careful movements in the dark
            _yaw += d.x;
            _pitch += s.InvertY ? d.y : -d.y;
            _pitch = Mathf.Clamp(_pitch, -85f, 85f);
            if (_hidden)
            {
                float off = Mathf.Clamp(Mathf.DeltaAngle(_hideYaw0, _yaw), -_hideYawLimit, _hideYawLimit);
                _yaw = _hideYaw0 + off;
                _pitch = Mathf.Clamp(_pitch, _hidePitchUp, _hidePitchDown);
            }
        }

        void Move(float dt, bool control)
        {
            var s = Game.Settings;
            if (_hidden)
            {
                Speed = 0f;
                Sprinting = false;
                Wading = false;
                _vel = Vector3.zero;
                _eye = Mathf.MoveTowards(_eye, _hideEye, dt * 3f);
                _roll = Mathf.Lerp(_roll, 0f, dt * 4f);
                return;
            }
            Vector2 mv = control ? Vector2.ClampMagnitude(Game.Input.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            // crouch
            if (control)
            {
                if (s.ToggleCrouch) { if (Game.Input.Crouch.WasPressedThisFrame()) _crouch = !_crouch; }
                else _crouch = Game.Input.Crouch.IsPressed();
            }
            if (!_crouch && _height < StandHeight - 0.01f && !CanStand()) _crouch = true;
            float targetH = _crouch ? CrouchHeight : StandHeight;
            float newH = Mathf.MoveTowards(_height, targetH, dt * 3.2f);
            if (!Mathf.Approximately(newH, _height))
            {
                _height = newH;
                Body.height = _height;
                Body.center = new Vector3(0, _height * 0.5f, 0);
            }
            _eye = Mathf.Lerp(CrouchEye, StandEye, Mathf.InverseLerp(CrouchHeight, StandHeight, _height));
            // sprint
            bool sprintHeld = control && Game.Input.Sprint.IsPressed();
            if (s.ToggleSprint)
            {
                if (control && Game.Input.Sprint.WasPressedThisFrame()) _sprintLatched = !_sprintLatched;
                if (mv.sqrMagnitude < 0.04f) _sprintLatched = false;
                sprintHeld = _sprintLatched;
            }
            Sprinting = sprintHeld && !_crouch && mv.y > 0.35f;
            // water
            float depth = Rt.WaterDepthAt(transform.position);
            Wading = depth > 0.12f;
            float speed = _crouch ? Balance.CrouchSpeed : (Sprinting ? Balance.SprintSpeed : Balance.WalkSpeed);
            if (mv.y < -0.1f) speed *= 0.8f;
            if (Wading) speed *= Mathf.Lerp(1f, Balance.WadeFactor, Mathf.InverseLerp(0.12f, 0.5f, depth));
            if (Rt.Listening) speed *= 0.6f;
            var fwd = Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, _yaw, 0) * Vector3.right;
            var target = (fwd * mv.y + right * mv.x) * speed;
            float accel = target.sqrMagnitude > _vel.sqrMagnitude ? 12f : 17f;
            if (Vector3.Dot(_vel,target) < 0f) accel = 22f;
            if (Wading) accel *= .8f;
            // Space / RT is shared with holding breath, which runs only inside a hiding place.
            bool grounded = Body.isGrounded;
            _jumpCooldown -= dt;
            _groundGrace = grounded && !_inJump ? .085f : _groundGrace - dt;
            _jumpBuffer = control && Game.Input.HoldBreath.WasPressedThisFrame() ? .11f : _jumpBuffer - dt;
            bool jump = control && !_crouch && !Wading && !Rt.Listening && _jumpBuffer > 0f &&
                _groundGrace > 0f && _jumpCooldown <= 0f && !_inJump &&
                !Physics.SphereCast(transform.position + Vector3.up * (_height - Body.radius),
                    Body.radius * .95f, Vector3.up, out _, .2f, LosMask, QueryTriggerInteraction.Ignore);
            if(jump)
            {
                _vy = 3.05f;
                _impactVelocity = .38f;
                _jumpCooldown = .65f;
                _jumpBuffer = _groundGrace = 0f;
                _inJump = true;
                _stepAcc = 0f;
            }
            // Trapezoid integration preserves jump height when the frame rate drops.
            bool falling = !grounded || _inJump;
            float before = _vy;
            _vy = falling ? Mathf.Max(before - (_inJump ? 11.8f : 19.6f) * dt, -30f) : -2f;
            float verticalSpeed = falling ? (before + _vy) * .5f : _vy;
            _vel = Vector3.MoveTowards(_vel, target, accel * dt * (grounded ? 1f : .24f));
            var flags = Body.Move((_vel + Vector3.up * verticalSpeed) * dt);
            if ((flags & CollisionFlags.Above) != 0 && _vy > 0f) _vy = 0f;
            if ((flags & CollisionFlags.Below) != 0 && _vy <= 0f)
            {
                if (_inJump || (!grounded && _vy < -4.1f))
                {
                    float impactDepth = Rt.WaterDepthAt(transform.position);
                    _impactVelocity = -Mathf.Clamp(-_vy * .42f, .7f, 2.6f);
                    Footstep(impactDepth, true);
                    KeeperAI.Noise(transform.position, impactDepth > .08f ? 11f : 7f);
                    Shake(Mathf.Clamp(-_vy*.012f,.025f,.10f),.15f);
                    _stepAcc=0f;
                }
                _inJump=false;
                _vy=-2f;
            }
            var hv = Body.velocity; hv.y = 0f;
            Speed = hv.magnitude;
            if ((flags & CollisionFlags.Sides) != 0 && Speed < _vel.magnitude * 0.5f) _vel = Vector3.Lerp(_vel, hv, 0.5f);
            // fell off the world somehow: back to the last safe point
            if (transform.position.y < Rt.KillY) Rt.Rescue("fell");
            // a low beam ahead and she is standing: say once in a while that the way is under it
            _beamHintCd -= dt;
            if (!_crouch && _beamHintCd <= 0f && SolidPass.Beams.Count > 0 && SolidPass.NearestBeam(transform.position) < 0.9f)
            {
                _beamHintCd = 25f;
                Game.UI.Hud.Message(Game.Input.Tag(Game.Input.Crouch) + "  " + Game.Loc["msg.crouch_under"], 3.5f);
            }
            // footsteps
            if (Body.isGrounded && Speed > 0.4f)
            {
                float stride = StepLength;
                _stepAcc += Speed * dt;
                if (_stepAcc >= stride)
                {
                    _stepAcc %= stride;
                    Footstep(Rt.WaterDepthAt(transform.position));
                }
            }
            else _stepAcc = Mathf.Min(_stepAcc, 0.3f);
            // roll a little into strafes
            _roll = Mathf.Lerp(_roll, -mv.x * 1.1f * s.HeadBob, dt * 4f);
        }

        bool CanStand()
        {
            var bottom = transform.position + Vector3.up * (Body.radius + 0.05f);
            float dist = StandHeight - Body.radius * 2f - 0.05f;
            return !Physics.SphereCast(bottom, Body.radius * 0.95f, Vector3.up, out _, dist, LosMask, QueryTriggerInteraction.Ignore);
        }

        public static string FloorSound(ActRuntime rt, Vector3 feet, float depth)
        {
            var room = rt.World.RoomAt(feet);
            string surf = "wood";
            if (depth > 0.08f) surf = "water";
            else if (room != null)
            {
                switch (room.Surface)
                {
                    case Surface.WetWood: surf = "wetwood"; break;
                    case Surface.Stone: surf = "stone"; break;
                    case Surface.Sand: surf = "sand"; break;
                    case Surface.Shallow: surf = "stone"; break;   // drained streets: wet stone
                    case Surface.Metal: surf = "metal"; break;
                    case Surface.Rug: surf = "rug"; break;
                    default: surf = "wood"; break;
                }
            }
            if(depth <= .08f && (room?.Id=="a3_garden" || room?.Kind==RoomKind.Cove)) return "sand";
            return surf;
        }

        void Footstep(float depth, bool landing=false)
        {
            string surf = FloorSound(Rt,transform.position,depth);
            int n = Random.Range(1, 5);
            if(n==_lastStep) n=n%4+1;
            _lastStep=n;
            float vol = _crouch ? 0.35f : (Sprinting ? 0.95f : 0.65f);
            // 2.0: Elis lost her right boot on the Vera: one step a rubber boot, the next a bare foot (softer, lighter)
            bool lostBoot = MemoryAlbum.BareRightFoot(Rt.State);
            _rightFoot = !_rightFoot;
            bool bare = _rightFoot && lostBoot && !landing;
            if (bare && surf != "water") vol *= .55f;
            float pitch = (bare ? 1.14f : .97f) * Random.Range(.95f, 1.05f);
            var contact = transform.position + Vector3.up*.05f + transform.right * (_rightFoot ? .075f : -.075f);
            if(landing) { pitch*=.88f; vol=Mathf.Min(1f,vol*1.38f); }
            Game.Audio.PlayAt("step_" + surf + "_" + n, contact, Bus.Effects, vol, pitch, 1f, 18f);
            var room=Rt.World.RoomAt(contact);
            if(surf=="sand" && (room?.Id=="a3_garden" || room?.Kind==RoomKind.Cove))
                Game.Audio.PlayAt("step_water_"+(n%4+1),contact,Bus.Effects,vol*.32f,pitch*.78f,1f,10f);
            if((surf=="wood" || surf=="wetwood") && (landing || Random.value<.12f))
                Game.Audio.PlayAt("sfx_hull_creak_"+Random.Range(1,4),contact,Bus.Effects,vol*.22f,pitch,1f,12f);
            Rt.World.TraceStep(contact, transform.forward, _rightFoot, bare, landing, depth, surf);
            Rt.OnFootstep(Sprinting || landing);
        }

        public float PortraitWeight;

        void UpdateFov(float dt)
        {
            float listen = Rt.Listening ? -7f : 0f;
            _fovListen = Mathf.Lerp(_fovListen, listen, dt * 3f);
            _fovKick = Mathf.Lerp(_fovKick, Sprinting ? 3.5f : 0f, dt * 2.5f);
            float h = Mathf.Clamp(Game.Settings.Fov, 60f, 120f) + _fovKick + _fovListen;
            float aspect = Cam.pixelHeight > 0 ? Cam.pixelWidth / (float)Cam.pixelHeight : 16f / 9f;
            float v = 2f * Mathf.Atan(Mathf.Tan(h * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
            Cam.fieldOfView = Mathf.Lerp(Mathf.Clamp(v, 30f, 110f), 33f, PortraitWeight);
        }

        /// <summary>Vertical FOV for a horizontal FOV at the current aspect (used by photo mode too).</summary>
        public float VerticalFov(float horizontal)
        {
            float aspect = Cam.pixelHeight > 0 ? Cam.pixelWidth / (float)Cam.pixelHeight : 16f / 9f;
            return 2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
        }

        void Bob(float dt)
        {
            float k = Game.Settings.HeadBob;
            bool moving = Body.isGrounded && Speed > 0.3f;
            float target = moving ? Mathf.Clamp01(Speed / Balance.SprintSpeed) : 0f;
            _bobAmp = Mathf.Lerp(_bobAmp, target, dt * 6f);
            if (moving) _bobT = Mathf.PI * ((_rightFoot ? 1f : 0f) + _stepAcc / StepLength);
            // Closed-form critically damped suspension. Never feed visual impulses
            // into the controller or its collision / checkpoint coordinates.
            float c = _impactVelocity + 15f * _impact;
            float decay = Mathf.Exp(-15f*dt);
            _impact = (_impact + c*dt) * decay;
            _impactVelocity = (_impactVelocity - 15f*c*dt) * decay;
            float y = (-Mathf.Cos(2f*_bobT) * .017f * _bobAmp + _impact) * k;
            float x = Mathf.Cos(_bobT) * .021f * _bobAmp * k;
            // breathing when still (hiding: as hard as she breathes, and still while she holds it)
            float breathe = Mathf.Sin(Time.time * 1.3f) * 0.006f * (1f - _bobAmp);
            if (_hidden) breathe = HideSpot.Holding ? 0f : Mathf.Sin(Time.time * Mathf.Lerp(3.7f, 11.4f, HideSpot.Panting)) * Mathf.Lerp(0.005f, 0.013f, HideSpot.Panting);
            _sink = Mathf.MoveTowards(_sink, _sinkTarget, dt * _sinkSpeed);
            Head.localPosition = new Vector3(x, Mathf.Max(0.15f, _eye + y + breathe - _sink), 0f);
        }

        void ShakeTick()
        {
            float amp = 0f;
            if (Time.time < _shakeUntil) amp = _shakeAmp * Mathf.Clamp01((_shakeUntil - Time.time) * 2f);
            else _shakeAmp = 0f;
            // sanity tremor is folded in by the runtime
            amp += Rt.Tremor * (Game.Settings.CameraShake);
            if (amp <= 0.0001f)
            {
                Shaker.localRotation = Quaternion.identity;
                return;
            }
            float t = Time.time * 18f;
            Shaker.localRotation = Quaternion.Euler(
                (Mathf.PerlinNoise(t, _shakeSeed) - 0.5f) * 3.2f * amp,
                (Mathf.PerlinNoise(_shakeSeed, t) - 0.5f) * 3.2f * amp,
                (Mathf.PerlinNoise(t * 0.7f, _shakeSeed + 3f) - 0.5f) * 2f * amp);
        }

        void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            if (Head != null) Head.localRotation = Quaternion.Euler(_pitch, 0, _roll);
        }

        // ------------------------------------------------------------------ interaction focus
        void FindFocus()
        {
            Interactable best = null;
            if (!InputLocked && Game.UI.ScreenCount == 0 && !Game.UI.Cinematic)
            {
                var eye = EyePos;
                var fwd = Forward;
                float bestScore = 0f;
                // direct hit on an item's trigger wins
                if (Physics.Raycast(eye, fwd, out var hit, Balance.InteractRange + 0.2f, LosMask, QueryTriggerInteraction.Collide))
                {
                    var ia = hit.collider.GetComponentInParent<Interactable>();
                    if (ia != null && Usable(ia)) { best = ia; bestScore = 2f; }
                }
                if (best == null)
                {
                    foreach (var kv in Rt.World.Items)
                    {
                        var ia = kv.Value;
                        if (ia == null || !Usable(ia)) continue;
                        var to = ia.Point - eye;
                        float d = to.magnitude;
                        if (d > Balance.InteractRange || d < 0.01f) continue;
                        float ang = Vector3.Angle(fwd, to);
                        float maxAng = Mathf.Lerp(24f, 10f, d / Balance.InteractRange);
                        if (ang > maxAng) continue;
                        if (Physics.Raycast(eye, to / d, out var h2, Mathf.Max(0f, d - 0.3f), LosMask, QueryTriggerInteraction.Ignore) && !h2.collider.transform.IsChildOf(ia.transform)) continue;
                        float score = (1f - ang / maxAng) * 0.7f + (1f - d / Balance.InteractRange) * 0.3f;
                        // Stabilise adjacent bells and clock hands within the existing line-of-sight cone.
                        if (ia == Focus) score += .065f;
                        if (score > bestScore) { bestScore = score; best = ia; }
                    }
                }
            }
            Focus = best;
            var hud = Game.UI.Hud;
            var inp = Game.Input;
            bool free = !InputLocked && Game.UI.ScreenCount == 0 && !Game.UI.Cinematic;
            HideFocus = best == null && !_hidden && free && HideSpot.Current == null ? HideSpot.FindFocus(EyePos, Forward, Balance.InteractRange) : null;
            if (_hidden)
            {
                Focus = null;
                hud.LookingAtInteractable = false;
                hud.PromptText = free ? inp.Tag(inp.Interact) + "  " + Game.Loc["ui.hide.leave"] + "      " + inp.Tag(inp.HoldBreath) + "  " + Game.Loc["ui.hide.hold"] : null;
                hud.PromptDimmed = false;
                return;
            }
            if (HideFocus != null)
            {
                hud.LookingAtInteractable = true;
                hud.PromptText = inp.Tag(inp.Interact) + "  " + Game.Loc[HideFocus.PromptKey];
                hud.PromptDimmed = false;
                return;
            }
            hud.LookingAtInteractable = best != null;
            hud.PromptText = best != null ? inp.Tag(inp.Interact) + "  " + best.Prompt : null;
            hud.PromptDimmed = best != null && best.Item.Need != null && !Rt.Session.NeedsMet(best.Item);
        }

        bool Usable(Interactable ia)
        {
            if (ia.Gone || ia.Sliding || !ia.gameObject.activeInHierarchy) return false;
            var it = ia.Item;
            if (!Rt.Session.IsInteractable(it)) return false;
            var room = Rt.Act.Room(it.Room);
            if (room != null && !Rt.Session.RoomOpen(room)) return false;
            return true;
        }
    }
}
