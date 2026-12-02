using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterDistantMarch : MonoBehaviour
    {
        private ChapterOneGame game;
        private ChapterPhase cue;
        private Vector3[] route;
        private float[] distances;
        private float cueDelay, speed, cueTime, previousPhaseTime;
        private float waitingDistance, playerCrossingTime;
        private bool favorsLeg, carriesStandard, finished, armored;
        private bool waitsForPlayer;
        private Transform torso;
        private Transform[] legs, arms, shins, forearms, shoes;
        private Vector3 torsoRestPosition;
        private Vector3[] legRestPositions, thighAxes, upperArmAxes, forearmAxes;
        private ChapterImportedLocomotion.Clip idleClip, movementClip;
        private readonly Vector3[] importedDirections = new Vector3[ChapterImportedLocomotion.DirectionsPerFrame];
        private readonly Vector3[] idleDirections = new Vector3[ChapterImportedLocomotion.DirectionsPerFrame];
        private readonly Vector3[] neutral = new Vector3[ChapterImportedLocomotion.DirectionsPerFrame];
        private readonly Vector3[] bootToe = new Vector3[2];
        private readonly Vector3[] bootHeel = new Vector3[2];
        private int groundedSide = -1;
        private Vector3 contactAt, visualDrift;
        private Renderer[] bodyParts;
        private ChapterPhase previousPhase = ChapterPhase.Title;

        internal bool UsesImportedLocomotion => idleClip != null && movementClip != null && !favorsLeg;
        internal string ActiveImportedClip { get; private set; } = string.Empty;
        internal float CurrentImportedPhase { get; private set; }

        internal void Configure(Vector3[] points, ChapterPhase startCue, float delay, float rate, bool unsteady,
                               Transform body, Transform[] footRig, Transform[] armRig,
                               Transform[] forearmRig, Transform[] shoeRig)
        {
            route = points;
            cue = startCue;
            cueDelay = delay;
            speed = rate;
            favorsLeg = unsteady;
            torso = body;
            legs = footRig;
            arms = armRig;
            forearms = forearmRig;
            shoes = shoeRig;
            shins = new[] { legs[0].GetChild(1), legs[1].GetChild(1) };
            torsoRestPosition = torso.localPosition;
            legRestPositions = new[] { legs[0].localPosition, legs[1].localPosition };
            thighAxes = new[] { shins[0].localPosition.normalized, shins[1].localPosition.normalized };
            upperArmAxes = new[] { forearms[0].localPosition.normalized, forearms[1].localPosition.normalized };
            forearmAxes = new[] { forearms[0].GetChild(0).localPosition.normalized, forearms[1].GetChild(0).localPosition.normalized };
            var army = GetComponent<ChapterArmyModel>();
            armored = army != null;
            bodyParts = army?.VisibleRenderers
                ?? GetComponent<ChapterPersonModel>()?.VisibleRenderers ?? GetComponentsInChildren<Renderer>();
            if (!favorsLeg)
            {
                idleClip = ChapterImportedLocomotion.Find("Idle_Loop");
                idleClip?.Sample(.25f, neutral);
                movementClip = name.StartsWith("运送队 ·", System.StringComparison.Ordinal)
                    ? ChapterImportedLocomotion.Find("Walk_Formal_Loop") : null;
                movementClip ??= ChapterImportedLocomotion.FindMovement(speed);
            }
            for (int side = 0; side < legs.Length; side++)
            {
                float x = (side * 2 - 1) * .081f;
                bootToe[side] = shins[side].InverseTransformPoint(transform.TransformPoint(new Vector3(x, .012f, -.135f)));
                bootHeel[side] = shins[side].InverseTransformPoint(transform.TransformPoint(new Vector3(x, .012f, .095f)));
            }

            distances = new float[route.Length];
            for (int i = 1; i < route.Length; i++)
                distances[i] = distances[i - 1] + Vector3.Distance(route[i - 1], route[i]);

            ResetRoute();
        }

        internal void CarryStandard(Transform flag)
        {
            carriesStandard = true;
            movementClip = ChapterImportedLocomotion.Find("Walk_Formal_Loop") ?? movementClip;
            flag.SetParent(transform, true);
            flag.localPosition = new Vector3(-.32f, .27f, -.28f);
            SetPose(0f, 0f, 0f, false);
        }

        internal void StageForPlayerCrossing(Vector2 passage, float secondsToPassage)
        {
            int nearest = 0;
            float minimum = float.PositiveInfinity;
            for (int i = 0; i < route.Length; i++)
            {
                Vector2 offset = new Vector2(route[i].x, route[i].z) - passage;
                if (offset.sqrMagnitude >= minimum)
                    continue;
                minimum = offset.sqrMagnitude;
                nearest = i;
            }

            waitsForPlayer = true;
            waitingDistance = Mathf.Max(0f, distances[nearest] - secondsToPassage * speed);
            playerCrossingTime = float.PositiveInfinity;
            ResetRoute();
        }

        internal void SetPlayerCrossingTime(float time)
        {
            playerCrossingTime = time;
            if (float.IsPositiveInfinity(time))
                ResetRoute();
        }

        private void Start()
        {
            game = FindObjectOfType<ChapterOneGame>();
        }

        private void LateUpdate()
        {
            if (game == null || route == null)
                return;

            ChapterPhase phase = game.Phase;
            float phaseTime = game.PhaseElapsed;
            bool phaseChanged = phase != previousPhase;
            float motionDelta = phaseChanged ? phaseTime : Mathf.Max(0f, phaseTime - previousPhaseTime);
            if ((phase == ChapterPhase.Wake && phaseChanged) || (phase == cue && !phaseChanged && phaseTime < previousPhaseTime))
            {
                ResetRoute();
            }
            else if (phase > ChapterPhase.Wake && previousPhase == ChapterPhase.Wake && cue == ChapterPhase.Wake)
            {
                Show(false);
            }

            previousPhase = phase;
            previousPhaseTime = phaseTime;
            if (phase < cue || phase > ChapterPhase.Completion || finished || (cue == ChapterPhase.Wake && phase != ChapterPhase.Wake))
                return;
            if (motionDelta <= 0f)
                return;

            cueTime = phase == cue ? phaseTime : cueTime + motionDelta;
            float strideTime = cueTime - (waitsForPlayer ? playerCrossingTime : cueDelay);
            if (strideTime <= 0f)
            {
                if (UsesImportedLocomotion)
                    SetPose(waitingDistance, 0f, motionDelta, false);
                return;
            }

            float distance = waitingDistance + strideTime * speed;
            float routeLength = distances[distances.Length - 1];
            if (distance >= routeLength)
            {
                SetPose(routeLength, 0f, motionDelta, false);
                finished = true;
                if (cue == ChapterPhase.Searching && !carriesStandard)
                    Show(false);
                return;
            }

            SetPose(distance, strideTime, motionDelta, true);
        }

        private void ResetRoute()
        {
            finished = false;
            cueTime = 0f;
            groundedSide = -1;
            visualDrift = Vector3.zero;
            transform.localRotation = Facing(Tangent(waitingDistance));
            SetPose(waitingDistance, 0f, 0f, false);
            Show(true);
        }

        private void SetPose(float distance, float travelTime, float motionDelta, bool walking)
        {
            Vector3 point = Sample(distance);
            Vector3 lookAhead = Tangent(distance);
            if (lookAhead.sqrMagnitude > .001f)
            {
                Quaternion toward = Facing(lookAhead);
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, toward, 390f * motionDelta);
            }

            if (UsesImportedLocomotion)
            {
                transform.localPosition = point;
                ApplyImportedPose(Mathf.Max(0f, distance - waitingDistance), motionDelta, walking);
                return;
            }

            ActiveImportedClip = string.Empty;
            CurrentImportedPhase = 0f;
            SetBodyHeight(0f);
            float stride = travelTime * (favorsLeg ? 6.8f : speed * 5.65f);
            float step = walking ? Mathf.Sin(stride) : 0f;
            float bounce = walking ? Mathf.Abs(step) : 0f;
            transform.localPosition = point + Vector3.up * bounce * (favorsLeg ? .028f : .048f);
            torso.localRotation = Quaternion.Euler(walking ? (favorsLeg ? -14f : -9f) : -3f,
                step * 4f, favorsLeg ? -6f + step * 5f : step * 4f);

            for (int i = 0; i < legs.Length; i++)
            {
                float swing = step * (i == 0 ? 1f : -1f);
                float reach = favorsLeg ? (i == 0 ? 14f : 27f) : carriesStandard ? 19f : 32f;
                legs[i].localRotation = Quaternion.Euler(swing * reach, 0f, 0f);
                shins[i].localRotation = Quaternion.Euler(-Mathf.Max(0f, swing) * reach * .82f, 0f, 0f);
                arms[i].localRotation = carriesStandard && i == 0 ? Quaternion.Euler(28f, -9f, -4f) :
                    Quaternion.Euler(favorsLeg && i == 0 ? 48f : 15f - swing * 29f, 0f, i == 0 ? 5f : -5f);
                forearms[i].localRotation = Quaternion.identity;
            }
        }

        private Vector3 Tangent(float distance) => Sample(Mathf.Min(distances[distances.Length - 1], distance + .48f)) -
            Sample(Mathf.Max(0f, distance - .29f));

        private void ApplyImportedPose(float traveled, float dt, bool walking)
        {
            var clip = walking ? movementClip : idleClip;
            // The short armored jog covers less ground per step than the source's open stride.
            float strideFit = armored && clip.name == "Jog_Fwd_Loop" ? .86f : 1f;
            float cycle = walking ? traveled / (clip.stride * transform.localScale.y * strideFit) : cueTime / clip.duration;
            CurrentImportedPhase = Mathf.Repeat(cycle, 1f);
            ActiveImportedClip = clip.name;
            clip.Sample(CurrentImportedPhase, importedDirections);
            if (walking && traveled < .32f)
            {
                idleClip.Sample(cueTime / idleClip.duration, idleDirections);
                float blend = Mathf.SmoothStep(0f, 1f, traveled / .32f);
                for (int i = 0; i < importedDirections.Length; i++)
                    importedDirections[i] = Vector3.Slerp(idleDirections[i], importedDirections[i], blend);
            }

            SetBodyHeight(0f);
            if (armored)
            {
                ApplyArmoredGait(walking, dt);
                return;
            }
            AimSegment(torso, Vector3.up, importedDirections[0]);
            for (int side = 0; side < legs.Length; side++)
            {
                int direction = 1 + side * 4;
                AimSegment(legs[side], thighAxes[side], importedDirections[direction]);
                AimSegment(shins[side], Vector3.down, importedDirections[direction + 1]);
                if (carriesStandard && side == 0)
                {
                    arms[side].localRotation = Quaternion.Euler(28f, -9f, -4f);
                    forearms[side].localRotation = Quaternion.identity;
                    continue;
                }
                AimSegment(arms[side], upperArmAxes[side], importedDirections[direction + 2]);
                AimSegment(forearms[side], forearmAxes[side], importedDirections[direction + 3]);
            }

            // The route stays at ground level. Only the visible rig follows the lowest shoe.
            float ground = transform.position.y;
            float sole = Mathf.Min(SoleHeight(shoes[0]), SoleHeight(shoes[1]));
            float maxDrop = walking && speed >= 2.35f ? .045f : .10f;
            float correction = Mathf.Clamp(ground - sole, -maxDrop, .115f);
            SetBodyHeight(transform.InverseTransformVector(Vector3.up * correction).y);
        }

        private void ApplyArmoredGait(bool walking, float dt)
        {
            AimArmor(torso, 0, .53f, 23f);
            for (int side = 0; side < legs.Length; side++)
            {
                int direction = 1 + side * 4;
                AimArmor(legs[side], direction, .76f, 59f);
                AimArmor(shins[side], direction + 1, .82f, 63f);
                if (carriesStandard && side == 0)
                {
                    arms[side].localRotation = Quaternion.Euler(28f, -9f, -4f);
                    forearms[side].localRotation = Quaternion.identity;
                }
                else
                {
                    AimArmor(arms[side], direction + 2, .57f, 31f);
                    AimArmor(forearms[side], direction + 3, .62f, 36f);
                }
            }

            Vector3 right = BootContact(0);
            Vector3 left = BootContact(1);
            int lowerSide = right.y <= left.y ? 0 : 1;
            Vector3 lower = lowerSide == 0 ? right : left;
            Vector3 planted = groundedSide == 0 ? right : left;

            // A short, bounded plant adjustment keeps the visible boot from skating
            // without moving the actor's authored route or collisions.
            Vector3 targetDrift = Vector3.zero;
            if (walking && dt <= .15f)
            {
                if (groundedSide < 0 || (lowerSide != groundedSide && planted.y > lower.y + .035f))
                {
                    groundedSide = lowerSide;
                    planted = lower;
                    contactAt = lower + visualDrift;
                }
                targetDrift = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(contactAt - planted, Vector3.up), .115f);
            }
            else
                groundedSide = -1;

            visualDrift = Vector3.MoveTowards(visualDrift, targetDrift, dt * 2.8f);
            float rise = Mathf.Clamp(transform.position.y - lower.y, -.13f, .16f);
            SetBodyOffset(transform.InverseTransformVector(visualDrift + Vector3.up * rise));
        }

        private Vector3 BootContact(int side)
        {
            Vector3 toe = shins[side].TransformPoint(bootToe[side]);
            Vector3 heel = shins[side].TransformPoint(bootHeel[side]);
            Vector3 sole = (toe + heel) * .5f;
            sole.y = Mathf.Min(toe.y, heel.y);
            return sole;
        }

        private void AimArmor(Transform joint, int direction, float weight, float localLimit)
        {
            Quaternion change = Quaternion.FromToRotation(neutral[direction], importedDirections[direction]);
            Quaternion desired = transform.rotation * Quaternion.Slerp(Quaternion.identity, change, weight);
            joint.rotation = Quaternion.RotateTowards(joint.parent.rotation, desired, localLimit);
        }

        private void SetBodyHeight(float offset)
            => SetBodyOffset(Vector3.up * offset);

        private void SetBodyOffset(Vector3 offset)
        {
            torso.localPosition = torsoRestPosition + offset;
            for (int i = 0; i < legs.Length; i++)
                legs[i].localPosition = legRestPositions[i] + offset;
        }

        private void AimSegment(Transform joint, Vector3 restDirection, Vector3 actorDirection)
        {
            joint.rotation = transform.rotation * Quaternion.FromToRotation(restDirection, actorDirection);
        }

        private static float SoleHeight(Transform shoe)
        {
            Matrix4x4 shape = shoe.localToWorldMatrix;
            float radius = .5f * new Vector3(shape.m10, shape.m11, shape.m12).magnitude;
            return shape.m13 - radius;
        }

        private Vector3 Sample(float distance)
        {
            int upper = System.Array.BinarySearch(distances, distance);
            if (upper >= 0)
                return route[upper];
            upper = ~upper;
            float fraction = Mathf.InverseLerp(distances[upper - 1], distances[upper], distance);
            return Vector3.LerpUnclamped(route[upper - 1], route[upper], fraction);
        }

        private void Show(bool visible)
        {
            foreach (Renderer part in bodyParts)
                part.enabled = visible;
        }

        private static Quaternion Facing(Vector3 motion)
        {
            motion.y = 0f;
            return Quaternion.LookRotation(-motion);
        }
    }
}
