using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Wancheng
{
    public sealed partial class CampaignChapterTwo
    {
        private const float AcceptanceTick = .035f;
        private static readonly CampaignInput IdleInput = new CampaignInput(Vector2.zero);

        internal IEnumerator RunAcceptance(Action<string> log, Action<string> capture)
        {
            bool testSidestep = Array.IndexOf(Environment.GetCommandLineArgs(), "-wancheng-qa-sidestep") >= 0;
            EnableQa();
            Verify(phase == WheelPhase.Briefing, "Chapter Two begins beside the stalled cart", log);
            if (IsContinuousEntry)
                Verify(ReferenceEquals(cart.gameObject, PreviousRally.Cart) && wu == PreviousRally.WuCheng &&
                    zhao == PreviousRally.ZhaoPing, "The same cart and named companions carry over from the first task", log);
            yield return new WaitForEndOfFrame();
            capture("02-01-stalled-right-wheel");

            if (IsContinuousEntry && Feet.x < 1.04f)
            {
                float approachSide = Feet.x < 0 ? -1.7f : 1.7f;
                WalkForAcceptance(new Vector3(approachSide, 0, Feet.z));
                if (approachSide < 0)
                {
                    WalkForAcceptance(new Vector3(approachSide, 0, -2.3f));
                    WalkForAcceptance(new Vector3(WheelWorkFeet.x, 0, -2.3f));
                }
            }
            WalkForAcceptance(WheelWorkFeet);
            ExerciseUntil(() => phase == WheelPhase.Lift, 10f, IdleTick);
            QaAim(Eye.transform.position + Vector3.forward * 3f);
            IdleTick();
            Verify(FocusPoint == WheelAim && !FocusActionReady,
                "The nearby rope advertises a world point before the player looks at it", log);
            QaAim(WheelAim);
            ExerciseUntil(() => phaseTime % LiftPeriod < .55f, LiftPeriod, IdleTick);
            IdleTick();
            float pullBefore = extraction;
            for (int step = 0; step < 13; step++)
                QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, holdUse: true));
            Verify(extraction <= pullBefore && travel == 0f && !FocusActionReady,
                "Holding E against the grounded wheel cannot extract the rope or move the cart", log);
            ExerciseUntil(() => FocusActionReady, LiftPeriod, IdleTick);
            Verify(FocusPoint == WheelAim && FocusAction == "抽出牵绳",
                "Aiming at the raised wheel turns the white point into an actionable rope prompt", log);
            yield return new WaitForEndOfFrame();
            capture("02-01b-rope-prompt");
            ExerciseUntil(() => phase == WheelPhase.DefenceBriefing, 7.2f,
                () => QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, holdUse: true)));
            Verify(extraction >= 1f && foe.gameObject.activeSelf && FocusPoint == null,
                "Pulling during Zhao Ping's lift frees the rope, clears the prompt and reveals the threatened side", log);
            Verify(ArmyAppearanceAcceptance.IsEquipped(wu, false) && ArmyAppearanceAcceptance.IsEquipped(foe, true),
                "Wu Cheng and the approaching defender render the supplied textured mesh in distinct armor palettes", log);

            WalkForAcceptance(GuardFeet + new Vector3(.49f, 0, -.80f));
            ExerciseUntil(() => phase == WheelPhase.Defend, 8f, IdleTick);
            Transform saber = foeArm.Find("守军握住的出鞘刀");
            Verify(ArmyAppearanceAcceptance.HasVisibleMesh(saber), "The guard equips the imported drawn saber on their weapon arm", log);
            Quaternion approachArm = foeArm.localRotation;
            Quaternion approachSaber = saber.rotation;
            ExerciseUntil(() => swingClock >= SwingTelegraph, 4f, () => FaceFoe(false));
            Vector3 telegraph = foe.position;
            Quaternion telegraphPose = foe.rotation;
            Quaternion readyArm = foeArm.localRotation;
            Vector3 feetBeforeGuard = Feet;
            for (float elapsed = 0f; elapsed < 8f; elapsed += AcceptanceTick)
                IdleTick();
            Verify(ShowsCurrentObjective && CurrentObjective.StartsWith("任务二", StringComparison.Ordinal),
                "The current objective stays visible during an extended wait", log);
            QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, strike: true));
            QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, dodge: true));
            QaAim(Eye.transform.position + Vector3.left * 3f);
            QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, guard: true));
            Verify(Quaternion.Angle(approachArm, readyArm) > 25f && Quaternion.Angle(approachSaber, saber.rotation) > 25f &&
                phase == WheelPhase.Defend && !swingCommitted && foe.position == telegraph &&
                foe.rotation == telegraphPose && foeArm.localRotation == readyArm && travel == 0f &&
                Vector2.Distance(FeetXZ(Feet), FeetXZ(feetBeforeGuard)) < .04f,
                "The guard visibly raises their weapon, holds the pose for eight seconds and ignores invalid inputs", log);
            QaAim((wu.position + foe.position) * .5f + Vector3.up * 1.44f);
            IdleTick();
            yield return new WaitForEndOfFrame();
            capture("02-02a-guard-holds-pose");
            if (testSidestep)
            {
                QaAim(foe.position + Vector3.up * 1.14f);
                Vector3 beforeSidestep = Feet;
                QaTick(AcceptanceTick, new CampaignInput(Vector2.right, dodge: true));
                Verify(dodgeClock > 0f, "D and Space begin the sidestep during the held attack", log);
                ExerciseUntil(() => dodgeClock <= 0f, .5f, IdleTick);
                Verify(slippedPastBlade && Vector2.Distance(FeetXZ(Feet), FeetXZ(beforeSidestep)) >= .50f,
                    "Sidestepping moves the player at least half a metre and slips past the blade", log);
                ExerciseUntil(() => recoilClock >= FoeRecoilTime, 5f, IdleTick);
            }
            else
            {
                ExerciseUntil(() => recoilClock >= FoeRecoilTime, 5f, () => FaceFoe(true));
                Verify(!slippedPastBlade, "Holding the block opens the counter from beside Wu Cheng", log);
            }
            Vector3 opening = foe.position;
            for (float elapsed = 0f; elapsed < 4f; elapsed += AcceptanceTick)
                IdleTick();
            QaAim(foe.position + Vector3.up * 1.14f);
            yield return new WaitForEndOfFrame();
            capture(testSidestep ? "02-02-sidestep-opening" : "02-02-guarded-opening");
            Verify(phase == WheelPhase.Defend && recoilClock >= FoeRecoilTime && foe.position == opening,
                "The follow-up shove waits for the player after the defensive opening", log);
            Vector3 liveEye = Eye.transform.position;
            QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, strike: true));
            Verify(phase == WheelPhase.IntoMemory && Eye.transform.position == liveEye && ScreenFade == 0f,
                "The successful counter settles in the field before changing views", log);
            ExerciseUntil(() => ScreenFade >= .999f, 2.5f, IdleTick);
            Verify(Eye.transform.position == liveEye && !DialoguePlaying, "The wheel flashback reaches black before the camera cut", log);
            ExerciseUntil(() => memoryCutSwapped, 1f, IdleTick);
            Verify(ScreenFade >= .999f && FieldHudSuppressed && !DialoguePlaying,
                "The flashback hides the field guidance under black before opening the video", log);
            yield return new WaitForEndOfFrame();
            capture("02-03a-memory-cut-black");
            var video = GetComponentInChildren<VideoPlayer>();
            Verify(video != null && video.source == VideoSource.Url && File.Exists(new Uri(video.url).LocalPath),
                "The leg-wrap flashback plays the shipped MP4 from its installed path", log);
            float readyDeadline = Time.realtimeSinceStartup + 15f;
            while (phase == WheelPhase.IntoMemory && Time.realtimeSinceStartup < readyDeadline)
            {
                QaTick(Mathf.Min(Time.unscaledDeltaTime, .10f));
                yield return null;
            }
            Verify(phase == WheelPhase.Memory && ScreenFade < .01f && video.isPlaying &&
                SceneVideoFrame != null && FieldHudSuppressed && !DialoguePlaying &&
                video.length > 24.9d && video.length < 25.2d && video.audioTrackCount == 1,
                "The 25-second replacement plays with its own sound and a clear picture", log);

            float memoryDeadline = Time.realtimeSinceStartup + (float)video.length + 10f;
            while (phase == WheelPhase.Memory && video.time < 8d && Time.realtimeSinceStartup < memoryDeadline)
            {
                QaTick(Mathf.Min(Time.unscaledDeltaTime, .10f));
                yield return null;
            }
            Verify(phase == WheelPhase.Memory && video.time >= 8d, "The video reaches the leg wrapping shot", log);
            yield return new WaitForEndOfFrame();
            capture("02-03-tongpao-memory");

            SetPause(true);
            double pausedAt = video.time;
            yield return new WaitForSecondsRealtime(.25f);
            Verify(!video.isPlaying && Math.Abs(video.time - pausedAt) < .10d,
                "Pausing holds the flashback picture and audio", log);
            SetPause(false);

            double lastVideoTime = pausedAt;
            while (phase == WheelPhase.Memory && Time.realtimeSinceStartup < memoryDeadline)
            {
                lastVideoTime = Math.Max(lastVideoTime, video.time);
                QaTick(Mathf.Min(Time.unscaledDeltaTime, .10f));
                yield return null;
            }
            Verify(phase == WheelPhase.OutOfMemory && lastVideoTime >= video.length - StoryDissolve.FadeOut - .1d,
                "The flashback resumes and plays through to the fade back to the cart", log);

            ExerciseUntil(() => phase == WheelPhase.OutOfMemory && memoryCutSwapped, 3f, IdleTick);
            Verify(ScreenFade >= .999f && SceneVideoFrame == null && Vector3.Distance(Eye.transform.position, liveEye) < .04f && !DialoguePlaying,
                "The camera returns to the same field position during black before releasing play", log);
            ExerciseUntil(() => phase == WheelPhase.Tie, 3f, IdleTick);
            Verify(ScreenFade < .01f && DialoguePlaying && ShowsCurrentObjective && CurrentObjective.Contains("穿绳"),
                "The return to the cart shows where to rethread the rope before resuming play", log);
            WalkForAcceptance(WheelWorkFeet);
            QaAim(RopeKnotAim);
            ExerciseUntil(() => phase == WheelPhase.Clear, 3f,
                () => QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, holdUse: true)));
            Verify(threading == 1f && timberMove == 0f && CurrentHint == ClearTimberHint,
                "Finishing the rope immediately shows how to reach the blocking timber", log);
            WalkForAcceptance(BeamWorkFeet);
            QaAim(TimberGripPoint);
            for (int step = 0; step < 16; step++)
                QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, holdUse: true));
            float beamBefore = timberMove;
            for (int step = 0; step < 15; step++)
                IdleTick();
            Verify(phase == WheelPhase.Clear && beamBefore > 0 && timberMove == beamBefore,
                "Releasing E stops the timber partway and leaves it where the player left it", log);
            QaAim(TimberGripPoint);
            ExerciseUntil(() => phase == WheelPhase.Grip, 4f,
                () => QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, holdUse: true)));
            Verify(Vector3.Distance(timber.position, BlockingBeam) > 3f && travel == 0, "The timber physically clears before the cart can leave", log);
            Verify(CurrentObjective.Contains("扶车") && CurrentHint == CartGripHint,
                "Clearing the timber immediately updates both task and interaction guidance to the cart", log);
            yield return new WaitForEndOfFrame();
            capture("02-04-cleared-wood");

            WalkForAcceptance(WheelWorkFeet);
            WalkForAcceptance(new Vector3(1.86f, 0, -2.65f));
            WalkForAcceptance(CartWorkFeet);
            QaAim(CartGrip);
            QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, pressedUse: true));
            Verify(phase == WheelPhase.Push && travel == 0 && CurrentHint == PushHint,
                "Taking the cart immediately displays the push control without completing the task", log);
            for (int step = 0; step < 22; step++)
                QaTick(AcceptanceTick, new CampaignInput(Vector2.up));
            float stopped = travel;
            for (int step = 0; step < 17; step++)
                IdleTick();
            Verify(stopped > .5f && travel == stopped && phase == WheelPhase.Push, "W physically moves the cart and releasing W leaves it in place", log);
            ExerciseUntil(() => travel >= ClearedDistance, 4f,
                () => QaTick(AcceptanceTick, new CampaignInput(Vector2.up)));
            ExerciseUntil(() => phase == WheelPhase.Handoff, 4f, IdleTick);
            Verify(cart.position.z > BlockingBeam.z + 1f, "Q2 completes only after the cart and right wheel leave the pinch point", log);
            Verify(CompletionNotice.StartsWith("任务二完成", StringComparison.Ordinal) && LoreTitle == "同袍" && !IsFinished,
                "Task two publishes its completion notice and unlocks the military order while play remains active", log);
            yield return new WaitForEndOfFrame();
            capture("02-05a-task-two-complete");
            ExerciseUntil(() => QaReadyForEscort, 18f, IdleTick);
            yield return new WaitForEndOfFrame();
            capture("02-05-wheel-free");
            log("PASS Chapter Two: Q2 completed and 同袍 available");
        }

        private void FaceFoe(bool guard)
        {
            QaAim(foe.position + Vector3.up * 1.14f);
            QaTick(AcceptanceTick, new CampaignInput(Vector2.zero, guard: guard));
        }

        private void IdleTick() => QaTick(AcceptanceTick, IdleInput);

        private static Vector2 FeetXZ(Vector3 position) => new Vector2(position.x, position.z);

        private void WalkForAcceptance(Vector3 destination)
        {
            for (float elapsed = 0; elapsed < 10; elapsed += AcceptanceTick)
            {
                Vector3 gap = Vector3.ProjectOnPlane(destination - Feet, Vector3.up);
                if (gap.sqrMagnitude <= .15f * .15f)
                    return;
                QaAim(Eye.transform.position + gap);
                QaTick(AcceptanceTick, new CampaignInput(Vector2.up));
            }
            throw new InvalidOperationException($"Chapter Two could not walk to {destination}; feet {Feet}.");
        }

        private void ExerciseUntil(Func<bool> passed, float limit, Action tick)
        {
            for (float elapsed = 0; !passed() && elapsed < limit; elapsed += AcceptanceTick)
                tick();
            if (!passed())
                throw new InvalidOperationException($"Chapter Two timed out in {phase} at {Feet}, cart {cart.position.z:F2}.");
        }

        private static void Verify(bool passed, string label, Action<string> log)
        {
            if (!passed)
                throw new InvalidOperationException(label);
            log("OK " + label);
        }
    }
}
