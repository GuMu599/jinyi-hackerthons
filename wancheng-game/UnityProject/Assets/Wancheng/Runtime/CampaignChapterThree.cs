using UnityEngine;

namespace Wancheng
{
    [DefaultExecutionOrder(160)]
    public sealed partial class CampaignChapterThree : CampaignChapter
    {
        private enum Part { Escort, Loading, LetArcherShoot, Advance, Arrival, ClearRoad, Carrier, Ending, Finished }
        private enum Pressure { Approaching, Held, Recovering, Resolved }

        protected override int Number => 3;
        protected override string Title => "送过去";

        private static readonly Vector3 CartHalfSize = new Vector3(.91f, .51f, 1.42f);
        private static readonly Vector3 HandleOffset = new Vector3(0, .77f, -1.52f);
        private static readonly Vector3 HandlerFeetOffset = new Vector3(0, .03f, -2.03f);
        private const float HandlerClearance = .29f;
        private static readonly Vector3[] CartCorners =
        {
            new Vector3(-.86f, 0, -1.35f), new Vector3(.86f, 0, -1.35f),
            new Vector3(-.86f, 0, 1.36f), new Vector3(.86f, 0, 1.36f)
        };
        private readonly Collider[] obstructions = new Collider[24];
        private AllyFall wuFall, zhaoFall;
        private Part part;
        private Pressure pressure;
        private bool holdingCart, announcedFlags, calledApproach, announcedRoad;
        private bool wounded;
        private int lostCompanions, clearedStones, carriageInterruptions;
        private float rollingSpeed, handViewYaw, handViewPitch, brakedSeconds, exposure, stopSeconds;
        private float reloadSeconds, pressureTime, travelTime, endingTime;
        private Vector3 archerSpot, opponentStart, chokeOpponentStart, collapseStart;
        private const string Xianzhen = "陷阵是冒险攻入、冲击敌人的阵列。《典韦传》记曹操招募陷阵之士，典韦应募在先。陈安此处参加的是一场虚构的局部突入，任务成果是后队终于能走。";

        private sealed class AllyFall
        {
            private readonly Transform figure;
            private readonly Vector3 start, destination;
            private readonly Quaternion upright, fallen;
            private float elapsed;

            internal AllyFall(Transform figure, Vector3 at)
            {
                this.figure = figure;
                start = figure.position;
                destination = at + Vector3.up * .16f;
                upright = figure.rotation;
                fallen = Quaternion.Euler(-83f, figure.eulerAngles.y, 5f);
            }

            internal void Step(float dt)
            {
                if (elapsed >= .84f)
                    return;
                elapsed = Mathf.Min(.84f, elapsed + dt);
                ChapterFigureMotion.Imported(figure, "Hit_Chest", elapsed / .33f, .78f);
                float fall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.19f, .84f, elapsed));
                figure.SetPositionAndRotation(Vector3.Lerp(start, destination, fall), Quaternion.Slerp(upright, fallen, fall));
            }
        }

        internal string QaPart => part.ToString();
        internal Transform QaCart => cart;
        internal Transform QaArcher => archer;
        internal Transform QaOpponent => part is Part.Loading or Part.LetArcherShoot ? reloadOpponent : roadOpponent;
        internal Transform QaStone(int index) => stones[index].Model;
        internal Transform QaLog => log.Model;
        internal Transform QaCarrier => carrier;
        internal bool QaHoldingCart => holdingCart;
        internal int QaLostCompanions => lostCompanions;
        internal bool QaCartInside => CartInsideReceiving();
        internal bool QaWounded => wounded;

        protected override void BuildStage()
        {
            ArrangeEscort();
            SetWalkBounds(Rect.MinMaxRect(-39f, -28f, 39f, Mathf.Max(93f, WallZ(0f) + 4f)));
            if (Incoming?.KeepPlayerPose != true)
                PlacePlayer(OnGround(new Vector3(cart.position.x, .03f, cart.position.z - 2.7f)), cart.TransformPoint(HandleOffset));
            Objective("任务三 · 循横纹旗，推车到城墙下");
            Hint("看车把，按 E 扶车。左路较窄，有盾兵遮护。右路较宽，会受袭扰。");
            if (Incoming == null)
                AimAllies(.01f);
        }

        protected override void Step(float dt, CampaignInput input)
        {
            travelTime += dt;
            wuFall?.Step(dt);
            zhaoFall?.Step(dt);
            StepFlagSignals(dt);
            Controls(holdingCart ? "W / S 推退    A / D 转向    鼠标 观察    E 松手    Tab 军令    Esc 暂停" :
                "WASD 移动    E 互动    左键 推挡    右键 格挡    Space 闪避    Tab 军令");

            switch (part)
            {
                case Part.Escort:
                case Part.Advance:
                    Escort(dt, input);
                    break;
                case Part.Loading:
                    Loading(dt, input);
                    break;
                case Part.LetArcherShoot:
                    LetArcherShoot(dt, input);
                    break;
                case Part.Arrival:
                    Walk(dt, input);
                    if (!DialoguePlaying)
                    {
                        part = Part.ClearRoad;
                        Objective("任务四 · 与同袍清出通路，让搬运兵通过");
                    }
                    break;
                case Part.ClearRoad:
                    ClearRoad(dt, input);
                    break;
                case Part.Carrier:
                    Walk(dt, input);
                    MoveCarrier(dt);
                    break;
                case Part.Ending:
                    Fall(dt);
                    break;
            }
        }

        private void Escort(float dt, CampaignInput input)
        {
            if (holdingCart && input.PressedUse)
                LetGo();
            else if (!holdingCart)
            {
                Walk(dt, input);
                if (input.PressedUse && LooksAt(cart.TransformPoint(HandleOffset), 2.7f))
                {
                    holdingCart = true;
                    Vector3 look = Eye.transform.eulerAngles;
                    handViewYaw = Mathf.Clamp(Mathf.DeltaAngle(cart.eulerAngles.y, look.y), -69f, 69f);
                    handViewPitch = Mathf.Clamp(Mathf.DeltaAngle(0, look.x), -24f, 35f);
                }
            }

            if (holdingCart)
            {
                InteractionPoint(null);
                Drive(dt, input);
            }
            else
            {
                rollingSpeed = 0;
                Vector3 handle = cart.TransformPoint(HandleOffset);
                InteractionPoint(HorizontalDistance(Feet, handle) < 4.4f ? handle : (Vector3?)null,
                    "扶住车把", LooksAt(handle, 2.7f));
            }
            AimAllies(dt);
            if (holdingCart && Mathf.Abs(rollingSpeed) > .16f)
                ChapterFigureMotion.Imported(tail, "Push_Loop", travelTime * .64f, .84f);

            float z = cart.position.z;
            if (!announcedFlags && (z > RoadZ(8.5f) || Feet.z > RoadZ(8.5f)))
            {
                announcedFlags = true;
                Say("伍长", "认横纹旗！那队去别处，咱们车送前头！", 3.6f);
            }

            if (part == Part.Escort && z >= RoadZ(28.2f))
            {
                PrepareToReload();
                return;
            }

            if (part == Part.Advance)
            {
                ShowLosses(z);
                if (z > RoadZ(49.5f) && !calledApproach && !DialoguePlaying && lostCompanions == 2)
                {
                    calledApproach = true;
                    Say("接应兵", "车进来！这边我们挡着！", 2.35f);
                }

                bool inside = CartInsideReceiving();
                bool aligned = Vector3.Dot(cart.forward, Vector3.forward) >= .90f;
                bool stopped = Mathf.Abs(rollingSpeed) < .075f && (!holdingCart || Mathf.Abs(input.Move.y) < .025f);
                brakedSeconds = inside && aligned && stopped ? brakedSeconds + dt : 0;
                if (brakedSeconds >= .6f && lostCompanions == 2 && !DialoguePlaying)
                {
                    Arrive();
                    return;
                }
                if (z > RoadZ(50f))
                {
                    Hint(inside && !aligned ? "车已入场地。按 A / D 调正车头，再松开 W / S 停稳。" :
                        inside ? "车轮已全部入场地。松开 W / S 停稳，或按 E 松手。" :
                        "把完整车身带进车辙尽头的待命空地，再停车。可以按 S 倒回调整。");
                    Progress(inside && aligned ? Mathf.Clamp01(brakedSeconds / .6f) : -1);
                    return;
                }
            }

            if (!holdingCart)
            {
                Progress();
                Hint("看向车把，按 E 扶车。看横纹旗确认下一段方向。");
                return;
            }

            bool alongOutside = OutsideCover();
            Progress(alongOutside && stopSeconds == 0 ? exposure / 2.55f : -1f);
            if (stopSeconds > 0)
                Hint("外侧有袭扰。先停一停，车稳后再走。");
            else if (part == Part.Escort && z < RoadZ(7f))
                Hint("盾后的窄路省心，外侧宽路推得快。走外侧可以松开 W，避开连续袭扰。");
            else if (part == Part.Escort && z > RoadZ(7f) && z < RoadZ(26f))
                Hint(cart.position.x < 0 ? "盾兵身侧有遮护。窄处用 A / D 调头，必要时按 S 倒一点。" :
                    exposure > 1.5f ? "外侧压力升高 · 松开 W 停稳片刻，再推车。" : "外侧宽路 · 可以快推。注意袭扰进度。");
            else
                Hint(lostCompanions == 2 ? "牵引变弱了。用 A / D 带正车头，盯宽横纹旗继续走。" :
                    "W 推车　S 倒退　A / D 转向　E 松手");
        }

        private bool OutsideCover() => part == Part.Escort && cart.position.x > 2.7f && cart.position.z > RoadZ(9f) && cart.position.z < RoadZ(26f);

        private void Drive(float dt, CampaignInput input)
        {
            handViewYaw = Mathf.Clamp(handViewYaw + input.Look.x * 1.8f, -69f, 69f);
            handViewPitch = Mathf.Clamp(handViewPitch - input.Look.y * 1.8f, -24f, 35f);
            stopSeconds = Mathf.Max(0, stopSeconds - dt);
            bool exposed = OutsideCover();
            bool unsupported = part == Part.Advance && lostCompanions == 1 && cart.position.z < RoadZ(45.8f);
            if ((exposed || unsupported) && input.Move.y > .1f && stopSeconds == 0)
            {
                exposure += dt;
                if (exposure >= (unsupported ? 1.9f : 2.55f))
                {
                    exposure = 0;
                    stopSeconds = .85f;
                    carriageInterruptions++;
                    ShowCloseImpact();
                }
            }
            else if (stopSeconds == 0)
                exposure = Mathf.Max(0, exposure - dt * 1.6f);

            float pull = lostCompanions == 2 ? 1.68f : lostCompanions == 1 ? 2.03f : exposed ? 2.94f :
                part == Part.Escort && cart.position.x < -3.3f && cart.position.z < RoadZ(26f) ? 2.10f : 2.45f;
            float wanted = stopSeconds > 0 ? 0 : (input.Move.y >= 0 ? pull : 1.32f) * input.Move.y;
            rollingSpeed = Mathf.MoveTowards(rollingSpeed, wanted, dt * (Mathf.Abs(wanted) < .03f ? 8f : 3.25f));
            Vector3 at = cart.position;
            Quaternion current = cart.rotation;
            float turn = input.Move.x * dt * (Mathf.Abs(rollingSpeed) < .2f ? 69f : 58f);
            Quaternion turned = current * Quaternion.AngleAxis(turn, Vector3.up);
            if (CanSetCart(at, turned))
                current = turned;
            Vector3 advance = at + current * Vector3.forward * (rollingSpeed * dt);
            advance.y = GroundHeight(advance);
            if (CanSetCart(advance, current))
            {
                wheelTurn = Mathf.Repeat(wheelTurn + rollingSpeed * dt / .43f * Mathf.Rad2Deg, 360f);
                leftWheel.localRotation = rightWheel.localRotation = Quaternion.Euler(wheelTurn, 0, 0);
                at = advance;
            }
            else
                rollingSpeed = 0;

            cart.SetPositionAndRotation(at, current);
            SetCartCamera();
        }

        private bool CanSetCart(Vector3 position, Quaternion rotation)
        {
            if (position.z < RoadZ(-5f) || position.z > RoadZ(62f) || Mathf.Abs(position.x) > 10.1f)
                return false;
            int count = Physics.OverlapBoxNonAlloc(position + Vector3.up * .82f, CartHalfSize, obstructions,
                rotation, ~0, QueryTriggerInteraction.Ignore);
            if (!AreCartContactsClear(count))
                return false;

            Vector3 handlerFeet = position + rotation * HandlerFeetOffset;
            handlerFeet.y = GroundHeight(handlerFeet) + HandlerFeetOffset.y;
            count = Physics.OverlapCapsuleNonAlloc(handlerFeet + Vector3.up * .32f,
                handlerFeet + Vector3.up * 1.46f, HandlerClearance, obstructions, ~0, QueryTriggerInteraction.Ignore);
            return AreCartContactsClear(count);
        }

        private bool AreCartContactsClear(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Collider hit = obstructions[i];
                if (hit != terrain && hit.transform != cart && !hit.transform.IsChildOf(cart) && !(hit is CharacterController))
                    return false;
            }
            return true;
        }

        private void SetCartCamera()
        {
            Vector3 at = cart.TransformPoint(HandlerFeetOffset);
            at.y = GroundHeight(at) + HandlerFeetOffset.y;
            Vector3 view = cart.rotation * Quaternion.Euler(handViewPitch, handViewYaw, 0) * Vector3.forward;
            PlacePlayer(at, at + Vector3.up * 1.66f + view * 10f);
        }

        private void LetGo()
        {
            if (!holdingCart)
                return;
            holdingCart = false;
            rollingSpeed = 0;
            Vector3 drop = cart.TransformPoint(HandlerFeetOffset);
            drop.y = GroundHeight(drop) + HandlerFeetOffset.y;
            PlacePlayer(drop, drop + Vector3.up * 1.66f + Eye.transform.forward * 8f);
        }

        private bool CartInsideReceiving()
        {
            foreach (Vector3 offset in CartCorners)
            {
                Vector3 edge = cart.TransformPoint(offset);
                if (Mathf.Abs(edge.x) > 5.30f || edge.z < RoadZ(53.0f) || edge.z > RoadZ(61.0f))
                    return false;
            }
            return true;
        }

        private void PrepareToReload()
        {
            rollingSpeed = 0;
            part = Part.Loading;
            float side = cart.position.x > 0 ? -1f : 1f;
            archerSpot = OnGround(new Vector3(cart.position.x + side * 2.0f, .025f, cart.position.z + 1.08f));
            opponentStart = OnGround(new Vector3(archerSpot.x, .025f, archerSpot.z + 4.2f));
            archer.gameObject.SetActive(true);
            reloadOpponent.gameObject.SetActive(true);
            archer.SetPositionAndRotation(archerSpot, Quaternion.Euler(0, 180f, 0));
            reloadOpponent.SetPositionAndRotation(opponentStart, Quaternion.identity);
            wu.position = OnGround(new Vector3(archerSpot.x - side * .75f, .025f, archerSpot.z + .45f));
            DrawShot();
            PlayLines(new CampaignLine("弩手", "弦还没张好！挡住近的！", 2.2f),
                new CampaignLine("吴成", "车边留个人，别往前追！", 2.2f),
                new CampaignLine("伍长", "贴住他这边，等能走了再推！", 2.3f));
            Effect("order", .48f);
        }

        private void Loading(float dt, CampaignInput input)
        {
            if (holdingCart)
            {
                if (input.PressedUse)
                    LetGo();
                Hint("弩手正在装填。按 E 松开车把，走到弩手身边挡住逼近的人。");
                return;
            }

            Walk(dt, input);
            bool atArcher = HorizontalDistance(Feet, archerSpot) < 3.15f;
            ReceivePressure(reloadOpponent, reloadArm, opponentStart, archerSpot + Vector3.forward * .90f, dt, input, atArcher);
            if (atArcher && (pressure is Pressure.Recovering or Pressure.Resolved))
                reloadSeconds = Mathf.Min(5.2f, reloadSeconds + dt);
            ChapterFigureMotion.Imported(archer, "Fixing_Kneeling", .23f + reloadSeconds / 5.2f * .61f, .42f);
            crossbowPivot.rotation = Quaternion.Euler(24f + Mathf.Sin(reloadSeconds * 4.2f) * 13f, 0, 0);
            Progress(reloadSeconds / 5.2f);
            Hint(DefenceHint(atArcher, "到弩手身边，留在能互相照看的地方。", "守军退开了。留在弩手身边，护到弩手装好。"));

            if (reloadSeconds >= 5.2f && pressure == Pressure.Resolved && !DialoguePlaying)
            {
                ResetPressure();
                crossbowPivot.rotation = Quaternion.identity;
                Say("弩手", "装好了，退到旁边！", 2.1f);
                part = Part.LetArcherShoot;
            }
        }

        private void LetArcherShoot(float dt, CampaignInput input)
        {
            Walk(dt, input);
            Progress();
            Hint("向左或向右挪一步，让开弩手正前方。");
            Vector3 line = Feet - archerSpot;
            if (line.z > -.2f && line.z < 6.0f && Mathf.Abs(line.x) < .9f)
                return;
            if (DialoguePlaying)
                return;

            crossbowPivot.rotation = Quaternion.Euler(-6f, 0, 0);
            DrawShot();
            reloadOpponent.position += Vector3.forward * 2.8f;
            reloadOpponent.gameObject.SetActive(false);
            Say("赵平", "路空出来了，走！", 2.05f);
            Effect("steps", .45f);
            Objective("任务三 · 车轮全部进入待命空地，再把车停稳");
            part = Part.Advance;
        }

        private void ShowLosses(float z)
        {
            if (DialoguePlaying)
                return;
            if (lostCompanions == 0 && z > RoadZ(36.8f))
            {
                lostCompanions = 1;
                Vector3 fall = cart.position + cart.right * 2.35f - cart.forward * .25f;
                fall.y = GroundHeight(fall);
                wuFall = new AllyFall(wu, fall);
                PlayLines(new CampaignLine("吴成", "车别停。", 1.0f),
                    new CampaignLine("赵平", "吴成？", .9f),
                    new CampaignLine("伍长", "我顶这边。你拉。", 1.25f),
                    new CampaignLine("陈安", "……走。", 1.1f));
            }
            else if (lostCompanions == 1 && z > RoadZ(43.6f))
            {
                lostCompanions = 2;
                Vector3 fall = cart.position + cart.right * 1.9f + cart.forward * 2.1f;
                fall.y = GroundHeight(fall);
                zhaoFall = new AllyFall(zhao, fall);
                Quaternion slipped = cart.rotation * Quaternion.Euler(0, 12.5f, 0);
                if (CanSetCart(cart.position, slipped))
                    cart.rotation = slipped;
                PlayLines(new CampaignLine("陈安", "后头扶住车尾！", 1.1f),
                    new CampaignLine("推车兵", "扶着。你把绳拿住。", 1.28f),
                    new CampaignLine("陈安", "赵平……", 1.0f),
                    new CampaignLine("伍长", "先把车送到。", 1.1f));
            }
        }

        private void Arrive()
        {
            LetGo();
            part = Part.Arrival;
            InteractionPoint(null);
            Progress();
            corporal.position = RoadPoint(-1.65f, .025f, 63.9f);
            carrier.gameObject.SetActive(true);
            Objective("前往狭口 · 跟上伍长");
            Hint("看车前方，沿两侧的盾兵往前走。");
            AnnounceTaskCompletion("任务三完成 · 器材车已送达");
            PlayLines(new CampaignLine("推车兵", "车稳住了。", 1.45f),
                new CampaignLine("伍长", "前面那段路堵了，器材抬不过去。陈安，跟我清开。", 3.9f),
                new CampaignLine("陈安", "看见了，那根横木。", 2.1f));
        }

        private void ClearRoad(float dt, CampaignInput input)
        {
            Walk(dt, input);
            if (!announcedRoad && Feet.z > RoadZ(63.75f))
            {
                announcedRoad = true;
                ShieldAdvance();
                PlayLines(new CampaignLine("伍长", "盾顶过去！跟上，把这口子打开！", 2.8f),
                    new CampaignLine("接应兵", "这边顶住了！清木头！", 2.05f));
            }

            if (!wounded && roadOpponent.gameObject.activeSelf)
            {
                Progress();
                InteractionPoint(null);
                bool insideCover = HorizontalDistance(Feet, RoadPoint(0, 0, 67.95f)) < 4.45f;
                ReceivePressure(roadOpponent, roadArm, chokeOpponentStart, RoadPoint(-.82f, .02f, 68.25f), dt, input, insideCover);
                Hint(DefenceHint(insideCover, "回到横木前的盾兵身边。", "守军退开了。回到横木边。"));
                if (pressure == Pressure.Resolved)
                {
                    roadOpponent.gameObject.SetActive(false);
                    wounded = true;
                    ResetPressure();
                }
                return;
            }

            if (clearedStones < stones.Length)
            {
                DragStone(dt, input);
                return;
            }

            if (log.Amount >= 1f)
            {
                SendCarrier();
                return;
            }
            Vector3 handle = LogGrip();
            bool atLog = LooksAt(handle, 2.75f);
            InteractionPoint(HorizontalDistance(Feet, handle) < 4f ? handle : (Vector3?)null, "拖开横木", atLog);
            Hint(wounded ? "抓住横木最后一端。按住 E，把它拖到路边。" : "在盾兵旁看向横木，按住 E 和伍长一起拖。");
            Progress(atLog || log.Amount > 0 ? log.Amount : -1);
            if (!atLog || !input.HoldUse)
                return;
            if (!wounded && log.Amount + dt * .42f >= .5f)
            {
                log.Set(.5f);
                roadOpponent.gameObject.SetActive(true);
                roadOpponent.position = chokeOpponentStart;
                return;
            }

            log.Set(log.Amount + dt * (wounded ? .27f : .42f));
            if (wounded && log.Amount > .75f && !logLineSpoken && !DialoguePlaying)
            {
                logLineSpoken = true;
                Say("陈安", "还差一点……往外拖。", 1.95f);
            }
            if (log.Amount >= 1f)
                SendCarrier();
        }

        private void SendCarrier()
        {
            if (!logLineSpoken)
            {
                if (DialoguePlaying)
                    return;
                logLineSpoken = true;
                Say("陈安", "还差一点……往外拖。", 1.95f);
            }
            Physics.SyncTransforms();
            part = Part.Carrier;
            InteractionPoint(null);
            Progress();
            Hint("路口已清开，给搬运兵让出中间的路。");
        }

        private bool logLineSpoken;

        private void DragStone(float dt, CampaignInput input)
        {
            Hint("看向脚边的散石，按住 E 把它挪到路边。");
            Progress();
            InteractionPoint(null);
            float nearest = 4.0f;
            foreach (Shiftable piece in stones)
            {
                Vector3 grip = StoneGrip(piece);
                float distance = HorizontalDistance(Feet, grip);
                if (piece.Amount < 1f && distance < nearest)
                {
                    nearest = distance;
                    InteractionPoint(grip, "移开散石", false);
                }
            }
            foreach (Shiftable piece in stones)
            {
                if (piece.Amount >= 1f || !LooksAt(StoneGrip(piece), 2.42f))
                    continue;
                InteractionPoint(StoneGrip(piece), "移开散石", true);
                Progress(piece.Amount);
                if (input.HoldUse)
                {
                    piece.Set(piece.Amount + dt * 1.08f);
                    if (piece.Amount >= 1f)
                    {
                        clearedStones++;
                        Physics.SyncTransforms();
                        Effect("steps", .38f);
                    }
                }
                return;
            }
        }

        private void ReceivePressure(Transform opponent, Transform arm, Vector3 start, Vector3 threaten,
                                     float dt, CampaignInput input, bool atCover)
        {
            switch (pressure)
            {
                case Pressure.Approaching:
                    pressureTime = Mathf.Min(1f, pressureTime + dt * .54f);
                    float advance = Mathf.SmoothStep(0f, 1f, pressureTime);
                    float windup = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, 1f, pressureTime));
                    opponent.SetPositionAndRotation(Vector3.Lerp(start, threaten, advance),
                        Quaternion.Euler(0, 0, windup * 17f));
                    CampaignGuardPose.Arm(arm, windup);
                    ChapterFigureMotion.Guard(opponent, "Sword_Idle", .36f, .58f, arm);
                    if (pressureTime >= 1f)
                        pressure = Pressure.Held;
                    break;
                case Pressure.Held:
                    if (atCover && LooksAt(opponent.position + Vector3.up * 1.15f, 3.2f) &&
                        (input.Guard || input.Strike || (input.Dodge && Mathf.Abs(input.Move.x) > .2f)))
                    {
                        pressureTime = 0f;
                        pressure = Pressure.Recovering;
                        Effect("steps", .5f);
                    }
                    break;
                case Pressure.Recovering:
                    pressureTime = Mathf.Min(1f, pressureTime + dt / .9f);
                    float recoil = Mathf.SmoothStep(0f, 1f, pressureTime);
                    Vector3 retreat = Vector3.MoveTowards(threaten, start, 1.8f);
                    opponent.SetPositionAndRotation(Vector3.Lerp(threaten, retreat, recoil),
                        Quaternion.Euler(0f, -13f * recoil, 17f - 34f * recoil));
                    CampaignGuardPose.Arm(arm, 1f - recoil);
                    ChapterFigureMotion.Guard(opponent, "Hit_Chest", Mathf.Clamp01(recoil * 2.7f), .61f, arm);
                    if (pressureTime >= 1f)
                        pressure = Pressure.Resolved;
                    break;
            }
        }

        private string DefenceHint(bool atCover, string findCover, string recovered)
        {
            if (!atCover)
                return findCover;
            return pressure switch
            {
                Pressure.Held => "对准举起兵刃的守军。按住右键格挡，或按左键推挡。",
                Pressure.Recovering or Pressure.Resolved => recovered,
                _ => "留在同袍身边，面向逼近的守军。"
            };
        }

        private Vector3 LogGrip()
        {
            Transform beam = log.Model;
            float reach = Mathf.Clamp(Vector3.Dot(Feet - beam.position, beam.right), -1.43f, 1.43f);
            return beam.position + beam.right * reach + Vector3.up * .43f - Vector3.forward * .22f;
        }

        private static Vector3 StoneGrip(Shiftable piece) => piece.Model.position + Vector3.up * .27f;

        private void ResetPressure()
        {
            pressure = Pressure.Approaching;
            pressureTime = 0f;
        }

        private void MoveCarrier(float dt)
        {
            Vector3 next = Vector3.MoveTowards(carrier.position, RoadPoint(0, .025f, CarrierEnd), dt * 2.38f);
            next.y = GroundHeight(next) + .025f;
            Vector3 feet = next;
            bool playerInPassage = Feet.z > RoadZ(66.0f) && Feet.z < RoadZ(72.6f) && Mathf.Abs(Feet.x) < .79f;
            if (playerInPassage)
            {
                Hint("往左或右让开中间，让搬运兵通过。");
                return;
            }

            int count = Physics.OverlapBoxNonAlloc(feet + Vector3.up * .88f, new Vector3(.46f, .56f, .48f),
                obstructions, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int index = 0; index < count; index++)
            {
                Collider hit = obstructions[index];
                if (hit != terrain && !(hit is CharacterController) && !hit.transform.IsChildOf(carrier))
                    return;
            }
            carrier.position = next;
            if (next.z < RoadZ(72.25f) || DialoguePlaying)
                return;
            collapseStart = Eye.transform.position;
            PlayLines(new CampaignLine("搬运兵", "通了！这边能抬过去！", 2.0f),
                new CampaignLine("伍长", "陈安！陈安！", 2.2f));
            Objective("进路已清开 · 第一名搬运兵已通过");
            Hint(string.Empty);
            AnnounceTaskCompletion("任务四完成 · 搬运兵已通过");
            part = Part.Ending;
        }

        private void Fall(float dt)
        {
            endingTime += dt;
            Vector3 low = Feet + Vector3.up * .31f;
            Vector3 head = Vector3.Lerp(collapseStart, low, Mathf.SmoothStep(0, 1, (endingTime - 1.1f) / 2.3f));
            SetCamera(head, carrier.position + Vector3.up * .80f);
            Fade(Mathf.SmoothStep(0, 1, (endingTime - 3.0f) / 1.55f));
            if (!DialoguePlaying && endingTime >= 4.7f)
            {
                part = Part.Finished;
                UnlockOrder("陷阵", Xianzhen);
                if (CampaignNavigation.CanLoad(4))
                {
                    const float ladderX = 5.1f;
                    EnterChapter<CampaignChapterFour>(new CampaignBattlefieldHandoff
                    {
                        Cart = cart.gameObject,
                        GatePoint = RoadPoint(0, .035f, 73f),
                        WallPoint = OnGround(new Vector3(ladderX, .035f, WallZ(ladderX) - 1.65f)),
                        WallInward = wallInward
                    });
                }
                else
                    Complete("陷阵", Xianzhen);
            }
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }
    }
}
