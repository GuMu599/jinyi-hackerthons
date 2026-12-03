using UnityEngine;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private void DressStorySoldier(Transform actor, string role)
        {
            if (role != "吴成" && role != "赵平" && role != "伍长" && role != "推车兵" && role != "本方弩手" &&
                role != "丁进" && role != "徐直" && role != "带队兵")
                return;
            ChapterArmyModel army = actor.GetComponent<ChapterArmyModel>();
            if (army == null || army.IsDefender)
                return;

            Transform chest = actor.Find("布衣与甲");
            Transform clothing = Group(chest, "剧情服装 · " + role, -chest.localPosition);
            Material stitchedEdge = Cloth("#b0a48f");

            switch (role)
            {
                case "吴成":
                    DrapedBand(clothing, "靛青斜绶", Cloth("#487072"), .086f,
                        new Vector3(.144f, 1.395f, -.147f), new Vector3(.101f, 1.264f, -.205f),
                        new Vector3(-.002f, 1.129f, -.228f), new Vector3(-.119f, .961f, -.206f));
                    DrapedBand(clothing, "窄边线", stitchedEdge, .011f,
                        new Vector3(.165f, 1.399f, -.151f), new Vector3(.131f, 1.248f, -.208f),
                        new Vector3(.031f, 1.110f, -.232f), new Vector3(-.088f, .943f, -.210f));
                    break;
                case "赵平":
                    WorkApron(clothing);
                    break;
                case "伍长":
                    Material blue = Cloth("#547ea4");
                    DrapedBand(clothing, "分层立领织边", blue, .069f,
                        new Vector3(-.185f, 1.375f, -.135f), new Vector3(-.11f, 1.327f, -.160f),
                        new Vector3(0f, 1.303f, -.170f), new Vector3(.11f, 1.327f, -.160f),
                        new Vector3(.185f, 1.375f, -.135f));
                    DrapedBand(clothing, "前领压线", stitchedEdge, .010f,
                        new Vector3(-.181f, 1.351f, -.142f), new Vector3(-.109f, 1.303f, -.165f),
                        new Vector3(0f, 1.278f, -.176f), new Vector3(.109f, 1.303f, -.165f),
                        new Vector3(.181f, 1.351f, -.142f));
                    DrapedBand(clothing, "带队兵垂下的结带", blue, .058f,
                        new Vector3(.102f, .918f, -.218f), new Vector3(.119f, .760f, -.240f),
                        new Vector3(.109f, .601f, -.248f));
                    break;
                case "推车兵":
                    MatWrap(clothing, stitchedEdge);
                    break;
                case "丁进":
                    DrapedBand(clothing, "青布束衣", Cloth("#5b7872"), .082f,
                        new Vector3(-.198f, .986f, -.163f), new Vector3(-.095f, .981f, -.219f),
                        new Vector3(.078f, .975f, -.228f), new Vector3(.203f, .992f, -.166f));
                    break;
                case "徐直":
                    DrapedBand(clothing, "苔绿肩领", Cloth("#798350"), .094f,
                        new Vector3(-.168f, 1.389f, -.135f), new Vector3(-.113f, 1.320f, -.173f),
                        new Vector3(-.037f, 1.229f, -.208f), new Vector3(.062f, 1.125f, -.228f));
                    break;
                case "带队兵":
                    DrapedBand(clothing, "赭色束带", Cloth("#907348"), .053f,
                        new Vector3(.13f, 1.373f, -.153f), new Vector3(.10f, 1.265f, -.192f),
                        new Vector3(.03f, 1.117f, -.229f), new Vector3(-.091f, .917f, -.209f));
                    break;
                case "本方弩手":
                    Material leather = Surface("#735a41", woodGrain, .18f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        DrapedBand(clothing, "弩手窄革背带", leather, .034f,
                            new Vector3(side * .132f, 1.394f, -.132f), new Vector3(side * .142f, 1.259f, -.190f),
                            new Vector3(side * .102f, 1.125f, -.222f), new Vector3(side * .098f, .958f, -.212f));
                    }
                    ArcherCuffs(army, leather);
                    break;
            }
        }

        private void WorkApron(Transform clothing)
        {
            DrapedBand(clothing, "赵平的脏麻围布", Cloth("#9a845b"), .264f,
                new Vector3(-.036f, .905f, -.214f), new Vector3(-.049f, .755f, -.243f),
                new Vector3(-.057f, .592f, -.245f), new Vector3(-.046f, .492f, -.231f));
            DrapedBand(clothing, "围布压褶", Cloth("#75674a"), .027f,
                new Vector3(-.111f, .888f, -.222f), new Vector3(-.108f, .753f, -.251f),
                new Vector3(-.096f, .579f, -.249f), new Vector3(-.105f, .508f, -.239f));
            Material binding = Cloth("#a69878");
            DrapedBand(clothing, "围布系带", binding, .030f,
                new Vector3(-.164f, .899f, -.182f), new Vector3(-.042f, .897f, -.224f),
                new Vector3(.091f, .884f, -.232f), new Vector3(.155f, .912f, -.178f));
            Oval(clothing, "围布束结", new Vector3(.096f, .888f, -.241f), new Vector3(.068f, .047f, .028f), binding);
        }

        private void MatWrap(Transform clothing, Material binding)
        {
            Material pad = Cloth("#817e6a");
            Oval(clothing, "车兵叠起的护肩粗布", new Vector3(-.230f, 1.384f, -.017f),
                new Vector3(.218f, .142f, .308f), pad).localRotation = Quaternion.Euler(-2f, 13f, -10f);
            DrapedBand(clothing, "护肩布垂端", pad, .110f,
                new Vector3(-.224f, 1.400f, -.124f), new Vector3(-.209f, 1.290f, -.197f),
                new Vector3(-.181f, 1.225f, -.203f));
            DrapedBand(clothing, "粗布卷捆带", binding, .021f,
                new Vector3(-.174f, 1.454f, -.013f), new Vector3(-.169f, 1.426f, -.099f),
                new Vector3(-.178f, 1.359f, -.168f));
        }

        private void ArcherCuffs(ChapterArmyModel army, Material leather)
        {
            foreach (Renderer arm in army.VisibleRenderers)
            {
                if (arm.name != "RightForeArm" && arm.name != "LeftForeArm")
                    continue;
                string handName = arm.name == "RightForeArm" ? "RightHand" : "LeftHand";
                Renderer hand = System.Array.Find(army.VisibleRenderers, piece => piece.name == handName);
                if (hand == null)
                    continue;

                Transform joint = arm.transform.parent;
                Vector3 center = joint.InverseTransformPoint(arm.bounds.center);
                Vector3 wrist = joint.InverseTransformPoint(hand.bounds.center);
                Vector3 direction = (wrist - center).normalized;
                Vector3 from = Vector3.Lerp(center, wrist, .44f);
                Rod(joint, "弩手薄革护腕", from, from + direction * .071f, .092f, leather);
            }
        }

        private static void DrapedBand(Transform parent, string name, Material material, float width, params Vector3[] path)
        {
            const int ridgeCount = 5;
            var vertices = new Vector3[path.Length * ridgeCount];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(path.Length - 1) * (ridgeCount - 1) * 6];
            int index = 0;
            for (int row = 0; row < path.Length; row++)
            {
                Vector3 tangent = path[Mathf.Min(row + 1, path.Length - 1)] - path[Mathf.Max(row - 1, 0)];
                Vector3 across = new Vector3(-tangent.y, tangent.x, 0f).normalized;
                for (int ridge = 0; ridge < ridgeCount; ridge++)
                {
                    int point = row * ridgeCount + ridge;
                    float spread = ridge / (float)(ridgeCount - 1);
                    float fold = (ridge % 2 == 1 ? -.006f : .004f) * (row % 2 == 1 ? .65f : 1f);
                    vertices[point] = path[row] + across * (width * (spread - .5f)) + Vector3.forward * fold;
                    uv[point] = new Vector2(spread, row / (float)(path.Length - 1));
                    if (row == path.Length - 1 || ridge == ridgeCount - 1)
                        continue;

                    triangles[index++] = point;
                    triangles[index++] = point + 1;
                    triangles[index++] = point + ridgeCount;
                    triangles[index++] = point + 1;
                    triangles[index++] = point + ridgeCount + 1;
                    triangles[index++] = point + ridgeCount;
                }
            }
            Model(parent, name, MeshOf(name, vertices, triangles, uv), material);
        }
    }
}
