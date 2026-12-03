using System;
using System.Collections;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFive
    {
        private const float TrialStep = .05f;

        internal IEnumerator RunAcceptance(Action<string> log, Action<string> capture)
        {
            EnableQa();
            TrialCheck(part == Part.Ladder && CurrentObjective.StartsWith("任务七", StringComparison.Ordinal) &&
                 (Incoming?.Ladder == null || ladder.gameObject == Incoming.Ladder),
                "Q7 opens at the erected ladder, retaining the incoming ladder if provided.", log);
            int arrowsAtFoot = wallArrows.Launched;
            Vector3 rung = foot + Vector3.up * .87f;
            TrialUntil(() => part == Part.Climb, 5f, () =>
            {
                QaAim(rung);
                QaTick(TrialStep, new CampaignInput(Vector2.up, pressedUse: true));
            }, "approach the ladder and press E");

            TrialRun(1f, new CampaignInput(Vector2.up, pressedUse: true));
            TrialCheck(part == Part.Climb && level > .11f && level < .17f && Eye.transform.position.y < foot.y + 1.25f,
                "W climbs through the ladder-foot camera, and E cannot crest below the top.", log);
            float heldHeight = level;
            Quaternion facing = Eye.transform.rotation;
            TrialRun(.45f, new CampaignInput(Vector2.zero, new Vector2(-2.6f, 0)));
            TrialCheck(Mathf.Abs(heldHeight - level) < .001f && Quaternion.Angle(facing, Eye.transform.rotation) > 14f,
                "Releasing W holds the rung while looking left remains controllable.", log);
            TrialRun(.26f, new CampaignInput(Vector2.down));
            TrialCheck(level < heldHeight - .025f, "S moves back down the same ladder.", log);
            TrialUntil(() => lowerCue, 4f, () => QaTick(TrialStep, new CampaignInput(Vector2.up)), "hear the left-side impact");
            TrialCheck(LeftCueActive(), "The left-side impact plays with the upper soldier's authored warning.", log);
            yield return new WaitForEndOfFrame();
            capture("05-01-ladder-left");

            TrialUntil(() => middleCue, 6f, () => QaTick(TrialStep, new CampaignInput(Vector2.up)), "climb to the right-side defence");
            TrialRun(.47f, new CampaignInput(Vector2.zero, new Vector2(5.1f, 0)));
            TrialCheck(climbLook > 10f && CurrentHint.Contains("右上") && Eye.transform.position.y < foot.y + 1.3f,
                "The second cue gives a readable right-side direction while camera height stays at the foot.", log);
            yield return new WaitForEndOfFrame();
            capture("05-02-ladder-right");

            TrialUntil(() => level >= 1f && crestCue, 12f,
                () => QaTick(TrialStep, new CampaignInput(Vector2.up)), "reach the ledge with the forward cue");
            TrialCheck(part == Part.Climb && !CurrentObjective.Contains("任务八"),
                "Reaching the lip alone leaves Q7 in progress.", log);
            TrialCheck(wallArrows.Launched > arrowsAtFoot && wallArrows.VisibleBowmen > 0,
                "Visible wall archers keep shooting during the ladder climb.", log);
            TrialUntil(() => ledgePause >= .42f, 1f, () => QaTick(TrialStep), "wait for space at the ledge");
            QaTick(TrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            TrialRun(.38f);
            TrialCheck(part == Part.Crest && Eye.transform.position.y < foot.y + 1.3f &&
                Vector3.Dot(ding.position - lip, inward) < 0f && !CurrentObjective.Contains("任务八"),
                "The climber lifts above the outside ledge before crossing, with the camera still at the ladder foot.", log);
            yield return new WaitForEndOfFrame();
            capture("05-03a-crest-before-crossing");
            TrialUntil(() => part == Part.HoldOff, 2f, () => QaTick(TrialStep), "land on the deck");
            TrialCheck(part == Part.HoldOff && Mathf.Abs(Feet.y - lip.y) < .18f &&
                Eye.transform.position.y > lip.y + 1.3f && CurrentObjective.StartsWith("任务八", StringComparison.Ordinal),
                "E crests onto the physical wall, restores first person, and publishes Q8.", log);
            Vector3 approachingFrom = wallDefender.position;
            TrialRun(.48f);
            TrialCheck(Vector3.Distance(wallDefender.position, approachingFrom) > .25f && CurrentHint.Contains("逼近"),
                "Landing gives the approaching defender its own readable beat before the guard prompt.", log);
            TrialRun(.60f);
            yield return new WaitForEndOfFrame();
            capture("05-03-wall-reached");

            Vector3 waitingAt = wallDefender.position;
            TrialRun(1.3f);
            TrialCheck(part == Part.HoldOff && !defended && wallDefender.position == waitingAt,
                "The near defender holds his encounter pose while the player has not answered.", log);
            QaAim(wallDefender.position + Vector3.up * 1.15f);
            TrialRun(.32f, new CampaignInput(Vector2.zero, guard: true));
            TrialCheck(part == Part.HoldOff && defended && wallDefender.position == waitingAt,
                "Guard checks the weapon but the defender still occupies the ladder approach.", log);
            TrialRun(.95f, new CampaignInput(Vector2.zero, strike: true));
            TrialCheck(part == Part.ReachHand && Vector3.Distance(wallDefender.position, waitingAt) > 1.7f,
                "The follow-up push drives him out of reach without resetting the encounter.", log);

            QaAim(HandPoint);
            QaTick(TrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            TrialCheck(part == Part.ReachHand, "The hand interaction waits until the player leaves the ladder mouth.", log);
            QaAim(Eye.transform.position - inward * 3f);
            TrialRun(.65f, new CampaignInput(Vector2.up, sprint: true));
            TrialCheck(Vector3.Dot(Feet - lip, inward) >= .38f && Mathf.Abs(Feet.y - lip.y) < .18f,
                "Sprinting toward the angled ladder edge keeps the player's capsule on the wall deck.", log);
            TrialWalkTo(OnWall(1.02f, .99f));
            TrialUntil(() => part == Part.Pull, 2.6f, () =>
            {
                QaAim(HandPoint);
                QaTick(TrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            }, "step to the side and reach for Xu Zhi");
            TrialRun(.42f);
            Vector3 hand = xu.position;
            TrialRun(.32f, new CampaignInput(Vector2.zero, new Vector2(0f, -4f), holdingStrike: true));
            TrialCheck(pull == 0f && xu.position == hand && DragProgress == 0f,
                "A downwards drag leaves Xu Zhi holding the ledge.", log);
            TrialRun(.16f, new CampaignInput(Vector2.zero, new Vector2(.7f, 3.3f), holdingStrike: true));
            float partial = pull;
            TrialRun(.29f);
            TrialCheck(partial > .15f && partial < .8f && pull == partial &&
                Vector3.Dot(Eye.transform.position - lip, inward) >= .65f && Eye.transform.position.y > lip.y + 1.22f,
                "A partial pull survives releasing the mouse, with the close-up camera safely above the deck.", log);
            yield return new WaitForEndOfFrame();
            capture("05-04-lift-xu-zhi");
            TrialUntil(() => part == Part.Reinforcement, 3f, () =>
            {
                Vector2 direction = Vector2.Lerp(new Vector2(.20f, 1f), new Vector2(1f, .28f), pull);
                QaTick(TrialStep, new CampaignInput(Vector2.zero, direction * 3f, holdingStrike: true));
            }, "resume the upward arc and finish the pull");
            TrialCheck(!IsFinished && DragProgress < 0f && Mathf.Abs(xu.position.y - lip.y) < .025f,
                "Xu Zhi has physically stood on the wall and Q8 still waits for the following soldiers.", log);
            TrialWalkTo(OnWall(0f, .93f));
            float queued = followerAdvance;
            TrialRun(.43f);
            TrialCheck(followerAdvance == queued && part == Part.Reinforcement,
                "Blocking the mouth holds up the following soldiers.", log);
            TrialWalkTo(OnWall(1.23f, 1.02f));
            TrialUntil(() => part == Part.Breach, 8f, () => QaTick(TrialStep), "leave space for both following soldiers");
            TrialCheck(LoreTitle == "先登之功" && CompletionNotice.StartsWith("任务八完成", StringComparison.Ordinal) &&
                Mathf.Abs(followingTroops[0].position.y - lip.y) < .025f && Mathf.Abs(followingTroops[1].position.y - lip.y) < .025f,
                "Only both follow-on arrivals trigger Q8 completion and unlock 先登之功.", log);
            int arrowsAtBreach = wallArrows.Launched;
            yield return new WaitForEndOfFrame();
            capture("05-05-following-troops");

            TrialUntil(() => part == Part.ReliefApproach, 15f, () => QaTick(TrialStep), "hear the breach and return to the front in the epilogue");
            TrialCheck(wallArrows.Launched == arrowsAtBreach, "Active wall volleys stop at the secured-wall story beat.", log);
            TrialCheck(captiveGroup.gameObject.activeInHierarchy && !IsFinished &&
                 Vector3.ProjectOnPlane(Feet - reliefArrival, Vector3.up).magnitude < .12f,
                "The aftermath returns to playable ground with the captive civilian group in view.", log);
            Vector3 grip = injured.position + right * .23f + Vector3.up * .17f;
            TrialUntil(() => part == Part.CarryWounded, 6f, () =>
            {
                QaAim(grip);
                QaTick(TrialStep, new CampaignInput(Vector2.up, pressedUse: true));
            }, "approach and lift the injury with Xu Zhi");
            float atStart = Vector3.Distance(injured.position, reliefDrop);
            TrialWalkTo(reliefDrop - right * .2f, 1.15f, 13f);
            TrialCheck(Vector3.Distance(injured.position, reliefDrop) < atStart - 2f,
                "The wound carry requires moving the wounded soldier to the receiver with Xu Zhi.", log);
            yield return new WaitForEndOfFrame();
            capture("05-06-wounded-carry");

            TrialUntil(() => part == Part.ReliefReport, 5f,
                () => QaTick(TrialStep, new CampaignInput(Vector2.zero, pressedUse: true)), "put the casualty down at the receiver");
            TrialCheck(CurrentSubtitle == "张辽到了夹石，闻城破，退了。", "The final report uses the original epilogue line.", log);
            TrialUntil(() => IsFinished, 5f, () => QaTick(TrialStep), "finish after the report");
            TrialCheck(LoreTitle == "先登之功" && part == Part.Finished,
                "The final campaign screen is available after the battlefield action.", log);
            yield return new WaitForEndOfFrame();
            capture("05-07-campaign-history");
            log("PASS Chapter Five: Q7, Q8, reinforcements, wounded carry, and 先登之功.");
        }

        private bool LeftCueActive() => CurrentSubtitle == "落石！下面当心！" &&
            CurrentHint.Contains("左下") && oneStone.gameObject.activeSelf;

        private void TrialWalkTo(Vector3 goal, float radius = .075f, float limit = 6f)
        {
            TrialUntil(() => Vector3.ProjectOnPlane(Feet - goal, Vector3.up).magnitude <= radius, limit, () =>
            {
                QaAim(new Vector3(goal.x, Eye.transform.position.y, goal.z));
                float distance = Vector3.ProjectOnPlane(Feet - goal, Vector3.up).magnitude;
                QaTick(TrialStep, new CampaignInput(Vector2.up * Mathf.Clamp01(distance * 4f)));
            }, $"walk to {goal} from {Feet}");
        }

        private void TrialRun(float seconds, CampaignInput input = default)
        {
            for (float t = 0f; t < seconds; t += TrialStep)
                QaTick(TrialStep, input);
        }

        private static void TrialUntil(Func<bool> condition, float seconds, Action step, string description)
        {
            for (float t = 0f; t < seconds && !condition(); t += TrialStep)
                step();
            if (!condition())
                throw new InvalidOperationException("Chapter Five player could not " + description + ".");
        }

        private static void TrialCheck(bool passed, string description, Action<string> log)
        {
            if (!passed)
                throw new InvalidOperationException(description);
            log("OK " + description);
        }
    }
}
