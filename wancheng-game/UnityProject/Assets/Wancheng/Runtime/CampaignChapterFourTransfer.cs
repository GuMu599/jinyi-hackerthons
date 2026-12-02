using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour
    {
        private Vector3 originalCarryRear, originalCarryHeading, originalCarryOrigin, originalCarryGoal;
        private Vector3 originalLadderFront, droppedRear, woundHelpFeet;
        private Vector3? carryRejoinPoint;
        private float originalCarrierWalked, originalCarryStalled;
        private bool originalCarrierPrepared, originalLadderLowered;
        private CarrierArm originalArm, frontArm, frontFreeArm;
        private Transform helpingArm;
        private Vector3 helpEntryEye;
        private Quaternion helpEntryView;
        private float helpAge;

        private sealed class CarrierArm
        {
            internal readonly Transform Shoulder, Elbow;
            internal readonly Renderer Hand;

            internal CarrierArm(Renderer hand)
            {
                Hand = hand;
                Elbow = hand.transform.parent;
                Shoulder = Elbow.parent;
            }

            internal void Reach(Vector3 target, Vector3 elbowSide)
            {
                Vector3 upper = Elbow.position - Shoulder.position;
                Vector3 lower = Hand.bounds.center - Elbow.position;
                float upperLength = upper.magnitude;
                float lowerLength = lower.magnitude;
                Vector3 reach = target - Shoulder.position;
                if (reach.sqrMagnitude < .0005f || upperLength < .01f || lowerLength < .01f)
                    return;

                Vector3 direction = reach.normalized;
                float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f, upperLength + lowerLength - .001f);
                float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
                float away = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                Vector3 bend = Vector3.ProjectOnPlane(elbowSide, direction).normalized;
                Vector3 elbow = direction * along + bend * away;
                Shoulder.rotation = Quaternion.FromToRotation(upper, elbow) * Shoulder.rotation;
                lower = Hand.bounds.center - Elbow.position;
                Vector3 wrist = target - Elbow.position;
                if (wrist.sqrMagnitude > .0005f)
                    Elbow.rotation = Quaternion.FromToRotation(lower, wrist) * Elbow.rotation;
            }
        }

        private float OriginalCarryProgress => Mathf.Clamp01(originalCarrierWalked /
            Mathf.Max(.7f, Horizontal(originalCarryGoal - originalCarryOrigin).magnitude));
        private Vector3 OriginalCarrierFollowPoint => Ground(originalCarryRear - originalCarryHeading * 1.85f, .035f);
        private Vector3 WoundedHelpPoint => injury.TransformPoint(new Vector3(.055f, 1.03f, -.06f));
        private Vector3 WoundedHelpFeet => woundHelpFeet;
        private Vector3 TransferHeading => originalCarryHeading;
        private Vector3 TransferGrip => droppedRear + originalCarryHeading * .13f + Vector3.up * .05f;
        private Vector3 TransferFeet => Ground(droppedRear - originalCarryHeading * CarryRearOffset, .035f);

        private void PrepareOriginalCarrier()
        {
            if (originalCarrierPrepared)
                return;
            originalCarrierPrepared = true;
            originalCarryOrigin = originalCarryRear = rearGrip;
            originalCarryHeading = carryDirection;
            float lead = Mathf.Clamp(travelToOpening * .49f - .48f, 2.12f, 3.95f);
            Vector3 approach = Horizontal(opening - initialLadderHandler).normalized;
            originalCarryGoal = Ground(originalCarryRear + approach * lead, CarryHeight + .035f);
            originalArm = FindCarrierArm(injury, "RightHand");
            frontArm = FindCarrierArm(xu, "LeftHand");
            frontFreeArm = FindCarrierArm(xu, "RightHand");
            if (injury.TryGetComponent(out ChapterFigureMotion rearMotion))
                rearMotion.enabled = false;
            if (xu.TryGetComponent(out ChapterFigureMotion frontMotion))
                frontMotion.enabled = false;
            SampleCarrierPair(originalCarryRear, originalCarryHeading, PackedScale, 0f);
        }

        private static CarrierArm FindCarrierArm(Transform actor, string side)
        {
            if (!actor.TryGetComponent(out ChapterArmyModel model))
                return null;
            foreach (Renderer piece in model.VisibleRenderers)
                if (piece.name == side)
                    return new CarrierArm(piece);
            return null;
        }

        private void FrameOriginalCarrierLift(Vector3 rear, Vector3 direction, float scale, float phase)
        {
            SetLadderPose(rear, direction, scale);
            if (phase > 0f)
                SampleCarrierPair(rear, direction, scale, 0f);
        }

        private bool LeadWithOriginalCarrier(float dt, bool move)
        {
            Vector3 towardGoal = Horizontal(originalCarryGoal - originalCarryRear);
            if (move && towardGoal.sqrMagnitude > .018f &&
                Horizontal(Feet - originalCarryRear).sqrMagnitude < 4.30f * 4.30f)
            {
                float step = Mathf.Min(towardGoal.magnitude, dt * 1.53f);
                Vector3 heading = Vector3.RotateTowards(originalCarryHeading, towardGoal.normalized, dt * .58f, 0f).normalized;
                Vector3 next = Ground(originalCarryRear + towardGoal.normalized * step, CarryHeight + .035f);
                if (!LadderFits(next, heading))
                    TryCarrierDetour(step, towardGoal.normalized, out next, out heading);
                // Stop on the approach side of a pinch point while the supported ladder can still be lowered.
                if (originalCarrierWalked >= .55f && CanLowerCarrierLadder(originalCarryRear, originalCarryHeading) &&
                    !CanLowerCarrierLadder(next, heading))
                {
                    next = originalCarryRear;
                    heading = originalCarryHeading;
                }

                float traveled = Horizontal(next - originalCarryRear).magnitude;
                originalCarryRear = next;
                originalCarryHeading = heading;
                originalCarrierWalked += traveled;
                originalCarryStalled = traveled > .001f ? 0f : originalCarryStalled + dt;
            }

            currentCarryDirection = originalCarryHeading;
            SetLadderPose(originalCarryRear, originalCarryHeading, PackedScale);
            SampleCarrierPair(originalCarryRear, originalCarryHeading, PackedScale, originalCarrierWalked * .93f);
            bool atStop = towardGoal.sqrMagnitude <= .06f || (originalCarrierWalked >= .55f && originalCarryStalled > .82f);
            float distance = Horizontal(injury.position - Feet).magnitude;
            return atStop && CanLowerCarrierLadder(originalCarryRear, originalCarryHeading) &&
                distance >= 1.03f && distance <= 4.05f &&
                !Physics.Linecast(Eye.transform.position, injury.position + Vector3.up * 1.13f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void TryCarrierDetour(float distance, Vector3 toward, out Vector3 rear, out Vector3 heading)
        {
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            rear = originalCarryRear;
            heading = originalCarryHeading;
            for (int flank = -1; flank <= 1; flank++)
            {
                Vector3 detour = (toward + side * (.72f * flank)).normalized;
                Vector3 next = Ground(originalCarryRear + detour * distance, CarryHeight + .035f);
                if (LadderFits(next, heading))
                {
                    rear = next;
                    return;
                }
            }
        }

        private void SampleCarrierPair(Vector3 rear, Vector3 heading, float scale, float stride)
        {
            Vector3 right = Vector3.Cross(Vector3.up, heading).normalized;
            Vector3 rearHold = rear + heading * .24f - right * .405f + Vector3.up * .024f;
            Vector3 frontHold = rear + heading * (ladderLength * scale - .24f) + right * .405f + Vector3.up * .024f;
            SetNpcLadderHand(injury, originalArm, rearHold, heading, -right, stride);
            SetNpcLadderHand(xu, frontArm, frontHold, heading, right, stride + .34f);
        }

        private void SetNpcLadderHand(Transform actor, CarrierArm arm, Vector3 grip, Vector3 heading, Vector3 outward, float stride)
        {
            Vector3 feet = Ground(grip + outward * .36f - heading * .19f, .035f);
            actor.SetPositionAndRotation(feet, Quaternion.Euler(0f, Facing(heading), 0f));
            ChapterFigureMotion.Guard(actor, "Walk_Formal_Loop", stride, .43f, null);
            arm?.Reach(grip, Vector3.down + outward * .32f);
        }

        private void CaptureCarrierLadder()
        {
            originalCarryRear = ladder.position;
            droppedRear = originalCarryRear;
            originalLadderFront = originalCarryRear + ladder.up * (ladderLength * PackedScale);
        }

        private void LowerCarrierLadder()
        {
            float release = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .67f, injuryClock));
            CarrierDropPose(originalCarryRear, originalLadderFront, originalCarryHeading, release, out Vector3 rear, out Vector3 axis);
            if (!LadderFits(rear, axis))
                return;
            droppedRear = rear;
            SetLadderPose(rear, axis, PackedScale);
            if (!originalLadderLowered && release >= .999f)
            {
                originalLadderLowered = true;
                Effect("steps", .42f);
            }
        }

        private bool CanLowerCarrierLadder(Vector3 rear, Vector3 heading)
        {
            Vector3 head = rear + heading * (ladderLength * PackedScale);
            for (int index = 1; index <= 5; index++)
            {
                CarrierDropPose(rear, head, heading, index / 5f, out Vector3 dropped, out Vector3 tilt);
                if (!LadderFits(dropped, tilt))
                    return false;
            }
            return true;
        }

        private void CarrierDropPose(Vector3 carriedRear, Vector3 front, Vector3 heading, float release,
            out Vector3 rear, out Vector3 axis)
        {
            float length = ladderLength * PackedScale;
            float floor = Ground(carriedRear, .24f).y;
            float height = Mathf.Clamp(front.y - Mathf.Lerp(carriedRear.y, floor, release), 0f, length - .08f);
            float span = Mathf.Sqrt(length * length - height * height);
            rear = front - heading * span - Vector3.up * height;
            axis = (front - rear).normalized;
        }

        private void HoldDroppedLadder()
        {
            Vector3 right = Vector3.Cross(Vector3.up, originalCarryHeading).normalized;
            Vector3 grip = originalLadderFront - ladder.up * .24f + right * .405f + Vector3.up * .024f;
            SetNpcLadderHand(xu, frontArm, grip, originalCarryHeading, right, .34f);
        }

        private Vector3 FindWoundedHelpFeet()
        {
            Vector3 point = WoundedHelpPoint;
            Vector3 approach = Horizontal(Feet - point).normalized;
            if (approach.sqrMagnitude < .05f)
                approach = -originalCarryHeading;
            foreach (float distance in new[] { .93f, 1.14f, 1.44f })
            {
                for (int index = 0; index < 8; index++)
                {
                    float angle = index == 0 ? 0f : (index % 2 == 1 ? 1f : -1f) * ((index + 1) / 2) * 45f;
                    Vector3 feet = Ground(point + Quaternion.AngleAxis(angle, Vector3.up) * approach * distance, .04f);
                    if (!Physics.CheckCapsule(feet + Vector3.up * .34f, feet + Vector3.up * 1.40f, .28f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                        !Physics.Linecast(feet + Vector3.up * 1.65f, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        return feet;
                }
            }
            return Ground(point + approach * 1.18f, .035f);
        }

        private void PlanCarryRejoin(Vector3 from, Vector3 heading)
        {
            carryRejoinPoint = null;
            Vector3 towardGate = Horizontal(opening - from).normalized;
            if (ClearRunAhead(from, heading, towardGate))
                return;

            Vector3 right = Vector3.Cross(Vector3.up, heading).normalized;
            Vector3 side = right * Mathf.Sign(Vector3.Dot(opening - from, right));
            foreach (float back in new[] { 0f, .32f, .65f })
            {
                foreach (float offset in new[] { .55f, .84f, 1.16f, 1.52f, 1.91f })
                {
                    Vector3 merge = Ground(from + side * offset - heading * back, .035f);
                    Vector3 afterMerge = Horizontal(opening - merge).normalized;
                    if (ClearCarrySegment(from, merge, heading) && ClearRunAhead(merge, heading, afterMerge))
                    {
                        carryRejoinPoint = merge;
                        return;
                    }
                }
            }
        }

        private bool ClearRunAhead(Vector3 from, Vector3 heading, Vector3 forward)
        {
            Vector3 target = Ground(from + forward * 1.30f, .035f);
            return LadderFits(CarryRear(from, forward), forward) &&
                ClearCarrySegment(from, target, heading) && ClearCarrySegment(from, target, forward);
        }

        private bool ClearCarrySegment(Vector3 from, Vector3 to, Vector3 heading)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(Horizontal(to - from).magnitude / .15f));
            for (int index = 1; index <= samples; index++)
            {
                Vector3 feet = Ground(Vector3.Lerp(from, to, index / (float)samples), .035f);
                if (Physics.CheckCapsule(feet + Vector3.up * .34f, feet + Vector3.up * 1.42f, .27f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    !LadderFits(CarryRear(feet, heading), heading))
                    return false;
            }
            return true;
        }

        private void BeginHelping()
        {
            helpAge = 0f;
            helpEntryEye = Eye.transform.position;
            helpEntryView = Eye.transform.rotation;
            SuppressAimHud(true);
            if (helpingArm == null)
                BuildHelpingArm();
        }

        private bool FrameHelping(float dt)
        {
            helpAge += dt;
            HoldDroppedLadder();
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, .38f, helpAge));
            float drawBack = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1.04f, helpAge));
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.93f, 1.40f, helpAge));
            Vector3 eye = helpEntryEye - Vector3.up * (.26f * reach * (1f - settle));
            Vector3 toWounded = WoundedHelpPoint - eye;
            Vector3 towardXu = xu.position + Vector3.up * 1.38f;
            Vector3 aim = Vector3.Lerp(eye + toWounded, towardXu, .41f * drawBack * (1f - settle));
            Quaternion camera = Quaternion.Slerp(helpEntryView, Quaternion.LookRotation(aim - eye), reach * (1f - settle));
            SetCamera(eye, eye + camera * Vector3.forward * 5f);
            if (helpAge >= .47f && helpAge <= 1.15f)
            {
                Vector3 toPlayer = Horizontal(Feet - xu.position).normalized;
                frontFreeArm?.Reach(xu.position + Vector3.up * 1.47f + toPlayer * .35f, Vector3.down);
            }
            ShowHelpingArm(reach * (1f - drawBack));

            if (helpAge < 1.40f)
                return false;
            PlacePlayer(Feet, helpEntryEye + helpEntryView * Vector3.forward * 6f);
            SuppressAimHud(false);
            return true;
        }

        private void FrameHandoffGrip(float phase)
        {
            if (helpingArm == null)
                BuildHelpingArm();
            float hand = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.31f, .58f, phase)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.78f, 1f, phase)));
            ShowHelpingArm(hand);
        }

        private void RestoreCarrierAnimation()
        {
            if (xu.TryGetComponent(out ChapterFigureMotion motion))
                motion.enabled = true;
            if (helpingArm != null)
                helpingArm.gameObject.SetActive(false);
        }

        private void BuildHelpingArm()
        {
            helpingArm = Field.Group("丁进 · 伸手扶住同袍", Vector3.zero);
            Material sleeve = Field.Tint("#5b6252", .17f);
            Material wrap = Field.Tint("#625143", .17f);
            Material skin = Field.Tint("#b48970", .21f);
            Field.Beam("粗布袖", new Vector3(.055f, -.068f, -.36f), Vector3.back * .052f,
                new Vector2(.118f, .10f), sleeve, false, helpingArm);
            Field.Beam("绑腕", Vector3.back * .078f, Vector3.back * .025f,
                new Vector2(.083f, .072f), wrap, false, helpingArm);
            Field.Beam("露出的手背", Vector3.back * .021f, Vector3.forward * .05f,
                new Vector2(.080f, .045f), skin, false, helpingArm);
            for (int finger = 0; finger < 4; finger++)
            {
                float x = .029f - finger * .018f;
                float tip = .102f - Mathf.Abs(finger - 1) * .011f;
                Field.Beam("扶人的手指", new Vector3(x, -.005f, .039f), new Vector3(x, -.014f, tip),
                    new Vector2(.017f, .019f), skin, false, helpingArm);
            }
            Field.Beam("张开的拇指", new Vector3(-.033f, -.012f, .009f), new Vector3(-.061f, -.022f, .057f),
                new Vector2(.021f, .022f), skin, false, helpingArm);
            helpingArm.gameObject.SetActive(false);
        }

        private void ShowHelpingArm(float amount)
        {
            helpingArm.gameObject.SetActive(amount > .035f);
            if (amount <= .035f)
                return;
            Transform camera = Eye.transform;
            Vector3 point = camera.TransformPoint(new Vector3(.24f - amount * .105f, -.36f + amount * .192f, .34f + amount * .23f));
            helpingArm.SetPositionAndRotation(point, camera.rotation * Quaternion.Euler(18f, -22f, -26f));
        }
    }
}
