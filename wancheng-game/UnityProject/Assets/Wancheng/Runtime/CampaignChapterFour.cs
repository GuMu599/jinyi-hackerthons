using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour : CampaignChapter
    {
        private const float BalanceTargetSeconds = 15f;
        private const float RedLimit = .72f;
        private const float SlipSeconds = 1.5f;
        private const float LadderAssemblySeconds = 1.2f;
        private const float PackedScale = .50f;

        private enum Part
        {
            Anonymous, Reveal, FollowLadder, HelpWounded, TryHelp, TakeLadder, LiftLadder,
            Carry, SetLadder, Brace, Balance, Slip, Relinquish
        }
        private Part part;
        private float beat, dangerClock, volleyClock, injuryClock, life, install, braced, lean, velocity, redFor;
        private int carrySignals, swayEvents, slipCount, completedTasks;
        private bool passedOpening, roundedClearing, underFire, hurtBeat, deckWarning, warningCalled, readyToRaise;
        private Vector3 laidRear, layTarget, laidDirection, currentCarryDirection;
        private Vector3 pickupFrom, pickupAxis;
        private bool interventionSpoken, handoffCalled;
        private float revealPause;
        private Vector3? CarryRejoinPoint => carryRejoinPoint;

        protected override int Number => 4;
        protected override string Title => "城下接力";

        protected override void BuildStage()
        {
            BuildReliefField();
            SuppressFieldHud(true);
            Controls(string.Empty);
            Fade(1f);
            PlacePlayer(introFeet, cartKnot);
            SetCamera(introFeet + Vector3.up * .82f, cartKnot);
            currentCarryDirection = carryDirection;
            PrepareOriginalCarrier();
        }

        protected override void Step(float dt, CampaignInput input)
        {
            life += dt;
            beat += dt;
            if (ScreenFade < .95f)
                TickWallArrows(dt);
            if (woundFocusActive)
            {
                Hint(string.Empty);
                FrameWounded(dt);
                return;
            }
            if (woundVisible && part is (Part.FollowLadder or Part.HelpWounded or Part.TryHelp or
                Part.TakeLadder or Part.LiftLadder or Part.Carry))
                HoldWoundedPose(dt);
            switch (part)
            {
                case Part.Anonymous: Anonymous(dt); break;
                case Part.Reveal: Reveal(dt); break;
                case Part.FollowLadder: FollowLadder(dt, input); break;
                case Part.HelpWounded: HelpWounded(dt, input); break;
                case Part.TryHelp: TryToLiftWounded(dt); break;
                case Part.TakeLadder: TakeLadder(dt, input); break;
                case Part.LiftLadder: LiftLadder(dt, input); break;
                case Part.Carry: Carry(dt, input); break;
                case Part.SetLadder: SetLadder(dt, input); break;
                case Part.Brace: Brace(dt, input); break;
                case Part.Balance: Balance(dt, input); break;
                case Part.Slip: Slip(); break;
                case Part.Relinquish: Relinquish(dt, input); break;
            }
        }

        private void Enter(Part next)
        {
            part = next;
            beat = 0f;
            Hint(string.Empty);
            InteractionPoint(null);
            Progress();
        }

        private void Anonymous(float dt)
        {
            Fade(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 2.04f, beat)));
            float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.18f, 3.3f, beat));
            Vector3 observed = Vector3.Lerp(cartKnot, xu.position + Vector3.up * 1.16f, lift * .62f);
            SetCamera(introFeet + Vector3.up * Mathf.Lerp(.82f, 1.56f, lift), observed);
            MoveIntroHand(lift);
            if (carrySignals == 0 && beat >= 1.65f)
            {
                PlayLines(new CampaignLine("近旁士兵", "这头还捆着。先松开。", 2.02f),
                    new CampaignLine("带队兵", "车已经送到，前面路也通了。把长的那件抬下来。", 3.1f));
                carrySignals = 1;
            }
            if (carrySignals == 1 && !DialoguePlaying)
            {
                revealPause += dt;
                SetCamera(introFeet + Vector3.up * 1.56f, Vector3.Lerp(observed,
                    xu.position + Vector3.up * 1.44f, Mathf.SmoothStep(0f, 1f, revealPause / .56f)));
                if (revealPause < .56f)
                    return;
                revealPause = 0f;
                RevealLadder();
                carrySignals = 0;
                Enter(Part.Reveal);
            }
        }

        private void Reveal(float dt)
        {
            float unbundle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, 1.70f, beat));
            FrameOriginalCarrierLift(Vector3.Lerp(crateEnd, rearGrip, unbundle),
                Vector3.Slerp(cart.transform.forward, carryDirection, unbundle),
                Mathf.Lerp(.31f, PackedScale, unbundle), unbundle);
            float glance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1.78f, beat));
            Vector3 crew = Vector3.Lerp(injury.position, xu.position, .36f) + Vector3.up * 1.09f;
            SetCamera(introFeet + Vector3.up * Mathf.Lerp(1.56f, 1.66f, glance),
                Vector3.Lerp(xu.position + Vector3.up * 1.44f, crew, glance));
            if (beat < 2.15f)
                return;

            PlacePlayer(introFeet, crew);
            SuppressFieldHud(false);
            Controls("WASD 移动    鼠标 观察    E 协作    Tab 军令");
            Enter(Part.FollowLadder);
            Objective("任务五 · 跟随抬梯队，把梯具送到城墙下");
            Say("督攻传令兵", "甘宁督攻在前！各队接上！", 2.2f);
            Effect("order", .78f);
        }

        private void FollowLadder(float dt, CampaignInput input)
        {
            if (hurtBeat)
            {
                Enter(Part.HelpWounded);
                Say("我", "他还活着！", 1.48f);
                return;
            }

            Walk(dt, input);
            bool canWitness = LeadWithOriginalCarrier(dt, !underFire);
            float trip = OriginalCarryProgress;
            float pressure = originalCarrierWalked >= .43f ? Mathf.Max(.11f, trip * .40f) : trip * .40f;
            UpdateArrows(dt, pressure);
            InteractionPoint(injury.position + Vector3.up * 1.10f);
            bool tooClose = Horizontal(Feet - injury.position).sqrMagnitude < 1.10f * 1.10f;
            Hint(tooClose ? "给抬梯兵留出位置，退到他身后。" :
                underFire ? "箭落下来了，跟在抬梯兵和盾兵后面。" : "跟着徐直和抬梯兵，留在盾兵身后。");
            if (DialoguePlaying)
                return;

            if (carrySignals == 0 && (trip > .12f || canWitness))
            {
                Say("传令兵", "四面并攻！各队照令进！", 2.18f);
                carrySignals = 1;
            }
            else if (carrySignals == 1 && (trip > .27f || canWitness))
            {
                Say("带队军吏", "先上城的，记先登之功！城破之后，论功行赏！", 3.3f);
                carrySignals = 2;
            }
            else if (carrySignals == 2 && canWitness)
            {
                hurtBeat = true;
                carrySignals = 3;
                BeginWoundedBeat();
            }
        }

        private void HelpWounded(float dt, CampaignInput input)
        {
            HoldDroppedLadder();
            Walk(dt, input);
            Vector3 point = WoundedHelpPoint;
            bool ready = !DialoguePlaying && LooksAt(point, 2.32f);
            InteractionPoint(point, "扶伤兵", ready);
            Hint(ready ? "按 E 扶住刚才的抬梯兵。" : "走近倒地的抬梯兵，看向他肩旁的白点。");
            if (!ready || !input.PressedUse)
                return;

            Enter(Part.TryHelp);
            BeginHelping();
        }

        private void TryToLiftWounded(float dt)
        {
            HoldDroppedLadder();
            bool finished = FrameHelping(dt);
            if (!interventionSpoken && beat >= .34f)
            {
                interventionSpoken = true;
                PlayLines(new CampaignLine("徐直", "别停！杀退他们，才好收拾调理！", 2.4f),
                    new CampaignLine("我", "总得把他抬走……", 1.8f),
                    new CampaignLine("徐直", "箭还落着，怎么抬？先打过去，再回来抬人治伤！", 3.0f));
            }
            if (!finished || !interventionSpoken)
                return;

            Enter(Part.TakeLadder);
            Objective("任务五 · 接过梯尾，把梯具送到城墙下");
        }

        private void TakeLadder(float dt, CampaignInput input)
        {
            HoldDroppedLadder();
            Walk(dt, input);
            if (!handoffCalled && !DialoguePlaying)
            {
                handoffCalled = true;
                Say("徐直", "丁进，这头等你抬。", 1.85f);
            }
            Vector3 heading = TransferHeading;
            bool atRear = Horizontal(Feet - TransferFeet).sqrMagnitude < .87f * .87f;
            bool ready = handoffCalled && !DialoguePlaying && atRear && LooksAt(TransferGrip, 2.22f) &&
                LadderFits(CarryRear(Feet, heading), heading);
            Hint(ready ? "徐直撑着梯头。按 E 接过梯尾。" :
                atRear ? "看向松开的梯尾，听徐直指令。" : "徐直还撑着梯头。走到梯尾后面的白点。");
            InteractionPoint(atRear ? TransferGrip : TransferFeet + Vector3.up * .17f, "接过梯尾", ready);
            if (!ready || !input.PressedUse)
                return;

            currentCarryDirection = heading;
            pickupFrom = ladder.position;
            pickupAxis = ladder.up;
            ladderSolid.enabled = false;
            Enter(Part.LiftLadder);
            PlayLines(new CampaignLine("丁进", "来了。你抬前头，我托后头。", 2.08f),
                new CampaignLine("徐直", "前面刚有人把路清出来。把梯抬到盾兵前头、靠墙那块空地。跟我走。", 3.95f));
            Effect("steps", .35f);
        }

        private void LiftLadder(float dt, CampaignInput input)
        {
            Walk(dt, new CampaignInput(Vector2.zero, input.Look));
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(beat / .66f));
            Vector3 rear = Vector3.Lerp(pickupFrom, CarryRear(Feet, currentCarryDirection), lift);
            Vector3 heading = Vector3.Slerp(pickupAxis, currentCarryDirection, lift);
            SetLadderPose(rear, heading, PackedScale);
            SetCarrierPositions(rear, heading);
            FrameHandoffGrip(lift);
            if (lift < .999f)
                return;

            PlanCarryRejoin(Feet, currentCarryDirection);
            RestoreCarrierAnimation();
            Enter(Part.Carry);
            ShowLadderRoute(carryRejoinPoint.HasValue ? -1 : 0, false);
            Controls("WASD 同行    鼠标 观察    E 放下梯具");
        }

        private void Carry(float dt, CampaignInput input)
        {
            float trip = CarryProgress();
            UpdateArrows(dt, trip);
            CueDrumAdvance();
            if (carryRejoinPoint.HasValue)
            {
                Vector3 alignment = carryRejoinPoint.Value;
                if (Horizontal(Feet - alignment).sqrMagnitude < .15f * .15f)
                    carryRejoinPoint = null;
                else
                {
                    CarryWithGrip(dt, input);
                    InteractionPoint(alignment + Vector3.up * .18f);
                    Hint("和徐直往" + MarkerDirection(alignment) + "的白点平移，给梯头让出转向空间。");
                    return;
                }
            }
            Vector3 next = roundedClearing ? layTarget : passedOpening ? clearingTurn : opening;
            Vector3 gap = Horizontal(next - Feet);
            float turningRoom = ladderLength * PackedScale + CarryRearOffset + .38f;
            bool readyToTurn = passedOpening || gap.sqrMagnitude < turningRoom * turningRoom;
            Vector3 guideDirection = readyToTurn ? laidDirection : gap.normalized;
            if (guideDirection != Vector3.zero)
                SteerLadder(guideDirection, dt);
            Vector3 carriedRear = CarryWithGrip(dt, input);
            if (!passedOpening && Horizontal(Feet - opening).sqrMagnitude < .55f * .55f)
                passedOpening = true;
            else if (passedOpening && !roundedClearing && Horizontal(Feet - clearingTurn).sqrMagnitude < .55f * .55f)
                roundedClearing = true;

            bool bothEndsInPlace = roundedClearing && BothLadderEndsInside();
            bool safeToLay = bothEndsInPlace && carrySignals >= 4 && !underFire && MarkedBayClear();
            int leg = roundedClearing ? 2 : passedOpening ? 1 : 0;
            ShowLadderRoute(leg, safeToLay);
            Vector3 marker = roundedClearing ? layTarget : passedOpening ? clearingTurn : opening;
            InteractionPoint(bothEndsInPlace ? carriedRear + currentCarryDirection * .36f : marker + Vector3.up * .21f,
                "放下梯具", safeToLay);
            if (safeToLay)
                Hint("梯具两端已对准地上的横框。按 E 放下。");
            else if (underFire)
                Hint("箭落下来了，贴住盾兵，等这一阵过去。");
            else if (bothEndsInPlace)
                Hint("把梯托稳，等盾兵让开地上的横框。");
            else if (blockedWithLadder)
                Hint("梯端遇到障碍。退半步，沿地上白箭头对正再走。");
            else if (roundedClearing)
                Hint("看" + MarkerDirection(dropCenter) + "的赭布标桩，把梯具两端对准脚下的横框。");
            else if (passedOpening)
                Hint("过缺口后，沿地上白箭头转向赭布标桩。");
            else
                Hint("跟地上的白箭头，和徐直一起穿过土障之间的缺口。");

            if (!safeToLay || !input.PressedUse)
                return;
            StopArrows();
            laydownFrom = carriedRear;
            laydownHeading = currentCarryDirection;
            layingDown = true;
            readyToRaise = false;
            completedTasks = 5;
            AnnounceTaskCompletion("任务五完成 · 梯具已送达");
            PlayLines(new CampaignLine("邻近墙头的守军", "那边也上来了！分人过去！……这里留人！", 2.9f),
                new CampaignLine("带队兵", "趁他们分开，把梯立起来！", 1.75f),
                new CampaignLine("带队兵", "底脚放这儿，把梯立起来！", 1.85f));
            Enter(Part.SetLadder);
        }

        private Vector3 CarryWithGrip(float dt, CampaignInput input)
        {
            blockedWithLadder = false;
            float stride = underFire ? .30f : .60f;
            Walk(dt, new CampaignInput(input.Move * stride, input.Look), AllowCarryStep);
            Vector3 rear = CarryRear(Feet, currentCarryDirection);
            SetLadderPose(rear, currentCarryDirection, PackedScale);
            SetCarrierPositions(rear, currentCarryDirection);
            return rear;
        }

        private void CueDrumAdvance()
        {
            if (carrySignals != 3 || DialoguePlaying)
                return;

            Effect("drum", .86f);
            StopArrows();
            volleyClock = 2.55f;
            PlayLines(new CampaignLine("前列传令兵", "一鼓作气，往前进！盾顶住，梯跟上！", 2.4f),
                new CampaignLine("徐直", "盾往前了！握住，跟上！", 1.72f));
            carrySignals = 4;
        }

        private void SetLadder(float dt, CampaignInput input)
        {
            if (layingDown)
            {
                PlayLaydown(dt, input.Look);
                return;
            }
            bool holdingHere = install > 0f && input.HoldUse;
            Walk(dt, holdingHere ? new CampaignInput(Vector2.zero, input.Look) : input);
            if (beat >= 2.3f && !deckWarning)
            {
                MoveWallDefenders();
                deckWarning = true;
            }
            if (!readyToRaise && !DialoguePlaying)
            {
                readyToRaise = true;
                Objective("任务六 · 到脚印处长按 E 立梯");
                Effect("order", .78f);
            }
            bool atStance = Horizontal(Feet - assemblyFeet).sqrMagnitude < .95f * .95f;
            bool ready = readyToRaise && atStance && (holdingHere || LooksAt(braceAim, 2.55f));
            InteractionPoint(atStance ? braceAim : assemblyFeet + Vector3.up * .13f, "长按 · 立梯", ready);
            if (!readyToRaise)
            {
                Hint("走到梯脚前的白色脚印，听带队兵指令。");
                return;
            }
            Hint(atStance ? "看向金色梯脚框，长按 E 把梯立上墙。" :
                "走到" + MarkerDirection(assemblyFeet) + "的白色脚印，再面向金色梯脚框。");

            install = ready && input.HoldUse ? install + dt : Mathf.Max(0f, install - dt * 2f);
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(install / LadderAssemblySeconds));
            ladderSolid.enabled = lift <= 0f;
            SetLadderPose(Vector3.Lerp(laidRear, ladderFoot, lift), Vector3.Slerp(laidDirection, ladderDirection, lift),
                Mathf.Lerp(PackedScale, 1f, lift));
            Progress(install / LadderAssemblySeconds);
            if (install < LadderAssemblySeconds)
                return;

            install = 0f;
            ladderSolid.enabled = true;
            Enter(Part.Brace);
            Say("带队兵", "底脚别滑。先稳住。", 1.75f);
            Effect("shield-contact", .32f);
        }

        private void Brace(float dt, CampaignInput input)
        {
            Walk(dt, input);
            bool atStance = Horizontal(Feet - assemblyFeet).sqrMagnitude < 1.08f * 1.08f;
            bool ready = atStance && LooksAt(braceAim, 2.52f);
            InteractionPoint(atStance ? braceAim : assemblyFeet + Vector3.up * .13f, "扶住梯脚", ready);
            Hint(atStance ? "松开 E，再短按 E 扶住梯脚。A / D 抵消晃动。" : "回到梯脚前的白色脚印，按 E 扶梯。");
            if (!ready || !input.PressedUse)
                return;
            Enter(Part.Balance);
            assemblyMarks.gameObject.SetActive(false);
            lean = velocity = braced = redFor = 0f;
            swayEvents = 0;
            warningCalled = false;
            Say("前队士兵", "先上的往前顶！后面的接住梯脚！", 2.3f);
            BalanceGauge(0f);
        }

        private void Balance(float dt, CampaignInput input)
        {
            Walk(dt, new CampaignInput(Vector2.zero, input.Look));
            braced += dt;
            if (swayEvents < 3 && braced >= SwayBeat(swayEvents))
            {
                velocity += swayEvents == 1 ? -1.43f : 1.50f;
                if (swayEvents == 2)
                    DropBalanceStone();
                Effect("shield-contact", swayEvents == 2 ? .8f : .35f);
                swayEvents++;
            }
            float pressure = Mathf.Clamp(input.Move.x, -1f, 1f);
            velocity += dt * (.95f * lean + 3.65f * pressure - 1.34f * velocity);
            lean = Mathf.Clamp(lean + velocity * dt, -1.12f, 1.12f);
            float deflection = Mathf.Abs(lean);

            redFor = deflection >= RedLimit ? redFor + dt : 0f;
            BalanceGauge(lean);
            ApplyLadderLean(lean);
            MoveClimbers(braced);
            AnimateBraceStone(dt);
            Hint(lean > .22f ? "梯身往右偏 · 按 A 往左压" :
                lean < -.22f ? "梯身往左偏 · 按 D 往右压" : "扶住底脚 · A 往左压　D 往右压");
            if (deflection > .43f && !warningCalled && !DialoguePlaying)
            {
                Say("徐直", "往我这边压！", 1.28f);
                warningCalled = true;
            }

            if (redFor >= SlipSeconds)
            {
                slipCount++;
                BalanceGauge();
                ladderSolid.enabled = false;
                Enter(Part.Slip);
                return;
            }
            if (braced < BalanceTargetSeconds || deflection >= RedLimit)
                return;

            BalanceGauge();
            ApplyLadderLean(0f);
            completedTasks = 6;
            AnnounceTaskCompletion("任务六完成 · 梯脚已稳", "一鼓作气",
                "“一鼓作气，再而衰，三而竭。”\n《左传·庄公十年》\n\n曹刿以鼓声判断交战时机。本章在盾兵和横纹旗一同前移时跟队推进，体验了如何抓住同一次时机。\n\n收拾调理指收拢、救治和安置伤兵。措辞参考明代戚继光《练兵实纪》，用于本作虚构对白。");
            PlayLines(new CampaignLine("丁进", "压住了。上去！", 1.35f),
                new CampaignLine("接替扶梯的士兵", "底脚我们扶住了！", 1.52f),
                new CampaignLine("带队兵", "前面让出了地方，后面的跟上。", 2.1f));
            Enter(Part.Relinquish);
        }

        private static float SwayBeat(int index) => index == 0 ? 1.95f : index == 1 ? 6.45f : 10.64f;

        private void Slip()
        {
            float action = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(beat / .78f));
            Vector3 fallen = Vector3.Slerp(ladderDirection, laidDirection, action);
            SetLadderPose(Vector3.Lerp(ladderFoot, laidRear, action), fallen, Mathf.Lerp(1f, PackedScale, action));
            RecedeClimbers(action);
            AnimateBraceStone(.04f);
            Hint("梯脚滑了。就地重新立梯。");
            if (beat < 1.04f)
                return;
            install = 0f;
            Enter(Part.SetLadder);
            ladderSolid.enabled = true;
            assemblyMarks.gameObject.SetActive(true);
            Hint("回到梯脚白色脚印，长按 E 重新立梯。");
        }

        private void Relinquish(float dt, CampaignInput input)
        {
            Walk(dt, input);
            MoveReliefBracers(dt);
            Hint("友军已扶住梯脚，接前队上墙。");
            if (DialoguePlaying)
                return;

            ladderSolid.enabled = false;
            var handoff = new CampaignBattlefieldHandoff
            {
                WorldField = Field,
                Cart = cart,
                GatePoint = opening,
                WallPoint = ladderFoot - inward * .82f,
                WallInward = inward,
                Ladder = ladder.gameObject,
                LadderFoot = ladderFoot,
                LadderTop = ladderTop,
                Companion = xu,
                FrontClimbers = climbers,
                KeepPlayerPose = true
            };
            EnterChapter<CampaignChapterFive>(handoff);
        }
    }
}
