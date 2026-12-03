using UnityEngine;

namespace Wancheng
{
    [DefaultExecutionOrder(100)]
    internal sealed class ChapterFigureMotion : MonoBehaviour
    {
        private Transform torso, head;
        private Transform[] arms, forearms, thighs, shins;
        private Vector3[] hipBase, armAxes, forearmAxes;
        private Vector3 chestBase;
        private float rhythm;
        private int style;
        private bool usesArmoredStance, hasPreviousFeet, keepsWeaponUpright;
        private Vector3 previousFeet;
        private float gaitPhase, gaitWeight;
        private ChapterImportedLocomotion.Clip walk;
        private ChapterImportedLocomotion.Clip requestedTake, activeTake;
        private float requestedPhase, requestedWeight, activeWeight, activePhase;
        private int requestedFrame = -1;
        private readonly Vector3[] directions = new Vector3[ChapterImportedLocomotion.DirectionsPerFrame];

        internal string ActiveImportedClip { get; private set; } = string.Empty;

        internal void Configure(Transform chest, Transform face, Transform[] shoulders, float timeOffset)
        {
            torso = chest;
            head = face;
            arms = shoulders;
            chestBase = chest.localPosition;
            rhythm = timeOffset;
        }

        internal void SetGreeting() { style = 1; }
        internal void SetWorking() { style = 2; }
        internal void UseArmoredStance(Transform[] upperLegs, Transform[] lowerArms, bool holdsSpear)
        {
            usesArmoredStance = true;
            keepsWeaponUpright = holdsSpear;
            thighs = upperLegs;
            forearms = lowerArms;
            shins = new[] { thighs[0].GetChild(1), thighs[1].GetChild(1) };
            hipBase = new[] { thighs[0].localPosition, thighs[1].localPosition };
            armAxes = new[] { new Vector3(-.06f, -.19f, .025f), new Vector3(.06f, -.19f, .025f) };
            forearmAxes = new[] { new Vector3(-.02f, -.12f, -.075f), new Vector3(.085f, -.12f, -.075f) };
            walk = ChapterImportedLocomotion.Find("Walk_Formal_Loop");
            gaitPhase = Mathf.Repeat(rhythm * .37f, 1f);
        }

        internal static void Imported(Transform actor, string key, float phase, float weight = 1f)
        {
            if (actor == null || !actor.TryGetComponent(out ChapterFigureMotion motion) || !motion.usesArmoredStance)
                return;

            motion.requestedTake = ChapterImportedLocomotion.Find(key);
            motion.requestedPhase = phase;
            motion.requestedWeight = Mathf.Clamp01(weight);
            motion.requestedFrame = Time.frameCount;
        }

        // Guards are timed by the encounter. Sampling only on its ticks keeps the complete body
        // pose stable while waiting, and the authored shoulder continues to carry the blade.
        internal static void Guard(Transform actor, string key, float phase, float weight, Transform weaponArm)
        {
            if (actor == null || !actor.TryGetComponent(out ChapterFigureMotion motion) || !motion.usesArmoredStance)
                return;
            var clip = ChapterImportedLocomotion.Find(key);
            if (clip == null)
                return;

            motion.ResetArmoredJoints(weaponArm);
            motion.SetArmoredStance(0f, weaponArm);
            motion.ApplyTake(clip, phase, Mathf.Clamp01(weight), weaponArm);
            motion.ActiveImportedClip = clip.name;
        }

        private void LateUpdate()
        {
            float t = Time.time + rhythm;
            if (usesArmoredStance)
            {
                UpdateArmoredStance(t);
                return;
            }

            torso.localPosition = chestBase + Vector3.up * Mathf.Sin(t * 2.1f) * .012f;
            head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * 3.5f, Mathf.Sin(t * .67f) * 13f, Mathf.Sin(t) * 2f);
            float flex = style == 2 ? 64f + Mathf.Sin(t * 4f) * 8f : style == 1 ? 28f + Mathf.Sin(t * 2.2f) * 15f : 9f;
            arms[0].localRotation = Quaternion.Euler(flex,style == 2 ? -35f : -3f,Mathf.Sin(t * 1.19f) * 3.5f);
            arms[1].localRotation = Quaternion.Euler(style == 2 ? 72f + Mathf.Sin(t * 5f) * 8f : 7f,style == 2 ? 17f : 2f,2f);
        }

        private void UpdateArmoredStance(float time)
        {
            if (Time.deltaTime <= 0f)
                return;

            Vector3 now = transform.position;
            Vector3 travel = hasPreviousFeet ? Vector3.ProjectOnPlane(now - previousFeet, Vector3.up) : Vector3.zero;
            hasPreviousFeet = true;
            previousFeet = now;
            float distance = travel.magnitude;
            bool upright = Vector3.Dot(transform.up, Vector3.up) > .65f;
            if (!upright)
            {
                gaitWeight = activeWeight = 0f;
                ResetArmoredJoints(null);
                SetArmoredStance(0f, null);
                ActiveImportedClip = string.Empty;
                return;
            }

            float speed = distance <= .85f ? distance / Time.deltaTime : 0f;
            float wanted = Mathf.InverseLerp(.05f, .65f, speed);
            gaitWeight = Mathf.MoveTowards(gaitWeight, wanted, Time.deltaTime * (wanted > gaitWeight ? 7f : 5f));
            if (walk != null && speed > .05f)
            {
                float travelSign = Vector3.Dot(travel, transform.forward) > 0f ? -1f : 1f;
                gaitPhase += travelSign * distance / (walk.stride * Mathf.Max(.1f, transform.lossyScale.y));
                gaitPhase = Mathf.Repeat(gaitPhase, 1f);
            }

            bool hasRequestedTake = requestedFrame == Time.frameCount && requestedTake != null;
            if (hasRequestedTake)
            {
                if (activeTake != requestedTake)
                    activeWeight = 0f;
                activeTake = requestedTake;
                activePhase = requestedPhase;
            }
            activeWeight = Mathf.MoveTowards(activeWeight, hasRequestedTake ? requestedWeight : 0f, Time.deltaTime * 8f);

            ResetArmoredJoints(null);
            SetArmoredStance(time, null);
            ActiveImportedClip = string.Empty;
            if (walk != null && gaitWeight > .01f)
            {
                ApplyTake(walk, gaitPhase, gaitWeight * .87f, null);
                ActiveImportedClip = walk.name;
            }
            if (activeWeight > .01f && activeTake != null)
            {
                ApplyTake(activeTake, activePhase, activeWeight, null);
                ActiveImportedClip = activeTake.name;
            }
        }

        private void ResetArmoredJoints(Transform weaponArm)
        {
            torso.localRotation = Quaternion.identity;
            for (int side = 0; side < 2; side++)
            {
                thighs[side].localPosition = hipBase[side];
                thighs[side].localRotation = Quaternion.identity;
                shins[side].localRotation = Quaternion.identity;
                if (arms[side] != weaponArm)
                    forearms[side].localRotation = Quaternion.identity;
            }
        }

        private void SetArmoredStance(float time, Transform weaponArm)
        {
            torso.localPosition = chestBase + Vector3.up * (Mathf.Sin(time * 2.1f) * .009f);
            head.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.4f) * 3.5f, Mathf.Sin(time * .67f) * 13f, Mathf.Sin(time) * 2f);
            // The supplied sculpture already bends its elbows in the bind pose.
            float right = style == 2 ? 40f + Mathf.Sin(time * 4f) * 8f : style == 1 ? 5f + Mathf.Sin(time * 2.2f) * 10f : -20f;
            float left = style == 2 ? 37f + Mathf.Sin(time * 5f) * 8f : -24f;
            if (arms[0] != weaponArm)
                arms[0].localRotation = Quaternion.Euler(right, style == 2 ? -27f : -3f, 4f + Mathf.Sin(time * 1.19f) * 3f);
            if (arms[1] != weaponArm)
                arms[1].localRotation = Quaternion.Euler(left, style == 2 ? 14f : 2f, style == 2 ? -6f : -24f);
        }

        private void ApplyTake(ChapterImportedLocomotion.Clip clip, float phase, float weight, Transform weaponArm)
        {
            clip.Sample(phase, directions);
            Aim(torso, Vector3.up, directions[0], weight * .62f);
            bool staysPlanted = clip.name == "Idle_Talking_Loop" || clip.name == "Hit_Chest";
            for (int side = 0; side < 2; side++)
            {
                int pair = 1 + side * 4;
                if (!staysPlanted)
                {
                    float legWeight = clip.name == "Sword_Attack" ? weight * .58f : weight;
                    Aim(thighs[side], Vector3.down, directions[pair], legWeight);
                    Aim(shins[side], Vector3.down, directions[pair + 1], legWeight);
                }
                if (arms[side] == weaponArm || (side == 0 && keepsWeaponUpright))
                    continue;

                float armWeight = clip.name == "Walk_Formal_Loop" ? weight * .48f : weight * .74f;
                Aim(arms[side], armAxes[side], directions[pair + 2], armWeight);
                Aim(forearms[side], forearmAxes[side], directions[pair + 3], armWeight);
            }

            if (!staysPlanted)
            {
                // Each frame brings the lowest boot back toward the authored root's contact plane.
                float lowest = Mathf.Min(BootHeight(0), BootHeight(1));
                Vector3 offset = Vector3.up * Mathf.Clamp(.015f - lowest, -.07f, .055f) * weight;
                torso.localPosition += offset;
                for (int side = 0; side < 2; side++)
                    thighs[side].localPosition += offset;
            }
        }

        private float BootHeight(int side) => transform.InverseTransformPoint(shins[side].TransformPoint(new Vector3(0f, -.35f, -.035f))).y;

        private void Aim(Transform joint, Vector3 restDirection, Vector3 actorDirection, float weight)
        {
            Quaternion target = Quaternion.FromToRotation(joint.TransformDirection(restDirection), transform.TransformDirection(actorDirection)) * joint.rotation;
            joint.rotation = Quaternion.Slerp(joint.rotation, target, weight);
        }
    }
}
