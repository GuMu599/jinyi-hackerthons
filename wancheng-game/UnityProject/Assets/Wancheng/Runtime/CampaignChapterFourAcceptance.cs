using System;
using System.Collections;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour
    {
        private const float ReliefTrialStep = .045f;

        internal IEnumerator RunAcceptance(Action<string> write, Action<string> capture)
        {
            EnableQa();
            ReliefCheck(part == Part.Anonymous && ScreenFade >= .99f && FieldHudSuppressed &&
                        string.IsNullOrEmpty(CurrentObjective) && string.IsNullOrEmpty(CurrentSpeaker),
                "Chapter Four starts on a dark, unnamed first-person handoff.", write);
            ReliefUntil(() => CurrentSpeaker == "近旁士兵", 4f, ReliefIdle, "unidentified soldier's first line");
            ReliefCheck(FieldHudSuppressed && string.IsNullOrEmpty(CurrentObjective) &&
                        CurrentSubtitle == "这头还捆着。先松开。" &&
                        Array.TrueForAll(nearbyNames, name => !name.enabled),
                "The same cart is revealed before any new task, name tags or player identity.", write);
            yield return new WaitForEndOfFrame();
            capture("04-01-anonymous-cart");

            ReliefUntil(() => part == Part.Reveal, 7f, ReliefIdle, "the crew unbinds the ladder");
            ReliefCheck(ladder.gameObject.activeSelf && CurrentObjective.Length == 0 &&
                        CurrentSubtitle != "丁进，这头等你抬。",
                "The original ladder is uncovered before Xu Zhi calls for a replacement carrier.", write);
            Transform originalLadder = ladder;
            Transform originalRearCarrier = injury;
            Transform originalFrontCarrier = xu;
            ReliefUntil(() => part == Part.FollowLadder, 10f, ReliefIdle, "the order to follow the carrying crew");
            ReliefCheck(!FieldHudSuppressed && CurrentObjective.StartsWith("任务五", StringComparison.Ordinal),
                "The fifth order first lets the player follow the soldiers already carrying the ladder.", write);
            var tapUse = new CampaignInput(Vector2.zero, pressedUse: true);
            QaAim(rearGrip);
            QaTick(ReliefTrialStep, tapUse);
            ReliefCheck(part == Part.FollowLadder && !woundVisible && completedTasks == 0,
                "Pressing E beside the cart cannot take over the crew's ladder before the casualty.", write);

            Vector3 firstLadderPosition = ladder.position;
            ReliefUntil(() => originalCarrierWalked > .29f && Horizontal(ladder.position - firstLadderPosition).magnitude > .23f,
                10f, ReliefFollowOriginalCrew, "the original rear carrier walks while holding the ladder");
            Vector3 ladderFront = ladder.position + ladder.up * (ladderLength * ladder.localScale.y);
            ReliefCheck(part == Part.FollowLadder && !woundFocusActive && !woundVisible &&
                        injury == originalRearCarrier && xu == originalFrontCarrier && ladder == originalLadder &&
                        Horizontal(injury.position - ladder.position).magnitude < 1.35f &&
                        Horizontal(xu.position - ladderFront).magnitude < 1.45f,
                "The same unwounded soldier and Xu Zhi visibly transport the physical ladder before the arrow hits.", write);
            QaAim(Vector3.Lerp(injury.position, xu.position, .44f) + Vector3.up * 1.03f);
            yield return new WaitForEndOfFrame();
            capture("04-01a-original-ladder-carriers");

            ReliefUntil(() => underFire, 10f, ReliefFollowOriginalCrew, "a timed arrow volley during the approach");
            ReliefCheck(part == Part.FollowLadder && !woundVisible &&
                        Array.Exists(arrows, arrow => arrow.gameObject.activeSelf),
                "Arrow volleys raise the shields while the original crew is still carrying the ladder.", write);
            QaAim(Vector3.Lerp(injury.position, xu.position, .44f) + Vector3.up * 1.03f);
            yield return new WaitForEndOfFrame();
            capture("04-02-arrows-and-shields");

            ReliefUntil(() => woundFocusActive, 28f, ReliefFollowOriginalCrew,
                "the wounded comrade's foreground cue");
            Vector3 witnessFeet = Feet;
            var keepMoving = new CampaignInput(Vector2.up, new Vector2(18f, -2f));
            ReliefUntil(() => woundArrowLaunched && !woundVisible, 1.4f,
                () => QaTick(ReliefTrialStep, keepMoving), "frame the standing soldier before impact");
            Vector3 viewed = Eye.WorldToViewportPoint(injury.TransformPoint(new Vector3(0f, 1.02f, 0f)));
            ReliefCheck(viewed.z > 1.25f && Mathf.Abs(viewed.x - .5f) < .075f &&
                        Horizontal(Feet - witnessFeet).magnitude < .01f && AimHudSuppressed &&
                        injury == originalRearCarrier && !originalLadderLowered,
                "The first-person shot turns to the ladder's original rear carrier before the arrow hits.", write);
            Vector3 rearBeforeImpact = ladder.position;
            Vector3 frontBeforeImpact = rearBeforeImpact + ladder.up * (ladderLength * PackedScale);
            yield return new WaitForEndOfFrame();
            capture("04-02a-before-arrow-impact");

            ReliefUntil(() => woundVisible && injuryClock >= .40f, 2.5f, ReliefIdle, "arrow impact and stagger");
            ReliefCheck(lodgedArrow != null && lodgedArrow.parent == originalRearCarrier &&
                        Vector3.Dot(injury.up, Vector3.up) > .54f,
                "The arrow lodges in the original carrier's armor as he staggers.", write);
            yield return new WaitForEndOfFrame();
            capture("04-02b-arrow-hit");

            ReliefUntil(() => injuryClock >= WoundedSettled + .15f && originalLadderLowered, 2.5f, ReliefIdle,
                "the fallen carrier drops the ladder rear before the player can take over");
            Vector3 body = injury.TransformPoint(Vector3.up * 1.02f);
            viewed = Eye.WorldToViewportPoint(body);
            ReliefCheck(Vector3.Dot(injury.up, Vector3.up) < .28f && viewed.z > 1.25f &&
                        Mathf.Abs(viewed.x - .5f) < .10f && Mathf.Abs(viewed.y - .5f) < .13f &&
                        !Physics.Linecast(Eye.transform.position, body, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                        !LadderOccludesWound(Eye.transform.position, body) &&
                        !Array.Exists(woundForeground, ally => CutsWoundView(ally, Eye.transform.position, body, .47f)) &&
                        !CutsWoundView(xu, Eye.transform.position, body, .47f),
                "The actual rear carrier stays centered and unobstructed after falling.", write);
            Vector3 loweredRear = ladder.position;
            ladderFront = loweredRear + ladder.up * (ladderLength * PackedScale);
            ReliefCheck(ladder == originalLadder && loweredRear.y < rearBeforeImpact.y - .13f &&
                        Vector3.Distance(ladderFront, frontBeforeImpact) < .065f &&
                        Horizontal(xu.position - ladderFront).magnitude < 1.35f,
                "The same ladder's rear drops from the casualty's grip while Xu Zhi keeps its front planted.", write);
            yield return new WaitForEndOfFrame();
            capture("04-02c-wounded-on-ground");
            ReliefUntil(() => !woundFocusActive && part == Part.HelpWounded, 3f, ReliefIdle,
                "return to the player's feet for a playable aid interaction");
            ReliefCheck(!AimHudSuppressed && Horizontal(Feet - witnessFeet).magnitude < .01f &&
                        CurrentSpeaker == "我" && CurrentSubtitle == "他还活着！" &&
                        !handoffCalled && completedTasks == 0,
                "Ding Jin sees that the fallen man is alive, and the player can approach him without a scene relocation.", write);

            Vector3 beforeHelp = Feet;
            ReliefUntil(() => Horizontal(Feet - WoundedHelpFeet).magnitude < .38f, 8f,
                () => ReliefWalkToward(WoundedHelpFeet), "walk to the hurt carrier's reachable side");
            QaAim(WoundedHelpPoint);
            ReliefUntil(() => FocusActionReady, 2.5f, ReliefIdle, "the player can offer help after the exclamation");
            ReliefCheck(part == Part.HelpWounded && FocusActionReady && FocusAction.Contains("扶") &&
                        Horizontal(Feet - beforeHelp).magnitude > .10f && !handoffCalled,
                "Walking toward the fallen carrier reveals the physical help prompt without starting the handover.", write);
            QaTick(ReliefTrialStep, tapUse);
            ReliefUntil(() => part == Part.TryHelp && helpAge >= .53f && helpingArm != null && helpingArm.gameObject.activeSelf &&
                        CurrentSpeaker == "徐直" && CurrentSubtitle == "别停！杀退他们，才好收拾调理！",
                1.4f, ReliefIdle, "the player's outstretched hand and Xu Zhi's immediate intervention");
            ReliefCheck(ladder == originalLadder && originalLadderLowered && !handoffCalled &&
                        !Array.Exists(woundForeground, ally => WoundClearanceOffset(ally.position, out _)),
                "E reaches toward the fallen soldier; allies leave him room while Xu Zhi stops the player and holds the ladder.", write);
            yield return new WaitForEndOfFrame();
            capture("04-02d-reach-for-fallen-carrier");

            ReliefUntil(() => part == Part.TakeLadder && handoffCalled, 14f, ReliefIdle,
                "Xu Zhi calls Ding Jin over to take the vacant rear grip");
            ReliefCheck(CurrentSpeaker == "徐直" && CurrentSubtitle == "丁进，这头等你抬。",
                "Xu Zhi's authored call to Ding Jin follows the attempt to help, while he is still holding the front.", write);
            ReliefUntil(() => Horizontal(Feet - TransferFeet).magnitude < .34f, 12f,
                () => ReliefWalkToward(TransferFeet), "reach the original rear grip of the same ladder");
            QaAim(TransferGrip);
            ReliefUntil(() => FocusActionReady, 10f, ReliefIdle, "the second interaction to take the ladder");
            ReliefCheck(part == Part.TakeLadder && ladder == originalLadder && originalLadderLowered &&
                        Vector3.Distance(ladder.position, loweredRear) < .025f &&
                        FocusAction.Contains("梯") && completedTasks == 0,
                "The ladder remains at its dropped pose while Ding Jin stands at the vacant end.", write);
            yield return new WaitForEndOfFrame();
            capture("04-02e-vacant-ladder-end");
            QaTick(ReliefTrialStep, tapUse);
            ReliefCheck(part == Part.LiftLadder && ladder == originalLadder,
                "A separate E press physically raises the same ladder's rear.", write);
            ReliefUntil(() => part == Part.Carry, 2f, ReliefIdle, "the raised ladder transfers to player control");
            ReliefCheck((routeMarks[0].gameObject.activeSelf || CarryRejoinPoint.HasValue) &&
                        LadderFits(CarryRear(Feet, currentCarryDirection), currentCarryDirection) && completedTasks == 0,
                "The player continues Q5 with the real ladder after taking over the fallen soldier's place.", write);
            ReliefCheckLadderContact(write);
            yield return new WaitForEndOfFrame();
            capture("04-02f-player-carries-same-ladder");

            if (CarryRejoinPoint is Vector3 rejoin)
            {
                ReliefUntil(() => !CarryRejoinPoint.HasValue, 16f,
                    () => ReliefWalkToward(CarryRejoinPoint.Value), "carry the ladder around the bank and rejoin the marked lane");
                ReliefCheck(part == Part.Carry && ladder == originalLadder && !passedOpening && completedTasks == 0 &&
                            Horizontal(Feet - rejoin).magnitude < .85f &&
                            LadderFits(CarryRear(Feet, currentCarryDirection), currentCarryDirection),
                    "The player carries the same ladder around the bank onto the marked lane before approaching the opening.", write);
                QaAim(opening + Vector3.up * .45f);
                yield return new WaitForEndOfFrame();
                capture("04-02g-transfer-rejoins-route");
            }

            ReliefUntil(() => passedOpening, 35f, () => ReliefWalkToward(opening), "the cleared opening");
            ReliefCheck(completedTasks == 0 && injury != null,
                "Walking the cleared route leaves Q5 open until the physical ladder is delivered.", write);
            ReliefUntil(() => roundedClearing, 12f, () => ReliefWalkToward(clearingTurn), "the safer turn beyond the cleared opening");
            ReliefCheck(routeMarks[2].gameObject.activeSelf && laydownMarks.gameObject.activeSelf,
                "The final turn reveals the marked drop area with both ladder sockets.", write);
            ReliefUntil(() => Horizontal(Feet - layTarget).magnitude < .23f, 23f, () => ReliefWalkToward(layTarget),
                "the physical laydown slot");
            ReliefUntil(() => carrySignals == 4 && !underFire && BothLadderEndsInside() && MarkedBayClear(), 21f, ReliefIdle,
                "the drum and shield advance, followed by both ladder ends in the free drop zone");
            ReliefCheck(hurtBeat && woundVisible && completedTasks == 0 &&
                        Array.TrueForAll(climbers, actor => !OccupiesDropZone(actor.position)) &&
                        Array.TrueForAll(relievers, actor => !OccupiesDropZone(actor.position)),
                "The wounded comrade and drum-led advance played within Q5 and the waiting troops leave the docking bay clear.", write);
            QaAim(dropCenter + Vector3.up * .27f);
            yield return new WaitForEndOfFrame();
            capture("04-03-both-ends-at-wall");
            QaTick(ReliefTrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            ReliefCheck(part == Part.SetLadder && completedTasks == 5 && CompletionNotice.Contains("任务五完成"),
                "E near the wall lays down both ends and completes Q5.", write);

            int shotsAtDrop = wallArrows.Launched;
            ReliefUntil(() => readyToRaise, 9f, ReliefIdle, "Q6 begins after the wall orders");
            ReliefCheck(CurrentObjective.StartsWith("任务六", StringComparison.Ordinal) && deckWarning &&
                        assemblyMarks.gameObject.activeSelf && !laydownMarks.gameObject.activeSelf,
                "Q6 replaces the laydown marks with a wall-foot socket and the operator's footprints.", write);
            ReliefCheck(wallArrows.VisibleBowmen >= 3 && wallArrows.Launched > shotsAtDrop,
                "Wall archers keep firing while the squad switches from carrying to assembly.", write);
            QaAim(assemblyFeet);
            yield return new WaitForEndOfFrame();
            capture("04-03b-placement-and-footprints");
            ReliefRaiseAndBrace();
            Vector3 firstBraceFeet = Feet;
            ReliefUntil(() => part == Part.Slip, 8f, ReliefIdle, "unanswered red-zone lean and local failure");
            ReliefCheck(slipCount == 1 && completedTasks == 5 && redFor >= SlipSeconds &&
                        Horizontal(Feet - firstBraceFeet).magnitude < .045f,
                "A sustained uncontrolled lean fails at the wall without relocating the player or undoing Q5.", write);
            ReliefUntil(() => part == Part.SetLadder, 2f, ReliefIdle, "return to the local ladder setup");
            yield return new WaitForEndOfFrame();
            capture("04-04-ladder-retry");
            ReliefRaiseAndBrace();

            bool usedLeft = false;
            bool usedRight = false;
            while (part == Part.Balance && braced < BalanceTargetSeconds + 2f)
            {
                float command = -lean * 2.2f - velocity * .71f;
                float key = Mathf.Abs(command) > .35f ? Mathf.Sign(command) : 0f;
                usedLeft |= key < 0f;
                usedRight |= key > 0f;
                QaTick(ReliefTrialStep, new CampaignInput(new Vector2(key, 0f)));
                if (swayEvents == 2 && usedRight && usedLeft)
                {
                    yield return new WaitForEndOfFrame();
                    capture("04-05-balance-with-front-rank");
                    break;
                }
            }
            ReliefUntil(() => part != Part.Balance, 20f, () =>
            {
                float command = -lean * 2.2f - velocity * .71f;
                float key = Mathf.Abs(command) > .35f ? Mathf.Sign(command) : 0f;
                usedLeft |= key < 0f;
                usedRight |= key > 0f;
                QaTick(ReliefTrialStep, new CampaignInput(new Vector2(key, 0f)));
            }, "stabilize the ladder using only A and D");
            ReliefCheck(part == Part.Relinquish && completedTasks == 6 && swayEvents == 3 && usedLeft && usedRight &&
                        Array.TrueForAll(climbers, soldier => soldier.position.y > ladderFoot.y + ladderLength * .27f) &&
                        LoreTitle == "一鼓作气" && CompletionNotice.Contains("任务六完成"),
                "Three disruptions can be corrected with A/D, two soldiers climb, and Q6 unlocks the military order.", write);
            yield return new WaitForEndOfFrame();
            capture("04-06-front-rank-on-ladder");

            ReliefUntil(() => IsHandoffPending, 7f, ReliefIdle, "the relief squad passes the same ladder to Chapter Five");
            write("PASS Chapter Four: anonymous cart handoff, both ladder ends delivered, local retry and stabilized climb.");
        }

        private void ReliefRaiseAndBrace()
        {
            ReliefUntil(() => Horizontal(Feet - assemblyFeet).magnitude < .42f, 9f,
                () => ReliefWalkToward(assemblyFeet), "reach the visible operator footprints at the ladder foot");
            QaAim(braceAim);
            QaTick(ReliefTrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            if (part != Part.SetLadder || !FocusActionReady)
                throw new InvalidOperationException("The marked stance must show the hold prompt and cannot raise the ladder on a tap.");
            ReliefUntil(() => part == Part.Brace, 3f, () =>
            {
                QaAim(braceAim);
                QaTick(ReliefTrialStep, new CampaignInput(Vector2.zero, holdUse: true));
            }, "press and hold E to install the ladder");
            if (Vector3.Distance(ladder.position, ladderFoot) > .025f ||
                Vector3.Distance(ladder.position + ladder.up * ladderLength, ladderTop) > .045f)
                throw new InvalidOperationException("The upright ladder must rest in the foot socket and meet the actual wall lip.");
            QaAim(braceAim);
            QaTick(ReliefTrialStep, new CampaignInput(Vector2.zero, pressedUse: true));
            if (part != Part.Balance)
                throw new InvalidOperationException("The bracing action did not engage on tap.");
        }

        private void ReliefCheckLadderContact(Action<string> write)
        {
            Vector3 toward = currentCarryDirection;
            Vector3 rear = CarryRear(Feet, toward);
            Vector3 front = rear + toward * (ladderLength * PackedScale);
            Transform blocker = Field.Box("验收 · 梯头的临时碰撞障碍", front + toward * .31f,
                new Vector3(2.8f, 1.5f, .23f), Field.Stone, true);
            blocker.rotation = Quaternion.LookRotation(toward);
            Physics.SyncTransforms();
            try
            {
                ReliefCheck(LadderFits(rear, toward) && !LadderFits(rear + toward * .32f, toward) &&
                            !AllowCarryStep(Feet + toward * .32f) &&
                            AllowCarryStep(Feet - toward * .19f),
                    "The full ladder volume blocks entry into a solid obstacle while a backward step remains available.", write);
            }
            finally
            {
                blocker.gameObject.SetActive(false);
                Destroy(blocker.gameObject);
            }
        }

        private void ReliefWalkToward(Vector3 feetTarget)
        {
            QaAim(new Vector3(feetTarget.x, Eye.transform.position.y, feetTarget.z));
            QaTick(ReliefTrialStep, new CampaignInput(Vector2.up));
        }

        private void ReliefFollowOriginalCrew()
        {
            if (Horizontal(Feet - OriginalCarrierFollowPoint).sqrMagnitude > .27f * .27f)
                ReliefWalkToward(OriginalCarrierFollowPoint);
            else
            {
                QaAim(injury.position + Vector3.up);
                ReliefIdle();
            }
        }

        private void ReliefIdle() => QaTick(ReliefTrialStep);

        private void ReliefUntil(Func<bool> condition, float timeout, Action step, string what)
        {
            int ticks = Mathf.CeilToInt(timeout / ReliefTrialStep);
            while (!condition() && ticks-- > 0)
                step();
            if (!condition())
                throw new InvalidOperationException($"Chapter Four timed out waiting for {what}: {part}, feet {Feet}, " +
                    $"gate {opening}, turn {clearingTurn}, target {layTarget}, ladder {ladder.position}, progress {CarryProgress():F2}.");
        }

        private static void ReliefCheck(bool result, string detail, Action<string> write)
        {
            if (!result)
                throw new InvalidOperationException(detail);
            write("OK " + detail);
        }
    }
}
