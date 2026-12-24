using UnityEngine;

namespace Undertow
{
    // Skeletons are posed by CharacterStage before Start. Measure each actor's leg
    // segments in that pose so the child, the diver and the Keeper use their own reach.
    [DefaultExecutionOrder(120)]
    public sealed class CastMotion : MonoBehaviour
    {
        sealed class Leg
        {
            public Transform Hip, Knee, Ankle, Arm, Elbow;
            public Quaternion HipRest, KneeRest, AnkleRest, ArmRest, ElbowRest;
            public float Floor, Length, FloorEase;
            public Vector3 Normal = Vector3.up;

            public void Reset()
            {
                Hip.localRotation = HipRest;
                Knee.localRotation = KneeRest;
                Ankle.localRotation = AnkleRest;
            }
        }

        readonly Leg[] legs = { new Leg(), new Leg() };
        Transform chest, head, pelvis;
        Quaternion restChest, restHead;
        Vector3 restPelvis, previous, course;
        float stride, weight, offset, legLength, speed;
        public bool Walk, Crouch;
        float crouchAmount;

        public static float StepLength(float leg, float pace) =>
            leg * Mathf.Lerp(.61f, .92f, Mathf.InverseLerp(.7f, 3.8f, pace));

        void Start()
        {
            var bones = GetComponentsInChildren<Transform>(true);
            Transform Find(string key)
            {
                foreach (var bone in bones)
                    if (bone.name == key) return bone;
                return null;
            }
            chest = Find("spine02");
            head = Find("head");
            pelvis = Find("root");
            if (!head || !chest || !pelvis) { enabled = false; return; }
            restChest = chest.localRotation;
            restHead = head.localRotation;
            restPelvis = pelvis.localPosition;
            for (int i = 0; i < 2; ++i)
            {
                string side = i == 0 ? ".L" : ".R";
                var l = legs[i];
                l.Hip = Find("upperleg01" + side);
                l.Knee = Find("lowerleg01" + side);
                l.Arm = Find("upperarm01" + side);
                l.Elbow = Find("lowerarm01" + side);
                l.Ankle = Find("foot" + side);
                if (!l.Hip || !l.Knee || !l.Arm || !l.Ankle || !l.Elbow) { enabled = false; return; }
                l.HipRest = l.Hip.localRotation;
                l.KneeRest = l.Knee.localRotation;
                l.ArmRest = l.Arm.localRotation;
                l.ElbowRest = l.Elbow.localRotation;
                l.AnkleRest = l.Ankle.localRotation;
                l.Floor = l.Ankle.position.y - transform.position.y;
                l.Length = Vector3.Distance(l.Hip.position,l.Knee.position) + Vector3.Distance(l.Knee.position,l.Ankle.position);
                if (l.Length < .1f) { enabled = false; return; }
            }
            legLength = (legs[0].Length + legs[1].Length) * .5f;
            previous = transform.position;
            course = transform.forward;
            offset = Mathf.Abs(GetInstanceID() % 173);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 step = transform.position - previous;
            previous = transform.position;
            step.y = 0;
            float distance = step.magnitude;
            if (distance > .8f)
            {
                // A teleport must not carry the old stride or slope into a new shot.
                distance = speed = weight = stride = 0f;
                course = transform.forward;
                foreach (var leg in legs) { leg.FloorEase = 0f; leg.Normal = Vector3.up; }
            }
            float t = Time.time + offset;
            float gait = 0;
            if (Walk)
            {
                speed = Mathf.Lerp(speed, distance/dt, 1f-Mathf.Exp(-12f*dt));
                weight = Mathf.MoveTowards(weight, Mathf.Clamp01(speed / .85f), dt*7f);
                if (distance > .001f) course = Vector3.Slerp(course, step/distance, 1f-Mathf.Exp(-16f*dt));
                float length = StepLength(legLength,speed);
                stride = Mathf.Repeat(stride + distance/length,2f);
                gait = Mathf.Cos(stride*Mathf.PI) * weight;
                // The pelvis drops at double-support and rises over the loaded foot.
                crouchAmount=Mathf.MoveTowards(crouchAmount,Crouch ? 1 : 0,dt*5f);
                pelvis.localPosition = restPelvis;
                pelvis.position -= (Vector3.up*.43f+transform.forward*.09f)*legLength*crouchAmount;
                Vector3 drop = Vector3.down * (.024f + .085f*gait*gait);
                Vector3 shift = transform.right * (.025f*Mathf.Sin(stride*Mathf.PI));
                pelvis.position += (drop + shift) * (legLength*weight);
                for (int i = 0; i < 2; ++i)
                    AnimateLeg(legs[i],Mathf.Repeat(stride + i,2f),length,dt);
            }
            chest.localRotation = restChest * Quaternion.Euler(1.15f*Mathf.Sin(t*1.7f)+speed*1.6f+18*crouchAmount, -gait*5f,0);
            head.localRotation = restHead * Quaternion.Euler(1.2f*Mathf.Sin(t*1.4f)-speed*1.4f-14*crouchAmount, 2.2f*Mathf.Sin(t*.81f)+gait*3f,0);
        }

        void AnimateLeg(Leg leg,float phase,float length,float dt)
        {
            leg.Reset();
            // Linear travel exactly cancels forward motion during the stance half.
            // The ankle advances only during recovery.
            float swing = Mathf.Max(0f,phase-1f);
            float reach = phase <= 1f ? .5f-phase : Mathf.SmoothStep(-.5f,.5f,swing);
            float lift = Mathf.Sin(swing*Mathf.PI);
            float fast = Mathf.Clamp01(speed/3.6f);
            leg.Arm.localRotation = leg.ArmRest * Quaternion.Euler((31f+17f*fast)*reach*weight,0,0);
            leg.Elbow.localRotation = leg.ElbowRest * Quaternion.Euler(-(9f+28f*fast)*weight,0,0);
            if (weight <= 0f && crouchAmount <= 0f)
            {
                leg.FloorEase = 0;
                leg.Normal = Vector3.up;
                return;
            }
            Vector3 target = leg.Ankle.position + course*(length*reach*weight);
            target.y = transform.position.y + leg.Floor;
            float desired = 0f;
            var normal = Vector3.up;
            // Ground only. A nearby actor or an interactable must not support a foot.
            if (Physics.Raycast(target+Vector3.up*.27f,Vector3.down,out var hit,.62f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                hit.normal.y > .72f && !(hit.collider is CharacterController) &&
                !hit.collider.transform.IsChildOf(transform) &&
                hit.collider.GetComponentInParent<Interactable>() == null)
            {
                desired = Mathf.Clamp(hit.point.y-transform.position.y,-.21f,.21f);
                normal = hit.normal;
            }
            float damp = 1f-Mathf.Exp(-22f*dt);
            leg.FloorEase = Mathf.Lerp(leg.FloorEase,desired,damp);
            leg.Normal = Vector3.Slerp(leg.Normal,normal,damp);
            target.y += (leg.FloorEase+lift*leg.Length*(.10f+.09f*fast))*weight;

            // Solve the actual two segments, including intermediate twist bones.
            var hip = leg.Hip.position;
            var knee = leg.Knee.position;
            var foot = leg.Ankle.position;
            float a = Vector3.Distance(hip,knee), b = Vector3.Distance(knee,foot);
            var delta = target-hip;
            if (a < .01f || b < .01f || delta.sqrMagnitude < .001f) return;
            var axis = delta.normalized;
            float d = Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            float along = (a*a-b*b+d*d)/(2f*d);
            float bend = Mathf.Sqrt(Mathf.Max(0f,a*a-along*along));
            var pole = Vector3.ProjectOnPlane(transform.forward,axis).normalized;
            var ankleRotation = leg.Ankle.rotation;
            leg.Hip.rotation = Quaternion.FromToRotation(knee-hip,axis*along+pole*bend)*leg.Hip.rotation;
            leg.Knee.rotation = Quaternion.FromToRotation(leg.Ankle.position-leg.Knee.position,
                hip+axis*d-leg.Knee.position)*leg.Knee.rotation;
            var slope = Quaternion.FromToRotation(Vector3.up,leg.Normal);
            leg.Ankle.rotation = Quaternion.Slerp(Quaternion.identity,slope,(1f-lift)*weight)*ankleRotation;
        }
    }
}
