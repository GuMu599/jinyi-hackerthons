using System;
using System.Collections;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterThree
    {
        private const float TrialStep = .045f;
        private static readonly CampaignInput NoTrialInput = new CampaignInput(Vector2.zero);

        internal IEnumerator RunAcceptance(Action<string> logEvidence, Action<string> capture)
        {
            EnableQa();
            TrialRequire(part == Part.Escort && !holdingCart && ScreenFade == 0f,
                "Chapter Three begins with live first-person control and no fade.", logEvidence);
            if (Incoming != null)
                TrialRequire(Incoming.Cart == cart.gameObject && tiedRope != null && !tiedRope.useWorldSpace &&
                             tiedRope.transform.parent == cart && (PreviousRally == null || frontFlag == PreviousRally.CompanyFlag),
                    "The repaired cart keeps its tied rope and the same company banner leads the escort.", logEvidence);
            TrialRequire(ArmyAppearanceAcceptance.IsEquipped(wu, false) && ArmyAppearanceAcceptance.IsEquipped(zhao, false) &&
                         ArmyAppearanceAcceptance.IsEquipped(shieldA, false) && ArmyAppearanceAcceptance.IsEquipped(shieldB, false),
                "The escort companions and both receiving shield carriers wear allied armor.", logEvidence);
            TrialGrip();
            Vector3 start = cart.position;
            Quaternion startingWheel = rightWheel.localRotation;
            for (int n = 0; n < 3; n++)
                QaTick(TrialStep, new CampaignInput(Vector2.right));
            TrialRequire(holdingCart && Mathf.Abs(Mathf.DeltaAngle(0, cart.eulerAngles.y)) > 3f &&
                         Vector3.Distance(start, cart.position) < .02f,
                "E grips the real cart; A/D turns it without changing position.", logEvidence);

            TrialDriveTo(-4.75f, 6.4f);
            TrialTurn(0);
            TrialDriveTo(-4.75f, 24.9f);
            TrialRequire(cart.position.x < -4.3f && cart.position.z > RoadZ(24.5f) && carriageInterruptions == 0,
                "The cart fits through the narrow covered lane without an exposure stop.", logEvidence);
            TrialRequire(Quaternion.Angle(startingWheel, rightWheel.localRotation) > 3f &&
                         Mathf.Abs(cart.position.y - GroundHeight(cart.position)) < .02f,
                "The repaired wheel rotates as the same cart follows the actual ground.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-01-covered-route");

            TrialTurn(0);
            TrialUntil(() => cart.position.z < RoadZ(6.5f), 22f,
                () => QaTick(TrialStep, new CampaignInput(Vector2.down)), "reverse back down the left lane");
            TrialBrake();
            TrialDriveTo(-.3f, 6.25f);
            TrialDriveTo(6.27f, 7.65f);
            TrialTurn(0);
            TrialUntil(() => cart.position.z > RoadZ(11.55f), 4f, () => QaTick(TrialStep, new CampaignInput(Vector2.up)),
                "take the faster open approach before reaching the exposure threshold");
            float exposedBeforeBrake = exposure;
            TrialFor(.75f, TrialIdle);
            TrialRequire(exposedBeforeBrake > .4f && exposure < exposedBeforeBrake - .4f && carriageInterruptions == 0,
                "Braking on the wide route reduces accumulated exposure before an interruption.", logEvidence);
            TrialDriveTo(6.27f, 24.75f);
            TrialRequire(carriageInterruptions > 0 && cart.position.x > 5.5f,
                "The wider exposed lane is traversable, and real pressure forces the cart to stop briefly.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-02-exposed-route");

            TrialTurn(0);
            TrialUntil(() => part == Part.Loading, 4.5f, () => QaTick(TrialStep, new CampaignInput(Vector2.up)),
                "drive to the archer's reload line");
            Vector3 halted = cart.position;
            TrialFor(.5f, () => QaTick(TrialStep, new CampaignInput(Vector2.up)));
            TrialRequire(holdingCart && cart.position == halted && reloadSeconds == 0,
                "Pressing W alone cannot move the cart through the reload encounter.", logEvidence);
            QaTick(TrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            TrialWalkTo(new Vector3(archerSpot.x, 0, Feet.z));
            TrialWalkTo(archerSpot + Vector3.forward * .05f);
            TrialGuardWait(reloadOpponent, reloadArm, logEvidence);
            TrialRequire(ArmyAppearanceAcceptance.IsEquipped(archer, false) && ArmyAppearanceAcceptance.IsEquipped(reloadOpponent, true),
                "The crossbow loader and the opposing defender wear their respective faction armor.", logEvidence);
            TrialRequire(part == Part.Loading && reloadSeconds == 0f,
                "The archer still needs an actual block before loading can finish.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-03a-archer-guard-waits");
            TrialUntil(() => part == Part.LetArcherShoot, 13f, () => TrialFaceAndGuard(reloadOpponent),
                "hold cover until the archer is loaded");
            TrialRequire(reloadSeconds >= 5.2f && !holdingCart && part == Part.LetArcherShoot,
                "Guarding from the archer's side lets him finish reloading.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-03-archer-reloaded");

            TrialFor(2.3f, TrialIdle);
            TrialRequire(part == Part.LetArcherShoot, "Standing in the firing lane postpones the second shot.", logEvidence);
            float freeSide = archerSpot.x < halted.x ? -1f : 1f;
            TrialWalkTo(archerSpot + Vector3.forward * .36f + Vector3.right * (freeSide * 1.34f));
            TrialUntil(() => part == Part.Advance, 2.5f, TrialIdle, "clear the archer's line of fire");
            TrialWalkTo(new Vector3(Feet.x, 0, halted.z - 2.65f));
            TrialWalkTo(new Vector3(halted.x, 0, halted.z - 2.65f));
            TrialGrip();
            TrialDriveTo(0, 37.65f);
            TrialRequire(lostCompanions == 1, "Wu Cheng falls while the player remains in control of the cart.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-04-wu-cheng-falls");
            TrialDriveTo(0, 46.55f);
            TrialUntil(() => lostCompanions == 2, 6f, TrialIdle, "witness the loss of Zhao Ping");
            TrialRequire(lostCompanions == 2, "Zhao Ping also falls before any successful delivery.", logEvidence);

            TrialDriveTo(0, 53.45f);
            TrialTurn(0);
            TrialFor(2.4f, TrialIdle);
            TrialRequire(!CartInsideReceiving() && part == Part.Advance,
                "Stopping with part of the cart outside the receiving area does not complete Q3.", logEvidence);
            TrialDriveTo(0, 57.0f);
            TrialTurn(0);
            TrialUntil(() => part == Part.Arrival || part == Part.ClearRoad, 8f, TrialIdle,
                "park the complete aligned cart in the receiving area");
            TrialRequire(CartInsideReceiving() && !holdingCart,
                "Q3 finishes with the entire aligned cart inside the marked area and stopped.", logEvidence);
            float wallGap = WallZ(cart.position.x) - cart.position.z;
            TrialRequire(wallGap > 0 && wallGap < 18f && cart.position.z - start.z > 24f,
                "The repaired cart rolls from the wreck to the receiving area below the intact wall.", logEvidence);
            TrialRequire(CompletionNotice.StartsWith("任务三完成", StringComparison.Ordinal) && !IsFinished,
                "The delivery publishes its own completion notice without pausing movement.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-05-cart-delivered");

            TrialWalkTo(new Vector3(1.81f, 0, Feet.z));
            TrialWalkTo(RoadPoint(1.81f, 0, 63.8f));
            TrialWalkTo(RoadPoint(0f, 0, 63.8f));
            TrialUntil(() => part == Part.ClearRoad, 8f, TrialIdle, "receive the clearing order");
            TrialRequire(CurrentObjective.StartsWith("任务四", StringComparison.Ordinal),
                "The corporal's handoff publishes the numbered road-clearing order in the same scene.", logEvidence);
            TrialWalkTo(RoadPoint(0, 0, 66.24f));
            foreach (Shiftable piece in stones)
                TrialUntil(() => piece.Amount >= 1f, 2.3f, () => TrialHold(StoneGrip(piece)), "move a physical stone");
            TrialRequire(clearedStones == stones.Length && log.Amount == 0,
                "Holding E moves both stones and leaves the separate log physically in place.", logEvidence);
            TrialWalkTo(RoadPoint(0f, 0, 67.78f));
            TrialFor(.40f, () => TrialHold(LogGrip()));
            float partial = log.Amount;
            TrialFor(.45f, TrialIdle);
            TrialRequire(partial > 0 && log.Amount == partial,
                "Releasing E leaves the partially dragged beam where the player stopped it.", logEvidence);
            TrialUntil(() => roadOpponent.gameObject.activeSelf, 3f, () => TrialHold(LogGrip()),
                "drag the beam until resistance reaches the opening");
            TrialGuardWait(roadOpponent, roadArm, logEvidence);
            TrialRequire(ArmyAppearanceAcceptance.IsEquipped(roadOpponent, true),
                "The roadblock defender remains visually distinct from the allied shield carriers.", logEvidence);
            TrialRequire(log.Amount == .5f && !wounded, "The beam pauses halfway and play changes to close defence.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-06-shield-gap");
            TrialUntil(() => wounded, 9f, () => TrialFaceAndGuard(roadOpponent), "guard beside the shields");
            TrialRequire(wounded && log.Amount == .5f && !IsFinished,
                "The authored wound follows playable defence and does not prematurely complete Q4.", logEvidence);
            TrialWalkTo(RoadPoint(.95f, 0, 68.95f));
            TrialUntil(() => part == Part.Carrier, 5.5f, () => TrialHold(LogGrip()), "clear the last section of beam");
            TrialWalkTo(RoadPoint(0, 0, 68.56f));
            float waitsAt = carrier.position.z;
            TrialFor(.8f, TrialIdle);
            TrialRequire(!IsFinished && carrier.position.z == waitsAt,
                "The first carrier waits while the player still blocks the physical opening.", logEvidence);
            TrialWalkTo(RoadPoint(1.17f, 0, 68.56f));
            TrialUntil(() => part == Part.Ending, 8.5f, TrialIdle, "let the first carrier walk through the cleared opening");
            TrialRequire(carrier.position.z >= RoadZ(72.25f) && log.Amount >= 1f,
                "A carrier walks through the actual cleared lane before the scripted fall starts.", logEvidence);
            TrialRequire(CompletionNotice.StartsWith("任务四完成", StringComparison.Ordinal) && !IsFinished,
                "The road-clearing completion is visible while the closing scene plays.", logEvidence);
            yield return new WaitForEndOfFrame();
            capture("03-07-carrier-passed");
            TrialUntil(() => Part.Finished == part && (IsHandoffPending || IsFinished), 7f, TrialIdle,
                "finish Chen An's scene after the carrier passes");
            TrialRequire(LoreTitle == "陷阵", "Chapter Three finishes with the documented 陷阵 order.", logEvidence);
            yield return new WaitForEndOfFrame();
            if (IsFinished)
                capture("03-08-end");
            logEvidence("PASS Chapter Three: both routes, Q3, Q4, and 陷阵.");
        }

        private void TrialGrip()
        {
            QaAim(cart.TransformPoint(HandleOffset));
            QaTick(TrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            if (!holdingCart)
                throw new InvalidOperationException($"Cannot grip Chapter Three cart. Player {Feet}, cart {cart.position}.");
        }

        private void TrialFaceAndGuard(Transform opponent)
        {
            QaAim(opponent.position + Vector3.up * 1.15f);
            QaTick(TrialStep, new CampaignInput(Vector2.zero, guard: true));
        }

        private void TrialGuardWait(Transform opponent, Transform arm, Action<string> logEvidence)
        {
            TrialUntil(() => pressure == Pressure.Held, 3f, TrialIdle, "see the guard ready their strike");
            Vector3 guardPosition = opponent.position;
            Quaternion guardPose = opponent.rotation;
            Quaternion armPose = arm.localRotation;
            Vector3 playerPosition = Feet;
            QaAim(guardPosition + Vector3.up * 1.15f);
            TrialFor(8f, TrialIdle);
            TrialHold(guardPosition + Vector3.up * 1.15f);
            QaAim(Eye.transform.position * 2f - (guardPosition + Vector3.up * 1.15f));
            QaTick(TrialStep, new CampaignInput(Vector2.zero, guard: true));
            TrialRequire(pressure == Pressure.Held && guardPosition == opponent.position && guardPose == opponent.rotation &&
                arm.localRotation == armPose && HorizontalDistance(Feet, playerPosition) < .04f,
                "The guard holds their pose for eight seconds and ignores E and a block facing away.", logEvidence);
            QaAim(guardPosition + Vector3.up * 1.52f);
            TrialIdle();
        }

        private void TrialHold(Vector3 point)
        {
            QaAim(point);
            QaTick(TrialStep, new CampaignInput(Vector2.zero, holdUse: true));
        }

        private void TrialWalkTo(Vector3 at)
        {
            TrialUntil(() => HorizontalDistance(Feet, at) < .16f, 11f, () =>
            {
                QaAim(new Vector3(at.x, Eye.transform.position.y, at.z));
                QaTick(TrialStep, new CampaignInput(Vector2.up));
            }, $"walk to {at}");
        }

        private void TrialDriveTo(float x, float z)
        {
            Vector3 at = RoadPoint(x, 0, z);
            TrialUntil(() => HorizontalDistance(cart.position, at) < .20f, 38f, () =>
            {
                Vector3 delta = at - cart.position;
                float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                float error = Mathf.DeltaAngle(cart.eulerAngles.y, yaw);
                float turn = Mathf.Clamp(error / (TrialStep * 58f), -1f, 1f);
                float forward = Mathf.Abs(error) > 14f ? 0 : Mathf.Clamp01(delta.magnitude * 1.01f);
                QaTick(TrialStep, new CampaignInput(new Vector2(turn, forward)));
            }, $"drive the cart to {at}");
            TrialBrake();
        }

        private void TrialTurn(float yaw)
        {
            TrialUntil(() => Mathf.Abs(Mathf.DeltaAngle(cart.eulerAngles.y, yaw)) < .31f, 8f, () =>
            {
                float error = Mathf.DeltaAngle(cart.eulerAngles.y, yaw);
                float turn = Mathf.Clamp(error / (TrialStep * 69f), -1f, 1f);
                QaTick(TrialStep, new CampaignInput(new Vector2(turn, 0)));
            }, $"turn the cart to heading {yaw}");
        }

        private void TrialBrake() => TrialFor(.42f, TrialIdle);
        private void TrialIdle() => QaTick(TrialStep, NoTrialInput);

        private static void TrialFor(float seconds, Action tick)
        {
            for (float elapsed = 0; elapsed < seconds; elapsed += TrialStep)
                tick();
        }

        private void TrialUntil(Func<bool> condition, float maximum, Action tick, string instruction)
        {
            for (float elapsed = 0; elapsed < maximum && !condition(); elapsed += TrialStep)
                tick();
            if (!condition())
                throw new InvalidOperationException($"Could not {instruction}. Phase {part}, feet {Feet}, cart {cart.position}, yaw {cart.eulerAngles.y:F1}°, load {reloadSeconds:F2}, beam {log.Amount:F2}.");
        }

        private static void TrialRequire(bool outcome, string message, Action<string> logEvidence)
        {
            if (!outcome)
                throw new InvalidOperationException(message);
            logEvidence("OK " + message);
        }
    }
}
