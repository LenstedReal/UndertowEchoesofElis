using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0: a real door leaf in every plain doorway (1.0 had only empty frames). The leaf swings away from
    /// the player when they walk up to it, creaks, and drifts shut a while after they have gone through.
    /// It never traps anyone: while the player stands in the doorway the leaf stays open and its collider is off.
    /// Locked doors are still the logic's blockers (Blockers.cs); no leaf is built where a blocker stands.
    /// </summary>
    public sealed class SwingDoor : MonoBehaviour
    {
        const float OpenAngle = 100f;
        const float OpenTime = 0.55f;
        const float CloseTime = 2.2f;
        const float Reach = 1.7f;         // metres from the doorway centre that open it (1.35 left a door shut when a crate stood near)
        const float StayOpen = 4.5f;      // seconds after the player left before it starts to close

        Transform _hinge;
        Collider _solid;
        Vector3 _center;
        Vector3 _across;                  // unit normal of the doorway
        float _angle;                     // current, signed
        float _target;
        float _away;                      // time since the player was near
        bool _wasOpen;

        public static void Build(Transform parent, Vector3 center, Vector3 along, Vector3 across, float width, float height, string chunkMat)
        {
            var go = new GameObject("SwingDoor");
            go.transform.SetParent(parent, false);
            // same space as the rest of the level geometry (local to the kit root)
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.LookRotation(across, Vector3.up);
            var door = go.AddComponent<SwingDoor>();

            float leafW = Mathf.Max(0.5f, width - 0.14f);
            float leafH = Mathf.Max(1.6f, height - 0.1f);
            var hinge = new GameObject("hinge").transform;
            hinge.SetParent(go.transform, false);
            hinge.localPosition = new Vector3(-leafW * 0.5f, 0f, 0f);
            door._hinge = hinge;

            var pm = new PropMesh();
            pm["wood_dark"].Box(new Vector3(leafW * 0.5f, leafH * 0.5f + 0.02f, 0f), new Vector3(leafW, leafH, 0.05f), Quaternion.identity);
            // planks and braces read at a glance as a ship's door
            for (int i = 0; i < 3; i++)
                pm["wood_dark"].Box(new Vector3(leafW * 0.5f, 0.35f + i * (leafH - 0.7f) * 0.5f, 0.032f), new Vector3(leafW - 0.08f, 0.09f, 0.02f), Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
                pm["iron"].Box(new Vector3(0.12f, leafH * 0.5f + s * leafH * 0.32f, 0.03f), new Vector3(0.22f, 0.05f, 0.012f), Quaternion.identity);
            pm["iron"].Cylinder(new Vector3(leafW - 0.12f, 1.0f, 0.05f), Quaternion.Euler(90, 0, 0), 0.04f, 0.03f, 0.03f, 8);
            pm["iron"].Cylinder(new Vector3(leafW - 0.12f, 1.0f, -0.05f), Quaternion.Euler(-90, 0, 0), 0.04f, 0.03f, 0.03f, 8);
            pm.Spawn("leaf", hinge, Vector3.zero, Quaternion.identity);

            var col = new GameObject("solid");
            col.transform.SetParent(hinge, false);
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(leafW * 0.5f, leafH * 0.5f, 0f);
            bc.size = new Vector3(leafW, leafH, 0.08f);
            door._solid = bc;
        }

        void Start()
        {
            _center = transform.position;
            _across = transform.forward;
        }

        void Update()
        {
            var act = Game.Act;
            if (act == null || act.Player == null || _hinge == null) return;
            var p = act.Player.transform.position;
            var d = p - _center;
            d.y = 0f;
            float dist = d.magnitude;
            bool near = dist < Reach && Mathf.Abs(p.y - _center.y) < 2.2f;
            if (near)
            {
                _away = 0f;
                if (Mathf.Abs(_target) < 1f)
                {
                    // swing away from the side the player is coming from
                    // Positive yaw rotates the leaf (+X) toward local -Z.
                    float side = Vector3.Dot(d, _across) >= 0f ? 1f : -1f;
                    _target = OpenAngle * side;
                }
            }
            else
            {
                _away += Time.deltaTime;
                if (_away > StayOpen) _target = 0f;
            }

            if (_slamming && _slamStarted && !near) return;
            float speed = (Mathf.Abs(_target) > Mathf.Abs(_angle) ? OpenAngle / OpenTime : OpenAngle / CloseTime) * Time.deltaTime;
            float before = _angle;
            _angle = Mathf.MoveTowards(_angle, _target, speed);
            if (!Mathf.Approximately(before, _angle))
            {
                float eased = Mathf.SmoothStep(0f, OpenAngle, Mathf.Abs(_angle) / OpenAngle);
                _hinge.localRotation = Quaternion.Euler(0f, Mathf.Sign(_angle) * eased, 0f);
            }

            bool open = Mathf.Abs(_target) > 1f;
            if (open != _wasOpen)
            {
                _wasOpen = open;
                if (Game.Audio != null)
                    Game.Audio.PlayAt("sfx_door_creak", _center + Vector3.up * 1.2f, Bus.Effects, open ? 0.55f : 0.35f, open ? Random.Range(0.95f, 1.05f) : Random.Range(0.8f, 0.9f), 1.2f, 16f);
            }
            // the leaf only blocks when shut, so it can never pin the player against a wall
            if (_solid != null) _solid.enabled = Mathf.Abs(_angle) < 5f && !near;
        }

        // ------------------------------------------------------------------ 2.0: chases (added for KeeperAI)
        static readonly System.Collections.Generic.List<SwingDoor> _all = new System.Collections.Generic.List<SwingDoor>();
        bool _slamming, _slamStarted;
        float _slamDelay;
        bool _keeperOpen;

        void OnEnable() { if (!_all.Contains(this)) _all.Add(this); }
        void OnDisable() { _all.Remove(this); }

        /// <summary>Slams this door shut (after an optional delay; never onto the player standing in it).</summary>
        public void Slam(float delay = 0f)
        {
            _slamming = true;
            _slamStarted = false;
            _slamDelay = delay;
        }

        /// <summary>Slams up to 'count' doors within 'radius' of a point, one after another.</summary>
        public static void SlamNear(Vector3 pos, float radius, int count)
        {
            var list = new System.Collections.Generic.List<SwingDoor>();
            foreach (var d in _all) if (d != null && (d.transform.position - pos).sqrMagnitude < radius * radius) list.Add(d);
            list.Sort((a, b) => (a.transform.position - pos).sqrMagnitude.CompareTo((b.transform.position - pos).sqrMagnitude));
            for (int i = 0; i < list.Count && i < count; i++) list[i].Slam(0.25f + i * 0.45f);
        }

        /// <summary>The door nearest the player (within 'within' metres) that lies between the player and 'from': slammed. Null when none.</summary>
        public static SwingDoor SlamBetween(Vector3 player, Vector3 from, float within)
        {
            SwingDoor best = null;
            float bd = within * within;
            foreach (var d in _all)
            {
                if (d == null) continue;
                var c = d.transform.position;
                float dp = (c - player).sqrMagnitude;
                if (dp > bd) continue;
                // on the way from her to the player
                if (Vector3.Dot(c - player, from - player) < 0f) continue;
                bd = dp;
                best = d;
            }
            if (best != null) best.Slam(0f);
            return best;
        }

        void LateUpdate()
        {
            var act = Game.Act;
            if (act == null || act.Player == null || _hinge == null) return;
            var p = act.Player.transform.position;
            var dp = p - _center; dp.y = 0f;
            bool playerNear = dp.magnitude < Reach && Mathf.Abs(p.y - _center.y) < 2.2f;
            if (_slamming)
            {
                _slamDelay -= Time.deltaTime;
                if (_slamDelay > 0f || playerNear) return;
                // a shut door jolts open a hand's width first, so the slam is seen as well as heard
                if (!_slamStarted)
                {
                    _slamStarted = true;
                    _angle = Mathf.DeltaAngle(0f, _hinge.localEulerAngles.y);
                    if (Mathf.Abs(_angle) < 3f && _target == 0f) _angle = 28f;
                    if (_solid != null) _solid.enabled = false;
                }
                _target = 0f;
                _angle = Mathf.MoveTowards(_angle, 0f, OpenAngle / 0.16f * Time.deltaTime);
                _hinge.localRotation = Quaternion.Euler(0f, _angle, 0f);
                if (Mathf.Abs(_angle) < 0.5f)
                {
                    _slamming = false;
                    _wasOpen = false;
                    _away = 0f;
                    if (Game.Audio != null) Game.Audio.PlayAt("sfx_door_slam", _center + Vector3.up * 1.2f, Bus.Effects, 1f, Random.Range(0.92f, 1.04f), 2f, 30f);
                    if (dp.magnitude < 8f) act.Player.Shake(0.18f, 0.35f);
                    if (_solid != null) _solid.enabled = true;
                }
                return;
            }
            // the Keeper opens doors too (she is let through; KeeperAI ignores the leaf's collider)
            var k = KeeperAI.Position;
            bool keeper = false;
            if (k.HasValue)
            {
                var dk = k.Value - _center; dk.y = 0f;
                keeper = dk.magnitude < Reach + 0.3f && Mathf.Abs(k.Value.y - _center.y) < 2.4f;
                if (keeper && !_keeperOpen && !playerNear)
                {
                    _keeperOpen = true;
                    _target = OpenAngle * (Vector3.Dot(dk, _across) >= 0f ? 1f : -1f);
                    _away = 0f;
                    if (Game.Audio != null) Game.Audio.PlayAt("sfx_door_creak", _center + Vector3.up * 1.2f, Bus.Effects, 0.6f, Random.Range(0.75f, 0.85f), 1.2f, 18f);
                }
            }
            if (!keeper) { _keeperOpen = false; return; }
            _away = 0f;
            // Update advances the hinge exactly once per frame.
            _wasOpen = true;
            if (_solid != null) _solid.enabled = false;
        }
    }
}
