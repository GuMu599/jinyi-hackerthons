using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    public sealed partial class CampaignChapterTwo
    {
        private static readonly Vector3 StartFeet = new Vector3(1.0f, 0, -3.9f);
        private static readonly Vector3 WheelWorkFeet = new Vector3(1.64f, 0, -.52f);
        private static readonly Vector3 WheelAim = new Vector3(1.03f, .34f, .27f);
        private static readonly Vector3 RopeKnotAim = new Vector3(1.04f, .91f, -.67f);
        private static readonly Vector3 BlockingBeam = new Vector3(0, .26f, 1.83f);
        private static readonly Vector3 BeamWorkFeet = new Vector3(1.88f, 0, 1.04f);
        private static readonly Vector3 BeamParked = new Vector3(-3.35f, .24f, 1.52f);
        private static readonly Vector3 CartGrip = new Vector3(0, 1.03f, -1.52f);
        private static readonly Vector3 CartWorkFeet = new Vector3(0, 0, -2.59f);
        private static readonly Vector3 GuardFeet = new Vector3(2.02f, 0, .43f);
        private static readonly Vector3 FoeWaiting = new Vector3(5.86f, 0, 1.98f);
        private static readonly Vector3 FoeStrike = new Vector3(3.33f, 0, 1.05f);
        private static readonly Vector3 WuCartSpot = new Vector3(2.47f, 0, 1.24f);
        private static readonly Vector3 ZhaoCartSpot = new Vector3(1.37f, 0, .44f);
        private static readonly Vector3 CorporalCartSpot = new Vector3(-1.63f, 0, 1.25f);
        private static readonly Vector3 SoldierCartSpot = new Vector3(-1.19f, 0, -1.32f);
        private Transform cart, leftWheel, rightWheel, timber, wu, zhao, corporal, cartSoldier, foe, foeArm, shield;
        private Transform companyFlag;
        private LineRenderer workingRope;
        private Pose[] rallyFormation;

        private void BuildWheelScene()
        {
            Material mud = Field.Tint("#625748", .2f);
            Material lightWood = Field.Tint("#8d775f", .21f);
            if (PreviousRally == null)
                DressStandaloneWheelScene();
            Field.DressWheel(PreviousRally != null);

            cart = PreviousRally == null ? Field.Cart("压住牵绳的器材车", Vector3.zero) : PreviousRally.Cart.transform;
            cart.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            cart.gameObject.SetActive(true);
            var cartCollider = cart.gameObject.AddComponent<BoxCollider>();
            cartCollider.center = new Vector3(0, .62f, .18f);
            cartCollider.size = new Vector3(1.39f, .96f, 1.57f);
            leftWheel = CollectWheel(Field, cart, -1);
            rightWheel = CollectWheel(Field, cart, 1);
            Field.Box("右车轮卡点", new Vector3(.82f, .055f, .22f), new Vector3(.54f, .12f, .57f), mud);

            timber = Field.Box("挡住转向的木料", BlockingBeam, new Vector3(2.86f, .4f, .32f), lightWood, true);
            timber.rotation = Quaternion.Euler(-1, -10f, 0);
            Field.DressTimberStack(timber);
            ArrangeWheelTeam();
            shield.localRotation = Quaternion.Euler(3, 0, 12);
            foe = Field.Figure("逼到车边的守军", FoeWaiting, 75f, "#65504c", 5, defender: true);
            foeArm = CampaignGuardPose.Prepare(Field, foe);
            foe.gameObject.SetActive(false);

            workingRope = Field.Group("压进轮下的牵绳", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            workingRope.sharedMaterial = Field.Rope;
            workingRope.useWorldSpace = true;
            workingRope.widthMultiplier = .046f;
            workingRope.numCornerVertices = 2;
            workingRope.numCapVertices = 3;
            DrawRope(0, 0);
        }

        private void DressStandaloneWheelScene()
        {
            Material clay = Field.Tint("#655d51", .14f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int post = 0; post < 7; post++)
                {
                    float z = -5.8f + post * .68f;
                    float x = side * (3.42f + .16f * Mathf.Sin(post * 2.7f));
                    Field.Beam("前沿断栅", new Vector3(x, 0, z), new Vector3(x + side * .32f, 1.2f + .14f * (post % 4), z + .12f),
                        new Vector2(.17f, .22f), Field.DarkWood, true);
                }
                Field.Beam("断栅旧横梁", new Vector3(side * 3.41f, .59f, -6.05f),
                    new Vector3(side * 3.57f, .89f, -1.09f), new Vector2(.139f, .16f), Field.Wood, true);
                var shoulder = Field.Box("挡住远处视线的坍倒土障", new Vector3(side * 6.1f, .72f, 4.96f),
                    new Vector3(4.3f, 1.45f, 2.43f), clay, true);
                shoulder.rotation = Quaternion.Euler(0, side * 12f, side * 4f);
                Field.DressBank(shoulder);
            }

            for (int piece = 0; piece < 18; piece++)
            {
                float side = piece % 2 == 0 ? -1 : 1;
                float x = side * (4.24f + .46f * (piece % 5));
                float z = -7.62f + piece * .8f;
                Field.Box("碎木和土石", new Vector3(x, .08f, z),
                    new Vector3(.21f + (piece % 4) * .11f, .16f, .37f), piece % 3 == 0 ? Field.Wood : Field.Stone)
                    .rotation = Quaternion.Euler(0, piece * 28f, piece % 4 * 8f);
            }
        }

        private void ArrangeWheelTeam()
        {
            if (PreviousRally != null)
            {
                companyFlag = PreviousRally.CompanyFlag;
                wu = PreviousRally.WuCheng;
                zhao = PreviousRally.ZhaoPing;
                corporal = PreviousRally.Corporal;
                cartSoldier = PreviousRally.CartSoldier;
                rallyFormation = new[] { WorldPose(wu), WorldPose(zhao), WorldPose(corporal), WorldPose(cartSoldier) };
                shield = wu.Find("吴成 · 木盾");
            }
            else
            {
                companyFlag = Field.Flag("近处 · 宽横纹旗", new Vector3(-1.8f, 0, 4.94f));
                Field.Flag("前队 · 斜出的边旗", new Vector3(-9.2f, 0, 19.7f), false);
                Field.Flag("城外另一列 · 边旗", new Vector3(12.6f, 0, 35.4f), false);
                wu = Field.Figure("吴成", WuCartSpot, 77f, "#30434e", 0, shield: true);
                zhao = Field.Figure("赵平", ZhaoCartSpot, 170f, "#665244", 1);
                corporal = Field.Figure("伍长", CorporalCartSpot, 36f, "#4b5351", 2);
                cartSoldier = Field.Figure("推车兵", SoldierCartSpot, -19f, "#585548", 3);
                shield = wu.Find("吴成 · 木盾");
            }
        }

        private static Pose WorldPose(Transform figure) => new Pose(figure.position, figure.rotation);

        private void MoveWheelTeam()
        {
            if (rallyFormation == null)
                return;
            float blend = Mathf.SmoothStep(0f, 1f, phaseTime / 2.1f);
            MoveIntoFormation(wu, rallyFormation[0], WuCartSpot, 77f, blend);
            MoveIntoFormation(zhao, rallyFormation[1], ZhaoCartSpot, 170f, blend);
            MoveIntoFormation(corporal, rallyFormation[2], CorporalCartSpot, 36f, blend);
            MoveIntoFormation(cartSoldier, rallyFormation[3], SoldierCartSpot, -19f, blend);
            if (blend >= 1f)
                rallyFormation = null;
        }

        private static void MoveIntoFormation(Transform figure, Pose start, Vector3 spot, float yaw, float blend)
        {
            figure.SetPositionAndRotation(Vector3.Lerp(start.position, spot, blend),
                Quaternion.Slerp(start.rotation, Quaternion.Euler(0, yaw, 0), blend));
        }

        internal static Transform CollectWheel(CampaignFieldArt field, Transform cart, int side)
        {
            var pieces = new List<Transform>();
            foreach (Transform piece in cart)
            {
                if (Mathf.Sign(piece.localPosition.x) != side)
                    continue;
                if (piece.name == "木车轮" || piece.name == "车轮外缘" || piece.name == "木辐")
                    pieces.Add(piece);
            }

            Transform hub = field.Group(side < 0 ? "左车轮 · 滚动" : "右车轮 · 滚动",
                new Vector3(side * .74f, .47f, .28f), cart);
            foreach (Transform piece in pieces)
                piece.SetParent(hub, true);
            return hub;
        }

        private void DrawRope(float freed, float tied)
        {
            Vector3 start = cart.TransformPoint(new Vector3(1.09f, .10f, 1.03f));
            Vector3 pinch = cart.TransformPoint(new Vector3(.76f + .46f * freed, .08f + .22f * freed, .34f - .19f * freed));
            Vector3 end = Vector3.Lerp(
                cart.TransformPoint(new Vector3(1.16f + .31f * freed, .14f, -.74f - .45f * freed)),
                cart.TransformPoint(new Vector3(.8f, .88f, -.66f)), tied);
            workingRope.positionCount = 7;
            workingRope.SetPosition(0, start);
            workingRope.SetPosition(1, Vector3.Lerp(start, pinch, .4f) + Vector3.down * .04f);
            workingRope.SetPosition(2, pinch);
            workingRope.SetPosition(3, Vector3.Lerp(pinch, end, .46f) + Vector3.right * .22f + Vector3.down * .07f);
            workingRope.SetPosition(4, Vector3.Lerp(pinch, end, .80f) + Vector3.right * (.12f + .06f * tied));
            workingRope.SetPosition(5, end + Vector3.up * (.125f * tied) + Vector3.right * (.082f * tied));
            workingRope.SetPosition(6, end);
        }
    }

    internal static class CampaignGuardPose
    {
        internal static Transform Prepare(CampaignFieldArt field, Transform figure)
        {
            figure.GetComponent<ChapterFigureMotion>().enabled = false;
            Transform arm = figure.Find("布衣与甲/袖肩");
            Renderer hand = figure.GetComponent<ChapterArmyModel>()?.RightHand;
            Vector3 grip = hand != null ? arm.InverseTransformPoint(hand.bounds.center) : new Vector3(-.085f, -.45f, -.107f);
            if (field.Weapon("DrawnSaber", "守军握住的出鞘刀", arm, grip, Quaternion.Euler(-90f, 0f, 0f)) == null)
            {
                field.Beam("守军手中的刀柄", grip + Vector3.forward * .10f, grip + Vector3.back * .09f,
                    new Vector2(.045f, .052f), field.DarkWood, false, arm);
                field.Beam("守军手中的刀身", grip + Vector3.back * .09f, grip + Vector3.back * .61f,
                    new Vector2(.026f, .066f), field.Iron, false, arm);
            }
            Arm(arm, 0f);
            return arm;
        }

        internal static void Arm(Transform arm, float windup, float reach = 0f)
        {
            arm.localRotation = Quaternion.Euler(9f + windup * 104f - reach * 50f, -16f * windup, -19f * windup);
        }
    }
}
