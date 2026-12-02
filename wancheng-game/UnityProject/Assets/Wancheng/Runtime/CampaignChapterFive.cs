using UnityEngine;

namespace Wancheng
{
    [DefaultExecutionOrder(160)]
    public sealed partial class CampaignChapterFive : CampaignChapter
    {
        private enum Part
        {
            Ladder, Climb, Crest, HoldOff, ReachHand, Pull, PullSettle, Reinforcement, Breach,
            ReliefApproach, CarryWounded, ReliefReport, Finished
        }

        private const string Lore = "在攻城语境中，先登指率先向城上突击的行动及相应功劳。甘宁在皖城督攻在前，吕蒙率精锐跟进。前队冒险先上，你随后架稳梯具、跟进登城，让这股攻势接续下去。\n\n《三国志·吴书·甘宁传》《吕蒙传》";
        private const float ClimbSpeed = .146f;
        private const float LedgeSpace = .66f;
        private const float CrestSeconds = 1.18f;
        private const float DefenderApproachSeconds = .95f;
        private const float FollowerSeconds = 1.67f;
        private const float FollowerInterval = 1.24f;

        protected override int Number => 5;
        protected override string Title => "先登";

        private Part part;
        private float level, climbLook, rungGap, ledgePause, eventTime, beat, guardBeat, retreat, pull, followerAdvance;
        private readonly float[] frontHeight = new float[2];
        private readonly float[] frontCrest = new float[2];
        private bool lowerCue, middleCue, crestCue, defended, reliefMoved, reportQueued, landingLineQueued;
        private Vector3 foot, lip, inward, right, defenderStart, defenderApproach, pullStart, pullLook, pullCamera;
        private Vector3 settlePosition, settleLook, retreatFrom;
        private Vector3 reliefArrival, reliefDrop, injuredStart;
        private Transform stage, ladder, ding, xu, leftShield, rightDefender, fallingSoldier, oneStone, wallDefender;
        private Transform wallDefenderArm, wallAllied, wallGuard, injured, receiver, nearbyTroop, captiveGroup, handCloseUp, sleeve;
        private Transform carryHands;
        private Transform[] firstClimbers, followingTroops;
        private AudioSource relay;
        private CampaignWallArrows wallArrows;
        private float elapsed;
        private float cameraFov;
        private float pullSide;
        private Rect exteriorBounds, wallBounds, aftermathBounds;

        private Vector3 OnWall(float across, float depth, float rise = 0f) =>
            lip + right * across + inward * depth + Vector3.up * rise;

        private Vector3 OnLadder(float point) => Vector3.LerpUnclamped(foot, lip, point);

        protected override void BuildStage()
        {
            BuildWallStage();
            PlacePlayer(foot - inward * 1.45f + right * .27f, foot + Vector3.up * 1.14f);
            SetWalkBounds(exteriorBounds);
            cameraFov = Eye.fieldOfView;
            Objective("任务七 · 攀上城墙，接上前队");
            Hint("靠近梯脚，按 E 上梯。");
            Controls("E 上梯    W / S 攀爬    鼠标 左右观察    Tab 军令");
        }

        protected override void Step(float dt, CampaignInput input)
        {
            elapsed += dt;
            wallArrows.TrackGround(part == Part.Ladder ? Feet : foot);
            wallArrows.Advance(dt);
            if (part is Part.HoldOff or Part.ReachHand or Part.Pull or Part.PullSettle or Part.Reinforcement)
                WallSkirmish();
            switch (part)
            {
                case Part.Ladder:
                    AtFoot(dt, input);
                    break;
                case Part.Climb:
                    Climb(dt, input);
                    break;
                case Part.Crest:
                    Crest(dt);
                    break;
                case Part.HoldOff:
                    HoldOff(dt, input);
                    break;
                case Part.ReachHand:
                    ReachHand(dt, input);
                    break;
                case Part.Pull:
                    PullXu(dt, input);
                    break;
                case Part.PullSettle:
                    SettlePull(dt);
                    break;
                case Part.Reinforcement:
                    Reinforce(dt, input);
                    break;
                case Part.Breach:
                    CityBreach(dt, input);
                    break;
                case Part.ReliefApproach:
                case Part.CarryWounded:
                case Part.ReliefReport:
                    Relief(dt, input);
                    break;
            }
        }

        private void AtFoot(float dt, CampaignInput input)
        {
            Walk(dt, input);
            Vector3 rung = foot + Vector3.up * .87f;
            bool ready = LooksAt(rung, 2.5f);
            InteractionPoint(rung, "上梯", ready);
            if (!ready || !input.PressedUse)
                return;

            part = Part.Climb;
            InteractionPoint(null);
            SuppressAimHud(true);
            ding.gameObject.SetActive(true);
            fallingSoldier.gameObject.SetActive(false);
            foreach (Transform soldier in firstClimbers)
                soldier.gameObject.SetActive(true);
            Effect("steps", .44f);
            ShowClimbView();
        }

        private void Climb(float dt, CampaignInput input)
        {
            AdvanceFrontClimbers(dt);
            float before = level;
            float ceiling = frontCrest[1] >= .76f ? 1f : Mathf.Max(0f, frontHeight[1] - rungGap);
            level = Mathf.Clamp(level + input.Move.y * ClimbSpeed * dt, 0f, ceiling);
            climbLook = Mathf.Clamp(climbLook + input.Look.x * 1.75f, -49f, 49f);
            float gait = level * 46f;
            bool moving = Mathf.Abs(level - before) > .0001f;
            PoseClimber(ding, OnLadder(level), gait);
            float xuHeight = Mathf.Max(0f, level - rungGap);
            if (xuHeight > .025f || before > rungGap)
                PoseClimber(xu, OnLadder(xuHeight), xuHeight * 44f);

            if (moving && Mathf.FloorToInt(level * 19f) != Mathf.FloorToInt(before * 19f))
                Effect("steps", .28f);
            if (!lowerCue && level >= .20f && !DialoguePlaying)
            {
                lowerCue = true;
                eventTime = elapsed;
                PositionalCue(leftShield.position + Vector3.up * .7f, "shield-contact", .79f);
                Say("上方士兵", "落石！下面当心！", 1.7f);
            }
            if (!middleCue && level >= .48f && !DialoguePlaying)
            {
                middleCue = true;
                eventTime = elapsed;
                PositionalCue(rightDefender.position + Vector3.up * 1.2f, "walls_far", .57f);
                PlayLines(new CampaignLine("徐直（下方）", "上头有人掉下来了，抓稳！", 1.9f),
                    new CampaignLine("丁进", "我还在。往上走。", 1.5f));
            }
            if (!crestCue && level >= .77f && !DialoguePlaying)
            {
                crestCue = true;
                eventTime = elapsed;
                PositionalCue(lip + Vector3.up * 1.4f, "steps", .64f);
                Say("上方士兵", "上来了！还站不住，后面的快上！", 2.3f);
            }

            UpdateClimbDetails();
            ShowClimbView();
            if (level < .994f)
                ledgePause = 0f;
            if (level >= .994f)
            {
                ledgePause += dt;
                bool canCrest = ledgePause >= .42f && crestCue;
                Hint(canCrest ? "到墙沿了。按 E 翻上城墙。" : "贴住墙沿，等前队腾出落脚处。");
                if (input.PressedUse && canCrest)
                {
                    part = Part.Crest;
                    SuppressAimHud(true);
                    beat = 0f;
                    Hint(string.Empty);
                }
            }
            else if (elapsed - eventTime < 3.7f && (lowerCue || middleCue || crestCue))
                Hint(crestCue ? "正上方 · 前队还没站稳    W 继续上攀" : middleCue ?
                    "右上 · 邻段守军喊声    鼠标 向右看" : "左下 · 落石与盾响    鼠标 向左看");
            else
                Hint(input.Move.y > 0f && level >= ceiling - .003f ? "留出一档，等前队越过墙沿。" :
                    "W 上攀    S 退下    松开停住    鼠标 左右看");
        }

        private void AdvanceFrontClimbers(float dt)
        {
            for (int index = 0; index < firstClimbers.Length; index++)
            {
                float ceiling = index == 0 || frontCrest[index - 1] >= .76f
                    ? 1f : Mathf.Max(frontHeight[index], frontHeight[index - 1] - rungGap);
                frontHeight[index] = Mathf.MoveTowards(frontHeight[index], ceiling, dt * .215f);
                Transform soldier = firstClimbers[index];
                if (frontHeight[index] < 1f)
                {
                    PoseClimber(soldier, OnLadder(frontHeight[index]), frontHeight[index] * 45f);
                    continue;
                }
                frontCrest[index] = Mathf.Min(1f, frontCrest[index] + dt / CrestSeconds);
                PlaceCrossingClimber(soldier, frontCrest[index], index == 0 ? -1.55f : 1.7f, .96f);
            }
        }

        private void ShowClimbView()
        {
            Vector3 bottomCamera = foot - inward * 3.65f - right * .43f;
            Vector3 origin = bottomCamera + inward * Mathf.SmoothStep(0f, .79f, level)
                + Vector3.up * Mathf.Lerp(.53f, .89f, level);
            Vector3 guide = OnLadder(level) + Vector3.up * 1.24f - inward * .08f;
            Vector3 heading = Quaternion.AngleAxis(climbLook, Vector3.up) * (guide - origin).normalized;
            Eye.fieldOfView = Mathf.Lerp(cameraFov, cameraFov - 6f, level);
            SetCamera(origin, origin + heading * 8f);
        }

        private void Crest(float dt)
        {
            beat += dt;
            AdvanceFrontClimbers(dt);
            float up = Mathf.Clamp01(beat / CrestSeconds);
            PlaceCrossingClimber(ding, up, 0f, .93f);
            float xuHeight = Mathf.Lerp(1f - rungGap, .87f, up);
            PoseClimber(xu, OnLadder(xuHeight), xuHeight * 44f);
            if (beat < CrestSeconds)
                return;

            ding.gameObject.SetActive(false);
            Eye.fieldOfView = cameraFov;
            SetWalkBounds(wallBounds);
            PlacePlayer(OnWall(0, .93f, .045f), defenderApproach + Vector3.up * 1.16f);
            ActivateWallDefence();
            SuppressAimHud(false);
            part = Part.HoldOff;
            beat = 0f;
            AnnounceTaskCompletion("任务七完成 · 已登墙");
            Objective("任务八 · 清出梯口，接应徐直和后队");
            Controls("WASD 沿墙移动    右键 格挡    左键 推挡    E 互动");
        }

        private void HoldOff(float dt, CampaignInput input)
        {
            WalkOnWall(dt, input);
            float priorBeat = beat;
            beat += dt;
            if (beat >= .34f && !landingLineQueued)
            {
                landingLineQueued = true;
                Say("带队兵", "让后面的人上来！", 1.9f);
            }
            if (priorBeat < DefenderApproachSeconds)
            {
                float step = Mathf.SmoothStep(0f, 1f, beat / DefenderApproachSeconds);
                Vector3 advancing = Vector3.Lerp(defenderApproach, defenderStart, step);
                if (Vector3.ProjectOnPlane(Feet - advancing, Vector3.up).sqrMagnitude < .65f * .65f)
                    advancing = wallDefender.position;
                Face(wallDefender, advancing, Feet - advancing);
                ChapterFigureMotion.Imported(wallDefender, "Sword_Idle", step, .55f);
            }
            if (beat < DefenderApproachSeconds)
            {
                Hint("站稳。梯口右侧，守军正逼近。");
                return;
            }
            Vector3 feetToDefender = wallDefender.position - Feet;
            bool within = Vector3.ProjectOnPlane(feetToDefender, Vector3.up).magnitude < 2.35f;
            bool facing = Vector3.Dot(Vector3.ProjectOnPlane(Eye.transform.forward, Vector3.up).normalized,
                Vector3.ProjectOnPlane(feetToDefender, Vector3.up).normalized) > .45f;
            if (!defended)
            {
                Face(wallDefender, wallDefender.position, -feetToDefender);
                if (within && facing && input.Guard)
                    guardBeat = Mathf.Min(.24f, guardBeat + dt);
                else
                    guardBeat = 0f;
                ChapterFigureMotion.Guard(wallDefender, "Sword_Attack", guardBeat >= .24f ? .34f : .22f, 1f, wallDefenderArm);
                Hint("对准梯口近敌。右键格挡，再用左键推开。");
                if (guardBeat < .24f)
                    return;

                defended = true;
                Effect("shield-contact", .74f);
            }
            if (retreat == 0f)
            {
                ChapterFigureMotion.Guard(wallDefender, "Hit_Chest", .17f, .74f, wallDefenderArm);
                Hint("守军兵器被挡开了。看准近敌，用左键推开。");
                if (!(within && facing && input.Strike))
                    return;

                retreatFrom = wallDefender.position;
                retreat = dt;
                Effect("shield-contact", .50f);
            }

            retreat = Mathf.Min(.78f, retreat + dt);
            Vector3 destination = OnWall(3.8f, 2.07f);
            wallDefender.position = Vector3.Lerp(retreatFrom, destination, Mathf.SmoothStep(0, 1, retreat / .78f));
            ChapterFigureMotion.Guard(wallDefender, "Hit_Chest", retreat / .78f, .89f, wallDefenderArm);
            if (retreat < .78f)
                return;

            Face(wallDefender, destination, right);
            part = Part.ReachHand;
            Say("徐直", "别站在口上！", 1.5f);
        }

        private void WalkOnWall(float dt, CampaignInput input) => Walk(dt, input, DeckMovementFits);

        private bool DeckMovementFits(Vector3 destination)
        {
            Vector3 rel = destination - lip;
            float depth = Vector3.Dot(rel, inward);
            if (depth < .40f || depth > 2.57f || Mathf.Abs(Vector3.Dot(rel, right)) > 4.62f)
                return false;
            if (part != Part.HoldOff)
                return true;
            Vector3 currentGap = Vector3.ProjectOnPlane(Feet - wallDefender.position, Vector3.up);
            Vector3 nextGap = Vector3.ProjectOnPlane(destination - wallDefender.position, Vector3.up);
            return nextGap.sqrMagnitude >= .61f * .61f || nextGap.sqrMagnitude >= currentGap.sqrMagnitude;
        }

        private bool MouthClear => Mathf.Abs(Vector3.Dot(Feet - lip, right)) >= LedgeSpace ||
            Vector3.Dot(Feet - lip, inward) >= 1.58f;

        private Vector3 HandPoint => OnWall(.04f, -.08f, .60f);

        private void ReachHand(float dt, CampaignInput input)
        {
            WalkOnWall(dt, input);
            bool atHand = MouthClear && LooksAt(HandPoint, 2.52f);
            InteractionPoint(HandPoint, "握住徐直的手", atHand);
            Hint(MouthClear ? "回头看墙沿，按 E 握住徐直的手。" : "先沿城墙侧挪，把梯口让出来。");
            if (!atHand || !input.PressedUse)
                return;

            part = Part.Pull;
            InteractionPoint(null);
            SuppressAimHud(true);
            pullStart = Eye.transform.position;
            pullLook = Eye.transform.forward;
            pullSide = Vector3.Dot(Feet - lip, right) < 0f ? -1f : 1f;
            pullCamera = OnWall(.91f * pullSide, .84f, 1.67f);
            beat = 0f;
            Hint("按住左键，沿弧线向上、向墙内拉。");
            DragArc(0f);
            Say("丁进", "等我让开。手给我。", 1.8f);
        }

        private void PullXu(float dt, CampaignInput input)
        {
            beat += dt;
            float blend = Mathf.SmoothStep(0f, 1f, beat / .46f);
            if (input.HoldingStrike && beat >= .52f && input.Look.sqrMagnitude > .001f)
            {
                Vector2 expected = Vector2.Lerp(new Vector2(.20f, 1f), new Vector2(1f, .28f), pull).normalized;
                Vector2 direction = input.Look.normalized;
                bool intoWall = pull < .48f || direction.x > .17f;
                if (intoWall && Vector2.Dot(direction, expected) >= .62f && direction.y > -.22f)
                    pull = Mathf.Min(1f, pull + Mathf.Min(.23f, Vector2.Dot(input.Look, expected) * .050f));
            }
            Vector3 nearHand = PullGrip(pull);
            Vector3 camera = Vector3.Lerp(pullStart, pullCamera, blend);
            Vector3 focus = Vector3.Lerp(pullStart + pullLook * 1.2f, nearHand, blend);
            SetCamera(camera, focus);
            handCloseUp.gameObject.SetActive(blend > .25f);
            Quaternion gripAngle = Quaternion.AngleAxis(61f * pullSide, Vector3.up) * Quaternion.LookRotation(inward);
            handCloseUp.SetPositionAndRotation(nearHand, gripAngle);
            sleeve.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-11f, 9f, pull));
            DragArc(pull);
            if (pull < .28f)
                PoseClimber(xu, OnLadder(Mathf.Lerp(.87f, 1f, pull / .28f)), 44f + pull * 2f);
            else
                PlaceCrossingClimber(xu, (pull - .28f) / .72f, -.94f, .89f);
            if (pull < 1f)
                return;

            settlePosition = Eye.transform.position;
            settleLook = Eye.transform.forward;
            DragArc();
            Effect("steps", .56f);
            part = Part.PullSettle;
            beat = 0f;
            Hint(string.Empty);
        }

        private void SettlePull(float dt)
        {
            beat += dt;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.19f, .76f, beat));
            Vector3 camera = Vector3.Lerp(settlePosition, pullStart, blend);
            Vector3 look = Vector3.Slerp(settleLook, pullLook, blend);
            SetCamera(camera, camera + look * 3f);
            if (beat > .16f)
                handCloseUp.gameObject.SetActive(false);
            if (beat < .76f)
                return;

            PlacePlayer(Feet, pullStart + pullLook * 3f);
            SuppressAimHud(false);
            part = Part.Reinforcement;
            Hint("守住梯口，把中间留给后面的人。");
        }

        private void Reinforce(float dt, CampaignInput input)
        {
            WalkOnWall(dt, input);
            if (MouthClear)
                followerAdvance += dt;
            for (int i = 0; i < followingTroops.Length; i++)
            {
                float travel = followerAdvance - i * FollowerInterval;
                Transform soldier = followingTroops[i];
                soldier.gameObject.SetActive(travel >= 0f);
                if (travel < .56f)
                    PoseClimber(soldier, OnLadder(Mathf.Lerp(.69f, 1f, Mathf.Clamp01(travel / .56f))), 39f + travel * 8f);
                else
                    PlaceCrossingClimber(soldier, Mathf.InverseLerp(.56f, FollowerSeconds, travel), i == 0 ? 1.6f : -1.91f, 1.16f);
            }
            Hint(MouthClear ? "守住两侧，等后队双脚踏上墙面。" : "把梯口中间让开，后队才上得来。");
            if (followerAdvance >= 1.66f && !reportQueued)
            {
                reportQueued = true;
                PositionalCue(OnWall(-2.4f, 2.1f, 1.6f), "order", .37f);
                Say("本方士兵", "另一面也登上去了！守住梯口，后队快上！", 2.6f);
            }
            if (followerAdvance < FollowerSeconds + FollowerInterval || DialoguePlaying)
                return;

            part = Part.Breach;
            beat = 0f;
            captiveGroup.gameObject.SetActive(false);
            AnnounceTaskCompletion("任务八完成 · 后队已登墙", "先登之功", Lore);
            Objective(string.Empty);
            Hint(string.Empty);
            wallArrows.CeaseFire();
            Effect("drum", .46f);
            PlayLines(new CampaignLine("徐直", "下面还在上。", 1.9f),
                new CampaignLine("丁进", "这边能站了。叫他们上来。", 2.2f),
                new CampaignLine("报信者", "城破了。朱光已被获。", 2.3f),
                new CampaignLine("带队兵", "先把这边的人接完。", 2.0f));
        }

        private void CityBreach(float dt, CampaignInput input)
        {
            if (DialoguePlaying)
            {
                WalkOnWall(dt, input);
                return;
            }
            beat += dt;
            Fade(beat < 1f ? Mathf.InverseLerp(.17f, .68f, beat) : 1f - Mathf.InverseLerp(1.16f, 1.83f, beat));
            if (beat >= .92f && !reliefMoved)
            {
                reliefMoved = true;
                SuppressAimHud(true);
                SetWalkBounds(aftermathBounds);
                PlacePlayer(reliefArrival, injured.position + Vector3.up * .35f);
                xu.gameObject.SetActive(true);
                Face(xu, injured.position + right * .82f, -right);
                injured.gameObject.SetActive(true);
                nearbyTroop.gameObject.SetActive(true);
                receiver.gameObject.SetActive(true);
                captiveGroup.gameObject.SetActive(true);
                BlendAmbience("battle", .34f);
            }
            if (beat < 1.85f)
                return;

            Fade(0f);
            SuppressAimHud(false);
            part = Part.ReliefApproach;
            beat = 0f;
            Hint("走近伤兵，按 E 和徐直搭手。");
            Controls("WASD 移动    E 搭手    Tab 军令");
            Say("徐直", "这人还有气。来，抬一把。", 2.4f);
        }

        private void Relief(float dt, CampaignInput input)
        {
            if (part == Part.ReliefReport)
            {
                Walk(dt, input);
                if (!DialoguePlaying)
                {
                    part = Part.Finished;
                    Hint(string.Empty);
                    FinishCampaign("先登之功", Lore);
                }
                return;
            }

            Walk(dt, part == Part.CarryWounded ? new CampaignInput(input.Move * .58f, input.Look) : input);
            if (part == Part.ReliefApproach)
            {
                Vector3 grip = injured.position + right * .23f + Vector3.up * .17f;
                bool ready = LooksAt(grip, 2.55f);
                InteractionPoint(grip, "抬伤兵", ready);
                if (!ready || !input.PressedUse)
                    return;

                part = Part.CarryWounded;
                Hint("和徐直一起把伤兵抬到接应兵身旁。");
                Face(xu, Feet - inward * .92f - right * .23f, inward);
                injuredStart = injured.position;
                PlayLines(new CampaignLine("丁进", "我托腿。", 1.2f),
                    new CampaignLine("接应兵", "伤的抬这边来，腾开路！", 2.2f));
                Effect("steps", .30f);
                InteractionPoint(null);
                return;
            }

            beat = Mathf.Min(1f, beat + dt * 2.6f);
            Vector3 heading = Vector3.ProjectOnPlane(Eye.transform.forward, Vector3.up).normalized;
            Vector3 carry = Feet + heading * .76f + Vector3.up * .71f;
            injured.SetPositionAndRotation(Vector3.Lerp(injuredStart, carry, Mathf.SmoothStep(0f, 1f, beat)),
                Quaternion.LookRotation(Vector3.down, heading));
            Face(xu, Feet + heading * 2.35f, -heading);
            ChapterFigureMotion.Imported(xu, "Push_Loop", elapsed * .54f, .62f);
            carryHands.gameObject.SetActive(true);
            carryHands.SetPositionAndRotation(injured.position, Quaternion.LookRotation(heading));
            bool byReceiver = Vector3.ProjectOnPlane(Feet - reliefDrop, Vector3.up).magnitude < 1.41f;
            InteractionPoint(reliefDrop + Vector3.up * .45f, "放下伤兵", byReceiver);
            if (!input.PressedUse || !byReceiver || DialoguePlaying)
                return;

            injured.position = reliefDrop + Vector3.up * .19f;
            carryHands.gameObject.SetActive(false);
            Face(xu, reliefDrop - right * .73f, right);
            InteractionPoint(null);
            Hint(string.Empty);
            part = Part.ReliefReport;
            Say("报信者", "张辽到了夹石，闻城破，退了。", 2.9f);
        }
    }
}
