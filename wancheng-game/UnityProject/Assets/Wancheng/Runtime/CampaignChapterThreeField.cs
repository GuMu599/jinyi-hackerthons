using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterThree
    {
        private Transform cart, wu, zhao, corporal, tail;
        private Transform frontFlag, otherFlag, archer, crossbowPivot, reloadOpponent, reloadArm;
        private Transform roadOpponent, roadArm, carrier, shieldA, shieldB;
        private Transform impact, shot, leftWheel, rightWheel;
        private LineRenderer tiedRope;
        private MeshCollider terrain;
        private Vector3 wallCenter;
        private Vector3 wallInward = Vector3.forward;
        private float deliveryScale;
        private float wheelTurn;

        private const float ApproachEnd = 62f;
        private const float CarrierEnd = 73.35f;
        private const float WallClearance = 3.35f;
        private Shiftable[] stones;
        private Shiftable log;
        private float splitTime, impactTime, shotTime;
        private Vector3 impactOrigin;

        private sealed class Shiftable
        {
            internal readonly Transform Model;
            private readonly Vector3 origin, clearing;
            private readonly Quaternion resting, setAside;
            internal float Amount { get; private set; }

            internal Shiftable(Transform model, Vector3 destination, float twist = 0)
            {
                Model = model;
                origin = model.position;
                clearing = destination;
                resting = model.rotation;
                setAside = Quaternion.Euler(0, twist, 0) * resting;
            }

            internal void Set(float amount)
            {
                Amount = Mathf.Clamp01(amount);
                Model.SetPositionAndRotation(Vector3.Lerp(origin, clearing, Amount),
                    Quaternion.Slerp(resting, setAside, Amount));
            }
        }

        internal void PrimeEscortField(CampaignFieldArt field, ChapterStage rally)
        {
            Transform backdrop = rally?.WorldRoot ?? field.Root;
            foreach (MeshCollider candidate in backdrop.GetComponentsInChildren<MeshCollider>())
            {
                if (candidate.name != "起伏场地网格" && candidate.name != "车道底土")
                    continue;
                terrain = candidate;
                break;
            }

            wallCenter = Vector3.forward * ChapterArtBuilder.WallFrontZ;
            foreach (BoxCollider boundary in backdrop.GetComponentsInChildren<BoxCollider>())
            {
                if (boundary.name != "皖城城墙边界")
                    continue;
                wallCenter = boundary.transform.TransformPoint(boundary.center);
                wallInward = boundary.transform.forward;
                break;
            }

            float approachEnd = WallZ(0f) - WallClearance - (CarrierEnd - ApproachEnd);
            deliveryScale = (approachEnd - CampaignChapterTwo.ClearedDistance) /
                (ApproachEnd - CampaignChapterTwo.ClearedDistance);
            Physics.SyncTransforms();

            var rock = field.Tint("#675e52", .13f);
            var ruts = field.Tint("#40392e", .11f);
            var exposed = field.Tint("#826e55", .16f);
            var warm = field.Tint("#98806b", .19f);
            var shelter = field.Tint("#524b3e", .12f);
            MakeCartRoutes(field, rock, ruts, exposed, shelter);
            MakeArrivalGround(field, ruts, warm, shelter);
            MakeRoadBlock(field, rock, ruts, warm);
            otherFlag = field.Flag("分路队旗", RoadPoint(.89f, .02f, 29.7f), false);
        }

        private float WallZ(float x) => wallCenter.z - (x - wallCenter.x) * (wallInward.x / wallInward.z);

        private float RoadZ(float z)
        {
            float start = CampaignChapterTwo.ClearedDistance;
            if (z <= start)
                return z;
            float end = start + (ApproachEnd - start) * deliveryScale;
            return z >= ApproachEnd ? end + z - ApproachEnd : start + (z - start) * deliveryScale;
        }

        private float GroundHeight(Vector3 point)
        {
            var above = new Vector3(point.x, wallCenter.y + 9f, point.z);
            return terrain != null && terrain.Raycast(new Ray(above, Vector3.down), out RaycastHit hit, 25f)
                ? hit.point.y : 0f;
        }

        private Vector3 OnGround(Vector3 point)
        {
            point.y += GroundHeight(point);
            return point;
        }

        private Vector3 RoadPoint(float x, float y, float z) => OnGround(new Vector3(x, y, RoadZ(z)));

        private void ArrangeEscort()
        {
            var second = Incoming?.PreviousChapter as CampaignChapterTwo;
            if (log == null)
                PrimeEscortField(Field, PreviousRally);

            if (second != null)
            {
                cart = Incoming.Cart.transform;
                wu = second.EscortWu;
                zhao = second.EscortZhao;
                corporal = second.EscortCorporal;
                tail = second.EscortTail;
                frontFlag = second.EscortFlag;
                leftWheel = second.EscortLeftWheel;
                rightWheel = second.EscortRightWheel;
                tiedRope = second.EscortRope;
                wheelTurn = rightWheel.localEulerAngles.x;
                KeepRopeWithCart();
            }
            else
            {
                cart = Field.Cart("器材车", RoadPoint(0, 0, CampaignChapterTwo.ClearedDistance));
                cart.rotation = Quaternion.identity;
                var hull = cart.gameObject.AddComponent<BoxCollider>();
                hull.center = new Vector3(0, .77f, 0);
                hull.size = new Vector3(1.54f, .85f, 1.98f);
                leftWheel = CampaignChapterTwo.CollectWheel(Field, cart, -1);
                rightWheel = CampaignChapterTwo.CollectWheel(Field, cart, 1);
                wu = Field.Figure("吴成", RoadPoint(2.10f, .025f, 3.46f), 0, "#30434e", 0, shield: true);
                zhao = Field.Figure("赵平", RoadPoint(.22f, .025f, 5.10f), 0, "#665244", 1);
                corporal = Field.Figure("伍长", RoadPoint(-1.67f, .025f, 4f), 0, "#4b5351", 2);
                tail = Field.Figure("推车兵", RoadPoint(-1.01f, .025f, 1.16f), 0, "#585548", 3);
                frontFlag = Field.Flag("本队宽横纹旗", RoadPoint(-1.1f, .015f, 14f));
            }

            archer = Field.Figure("本方弩手", Vector3.zero, 0, "#343f42", 4);
            crossbowPivot = Field.Group("弩手掌中弩", new Vector3(-.21f, 1.16f, -.23f), archer);
            archerHand = archer.GetComponent<ChapterArmyModel>()?.RightHand;
            if (Field.Weapon("TeammateCrossbow", "队友素材 · 弩", crossbowPivot, Vector3.zero, Quaternion.identity) == null)
            {
                Field.Box("弩身", Vector3.zero, new Vector3(.12f, .13f, .80f), Field.DarkWood, false, crossbowPivot);
                Field.Beam("横臂左", new Vector3(0, 0, .25f), new Vector3(-.39f, .03f, .03f),
                    new Vector2(.046f, .059f), Field.Wood, false, crossbowPivot);
                Field.Beam("横臂右", new Vector3(0, 0, .25f), new Vector3(.39f, .03f, .03f),
                    new Vector2(.046f, .059f), Field.Wood, false, crossbowPivot);
            }
            archer.gameObject.SetActive(false);
            reloadOpponent = Field.Figure("逼近车边的守军", Vector3.zero, 0f, "#66514a", 5, defender: true);
            reloadArm = CampaignGuardPose.Prepare(Field, reloadOpponent);
            reloadOpponent.gameObject.SetActive(false);

            impact = Field.Box("车外侧溅起的土", Vector3.zero, new Vector3(.31f, .26f, .24f), Field.Soil);
            impact.gameObject.SetActive(false);
            shot = Field.Weapon("CrossbowBolt", "弩手射出的一箭", null, Vector3.zero, Quaternion.identity)
                ?? Field.Box("弩手射出的一箭", Vector3.zero, new Vector3(.027f, .027f, .50f), Field.DarkWood);
            shot.gameObject.SetActive(false);
        }

        private void MakeCartRoutes(CampaignFieldArt field, Material rock, Material ruts, Material exposed, Material shelter)
        {
            RouteStrip(field, new Vector3(0, 0, -2), new Vector3(0, 0, 3.4f), 2.08f, ruts);
            RouteStrip(field, new Vector3(-.82f, 0, 2.4f), new Vector3(-4.85f, 0, 9.0f), 2.52f, shelter);
            RouteStrip(field, new Vector3(-4.85f, 0, 9.0f), new Vector3(-4.75f, 0, 24.5f), 2.60f, shelter);
            RouteStrip(field, new Vector3(-4.75f, 0, 24.5f), new Vector3(-2.3f, 0, 31.4f), 2.60f, shelter);
            RouteStrip(field, new Vector3(.66f, 0, 2.3f), new Vector3(6.15f, 0, 9.2f), 3.84f, exposed);
            RouteStrip(field, new Vector3(6.15f, 0, 9.2f), new Vector3(6.15f, 0, 24.1f), 4.04f, exposed);
            RouteStrip(field, new Vector3(6.15f, 0, 24.1f), new Vector3(2.55f, 0, 31.5f), 3.75f, exposed);

            field.DressBank(RoadBox(field, "岔路中间倒下的旧土堆", new Vector3(0, .77f, 17.2f),
                new Vector3(4.32f, 1.54f, 14.0f), rock, true));
            RoadBox(field, "遮挡视线的旧车板", new Vector3(.21f, 1.38f, 10.0f), new Vector3(3.83f, .54f, 1.16f), field.Wood)
                .rotation = Quaternion.Euler(-12f, -13f, -7.7f);
            for (int n = 0; n < 8; n++)
            {
                float z = 9.1f + n * 2.59f;
                float x = -7.58f + .18f * Mathf.Sin(n * 1.74f);
                field.DressTimberStack(RoadBox(field, "护路短木垛", new Vector3(x, .54f, z), new Vector3(.86f, 1.08f, 2.48f), field.DarkWood, true));
                RoadBeam(field, "撑住木垛的斜板", new Vector3(x + .08f, .04f, z - .54f),
                    new Vector3(x + .29f, 1.15f, z + .48f), new Vector2(.14f, .15f), field.Wood);
                if (n % 2 == 0)
                {
                    var ally = RoadFigure(field, "沿窄路布置的盾兵", new Vector3(x + 1f, .025f, z + .2f), -24f, "#525b54", 4);
                    Shield(field, ally, "沿路盾", new Vector3(-.43f, .94f, .34f));
                }
            }
            field.DressTimberStack(RoadBox(field, "窄道内弯散木", new Vector3(-2.52f, .46f, 16.0f), new Vector3(.85f, .92f, 3.42f), field.Wood, true));
            for (int n = 0; n < 7; n++)
            {
                float z = 10f + n * 3.32f;
                float x = 10.15f + Mathf.Sin(n * 1.25f) * .4f;
                RoadBeam(field, "开路外缘折断的木桩", new Vector3(x, 0, z),
                    new Vector3(x + .64f, .94f, z + .68f), new Vector2(.24f, .21f), field.DarkWood, true);
                var rubble = RoadBox(field, "裸露地上的残石", new Vector3(x + .2f, .25f, z - 1f), new Vector3(.98f, .51f, .78f), rock);
                rubble.rotation = Quaternion.Euler(13f, n * 31f, -8f);
                field.DressBank(rubble);
            }
            field.DressBank(RoadBox(field, "东侧不可行的塌坡", new Vector3(12.7f, .81f, 17.9f),
                new Vector3(4.40f, 1.62f, 28.1f), rock, true));
            field.DressBank(RoadBox(field, "西侧碎土挡墙", new Vector3(-10.4f, .66f, 17.8f),
                new Vector3(3.6f, 1.32f, 27.3f), rock, true));

            for (int n = 0; n < 7; n++)
            {
                float z = 34.8f + n * 3.1f;
                float x = (n % 2 == 0 ? -1 : 1) * (6.8f + .7f * Mathf.Sin(n));
                var torn = RoadBox(field, "转运路沿的压坏木架", new Vector3(x, .45f, z), new Vector3(1.35f, .88f, 2.3f), field.DarkWood, true);
                torn.rotation = Quaternion.Euler(0, n * 17f, 0);
                field.DressTimberStack(torn);
            }
            for (int n = 0; n < 14; n++)
            {
                float z = n * 4.15f + 2.1f;
                float x = (n % 2 == 0 ? -1 : 1) * (12.3f + n % 4 * 1.95f);
                var litter = RoadBox(field, "边地的残木杂石", new Vector3(x, .49f, z), new Vector3(1.65f, .96f, 3.2f), rock);
                litter.rotation = Quaternion.Euler(7f, n * 23f, -9f);
                field.DressBank(litter);
            }
        }

        private void MakeArrivalGround(CampaignFieldArt field, Material ruts, Material warm, Material shelter)
        {
            RouteStrip(field, new Vector3(0, 0, 52.6f), new Vector3(0, 0, 61.4f), 8.9f, warm, .015f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 5.25f;
                RouteStrip(field, new Vector3(x, 0, 53f), new Vector3(x, 0, 61f), .16f, shelter, .031f);
                RouteStrip(field, new Vector3(side * .86f, 0, 43f), new Vector3(side * .86f, 0, 60f), .21f, ruts, .036f);
                for (int end = 0; end < 2; end++)
                {
                    float z = end == 0 ? 53.07f : 60.95f;
                    RoadBeam(field, "待命地角桩", new Vector3(x, .02f, z), new Vector3(x - side * .07f, 1.1f, z + .11f),
                        new Vector2(.13f, .13f), field.Wood);
                }
                var ally = RoadFigure(field, "待命地接应兵", new Vector3(side * 4.23f, .02f, 58.4f + side), -side * 50f, "#424b44", 4);
                Shield(field, ally, "接车等候的盾", new Vector3(-.4f, .98f, .33f));
            }
            RouteStrip(field, new Vector3(-5.32f, 0, 53f), new Vector3(5.32f, 0, 53f), .16f, shelter, .031f);
            RouteStrip(field, new Vector3(-5.32f, 0, 61f), new Vector3(5.32f, 0, 61f), .16f, shelter, .031f);
        }

        private void MakeRoadBlock(CampaignFieldArt field, Material rock, Material ruts, Material warm)
        {
            field.DressBank(RoadBox(field, "狭口左侧断土墙", new Vector3(-3.05f, 1.07f, 67.65f), new Vector3(2.68f, 2.14f, 8.70f), rock, true));
            field.DressBank(RoadBox(field, "狭口右侧断土墙", new Vector3(3.05f, .94f, 66.49f), new Vector3(2.68f, 1.88f, 2.86f), rock, true));
            RouteStrip(field, new Vector3(0, 0, 62f), new Vector3(0, 0, 77.4f), 2.15f, ruts);

            Transform left = RoadBox(field, "左边散石", new Vector3(-.88f, .31f, 67.39f), new Vector3(.79f, .54f, .82f), rock, true);
            left.rotation = Quaternion.Euler(9f, -18f, 15f);
            Transform right = RoadBox(field, "右边散石", new Vector3(.94f, .27f, 67.55f), new Vector3(.81f, .54f, .76f), warm, true);
            right.rotation = Quaternion.Euler(-13f, 13f, -8f);
            field.DressBank(left);
            field.DressBank(right);
            stones = new[]
            {
                new Shiftable(left, RoadPoint(-1.49f, .31f, 66.17f), 22f),
                new Shiftable(right, RoadPoint(1.49f, .28f, 66.19f), -22f)
            };
            var beam = RoadBox(field, "堵着狭口的横木", new Vector3(0, .44f, 69.33f),
                new Vector3(3.8f, .72f, .64f), field.DarkWood, true);
            beam.rotation = Quaternion.Euler(5f, 2.8f, -3.75f);
            field.DressTimberStack(beam);
            for (int n = -1; n <= 1; n += 2)
                field.Box("横木缠绕旧绳", new Vector3(n * 1.53f, 0, 0),
                    new Vector3(.042f, 1.025f, 1.025f), field.Rope, false, beam);
            log = new Shiftable(beam, RoadPoint(3.65f, .46f, 70.2f), 26f);

            shieldA = RoadFigure(field, "左侧顶盾接应兵", new Vector3(-1.95f, .025f, 65.25f), 22f, "#384b48", 4);
            shieldB = RoadFigure(field, "右侧顶盾接应兵", new Vector3(1.84f, .025f, 65.17f), -22f, "#46544c", 5);
            Shield(field, shieldA, "左接应盾", new Vector3(-.23f, .94f, .43f));
            Shield(field, shieldB, "右接应盾", new Vector3(-.23f, .94f, .43f));
            chokeOpponentStart = RoadPoint(-.82f, .025f, 71.8f);
            roadOpponent = field.Figure("阻住狭口的守军", chokeOpponentStart, 0f, "#66514a", 5, defender: true);
            roadArm = CampaignGuardPose.Prepare(field, roadOpponent);
            roadOpponent.gameObject.SetActive(false);
            carrier = RoadFigure(field, "第一名通过的搬运兵", new Vector3(0f, .025f, 62.4f), 0f, "#46524b", 3);
            field.Beam("搬运兵抬过的捆扎器材", new Vector3(.38f, 1.32f, -1.1f),
                new Vector3(.38f, 1.32f, 1.25f), new Vector2(.25f, .24f), field.DarkWood, false, carrier);
            field.Beam("器材的边绳", new Vector3(.36f, 1.46f, -.82f),
                new Vector3(.48f, 1.46f, .97f), new Vector2(.025f, .025f), field.Rope, false, carrier);
            carrier.gameObject.SetActive(false);
        }

        private Transform RoadBox(CampaignFieldArt field, string name, Vector3 at, Vector3 size, Material material, bool solid = false)
        {
            size.z = RoadZ(at.z + size.z * .5f) - RoadZ(at.z - size.z * .5f);
            return field.Box(name, RoadPoint(at.x, at.y, at.z), size, material, solid);
        }

        private Transform RoadBeam(CampaignFieldArt field, string name, Vector3 a, Vector3 b, Vector2 size, Material material, bool solid = false) =>
            field.Beam(name, RoadPoint(a.x, a.y, a.z), RoadPoint(b.x, b.y, b.z), size, material, solid);

        private Transform RoadFigure(CampaignFieldArt field, string name, Vector3 at, float yaw, string hex, int identity) =>
            field.Figure(name, RoadPoint(at.x, at.y, at.z), yaw, hex, identity);

        private void RouteStrip(CampaignFieldArt field, Vector3 a, Vector3 b, float width, Material material, float y = .012f)
        {
            field.DressTrack(new Vector3(a.x, 0f, RoadZ(a.z)), new Vector3(b.x, 0f, RoadZ(b.z)), width, material, y, GroundHeight);
        }

        private static Transform Shield(CampaignFieldArt field, Transform parent, string name, Vector3 at)
        {
            Transform shield = field.Weapon("TeammateRoundShield", name, parent, at, Quaternion.identity)
                ?? field.Shield(parent, name, at);
            shield.localRotation = Quaternion.Euler(-12f, 12f, -7f);
            return shield;
        }

        private void KeepRopeWithCart()
        {
            Vector3[] ropePoints = new Vector3[tiedRope.positionCount];
            tiedRope.GetPositions(ropePoints);
            for (int index = 0; index < ropePoints.Length; index++)
                ropePoints[index] = cart.InverseTransformPoint(ropePoints[index]);
            tiedRope.transform.SetParent(cart, false);
            tiedRope.transform.localPosition = Vector3.zero;
            tiedRope.transform.localRotation = Quaternion.identity;
            tiedRope.useWorldSpace = false;
            tiedRope.SetPositions(ropePoints);
        }

        private void AimAllies(float dt)
        {
            float follow = Mathf.Min(1f, dt * 5.6f);
            if (lostCompanions == 0)
                Follow(wu, new Vector3(2.10f, .025f, .31f), follow);
            if (lostCompanions < 2)
                Follow(zhao, new Vector3(.42f, .025f, 2.48f), follow);
            Follow(corporal, new Vector3(lostCompanions > 0 ? 1.84f : -1.67f, .025f, .58f), follow);
            Follow(tail, new Vector3(-1.01f, .025f, -2.13f), follow);
        }

        private void Follow(Transform member, Vector3 offset, float follow)
        {
            Vector3 target = cart.TransformPoint(offset);
            target.y = GroundHeight(target) + offset.y;
            Vector3 travel = Vector3.ProjectOnPlane(target - member.position, Vector3.up);
            member.position = Vector3.Lerp(member.position, target, follow);
            if (travel.sqrMagnitude > .055f * .055f)
                member.rotation = Quaternion.Slerp(member.rotation, Quaternion.LookRotation(-travel), follow);
        }

        private void StepFlagSignals(float dt)
        {
            if (announcedFlags)
                splitTime = Mathf.Min(1f, splitTime + dt * .22f);
            float eased = Mathf.SmoothStep(0, 1, splitTime);
            otherFlag.position = OnGround(Vector3.Lerp(new Vector3(.89f, .02f, RoadZ(29.7f)),
                new Vector3(-14.2f, .02f, RoadZ(34.7f)), eased));
            float bannerGoal = Mathf.Clamp(cart.position.z + 8.6f, RoadZ(14f), RoadZ(58.4f));
            if (part is Part.Loading or Part.LetArcherShoot)
                bannerGoal = Mathf.Max(bannerGoal, RoadZ(30.7f));
            LeadFlagForward(frontFlag, bannerGoal, dt);

            if (impactTime > 0)
            {
                impactTime -= dt;
                impact.position = impactOrigin + new Vector3((.6f - impactTime) * .39f, (.6f - impactTime) * .51f, 0);
                impact.gameObject.SetActive(impactTime > 0);
            }
            if (shotTime > 0)
            {
                shotTime -= dt;
                shot.position += Vector3.forward * (dt * 27f);
                shot.gameObject.SetActive(shotTime > 0);
            }
        }

        internal void MoveLeadFlag(Transform flag, float pathDistance, float dt) => LeadFlagForward(flag, RoadZ(pathDistance), dt);

        private void LeadFlagForward(Transform flag, float destination, float dt)
        {
            Vector3 at = flag.position;
            at.y = 0f;
            at = Vector3.MoveTowards(at, new Vector3(.14f, 0f, Mathf.Max(at.z, destination)), dt * 2.65f);
            flag.position = OnGround(at + Vector3.up * .015f);
        }

        private void DrawShot()
        {
            shot.position = crossbowPivot.position + Vector3.forward * .51f;
            shot.rotation = Quaternion.identity;
            shotTime = .26f;
            shot.gameObject.SetActive(true);
        }

        private Renderer archerHand;

        private void LateUpdate()
        {
            if (archerHand != null && archer.gameObject.activeInHierarchy)
                crossbowPivot.position = archerHand.bounds.center;
        }

        private void ShowCloseImpact()
        {
            impactOrigin = cart.position + cart.right * 1.72f + Vector3.up * .16f + cart.forward * 1.1f;
            impact.position = impactOrigin;
            impact.rotation = Quaternion.Euler(travelTime * 77f, 25f, travelTime * 53f);
            impactTime = .60f;
            impact.gameObject.SetActive(true);
            Effect("steps", .63f);
        }

        private void ShieldAdvance()
        {
            shieldA.position = RoadPoint(-1.16f, .025f, 67.92f);
            shieldB.position = RoadPoint(1.21f, .025f, 68.12f);
            corporal.position = RoadPoint(-1.28f, .025f, 68.75f);
        }
    }
}
