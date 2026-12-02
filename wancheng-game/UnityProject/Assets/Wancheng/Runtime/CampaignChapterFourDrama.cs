using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour
    {
        private static readonly Vector3 WoundPin = new Vector3(.13f, 1.23f, -.22f);
        private const float WoundedSettled = 1.14f;
        private Transform lodgedArrow;
        private Transform[] woundForeground;
        private Renderer[] woundedRenderers;
        private Quaternion woundEntryView, woundStandingRotation;
        private Vector3 woundEntryEye, woundMark, woundFallDirection, woundLeanSide;
        private float woundFocusAge, woundEntryFov;
        private bool woundFocusActive, woundArrowLaunched;

        private void BeginWoundedBeat()
        {
            woundEntryEye = Eye.transform.position;
            woundEntryView = Eye.transform.rotation;
            woundEntryFov = Eye.fieldOfView;
            woundFocusAge = injuryClock = 0f;
            woundFocusActive = true;
            woundArrowLaunched = false;
            CaptureCarrierLadder();
            var foreground = new List<Transform>(shields);
            foreach (ChapterArmyModel model in Field.Root.GetComponentsInChildren<ChapterArmyModel>(false))
            {
                Transform ally = model.transform;
                if (!model.IsDefender && ally != injury && ally != xu && Vector3.Dot(ally.up, Vector3.up) > .70f &&
                    Horizontal(ally.position - injury.position).sqrMagnitude < 36f && !foreground.Contains(ally))
                    foreground.Add(ally);
            }
            woundForeground = foreground.ToArray();
            woundMark = injury.position;
            woundLeanSide = Vector3.Cross(Vector3.up, originalCarryHeading).normalized;
            if (Vector3.Dot(woundLeanSide, woundMark - Feet) < 0f)
                woundLeanSide = -woundLeanSide;
            woundFallDirection = FindWoundFallDirection();
            woundStandingRotation = injury.rotation;
            woundedRenderers = injury.GetComponentsInChildren<Renderer>(false);
            SuppressAimHud(true);
            InteractionPoint(null);
            Hint(string.Empty);
        }

        private Vector3 FindWoundFallDirection()
        {
            Vector3 side = -Vector3.Cross(Vector3.up, originalCarryHeading).normalized;
            Vector3 eye = GetWoundEye(woundLeanSide);
            Vector3 first = (side * .86f - inward * .52f).normalized;
            foreach (Vector3 direction in new[]
            {
                first, (side * .40f - originalCarryHeading).normalized,
                (side * .40f + originalCarryHeading).normalized, side
            })
            {
                Vector3 landing = WoundLanding(woundMark, direction);
                if (!Physics.Linecast(eye, landing, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !Physics.Linecast(eye, landing - Vector3.up * .14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !Physics.CheckSphere(landing, .27f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !LadderOccludesWound(eye, landing))
                    return direction;
            }
            return first;
        }

        private static Vector3 WoundLanding(Vector3 spot, Vector3 knock) => spot + knock * 1.62f + Vector3.up * .53f;

        private Vector3 GetWoundEye(Vector3 side)
        {
            const float leanDistance = .47f;
            return Physics.SphereCast(woundEntryEye, .09f, side, out RaycastHit obstacle, leanDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? woundEntryEye + side * Mathf.Max(0f, obstacle.distance - .05f)
                : woundEntryEye + side * leanDistance;
        }

        private bool LadderOccludesWound(Vector3 from, Vector3 to)
        {
            const int steps = 22;
            for (int index = 1; index < steps; index++)
            {
                Vector3 point = ladder.InverseTransformPoint(Vector3.Lerp(from, to, index / (float)steps));
                if (Mathf.Abs(point.x) < .56f && Mathf.Abs(point.z) < .12f && point.y > -.11f && point.y < ladderLength + .16f)
                    return true;
            }
            return false;
        }

        private static bool CutsWoundView(Transform soldier, Vector3 eye, Vector3 target, float clearance)
        {
            Vector3 line = Horizontal(target - eye);
            if (line.sqrMagnitude < .01f)
                return false;
            float portion = Vector3.Dot(Horizontal(soldier.position - eye), line) / line.sqrMagnitude;
            if (portion <= -.07f || portion >= 1.04f)
                return false;
            Vector3 crossing = Vector3.Lerp(eye, target, portion);
            float level = crossing.y - soldier.position.y;
            return level > .03f && level < 1.87f &&
                Horizontal(crossing - soldier.position).sqrMagnitude < clearance * clearance;
        }

        private void ClearWoundedView(float dt)
        {
            Vector3 eye = GetWoundEye(woundLeanSide);
            Vector3 landing = WoundLanding(woundMark, woundFallDirection);
            Vector3 current = injury.TransformPoint(Vector3.up * 1.02f);
            foreach (Transform ally in woundForeground)
            {
                bool blocksLanding = CutsWoundView(ally, eye, landing, .73f);
                bool crowdsCasualty = WoundClearanceOffset(ally.position, out Vector3 stepAway);
                if (!crowdsCasualty && !blocksLanding && !CutsWoundView(ally, eye, current, .67f))
                    continue;
                Vector3 side = Vector3.Cross(Vector3.up, Horizontal((blocksLanding ? landing : current) - eye).normalized);
                float across = Vector3.Dot(ally.position - eye, side);
                Vector3 dodge = crowdsCasualty ? stepAway : side * Mathf.Sign(across);
                Vector3 next = Ground(ally.position + dodge * (3.15f * dt), .045f);
                if (Physics.CheckCapsule(next + Vector3.up * .31f, next + Vector3.up * 1.42f, .22f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    next = Ground(ally.position - dodge * (3.15f * dt), .045f);
                if (!Physics.CheckCapsule(next + Vector3.up * .31f, next + Vector3.up * 1.42f, .22f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    ally.position = next;
            }
        }

        private bool WoundClearanceOffset(Vector3 at, out Vector3 stepAway)
        {
            Vector3 baseOfFall = woundMark + woundFallDirection * .55f;
            Vector3 alongBody = Horizontal(at - baseOfFall);
            float part = Mathf.Clamp(Vector3.Dot(alongBody, woundFallDirection), -.16f, 1.74f);
            Vector3 offset = alongBody - woundFallDirection * part;
            stepAway = offset.sqrMagnitude > .005f ? offset.normalized : Vector3.Cross(Vector3.up, woundFallDirection);
            return offset.sqrMagnitude < .73f * .73f;
        }

        private void FrameWounded(float dt)
        {
            woundFocusAge += dt;
            if (!woundArrowLaunched && woundFocusAge >= .75f)
            {
                // Give the player time to see the standing comrade before the shot breaks the moment.
                woundArrowLaunched = true;
                LaunchWoundedArrow(injury.TransformPoint(WoundPin), WoundedImpact);
            }

            if (woundVisible)
            {
                HoldWoundedPose(dt);
                LowerCarrierLadder();
            }
            HoldDroppedLadder();

            ClearWoundedView(dt);
            float release = woundVisible ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.79f, 2.39f, injuryClock)) : 0f;
            float focus = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .57f, woundFocusAge)) * (1f - release);
            float reachesDown = (woundVisible ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, 1.04f, injuryClock)) : 0f) * focus;
            Vector3 eye = Vector3.Lerp(woundEntryEye, GetWoundEye(woundLeanSide), focus) - Vector3.up * (.13f * reachesDown);
            Vector3 aim = injury.TransformPoint(new Vector3(0f, 1.02f, 0f));
            Quaternion observed = Quaternion.LookRotation(aim - eye);
            Quaternion view = Quaternion.Slerp(woundEntryView, observed, focus);
            SetCamera(eye, eye + view * Vector3.forward * 5f);
            Eye.fieldOfView = Mathf.Lerp(woundEntryFov, woundEntryFov - 7f, focus);
            if (release < .999f)
                return;

            Eye.fieldOfView = woundEntryFov;
            PlacePlayer(Feet, woundEntryEye + woundEntryView * Vector3.forward * 7f);
            SuppressAimHud(false);
            ladderSolid.enabled = true;
            Physics.SyncTransforms();
            woundHelpFeet = FindWoundedHelpFeet();
            woundFocusActive = false;
        }

        private void WoundedImpact()
        {
            woundVisible = true;
            injuryClock = 0f;
            // The reaction clip is sampled directly throughout the fall, including while the rig is sideways.
            if (injury.TryGetComponent(out ChapterFigureMotion motion))
                motion.enabled = false;
            lodgedArrow = Field.Group("伤兵铠甲上的箭", WoundPin, injury);
            Material feather = Field.Tint("#c6bca0", .11f);
            Vector3 tail = new Vector3(-.07f, .04f, -.58f);
            Field.Beam("卡在甲片间的箭杆", Vector3.zero, tail, new Vector2(.022f, .022f), Field.DarkWood, false, lodgedArrow);
            Field.Beam("浅色箭羽", tail, tail * .76f, new Vector2(.052f, .024f), feather, false, lodgedArrow);
            Effect("shield-contact", .67f);
        }

        private void HoldWoundedPose(float dt)
        {
            injuryClock += dt;
            float buckles = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.19f, .56f, injuryClock));
            float drops = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.53f, WoundedSettled, injuryClock));
            float flinch = Mathf.Sin(Mathf.PI * Mathf.Clamp01(injuryClock / .31f));
            float breath = drops * Mathf.Sin(injuryClock * 3.1f) * .009f;
            Vector3 point = woundMark + woundFallDirection * (.19f * buckles + .41f * drops) +
                Vector3.up * (-.24f * buckles + .53f * drops + breath);
            Quaternion topple = Quaternion.AngleAxis(8f * flinch + 25f * buckles + 55f * drops,
                Vector3.Cross(Vector3.up, woundFallDirection));
            injury.SetPositionAndRotation(point, topple * woundStandingRotation);
            if (injuryClock < .32f)
                ChapterFigureMotion.Guard(injury, "Hit_Chest", injuryClock / .34f, 1f, null);
            else
                ChapterFigureMotion.Guard(injury, "Fixing_Kneeling", .23f + buckles * .25f, (1f - drops * .71f) * .94f, null);
            if (drops < .35f)
                return;

            float bottom = float.PositiveInfinity;
            foreach (Renderer piece in woundedRenderers)
                if (piece.enabled && piece.gameObject.activeInHierarchy)
                    bottom = Mathf.Min(bottom, piece.bounds.min.y);
            float ground = Ground(point, .026f).y;
            if (bottom < ground)
                injury.position += Vector3.up * Mathf.Min(.26f, ground - bottom);
        }
    }
}
