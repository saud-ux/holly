using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PCLockdown.PCBuilding;

namespace PCLockdown.Core
{
    /// <summary>
    /// The figure a player is seen as, and how it moves. Walking, running, standing and carrying are worked out
    /// on each device from how the player moves and what hangs in their hand, so nothing goes over the network.
    /// </summary>
    public class CrewBody : MonoBehaviour
    {
        // Longer steps than this are respawns, not running
        private const float TeleportDistance = 1.5f;
        private const float RunFrom = 2.6f;
        private const float RunFully = 4.4f;
        private const float SprintSpeed = 8.4f;
        private const float GroundReach = 0.35f;

        private class Bone
        {
            public Transform transform;
            public Quaternion rest;
            public Vector3 position;
        }

        private class Leg
        {
            public Bone thigh, shin, foot;
            public float side;
        }

        private class Arm
        {
            public Bone upper, fore, hand;
            public float side, upperLength, foreLength, reach;
            public Vector3 upperDirection, foreDirection, handDirection, palm;
        }

        [Tooltip("Where the part this player carries hangs.")]
        [SerializeField] private Transform hold;

        private GameObject figure;
        private Transform root;
        private Bone hips, spine, chest, head;
        private readonly Leg[] legs = new Leg[2];
        private readonly Arm[] arms = new Arm[2];
        private Renderer[] renderers = new Renderer[0];
        private bool holdsInFront;
        private bool isShadowOnly;
        private Vector3 holdRest;

        private bool isTracked;
        private Vector3 lastPosition;
        private float lastYaw;
        private Vector3 velocity;
        private Vector3 lastVelocity;
        private float turnSpeed;
        private Vector2 lean;
        private float walking, stride, hipTurn, drop, ground;
        private float legScale = 1f;
        private float moodSeed;

        private PCPartItem carried;
        private Bounds carriedBounds;

        /// <summary>Tells the body where its player's part hangs. Bodies seen by others carry it before the chest.</summary>
        public void Configure(Transform holdPoint, bool carryInFront)
        {
            hold = holdPoint;
            holdsInFront = carryInFront;
        }

        private void Awake()
        {
            moodSeed = transform.GetSiblingIndex() * 1.7f + 0.3f;
            LODGroup worn = GetComponentInChildren<LODGroup>(true);
            if (worn != null) Adopt(worn.gameObject);
        }

        private void OnEnable()
        {
            isTracked = false;
        }

        /// <summary>Puts on a figure. Does nothing when it is already worn.</summary>
        public void Wear(GameObject prefab)
        {
            if (figure != null && figure.name == prefab.name) return;
            if (figure != null)
            {
                // Destroy waits for the end of the frame
                figure.SetActive(false);
                Destroy(figure);
            }
            GameObject next = Instantiate(prefab, transform, false);
            next.name = prefab.name;
            Adopt(next);
        }

        /// <summary>Players must not see their own body from the inside, but it still throws a shadow.</summary>
        public void ShowShadowOnly(bool shadowOnly)
        {
            if (isShadowOnly == shadowOnly) return;
            isShadowOnly = shadowOnly;
            ApplyShadows();
        }

        private void ApplyShadows()
        {
            foreach (Renderer r in renderers) r.shadowCastingMode = isShadowOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        private void Adopt(GameObject worn)
        {
            figure = worn;
            root = worn.transform;
            renderers = worn.GetComponentsInChildren<Renderer>(true);
            if (isShadowOnly) ApplyShadows();

            Dictionary<string, Transform> found = new Dictionary<string, Transform>();
            foreach (Transform t in worn.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            Quaternion back = Quaternion.Inverse(root.rotation);
            Bone Find(string boneName) => new Bone
            {
                transform = found[boneName],
                rest = back * found[boneName].rotation,
                position = root.InverseTransformPoint(found[boneName].position)
            };

            hips = Find("hips");
            spine = Find("spine");
            chest = Find("chest");
            head = Find("head");
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "R" : "L";
                float side = i == 0 ? 1f : -1f;
                legs[i] = new Leg { thigh = Find("thigh" + s), shin = Find("shin" + s), foot = Find("foot" + s), side = side };
                Arm arm = new Arm { upper = Find("arm" + s), fore = Find("fore" + s), hand = Find("hand" + s), side = side };
                Vector3 upper = arm.fore.position - arm.upper.position;
                Vector3 fore = arm.hand.position - arm.fore.position;
                arm.upperLength = upper.magnitude;
                arm.foreLength = fore.magnitude;
                arm.upperDirection = upper.normalized;
                arm.foreDirection = fore.normalized;
                // The hands were modelled in line with the forearms, thumbs forward
                arm.handDirection = arm.foreDirection;
                arm.palm = Vector3.Cross(arm.handDirection, Vector3.forward).normalized * side;
                arms[i] = arm;
            }

            legScale = (legs[0].thigh.position.y - legs[0].foot.position.y) / 0.8f;
            if (hold != null && holdsInFront)
            {
                holdRest = new Vector3(0f, arms[0].upper.position.y - 0.25f, 0.37f) - PCPartItem.HeldOffset;
                hold.localPosition = holdRest;
            }
        }

        private void LateUpdate()
        {
            if (figure == null) return;
            Track(Mathf.Max(Time.deltaTime, 0.0001f));
            FindGround(Time.deltaTime);
            LookAtCarried();
            Pose(Time.deltaTime);
        }

        /// <summary>For pictures and tests: how the figure looks while moving like this.</summary>
        public void ShowMoving(Vector3 localVelocity, float strideAt)
        {
            velocity = lastVelocity = localVelocity;
            walking = localVelocity.magnitude > 0.25f ? 1f : 0f;
            stride = strideAt;
            LookAtCarried();
            Pose(0f);
        }

        private void Track(float dt)
        {
            Vector3 position = transform.position;
            float yaw = transform.eulerAngles.y;
            Vector3 step = isTracked ? position - lastPosition : Vector3.zero;
            float turn = isTracked ? Mathf.DeltaAngle(lastYaw, yaw) : 0f;
            isTracked = true;
            lastPosition = position;
            lastYaw = yaw;
            step.y = 0f;
            if (step.magnitude > TeleportDistance)
            {
                step = Vector3.zero;
                turn = 0f;
            }
            Vector3 local = Quaternion.Inverse(transform.rotation) * step / dt;
            velocity = Vector3.Lerp(velocity, local, 1f - Mathf.Exp(-12f * dt));
            turnSpeed = Mathf.Lerp(turnSpeed, Mathf.Clamp(turn / dt, -300f, 300f), 1f - Mathf.Exp(-6f * dt));
        }

        // The collider of a player ends a little above the floor. The shoes must not.
        private void FindGround(float dt)
        {
            Vector3 from = transform.position + Vector3.up * 0.5f;
            float height = 0f;
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 0.5f + GroundReach, ~0, QueryTriggerInteraction.Ignore))
                height = Mathf.Clamp(hit.point.y - transform.position.y, -GroundReach, GroundReach);
            ground = Mathf.Lerp(ground, height, 1f - Mathf.Exp(-18f * dt));
            root.localPosition = new Vector3(0f, ground, 0f);
        }

        private void LookAtCarried()
        {
            PCPartItem now = hold != null && hold.childCount > 0 ? hold.GetComponentInChildren<PCPartItem>() : null;
            if (now == carried) return;
            carried = now;
            if (carried != null) carriedBounds = MeasureCarried();
        }

        private Bounds MeasureCarried()
        {
            Bounds bounds = new Bounds();
            bool isFirst = true;
            foreach (MeshFilter filter in carried.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
                    Vector3 point = hold.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (isFirst) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    isFirst = false;
                }
            }
            return bounds;
        }

        // ---------------------------------------------------------------- The pose. Everything is in the space of the figure, facing +z.

        // Positive leans the top forward, and so swings what hangs down backward
        private static Quaternion Pitch(float degrees) => Quaternion.AngleAxis(degrees, Vector3.right);
        private static Quaternion Yaw(float degrees) => Quaternion.AngleAxis(degrees, Vector3.up);
        private static Quaternion Roll(float degrees) => Quaternion.AngleAxis(degrees, Vector3.forward);

        private void Set(Bone bone, Quaternion turn) => bone.transform.rotation = root.rotation * turn * bone.rest;

        // How a leg bends over one stride, as measured on people: part of the stride (0 = the heel comes down), degrees.
        // Hip and ankle: + is forward and toes up. A walk always has a foot down; a run leaves the ground twice in a stride.
        private static readonly float[] WalkHip = { 0f, 29f, 0.12f, 24f, 0.3f, 6f, 0.5f, -12f, 0.6f, -3f, 0.73f, 22f, 0.86f, 33f };
        private static readonly float[] WalkKnee = { 0f, 5f, 0.14f, 18f, 0.38f, 5f, 0.5f, 14f, 0.61f, 40f, 0.72f, 61f, 0.86f, 28f, 0.96f, 3f };
        private static readonly float[] WalkAnkle = { 0f, 1f, 0.07f, -6f, 0.28f, 5f, 0.45f, 10f, 0.62f, -17f, 0.76f, -2f, 0.88f, 3f };
        private static readonly float[] RunHip = { 0f, 37f, 0.1f, 32f, 0.2f, 13f, 0.3f, -7f, 0.38f, -17f, 0.48f, -9f, 0.62f, 20f, 0.78f, 47f, 0.9f, 43f };
        private static readonly float[] RunKnee = { 0f, 17f, 0.13f, 39f, 0.26f, 26f, 0.37f, 14f, 0.48f, 48f, 0.62f, 92f, 0.76f, 82f, 0.9f, 28f, 0.96f, 15f };
        private static readonly float[] RunAnkle = { 0f, 5f, 0.15f, 20f, 0.28f, 8f, 0.38f, -21f, 0.52f, -12f, 0.75f, 2f, 0.9f, 6f };

        /// <summary>Reads a closed curve of (time, value) pairs, smoothly.</summary>
        private static float Read(float[] curve, float time)
        {
            time = Mathf.Repeat(time, 1f);
            int count = curve.Length / 2;
            int a = count - 1;
            for (int k = 0; k < count; k++)
            {
                if (curve[k * 2] <= time) a = k;
            }
            int b = (a + 1) % count, before = (a + count - 1) % count, after = (a + 2) % count;
            float ta = curve[a * 2];
            float tb = curve[b * 2] + (b <= a ? 1f : 0f);
            float t0 = curve[before * 2] - (before >= a ? 1f : 0f);
            float t1 = curve[after * 2] + (after <= a ? 1f : 0f);
            float ya = curve[a * 2 + 1], yb = curve[b * 2 + 1];
            float width = tb - ta;
            float slopeA = (yb - curve[before * 2 + 1]) / (tb - t0) * width;
            float slopeB = (curve[after * 2 + 1] - ya) / (t1 - ta) * width;
            float u = (time - ta) / width, uu = u * u, uuu = uu * u;
            return (2f * uuu - 3f * uu + 1f) * ya + (uuu - 2f * uu + u) * slopeA + (3f * uu - 2f * uuu) * yb + (uuu - uu) * slopeB;
        }

        private static float Bump(float time, float from, float to)
        {
            float t = Mathf.Repeat(time - from, 1f) / (to - from);
            return t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
        }

        private static float Window(float time, float from, float to, float soft)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(time - from, to - time) / soft));
        }

        // Players are faster than people, so running takes quick steps rather than impossibly long ones
        private float StrideLength(float speed, float run)
        {
            float walk = Mathf.Lerp(0.72f, 1.33f, Mathf.Clamp01(speed / 1.6f)) + 0.45f * Mathf.InverseLerp(1.4f, 3.3f, speed);
            return Mathf.Lerp(walk, Mathf.Lerp(2.7f, 3.9f, Mathf.InverseLerp(4f, SprintSpeed, speed)), run) * legScale;
        }

        private void Pose(float dt)
        {
            float moving = velocity.magnitude;
            // Turning on the spot takes small steps
            float turning = Mathf.Clamp01((Mathf.Abs(turnSpeed) - 40f) / 120f) * (1f - Mathf.Clamp01(moving / 0.8f));
            walking = Mathf.MoveTowards(walking, moving > 0.25f || turning > 0f ? 1f : 0f, dt * 5f);
            float speed = Mathf.Max(moving, turning * 0.7f);
            float run = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RunFrom, RunFully, speed));
            float sprint = Mathf.InverseLerp(5.8f, SprintSpeed, speed);
            float go = Mathf.SmoothStep(0f, 1f, walking) * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(speed / 1.3f));
            float still = 1f - Mathf.SmoothStep(0f, 1f, walking);

            // A change of speed leans the body: into a start, back at a stop, and into a turn
            Vector3 push = dt > 0f ? (velocity - lastVelocity) / dt : Vector3.zero;
            lastVelocity = velocity;
            Vector2 wantedLean = new Vector2(Mathf.Clamp(push.z * 0.35f, -7f, 8f), Mathf.Clamp(-push.x * 0.25f - turnSpeed * Mathf.Clamp01(speed / 6f) * 0.045f, -8f, 8f));
            lean = Vector2.Lerp(lean, wantedLean, 1f - Mathf.Exp(-7f * dt));

            // Backwards is the same walk run backwards, sideways turns the hips into it
            bool isBackward = velocity.z < -0.35f * moving;
            Vector3 way = isBackward ? -velocity : velocity;
            float wantedTurn = moving > 0.25f ? Mathf.Clamp(Mathf.Atan2(way.x, Mathf.Max(way.z, 0.001f)) * Mathf.Rad2Deg, -60f, 60f) : 0f;
            hipTurn = dt > 0f ? Mathf.Lerp(hipTurn, wantedTurn, 1f - Mathf.Exp(-9f * dt)) : wantedTurn;
            stride = Mathf.Repeat(stride + (isBackward ? -1f : 1f) * walking * speed * dt / StrideLength(speed, run), 1f);

            float time = Time.time + moodSeed;
            float breath = Mathf.Sin(time * (1.5f + run * 1.2f));
            // 1 when the right leg is out in front, -1 when the left is
            float beat = Mathf.Cos((stride + 0.02f) * Mathf.PI * 2f);
            // 1 when the right leg carries, -1 when the left does
            float load = Mathf.Sin((stride + 0.05f) * Mathf.PI * 2f);
            // Standing, the weight goes slowly from one leg to the other
            float rest = still * Mathf.Sin(time * 0.31f);

            Quaternion course = Yaw(hipTurn * go);
            float forward = (isBackward ? -2f : Mathf.Lerp(1.5f, 8f + 5f * sprint, run)) * go + lean.x;
            Quaternion hipsTurn = course * Yaw(-beat * Mathf.Lerp(5f, 8f, run) * go) * Roll(load * 4f * go + rest * 1.6f + lean.y * 0.4f) * Pitch(forward * 0.55f);
            Quaternion spineTurn = Quaternion.Slerp(course, Quaternion.identity, 0.55f) * Yaw(beat * 1.5f * go) * Roll(-load * go - rest * 0.6f + lean.y * 0.8f) * Pitch(forward * 0.9f);
            Quaternion chestTurn = Yaw(beat * Mathf.Lerp(5f, 9f, run) * go) * Roll(-load * 1.8f * go - rest * 1.1f + lean.y) * Pitch(forward + 0.8f * breath * (0.4f + 0.6f * still));
            Set(hips, hipsTurn);
            Set(spine, spineTurn);
            Set(chest, chestTurn);

            // The head stays level. Standing, it glances about.
            float glance = still * (Mathf.PerlinNoise(time * 0.23f, moodSeed * 7f) - 0.5f) * 44f;
            float nod = still * (Mathf.PerlinNoise(moodSeed * 3f, time * 0.3f) - 0.5f) * 10f + (carried != null ? 7f * still : 0f);
            Set(head, Yaw(glance + beat * 1.2f * go) * Roll(lean.y * 0.35f) * Pitch(forward * 0.25f + nod));

            PoseLegs(dt, run, go, still, rest, beat, load, course);
            PoseArms(dt, run, sprint, go, still, breath, chestTurn);
        }

        private void PoseLegs(float dt, float run, float go, float still, float rest, float beat, float load, Quaternion course)
        {
            Vector3 sway = course * Vector3.right * (load * Mathf.Lerp(0.022f, 0.012f, run) * go + rest * 0.022f);
            hips.transform.position = root.TransformPoint(hips.position + sway);
            float lowest = float.MaxValue;
            for (int i = 0; i < 2; i++)
            {
                Leg leg = legs[i];
                float at = Mathf.Repeat(stride + (i == 0 ? 0f : 0.5f), 1f);
                float hip = Mathf.Lerp(Read(WalkHip, at), Read(RunHip, at) * 1.2f, run) * go;
                float knee = Mathf.Lerp(Read(WalkKnee, at), Read(RunKnee, at), run) * go + still * Mathf.Max(0f, 2f - leg.side * rest * 7f);
                float ankle = Mathf.Lerp(Read(WalkAnkle, at), Read(RunAnkle, at), run) * go;
                float thigh = -hip - still * Mathf.Max(0f, -leg.side * rest * 3.4f);
                float shin = thigh + knee;
                float flat = Mathf.Lerp(Window(at, 0.05f, 0.44f, 0.06f), Window(at, 0.02f, 0.29f, 0.06f), run);
                float foot = Mathf.Lerp(shin - ankle, 0f, Mathf.Max(flat, still));

                // The feet come in under the body
                Quaternion turn = course * Yaw(-beat * 2f * go) * Roll(-leg.side * Mathf.Lerp(0.8f, 2.4f, run) * go);
                Quaternion footTurn = course * Pitch(foot);
                Set(leg.thigh, turn * Pitch(thigh));
                Set(leg.shin, turn * Pitch(shin));
                Set(leg.foot, footTurn);

                Vector3 joint = root.InverseTransformPoint(leg.foot.transform.position);
                float sole = leg.foot.position.y;
                float heel = joint.y + (footTurn * new Vector3(0f, -sole, -0.09f)).y;
                float toe = joint.y + (footTurn * new Vector3(0f, -sole, 0.16f)).y;
                lowest = Mathf.Min(lowest, Mathf.Min(heel, toe));
            }
            // The lower foot stands on the floor, but for the moments a run is in the air
            float air = run * go * 0.06f * (Bump(stride, 0.36f, 0.52f) + Bump(stride, 0.86f, 1.02f));
            drop = dt > 0f ? Mathf.Lerp(drop, lowest, 1f - Mathf.Exp(-40f * dt)) : lowest;
            hips.transform.position += root.up * (air - drop);
        }

        private void PoseArms(float dt, float run, float sprint, float go, float still, float breath, Quaternion chestTurn)
        {
            if (hold != null && holdsInFront) hold.localPosition = holdRest + Vector3.up * (ground + (carried != null ? root.InverseTransformPoint(chest.transform.position).y - chest.position.y : 0f));
            for (int i = 0; i < 2; i++)
            {
                Arm arm = arms[i];
                arm.reach = dt > 0f ? Mathf.MoveTowards(arm.reach, carried != null ? 1f : 0f, dt * 5f) : carried != null ? 1f : 0f;

                // Arms go against the legs. Running, they bend at the elbow and swing from the shoulder.
                float swing = -arm.side * Mathf.Cos((stride - 0.02f) * Mathf.PI * 2f);
                float late = -arm.side * Mathf.Cos((stride - 0.07f) * Mathf.PI * 2f);
                float back = Mathf.Lerp(17f, 38f + 10f * sprint, run), ahead = Mathf.Lerp(16f, 24f + 14f * sprint, run);
                float upper = (swing > 0f ? -ahead * swing : -back * swing) * go + 1.5f * still;
                float elbow = Mathf.Lerp(16f + 9f * late, 82f + 14f * late, run) * go + (10f + breath) * still;
                float inward = Mathf.Lerp(2f, 13f, run) * go * (0.55f + 0.45f * swing);

                // The figures were modelled with their arms held away from the body
                Quaternion hang = Quaternion.FromToRotation(arm.upperDirection, new Vector3(arm.side * 0.17f, -1f, 0f));
                Quaternion hangFore = Quaternion.FromToRotation(arm.foreDirection, new Vector3(arm.side * 0.10f, -1f, 0f));
                Quaternion frame = chestTurn * Roll(arm.side * 3f * run * go);
                Quaternion upperTurn = frame * Pitch(upper) * hang;
                Quaternion foreTurn = frame * Yaw(-arm.side * inward) * Pitch(upper - elbow) * hangFore;
                Quaternion handTurn = frame * Yaw(-arm.side * inward) * Pitch(upper - elbow - 4f + 5f * late * go) * hangFore;

                if (arm.reach > 0f)
                {
                    ReachForCarried(arm, out Quaternion upperReach, out Quaternion foreReach, out Quaternion handReach);
                    float part = Mathf.SmoothStep(0f, 1f, arm.reach);
                    upperTurn = Quaternion.Slerp(upperTurn, upperReach, part);
                    foreTurn = Quaternion.Slerp(foreTurn, foreReach, part);
                    handTurn = Quaternion.Slerp(handTurn, handReach, part);
                }
                Set(arm.upper, upperTurn);
                Set(arm.fore, foreTurn);
                Set(arm.hand, handTurn);
            }
        }

        // One hand on each side of the part
        private void ReachForCarried(Arm arm, out Quaternion upper, out Quaternion fore, out Quaternion hand)
        {
            Vector3 grip = carriedBounds.center + new Vector3(arm.side * (carriedBounds.extents.x + 0.022f), -carriedBounds.extents.y * 0.25f, 0f);
            Vector3 fingers = new Vector3(-arm.side * 0.12f, 0.10f, 1f).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(new Vector3(-arm.side, 0.25f, 0f), fingers).normalized;
            Vector3 wrist = root.InverseTransformPoint(hold.TransformPoint(grip)) - fingers * 0.095f;
            Vector3 shoulder = root.InverseTransformPoint(arm.upper.transform.position);

            Vector3 way = wrist - shoulder;
            float a = arm.upperLength, b = arm.foreLength;
            float distance = Mathf.Clamp(way.magnitude, 0.1f, (a + b) * 0.995f);
            way.Normalize();
            float along = (a * a - b * b + distance * distance) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 pole = Vector3.ProjectOnPlane(new Vector3(arm.side * 0.5f, -1f, -0.35f), way).normalized;
            Vector3 elbow = way * along + pole * aside;
            Vector3 toWrist = (way * distance - elbow).normalized;

            upper = Quaternion.FromToRotation(arm.upperDirection, elbow.normalized);
            Quaternion bent = Quaternion.FromToRotation(upper * arm.foreDirection, toWrist) * upper;
            Quaternion turned = Quaternion.LookRotation(toWrist, palm) * Quaternion.Inverse(Quaternion.LookRotation(arm.foreDirection, arm.palm));
            fore = Quaternion.Slerp(bent, turned, 0.5f);
            hand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(Quaternion.LookRotation(arm.handDirection, arm.palm));
        }
    }
}
