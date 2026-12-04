using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterTwo : CampaignChapter
    {
        private enum WheelPhase
        {
            Briefing, Lift, DefenceBriefing, Defend, IntoMemory, Memory, OutOfMemory, Tie, Clear, Grip, Push, Handoff, Finished
        }

        private const float LiftPeriod = 6.2f;
        private const float SwingTelegraph = 1.83f;
        private const float SwingImpact = 2.19f;
        private const float FoeRecoilTime = .32f;
        internal const float ClearedDistance = 3.2f;
        private const float AfterGuardBeat = .28f;
        private const string MainObjective = "任务二 · 抽出牵绳、移开木料，让车脱困";
        private const string TieObjective = "任务二 · 穿绳并拉紧";
        private const string ClearTimberHint = "绕到车头，看向挡路的横木。";
        private const string CartGripHint = "回到车尾，看向两根车把。";
        private const string PushHint = "W 推车  ·  E 松手";
        private const string Tongpao = "《秦风·无衣》写同袍、修治兵器与共同出征。前夜分盖外衣，眼下同伴遮护你在车边做事；同袍后来也用来称战友。";
        private const string WalkControls = "WASD 移动    鼠标 观察    Tab 军令    Esc 暂停";
        private const string HoldControls = "WASD 移动    鼠标 观察    长按 E 用力    Tab 军令    Esc 暂停";

        private WheelPhase phase;
        private float phaseTime, extraction, threading, timberMove, travel;
        private float swingClock, recoilClock, dodgeClock;
        private bool liftCuePlayed, swingCommitted, slippedPastBlade, timberGripped;
        private float dodgeSide;
        private Vector3 dodgeStart;
        private Vector3 beforeMemory, beforeMemoryLook;
        private Pose foeBeforeFall;
        private bool memoryCutSwapped;
        private Vector3 timberGripFeet;
        private CampaignChapterThree preparedEscort;

        protected override int Number => 2;
        protected override string Title => "车轮";

        internal bool QaReadyForEscort => phase == WheelPhase.Handoff && CurrentSpeaker == "推车兵";
        internal Transform QaRepairCart => cart;
        internal Transform EscortWu => wu;
        internal Transform EscortZhao => zhao;
        internal Transform EscortCorporal => corporal;
        internal Transform EscortTail => cartSoldier;
        internal Transform EscortFlag => companyFlag;
        internal Transform EscortLeftWheel => leftWheel;
        internal Transform EscortRightWheel => rightWheel;
        internal LineRenderer EscortRope => workingRope;

        protected override void BuildStage()
        {
            BuildWheelScene();
            SceneVideo = StoryVideo.Create(transform, "ChenAnLegWrapMemory.mp4");
            SceneVideo.Prepare();
            if (CampaignNavigation.CanLoad(3))
            {
                var next = new GameObject("第三章 · 原地接车");
                next.SetActive(false);
                next.transform.SetParent(transform, false);
                preparedEscort = next.AddComponent<CampaignChapterThree>();
                preparedEscort.PrimeEscortField(Field, PreviousRally);
            }
            PlacePlayer(StartFeet, WheelAim);
            Objective(MainObjective);
            Hint("从车尾走到赵平那一侧，找到压进右车轮的牵绳。");
            Controls(WalkControls);
            PlayLines(new CampaignLine("吴成", "看轮子。别光拉绳。", 2f),
                new CampaignLine("赵平", "我抬这边，你抽。", 1.8f),
                new CampaignLine("陈安", "压得太紧。", 1.35f));
        }

        protected override void Step(float dt, CampaignInput input)
        {
            phaseTime += dt;
            Transform speaking = CurrentSpeaker switch { "吴成" => wu, "赵平" => zhao, "伍长" => corporal, "推车兵" => cartSoldier, _ => null };
            if (speaking != null && phase is WheelPhase.Briefing or WheelPhase.Handoff or WheelPhase.DefenceBriefing)
                ChapterFigureMotion.Imported(speaking, "Idle_Talking_Loop", phaseTime / 2.93f, .46f);
            switch (phase)
            {
                case WheelPhase.Briefing:
                    Walk(dt, input);
                    MoveWheelTeam();
                    MarkRope(WheelAim, "抽出牵绳", false);
                    if (!DialoguePlaying)
                        SetPhase(WheelPhase.Lift);
                    break;
                case WheelPhase.Lift:
                    Walk(dt, input);
                    PullRope(dt, input.HoldUse);
                    break;
                case WheelPhase.DefenceBriefing:
                    Walk(dt, input);
                    swingClock = Mathf.Min(.8f, phaseTime);
                    UpdateApproachingFoe(swingClock);
                    if (!DialoguePlaying)
                        SetPhase(WheelPhase.Defend);
                    break;
                case WheelPhase.Defend:
                    Defend(dt, input);
                    break;
                case WheelPhase.IntoMemory:
                    TransitionMemory(dt, entering: true);
                    break;
                case WheelPhase.Memory:
                    if (SceneVideo.Failed || SceneVideo.ReachedEnding)
                        EndMemory();
                    break;
                case WheelPhase.OutOfMemory:
                    TransitionMemory(dt, entering: false);
                    break;
                case WheelPhase.Tie:
                    Walk(dt, input);
                    TieRope(dt, input.HoldUse);
                    break;
                case WheelPhase.Clear:
                    Walk(dt, input);
                    ClearTimber(dt, input.HoldUse);
                    break;
                case WheelPhase.Grip:
                    Walk(dt, input);
                    GripCart(input.PressedUse);
                    break;
                case WheelPhase.Push:
                    PushCart(dt, input);
                    break;
                case WheelPhase.Handoff:
                    Walk(dt, input);
                    if (preparedEscort != null)
                        preparedEscort.MoveLeadFlag(companyFlag, 11.5f, dt);
                    if (!DialoguePlaying)
                    {
                        SetPhase(WheelPhase.Finished);
                        if (preparedEscort != null)
                            EnterChapter(new CampaignBattlefieldHandoff { Cart = cart.gameObject, KeepPlayerPose = true }, preparedEscort);
                        else
                            Complete("同袍", Tongpao);
                    }
                    break;
            }
        }

        private void SetPhase(WheelPhase next)
        {
            phase = next;
            phaseTime = 0f;
            Progress();
            InteractionPoint(null);
            Controls(next switch
            {
                WheelPhase.Lift or WheelPhase.Tie or WheelPhase.Clear => HoldControls,
                WheelPhase.Defend => "WASD 移动    鼠标右键 格挡    鼠标左键 推挡    Space 闪避    Esc 暂停",
                WheelPhase.IntoMemory or WheelPhase.Memory or WheelPhase.OutOfMemory => "Esc 暂停",
                WheelPhase.Grip => "WASD 移动    鼠标 观察    E 扶车    Esc 暂停",
                WheelPhase.Push => "W 推车    E 松手    Esc 暂停",
                _ => WalkControls
            });
            switch (next)
            {
                case WheelPhase.Clear:
                    Objective("任务二 · 移开车头的木料");
                    Hint(ClearTimberHint);
                    break;
                case WheelPhase.Grip:
                    Objective("任务二 · 回到车尾扶车");
                    Hint(CartGripHint);
                    break;
                case WheelPhase.Push:
                    Objective("任务二 · 推车越过卡点");
                    Hint(PushHint);
                    break;
            }
        }

        private void PullRope(float dt, bool held)
        {
            float cycle = phaseTime % LiftPeriod;
            float lift = Mathf.SmoothStep(0, 1f, Mathf.InverseLerp(.82f, 1.78f, cycle)) *
                (1f - Mathf.SmoothStep(0, 1f, Mathf.InverseLerp(4.85f, 5.6f, cycle)));
            bool open = lift > .83f;
            cart.rotation = Quaternion.Euler(0, 0, lift * 10.4f);
            cart.position = Vector3.up * (.029f * lift);
            zhao.position = ZhaoCartSpot + Vector3.up * (.07f * lift);
            zhao.rotation = Quaternion.Euler(-11f - lift * 14f, 170, -4);
            ChapterFigureMotion.Imported(zhao, "Fixing_Kneeling", .23f + lift * .52f, .51f);

            bool targetingWheel = LooksAt(WheelAim, 2.65f);
            MarkRope(WheelAim, "抽出牵绳", targetingWheel && open && extraction < 1f);
            if (open && !liftCuePlayed && !DialoguePlaying)
            {
                Say("赵平", "再抬一点。好了，抽！", 1.6f);
                liftCuePlayed = true;
            }

            Hint(!targetingWheel ? "绕到赵平身边，低头看右轮下的牵绳。"
                : open ? "右轮已抬起 · 按住 E 把牵绳抽出"
                : "右轮压着绳。看赵平把轮子抬高，再按住 E。");
            if (open && held && targetingWheel)
                extraction = Mathf.MoveTowards(extraction, 1f, dt / 1.42f);
            else if (!open)
                extraction = Mathf.MoveTowards(extraction, 0f, dt * .22f);
            DrawRope(extraction, 0f);
            if (targetingWheel)
                Progress(extraction);
            else
                Progress();

            if (extraction < 1f || DialoguePlaying)
                return;

            cart.position = Vector3.zero;
            cart.rotation = Quaternion.identity;
            zhao.position = ZhaoCartSpot;
            DrawRope(1, 0);
            foe.gameObject.SetActive(true);
            Objective("任务二 · 留在吴成身侧，挡开逼来的守军");
            Hint("转向右边，走到吴成举盾的一侧。");
            SetPhase(WheelPhase.DefenceBriefing);
            PlayLines(new CampaignLine("伍长", "别越过矛尖！近处留给我们。", 2.25f),
                new CampaignLine("吴成", "贴这边，先护同袍！", 1.65f));
        }

        private void UpdateApproachingFoe(float swing)
        {
            float stride = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0, 1.45f, swing));
            float windup = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.8f, SwingTelegraph, swing));
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SwingTelegraph, SwingImpact, swing));
            foe.position = Vector3.Lerp(FoeWaiting, FoeStrike, stride) + Vector3.left * (reach * .24f);
            foe.rotation = Quaternion.Euler(0, 75f, -2f + windup * 18f - reach * 40f);
            CampaignGuardPose.Arm(foeArm, windup, reach);
            ChapterFigureMotion.Guard(foe, reach > 0 ? "Sword_Attack" : "Sword_Idle",
                reach > 0 ? .17f + reach * .47f : .37f, .61f, foeArm);
            shield.localRotation = Quaternion.Euler(Mathf.Lerp(3f, -19f, stride), -7f * stride, 12f + 13f * reach);
        }

        private void Defend(float dt, CampaignInput input)
        {
            if (input.Dodge && dodgeClock <= 0 && !swingCommitted && swingClock >= SwingTelegraph &&
                Mathf.Abs(input.Move.x) > .15f && NearCover() && LooksAt(foe.position + Vector3.up * 1.14f, 3.18f))
            {
                dodgeSide = Mathf.Sign(input.Move.x);
                dodgeStart = Feet;
                dodgeClock = .23f;
            }
            if (dodgeClock > 0f)
            {
                float step = Mathf.Min(dodgeClock, dt);
                dodgeClock -= step;
                Walk(step, new CampaignInput(new Vector2(dodgeSide, 0), input.Look, sprint: true));
                if (dodgeClock <= 0 && Vector3.ProjectOnPlane(Feet - dodgeStart, Vector3.up).sqrMagnitude >= .50f * .50f)
                    swingCommitted = slippedPastBlade = true;
            }
            else
                Walk(dt, input);

            bool covered = NearCover();
            bool facing = LooksAt(foe.position + Vector3.up * 1.14f, 3.18f);
            if (swingClock >= SwingImpact)
            {
                recoilClock = Mathf.Min(recoilClock + dt, FoeRecoilTime);
                float recoil = Mathf.SmoothStep(0f, 1f, recoilClock / FoeRecoilTime);
                foe.position = FoeStrike + Vector3.Lerp(Vector3.left * .24f, new Vector3(slippedPastBlade ? .18f : .43f, 0, .06f), recoil);
                foe.rotation = Quaternion.Euler(0, Mathf.Lerp(75f, 79f, recoil), Mathf.Lerp(-24f, 24f, recoil));
                CampaignGuardPose.Arm(foeArm, 1f - recoil, 1f - recoil);
                ChapterFigureMotion.Guard(foe, "Hit_Chest", recoil, .64f, foeArm);
                shield.localRotation = Quaternion.Euler(Mathf.Lerp(-19f, -9f, recoil),
                    Mathf.Lerp(-7f, -17f, recoil), Mathf.Lerp(25f, 27f, recoil));
                bool reachedCounter = facing && (covered || slippedPastBlade);
                Hint(reachedCounter ? (slippedPastBlade ? "已避开刀锋 · 从侧面按鼠标左键推挡" : "守军被挡开 · 对准他，按鼠标左键推挡")
                    : "守军被挡开了。回到吴成身侧，对准守军。");
                if (reachedCounter && recoilClock >= FoeRecoilTime && input.Strike)
                    EnterMemory();
                return;
            }

            if (swingClock < SwingTelegraph)
                swingClock = Mathf.Min(SwingTelegraph, swingClock + dt);
            else if (!swingCommitted && covered && facing && input.Guard)
                swingCommitted = true;

            if (swingCommitted)
            {
                swingClock = Mathf.Min(SwingImpact, swingClock + dt);
                if (swingClock >= SwingImpact)
                    Effect("steps", .43f);
            }
            UpdateApproachingFoe(swingClock);
            Hint(!covered ? "走到吴成的木盾旁。"
                : !facing ? "转向木盾前的守军。"
                : swingCommitted ? (slippedPastBlade ? "避开了。转向守军。" : "稳住木盾。")
                : swingClock >= SwingTelegraph ? "按住右键格挡，或按 A / D + 空格侧闪"
                : "面向守军，等他抬起兵刃。");
        }

        private bool NearCover() => Vector3.ProjectOnPlane(Feet - GuardFeet, Vector3.up).sqrMagnitude < 1.3f * 1.3f
            && Feet.x <= wu.position.x + .54f;

        private void EnterMemory()
        {
            Effect("steps", .45f);
            foeBeforeFall = new Pose(foe.position, foe.rotation);
            beforeMemory = Feet;
            beforeMemoryLook = Eye.transform.position + Eye.transform.forward * 4f;
            Hint(string.Empty);
            memoryCutSwapped = false;
            SetPhase(WheelPhase.IntoMemory);
        }

        private void TransitionMemory(float dt, bool entering)
        {
            float time = phaseTime - (entering ? AfterGuardBeat : 0f);
            if (entering && phaseTime < AfterGuardBeat + StoryDissolve.FadeOut)
            {
                float tip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, AfterGuardBeat + .21f, phaseTime));
                foe.SetPositionAndRotation(Vector3.Lerp(foeBeforeFall.position, FoeStrike + new Vector3(.75f, 0, .27f), tip),
                    Quaternion.Slerp(foeBeforeFall.rotation, Quaternion.Euler(0, 81f, 83f), tip));
            }
            if (!memoryCutSwapped && time >= StoryDissolve.SwapAt)
            {
                memoryCutSwapped = true;
                if (entering)
                {
                    SuppressFieldHud(true);
                }
                else
                {
                    SceneVideo.Stop();
                    SceneVideoFrame = null;
                    PlacePlayer(beforeMemory, beforeMemoryLook);
                    wu.position = WuCartSpot + new Vector3(-.98f, 0, -.6f);
                    wu.rotation = Quaternion.Euler(-23f, 160, -4);
                    Objective(TieObjective);
                    SuppressFieldHud(false);
                }
            }

            if (entering && time >= StoryDissolve.RevealAt)
            {
                if (SceneVideo.ReadyToReveal(dt))
                    SceneVideoFrame = SceneVideo.Frame;
                else
                {
                    time = StoryDissolve.RevealAt;
                    phaseTime = AfterGuardBeat + time;
                    if (SceneVideo.Failed)
                    {
                        Fade(1f);
                        EndMemory();
                        phaseTime = StoryDissolve.FadeOut;
                        return;
                    }
                }
            }

            Fade(StoryDissolve.Opacity(time));
            bool battlefieldVisible = entering ? !memoryCutSwapped : memoryCutSwapped;
            BlendAmbience(null, battlefieldVisible ? StoryDissolve.RoomTone(ScreenFade) : 0f);
            SceneVideo.SetGain(1f - ScreenFade);

            if (time < StoryDissolve.Duration)
                return;

            if (entering)
                SetPhase(WheelPhase.Memory);
            else
                ResumeAtCart();
        }

        private void EndMemory()
        {
            memoryCutSwapped = false;
            SetPhase(WheelPhase.OutOfMemory);
        }

        private void ResumeAtCart()
        {
            SetPhase(WheelPhase.Tie);
            Hint("回到右轮边，寻找吴成按住的绳环。");
            PlayLines(new CampaignLine("吴成", "看我按着的地方。穿过去。", 2.1f),
                new CampaignLine("陈安", "……手有点抖。", 1.65f));
        }

        private void TieRope(float dt, bool held)
        {
            bool atKnot = LooksAt(RopeKnotAim);
            MarkRope(RopeKnotAim, "穿绳并拉紧", atKnot);
            Hint(atKnot ? "按住 E，把牵绳穿过车辕的绳环并拉紧"
                : "看近处车辕右侧的绳环，靠近后再系。");
            if (atKnot && held)
            {
                threading = Mathf.MoveTowards(threading, 1, dt / 1.6f);
                DrawRope(1, threading);
            }
            Progress(atKnot ? threading : -1f);
            if (threading < 1)
                return;

            wu.position = WuCartSpot;
            wu.rotation = Quaternion.Euler(0, 77, 0);
            SetPhase(WheelPhase.Clear);
        }

        private void MarkRope(Vector3 point, string action, bool available)
        {
            InteractionPoint((Feet - point).sqrMagnitude <= 5f * 5f ? point : (Vector3?)null,
                action, available);
        }

        private Vector3 TimberGripPoint => timber.TransformPoint(new Vector3(.37f, .62f, 0));

        private void ClearTimber(float dt, bool held)
        {
            bool nearby = LooksAt(TimberGripPoint, 2.95f);
            if (!held || (Feet - timberGripFeet).sqrMagnitude > 1.4f * 1.4f)
                timberGripped = false;
            if (held && nearby && !timberGripped)
            {
                timberGripped = true;
                timberGripFeet = Feet;
            }
            Hint(nearby || timberGripped ? "按住 E，把挡在车头前的木料拖到路边" : ClearTimberHint);
            if (timberGripped)
            {
                timberMove = Mathf.MoveTowards(timberMove, 1f, dt / 1.85f);
                float travel = Mathf.SmoothStep(0, 1, timberMove);
                timber.position = Vector3.Lerp(BlockingBeam, BeamParked, travel);
                timber.rotation = Quaternion.Euler(-1, -10f + travel * 21f, 0);
            }
            Progress(nearby || timberGripped ? timberMove : -1f);
            if (timberMove >= 1f)
                SetPhase(WheelPhase.Grip);
        }

        private void GripCart(bool pressed)
        {
            bool atGrip = LooksAt(CartGrip + Vector3.forward * travel, 2.4f);
            Hint(atGrip ? "E 扶住车尾。扶稳后，按 W 推过卡点。" : CartGripHint);
            if (atGrip && pressed)
            {
                SetPhase(WheelPhase.Push);
                AlignWithCart();
            }
        }

        private void AlignWithCart()
        {
            Vector3 feet = CartWorkFeet + Vector3.forward * travel;
            PlacePlayer(feet, new Vector3(.27f, 1.13f, 1.68f + travel));
        }

        private void PushCart(float dt, CampaignInput input)
        {
            if (travel >= ClearedDistance)
            {
                SettleCart();
                return;
            }
            if (input.PressedUse)
            {
                SetPhase(WheelPhase.Grip);
                return;
            }

            Hint(PushHint);
            if (input.Move.y <= .05f)
                return;

            float before = travel;
            travel = Mathf.Min(ClearedDistance, travel + dt * 1.43f * Mathf.Clamp01(input.Move.y));
            cart.position = Vector3.forward * travel;
            float wheelAngle = travel / .43f * Mathf.Rad2Deg;
            leftWheel.localRotation = rightWheel.localRotation = Quaternion.Euler(wheelAngle, 0, 0);
            zhao.position = ZhaoCartSpot + Vector3.forward * travel;
            corporal.position = CorporalCartSpot + Vector3.forward * travel;
            cartSoldier.position = SoldierCartSpot + Vector3.forward * travel;
            ChapterFigureMotion.Imported(zhao, "Push_Loop", travel / 1.15f, .61f);
            ChapterFigureMotion.Imported(cartSoldier, "Push_Loop", travel / 1.25f, .83f);
            DrawRope(1, 1);
            AlignWithCart();
            Progress(travel / ClearedDistance);
            if (before < 1.45f && travel >= 1.45f)
                Say("赵平", "动了！再一下。", 1.35f);
            if (travel >= ClearedDistance)
                SettleCart();
        }

        private void SettleCart()
        {
            if (DialoguePlaying)
            {
                Hint("右轮已越过卡点，稳住车尾。");
                return;
            }

            SetPhase(WheelPhase.Handoff);
            Objective("下一步 · 听伍长交代送车去向");
            Hint(string.Empty);
            AnnounceTaskCompletion("任务二完成 · 器材车已脱困", "同袍", Tongpao);
            PlayLines(new CampaignLine("赵平", "右轮出来了，车能走。", 2f),
                new CampaignLine("伍长", "前头本方兵守着一块空地。认准横纹旗，把车送到那里。吴成挡外侧。赵平拉绳，陈安把住车辕，带好车头。", 5.95f),
                new CampaignLine("推车兵", "车尾我跟着。", 1.5f));
        }
    }
}
