using System;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterFour
    {
        private Transform xu, leader, injury, ladder, introHand, flankFlag, leadingFlag, balanceStone;
        private Transform[] shields, shieldPanels, climbers, relievers, guards, arrows;
        private GameObject cart;
        private Vector3 inward, lateral, opening, clearingTurn, dropCenter, ladderFoot, ladderTop, ladderDirection, braceAim;
        private Vector3 introFeet, cartKnot, crateEnd, rearGrip, carryDirection, shieldStart, injuryStart, signalStart;
        private Vector3[] climberReady, shieldReady;
        private float ladderLength, travelToOpening, travelToClearingTurn, travelToLayTarget, stoneTime;
        private bool woundVisible;
        private MeshCollider terrain;
        private ChapterNameTag[] nearbyNames;

        private void BuildReliefField()
        {
            // The paired footholds come from the standing curtain rather than a duplicate wall.
            terrain = Array.Find(FindObjectsOfType<MeshCollider>(), mesh =>
                mesh.sharedMesh != null && (mesh.sharedMesh.name == "地表" || mesh.sharedMesh.name == "城外车道地表"));
            Physics.SyncTransforms();
            GameObject curtain = GameObject.Find("皖城 · 守御城垣");
            Transform wall = curtain != null ? curtain.transform : null;
            Vector3 suggested = Incoming?.WallPoint ?? new Vector3(-.38f, 0, 102f);
            inward = Horizontal(Incoming?.WallInward ?? (wall == null ? Vector3.forward : wall.forward)).normalized;
            if (inward == Vector3.zero)
                inward = Vector3.forward;
            lateral = Vector3.Cross(Vector3.up, inward).normalized;
            PlaceLadderAgainstWall(wall, suggested);

            opening = Ground(Incoming?.GatePoint ?? ladderFoot - inward * 7.25f, .035f);
            clearingTurn = Ground(opening + lateral * 2.60f + inward * .16f, .035f);
            cart = Incoming?.Cart ?? Field.Cart("已送到的器材车", Ground(opening - inward * 7.10f, .045f)).gameObject;
            if (Incoming?.Cart == null)
                cart.transform.rotation = Quaternion.LookRotation(inward);
            Vector3 towardOpening = Horizontal(opening - cart.transform.position).normalized;
            carryDirection = towardOpening != Vector3.zero ? towardOpening : inward;
            Vector3 carryRight = Vector3.Cross(Vector3.up, carryDirection);
            introFeet = Ground(cart.transform.position - carryDirection * .73f - carryRight * 1.73f, .045f);
            cartKnot = cart.transform.TransformPoint(new Vector3(-.46f, 1.00f, -.45f));
            crateEnd = cart.transform.TransformPoint(new Vector3(-.12f, .83f, -.94f));
            initialLadderHandler = Ground(cart.transform.position - carryRight * 1.88f - carryDirection * .76f, .035f);
            rearGrip = CarryRear(initialLadderHandler, carryDirection);
            travelToOpening = Mathf.Max(1f, Horizontal(opening - introFeet).magnitude);
            travelToClearingTurn = Mathf.Max(1f, Horizontal(clearingTurn - opening).magnitude);
            travelToLayTarget = Mathf.Max(1f, Horizontal(layTarget - clearingTurn).magnitude);

            SetWalkBounds(Rect.MinMaxRect(Mathf.Min(introFeet.x, ladderFoot.x) - 17f,
                Mathf.Min(introFeet.z, ladderFoot.z) - 15f, Mathf.Max(introFeet.x, ladderFoot.x) + 17f,
                Mathf.Max(introFeet.z, ladderFoot.z) + 4.5f));

            var roughMud = Field.Tint("#5b4f41", .14f);
            var wornPath = Field.Tint("#83755d", .14f);
            Field.DressTrack(introFeet, opening, 1.65f, roughMud);
            Field.DressTrack(opening, clearingTurn, 1.48f, roughMud);
            Field.DressTrack(clearingTurn, layTarget, 1.48f, roughMud);
            Field.DressTrack(laidRear - laidDirection * .32f, laidRear + laidDirection * (ladderLength * PackedScale + .28f),
                1.14f, wornPath, .024f);
            BuildLandingStakes();
            BuildLadder();
            BuildLadderGuidance();
            BuildReliefCast();
            BuildArrowVolley();
            BuildIntroHand();
            SetNamesVisible(false);
        }

        private void PlaceLadderAgainstWall(Transform wall, Vector3 suggested)
        {
            Transform bay = null;
            float nearest = float.PositiveInfinity;
            if (wall != null)
            {
                foreach (Transform child in wall)
                {
                    if (!child.name.StartsWith("HSK_Wall_Straight_8m", StringComparison.Ordinal) && child.name != "夯土基墙")
                        continue;
                    float spacing = Mathf.Abs(Vector3.Dot(child.position - suggested, lateral));
                    if (spacing < nearest)
                    {
                        nearest = spacing;
                        bay = child;
                    }
                }
            }

            Vector3 center = bay != null ? bay.position : suggested + inward * 1.55f;
            Vector3 lip = center - inward * 1.68f;
            lip.y = wall != null ? wall.position.y + 6.72f : suggested.y + 6.42f;
            ladderTop = lip;
            ladderFoot = Ground(center - inward * 3.77f, .10f);
            ladderDirection = (ladderTop - ladderFoot).normalized;
            ladderLength = Vector3.Distance(ladderTop, ladderFoot);
            braceAim = ladderFoot + Vector3.up * .45f;
            laidDirection = lateral;
            laidRear = Ground(ladderFoot - lateral * 1.20f - inward * .59f, .16f);
            dropCenter = laidRear + laidDirection * (ladderLength * PackedScale * .5f);
            layTarget = Ground(laidRear - laidDirection * .36f, .035f);
        }

        private static Vector3 Horizontal(Vector3 direction) => Vector3.ProjectOnPlane(direction, Vector3.up);

        private Vector3 Ground(Vector3 point, float lift)
        {
            var ray = new Ray(point + Vector3.up * 18f, Vector3.down);
            if (terrain != null && terrain.Raycast(ray, out RaycastHit ground, 26f))
                return new Vector3(point.x, ground.point.y + lift, point.z);
            return point + Vector3.up * lift;
        }

        private void BuildLandingStakes()
        {
            Material rawhide = Field.Tint("#a08c6d");
            for (int end = 0; end < 2; end++)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 basePoint = Ground(dropCenter + inward * side * .83f +
                    laidDirection * (end == 0 ? -.55f : .55f) * (ladderLength * PackedScale), .04f);
                Vector3 top = basePoint + Vector3.up * .35f;
                Field.Beam("放脚空地 · 标桩", basePoint, top, new Vector2(.082f, .097f), Field.DarkWood);
                Field.Beam("木桩上露出的麻布", top - Vector3.up * .14f, top - Vector3.up * .045f,
                    new Vector2(.117f, .107f), rawhide);
            }
            Vector3 goal = Ground(ladderFoot, .035f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 heel = goal + lateral * (.45f * side);
                Field.Beam("梯脚止滑枕", heel - inward * .21f, heel + inward * .36f,
                    new Vector2(.16f, .15f), Field.Wood);
            }
        }

        private void BuildLadder()
        {
            ladder = Field.Group("器材车卸下的合接木梯", Vector3.zero);
            Material wrapping = Field.Tint("#a39072");
            const float span = .82f;
            int rungCount = Mathf.CeilToInt(ladderLength / .325f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * span * .5f;
                Field.Beam("梯具通长木梁", new Vector3(x, -.085f, 0), new Vector3(x, ladderLength + .12f, 0),
                    new Vector2(.142f, .132f), side < 0 ? Field.Wood : Field.DarkWood, false, ladder);
                for (int scarf = 0; scarf < 4; scarf++)
                {
                    float point = ladderLength * .46f + (scarf - 1.5f) * .079f;
                    Field.Box("梯具合接处的紧索", new Vector3(x, point, .012f),
                        new Vector3(.176f, .054f, .161f), wrapping, false, ladder).localRotation =
                        Quaternion.Euler(0, 0, 9f * side);
                }
                Field.Box("防滑脚套", new Vector3(x, .025f, -.016f), new Vector3(.18f, .23f, .16f), Field.Iron, false, ladder);
            }
            for (int rung = 0; rung < rungCount; rung++)
            {
                float height = (rung + .5f) * ladderLength / rungCount;
                Field.Beam("楔接梯档", new Vector3(-span * .5f - .05f, height, .034f),
                    new Vector3(span * .5f + .05f, height, .034f), new Vector2(.089f, .102f), Field.Wood, false, ladder);
                for (int side = -1; side <= 1; side += 2)
                    Field.Box("槽口木楔", new Vector3(side * span * .50f, height + .01f, .046f),
                        new Vector3(.075f, .059f, .065f), rung % 4 == 0 ? wrapping : Field.DarkWood, false, ladder);
            }
            ladderSolid = ladder.gameObject.AddComponent<BoxCollider>();
            ladderSolid.center = new Vector3(0f, ladderLength * .5f, .014f);
            ladderSolid.size = new Vector3(.95f, ladderLength, .154f);
            ladderSolid.enabled = false;
            SetLadderPose(crateEnd, cart.transform.forward, .31f);
            ladder.gameObject.SetActive(false);
        }

        private void BuildReliefCast()
        {
            xu = Field.Figure("徐直", Ground(cart.transform.position + carryDirection * 1.65f, .045f),
                Facing(carryDirection), "#495352", 1);
            Vector3 leaderSpot = Ground(ladderFoot + lateral * 5.15f + inward * .24f, .045f);
            leader = Field.Figure("带队兵", leaderSpot, Facing(laidRear - leaderSpot), "#535142", 2);
            var unloader = Field.Figure("近旁士兵", Ground(cart.transform.position + lateral * 1.46f - carryDirection * .04f, .045f),
                Facing(-lateral), "#455760", 4);
            unloader.GetComponent<ChapterFigureMotion>()?.SetWorking();
            shields = new Transform[3];
            shieldPanels = new Transform[shields.Length];
            shieldReady = new Vector3[shields.Length];
            shieldStart = Vector3.Lerp(introFeet, opening, .66f);
            for (int index = 0; index < shields.Length; index++)
            {
                Vector3 at = Ground(shieldStart + carryDirection * .72f * index + lateral * (index - 1) * .94f, .035f);
                shieldReady[index] = at;
                shields[index] = Field.Figure("本队前排盾兵", at, Facing(carryDirection), index == 1 ? "#514d44" : "#3e5356", 4);
                shieldPanels[index] = Field.Shield(shields[index], "举盾遮护", new Vector3(-.31f, .94f, -.34f));
            }
            leadingFlag = Field.Flag("前队横纹旗", Ground(Vector3.Lerp(opening, layTarget, .55f) + lateral * 2.1f, .045f));
            signalStart = Ground(opening + lateral * -3.27f + inward * .31f, .04f);
            flankFlag = Field.Flag("分往邻段的队旗", signalStart, false);

            injuryStart = Ground(Vector3.Lerp(introFeet, opening, .60f) + lateral * 1.48f, .04f);
            injury = Field.Figure("箭雨中的同袍", injuryStart, Facing(carryDirection), "#575649", 3);

            climbers = new Transform[2];
            climberReady = new Vector3[2];
            relievers = new Transform[2];
            guards = new Transform[3];
            for (int index = 0; index < climbers.Length; index++)
            {
                Vector3 spot = Ground(ladderFoot + lateral * (3.02f + .91f * index) - inward * (.10f + .22f * index), .04f);
                climberReady[index] = spot;
                climbers[index] = Field.Figure("前队登梯兵 " + (index + 1), spot, Facing(inward), "#3f4b47", 3);
                var relief = Ground(ladderFoot + lateral * (3.16f + .95f * index) - inward * 2.18f, .04f);
                relievers[index] = Field.Figure("接替扶梯的士兵", relief, Facing(-inward), "#4b4e47", index == 0 ? 4 : 3);
            }
            for (int index = 0; index < guards.Length; index++)
            {
                Vector3 position = ladderTop + lateral * (1.8f + index * 1.3f) + inward * .72f;
                guards[index] = Field.Figure("城沿守军", position, Facing(-inward), "#66524c", 5, defender: true);
                Field.Shield(guards[index], "城沿守军的盾", new Vector3(-.36f, .93f, -.28f));
            }

            nearbyNames = Array.FindAll(FindObjectsOfType<ChapterNameTag>(),
                tag => Horizontal(tag.transform.position - cart.transform.position).sqrMagnitude < 90f);
        }

        private static float Facing(Vector3 direction) => Quaternion.LookRotation(-direction).eulerAngles.y;

        private void SetNamesVisible(bool enabled)
        {
            foreach (ChapterNameTag nameTag in nearbyNames)
                if (nameTag != null)
                    nameTag.enabled = enabled;
        }

        private void BuildIntroHand()
        {
            introHand = Field.Group("丁进 · 握住旧束绳的手", Vector3.zero);
            Vector3 clenched = Vector3.zero;
            Vector3 forearm = new Vector3(-.24f, -.26f, -.35f);
            Material sleeve = Field.Tint("#625c4f", .16f);
            Material cuff = Field.Tint("#483f37", .12f);
            Material skin = Field.Tint("#a57f68", .18f);
            Field.Beam("麻布袖口", forearm, clenched + new Vector3(-.026f, -.035f, -.052f),
                new Vector2(.116f, .107f), sleeve, false, introHand);
            Field.Box("挽住袖口的布带", new Vector3(-.041f, -.047f, -.064f), new Vector3(.123f, .05f, .10f), cuff, false, introHand)
                .localRotation = Quaternion.Euler(17f, 14f, -33f);
            Field.Box("握绳手背", clenched, new Vector3(.103f, .073f, .092f), skin, false, introHand)
                .localRotation = Quaternion.Euler(9f, -12f, 16f);
            for (int finger = 0; finger < 4; finger++)
            {
                Vector3 joint = new Vector3(-.031f + .022f * finger, .023f, .027f);
                Field.Beam("贴住绳环的手指", joint, joint + new Vector3(.008f, -.053f, .036f),
                    new Vector2(.019f, .025f), skin, false, introHand);
            }
            Field.Beam("按在绳环外面的拇指", new Vector3(-.047f, -.022f, -.031f),
                new Vector3(-.060f, .032f, .018f), new Vector2(.031f, .031f), skin, false, introHand);
            MoveIntroHand(0f);
        }

        private void MoveIntroHand(float lift)
        {
            introHand.SetPositionAndRotation(cartKnot + Vector3.up * (.028f + lift * .036f) - carryDirection * lift * .22f,
                Quaternion.LookRotation(carryDirection));
        }

        private void RevealLadder()
        {
            foreach (Transform item in cart.transform)
            {
                if (item.name == "布裹器材" || item.name == "器材束绳")
                    item.gameObject.SetActive(false);
            }
            introHand.gameObject.SetActive(false);
            ladder.gameObject.SetActive(true);
            SetNamesVisible(true);
        }

        private void SetLadderPose(Vector3 from, Vector3 direction, float scale)
        {
            ladder.SetPositionAndRotation(from, LadderRotation(direction));
            ladder.localScale = new Vector3(1f, scale, 1f);
        }

        private void SetCarrierPositions(Vector3 rear, Vector3 direction)
        {
            Vector3 grip = rear + direction * (ladderLength * PackedScale - .39f);
            Vector3 shoulder = Vector3.Cross(Vector3.up, direction) * .67f;
            xu.SetPositionAndRotation(Ground(grip + shoulder, .04f), Quaternion.Euler(0, Facing(direction), 0));
            ChapterFigureMotion.Imported(xu, "Push_Loop", life * .65f, .30f);
        }

        private bool BothLadderEndsInside()
        {
            Vector3 rear = ladder.position - dropCenter;
            Vector3 head = ladder.position + ladder.up * (ladderLength * PackedScale) - dropCenter;
            float halfLength = ladderLength * PackedScale * .5f + .50f;
            return Mathf.Abs(Vector3.Dot(rear, laidDirection)) <= halfLength &&
                   Mathf.Abs(Vector3.Dot(head, laidDirection)) <= halfLength &&
                   Mathf.Abs(Vector3.Dot(rear, inward)) <= .88f &&
                   Mathf.Abs(Vector3.Dot(head, inward)) <= .88f &&
                   Vector3.Dot(ladder.up, laidDirection) > .83f;
        }

        private float CarryProgress()
        {
            if (!passedOpening)
            {
                float towards = DotDistance(introFeet, opening, Feet);
                return Mathf.Clamp01(towards / travelToOpening) * .70f;
            }
            if (!roundedClearing)
                return .70f + Mathf.Clamp01(DotDistance(opening, clearingTurn, Feet) / travelToClearingTurn) * .10f;
            return .80f + Mathf.Clamp01(DotDistance(clearingTurn, layTarget, Feet) / travelToLayTarget) * .20f;
        }

        private static float DotDistance(Vector3 from, Vector3 to, Vector3 at) =>
            Vector3.Dot(Horizontal(at - from), Horizontal(to - from).normalized);

        private void MoveWallDefenders()
        {
            wallArrows.DivertFlank();
            for (int index = 1; index < guards.Length; index++)
                guards[index].rotation = Quaternion.Euler(0, Facing(lateral), 0);
        }

        private void ApplyLadderLean(float amount)
        {
            Vector3 leanDirection = Quaternion.AngleAxis(amount * -11.8f, inward) * ladderDirection;
            SetLadderPose(ladderFoot, leanDirection, 1f);
        }

        private void MoveClimbers(float elapsed)
        {
            for (int index = 0; index < climbers.Length; index++)
            {
                float progress = Mathf.InverseLerp(1.28f + index * 3.55f, 13.8f + index * .8f, elapsed);
                Vector3 step = ladder.position + ladder.up * (ladderLength * progress * (index == 0 ? .57f : .34f)) - inward * .47f;
                climbers[index].position = Vector3.Lerp(climberReady[index], step, Mathf.Clamp01(progress * 7.5f));
                climbers[index].rotation = Quaternion.Euler(0, Facing(inward), Mathf.Sin(progress * 25f) * 3.2f);
                ChapterFigureMotion.Imported(climbers[index], "Push_Loop", progress * 6.8f, .86f);
            }
        }

        private void RecedeClimbers(float amount)
        {
            for (int index = 0; index < climbers.Length; index++)
            {
                climbers[index].position = Vector3.MoveTowards(climbers[index].position, climberReady[index],
                    (0.7f + amount * 5.9f) * .16f);
                if (amount >= 1f)
                    climbers[index].position = climberReady[index];
            }
        }

        private void MoveReliefBracers(float dt)
        {
            for (int index = 0; index < relievers.Length; index++)
            {
                Transform relief = relievers[index];
                Vector3 spot = Ground(ladderFoot - inward * .35f + lateral * (index == 0 ? -.71f : .71f), .04f);
                Vector3 next = Vector3.MoveTowards(relief.position, spot, 2.2f * dt);
                relief.SetPositionAndRotation(next, Quaternion.Euler(0, Facing(ladderFoot - spot), 0));
                if ((next - spot).sqrMagnitude < .03f)
                    ChapterFigureMotion.Imported(relief, "Fixing_Kneeling", .38f, .80f);
            }
        }

        private void DropBalanceStone()
        {
            stoneTime = 0f;
            balanceStone.gameObject.SetActive(true);
        }

        private void AnimateBraceStone(float dt)
        {
            if (!balanceStone.gameObject.activeSelf)
                return;
            stoneTime += dt;
            float action = Mathf.Clamp01(stoneTime / .72f);
            Vector3 strike = Ground(ladderFoot - inward * .72f - lateral * .83f, .14f);
            balanceStone.SetPositionAndRotation(Vector3.Lerp(ladderTop + lateral * .72f, strike, action * action),
                Quaternion.Euler(308f * action, 67f * action, 96f * action));
            if (stoneTime >= 1.15f)
                balanceStone.gameObject.SetActive(false);
        }
    }
}
