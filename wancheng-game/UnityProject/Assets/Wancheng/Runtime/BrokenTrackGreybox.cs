using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed class BrokenTrackGreybox
    {
        internal const float MeetingLineZ = 16f;
        internal const float QueueBlockingDuration = 6.4f;
        private const float QueueStartX = 1.3f;
        private const float QueueEndX = -12.35f;
        private const float QueueLength = 10.7f;
        private const float QueueZ = 1.7f;
        private const float UpperLeft = -6.37f;
        private const float UpperRight = -3.83f;
        private const float NearEdge = 2.65f;
        private const float FarEdge = 15.2f;
        private const float DrainBottom = -2.6f;
        private const float DrainLeft = 6f;
        private const float DrainRight = 10f;

        internal Transform PlayerSpawn { get; private set; }
        internal Transform LookAt { get; private set; }
        internal Transform Drum { get; private set; }
        internal Transform Goal { get; private set; }
        internal Transform UpperApproach { get; private set; }
        internal Transform UpperExit { get; private set; }
        internal Transform LowerApproach { get; private set; }
        internal Transform LowerExit { get; private set; }
        internal Transform CrouchEntry { get; private set; }
        internal Transform CrouchExit { get; private set; }
        internal Transform Recovery { get; private set; }
        internal Transform WrongTurn { get; private set; }
        internal Transform QueueRoot { get; private set; }
        internal Transform CompanyFlag { get; private set; }
        internal Bounds WrongWayRegion { get; private set; }

        internal bool IsQueueBlocking =>
            QueueRoot.localPosition.x + QueueLength / 2f > UpperLeft &&
            QueueRoot.localPosition.x - QueueLength / 2f < UpperRight;

        private readonly Transform root;
        private readonly Transform[] queueLeftLegs = new Transform[11];
        private readonly Transform[] queueRightLegs = new Transform[11];
        private readonly Material ground, groundSide, stone, dryTrack, mudTrack, wetTrack, wood, woodCut;
        private readonly Material queueCoat, companyCoat, pale, ochre, bronze, flagInk, flagCloth;

        private BrokenTrackGreybox(Transform parent)
        {
            root = Anchor(parent, "断车道灰盒", Vector3.zero);
            ground = Surface("荒土", 0x827568);
            groundSide = Surface("土坎截面", 0x564F47);
            stone = Surface("坍落的夯土和石块", 0x6D6254);
            dryTrack = Surface("高处车道", 0xA39782);
            mudTrack = Surface("沟底沉泥", 0x626152);
            wetTrack = Surface("泥地双车辙", 0x454840, .17f);
            wood = Surface("木构", 0x5E4E42);
            woodCut = Surface("折断的木截面", 0xB39873);
            queueCoat = Surface("前队衣甲", 0x806652);
            companyCoat = Surface("运送队衣甲", 0x465B5C);
            pale = Surface("旗纹", 0xD7C49D);
            ochre = Surface("灰盒布料", 0xAB8262);
            bronze = Surface("旧铜", 0x81684D, .24f);
            flagInk = Surface("深青染色", 0x354850);
            flagCloth = Surface("未染的布面", 0xC6BA9D);
        }

        internal static BrokenTrackGreybox Build(Transform parent)
        {
            var stage = new BrokenTrackGreybox(parent);
            stage.Arrange();
            return stage;
        }

        internal void SetQueueProgress(float progress)
        {
            float amount = Mathf.Clamp01(progress);
            QueueRoot.localPosition = new Vector3(Mathf.Lerp(QueueStartX, QueueEndX, amount), 0.012f, QueueZ);
            for (int member = 0; member < queueLeftLegs.Length; member++)
            {
                float gait = amount < 1f ? Mathf.Sin(amount * 92f - member * .8f) * 19f : 0f;
                queueLeftLegs[member].localRotation = Quaternion.Euler(gait, 0, 0);
                queueRightLegs[member].localRotation = Quaternion.Euler(-gait, 0, 0);
            }
        }

        private void Arrange()
        {
            SetLighting();
            PlayerSpawn = Mark("岔口 · 起始脚位", 0, .06f, -5);
            LookAt = Mark("第一眼 · 对岸横旗", 0, 1.7f, 15);
            UpperApproach = Mark("高处窄口 · 入口", -5.1f, 0, .65f);
            UpperExit = Mark("高处窄口 · 出口", -5.1f, 0, 14.9f);
            LowerApproach = Mark("低沟 · 入口", 8, 0, 2.15f);
            LowerExit = Mark("低沟 · 对岸坡口", 8, 0, 15.55f);
            CrouchEntry = Mark("车架 · 俯身前", 8, -2.54f, 7.35f);
            CrouchExit = Mark("车架 · 俯身后", 8, -2.54f, 10.15f);
            Recovery = Mark("错路 · 回接坡口", -7.2f, 0, -3.5f);
            WrongTurn = Mark("跟错旗 · 城下支路", -13, 0, 0);
            WrongWayRegion = new Bounds(new Vector3(-14, .8f, -2.05f), new Vector3(7, 4, 8.7f));

            BuildBanks();
            BuildUpperRoad();
            BuildDrain();
            BuildWrongBranch();
            BuildRallyPoint();
            BuildQueue();
            BuildHorizon();
        }

        private void BuildBanks()
        {
            Slab("近岸 · 残破旧道", -18, 16, -14, NearEdge, 0, ground);
            Slab("对岸 · 汇合地", -18, 16, FarEdge, 34f, 0, ground);
            Slab("冲沟底", -18, 16, NearEdge, FarEdge, DrainBottom, mudTrack);
            Box(root, "近岸冲沟断面", new Vector3(0, DrainBottom / 2f, NearEdge - .13f), new Vector3(35, -DrainBottom, .25f), groundSide);
            Box(root, "对岸冲沟断面", new Vector3(0, DrainBottom / 2f, FarEdge + .13f), new Vector3(35, -DrainBottom, .25f), groundSide);

            Lip(-18f, UpperLeft, NearEdge, "西侧塌岸");
            Lip(UpperRight, DrainLeft, NearEdge, "断车道 · 正面断口");
            Lip(DrainRight, 16f, NearEdge, "东侧塌岸");
            Lip(-18f, UpperLeft, FarEdge, "对岸西侧塌岸");
            Lip(UpperRight, DrainLeft, FarEdge, "对岸断面");
            Lip(DrainRight, 16f, FarEdge, "对岸东侧塌岸");

            Box(root, "破损路肩", new Vector3(.70f, .34f, 2.21f), new Vector3(7.9f, .79f, .64f), wood, false)
                .localRotation = Quaternion.Euler(-7f, 0, 4f);
            for (int post = 0; post < 9; post++)
            {
                float x = -3.45f + post * 1.06f;
                Box(root, "旧道断裂的立桩", new Vector3(x, .59f, 2.45f), new Vector3(.14f, 1.43f, .17f), wood, false)
                    .localRotation = Quaternion.Euler(post % 2 == 0 ? 12f : -15f, post * 17f, 7f);
            }

            Box(root, "东面土肩边界", new Vector3(16f, .4f, 9.8f), new Vector3(1.2f, 3.2f, 48.5f), stone);
            Box(root, "西面土肩边界", new Vector3(-18f, .4f, 9.8f), new Vector3(1.2f, 3.2f, 48.5f), stone);
            Box(root, "来路山坎", new Vector3(-1f, .6f, -14f), new Vector3(35, 2.3f, 1.8f), stone);
            Box(root, "汇合地尽头的垄", new Vector3(-1f, .34f, 32.5f), new Vector3(35, 1.5f, 4), stone);
        }

        private void BuildUpperRoad()
        {
            Slab("坡上车道 · 窄口", UpperLeft, UpperRight, 2.52f, 15.32f, 0, dryTrack);
            Strip(-5.1f, 0, -3.35f, 2.5f, 2.15f, dryTrack);
            Strip(-5.1f, 0, 15.21f, 16.7f, 2.15f, dryTrack);
            for (int edge = 0; edge < 2; edge++)
            {
                float x = edge == 0 ? UpperLeft + .075f : UpperRight - .075f;
                Box(root, "窄口护木", new Vector3(x, .66f, 8.87f), new Vector3(.16f, .24f, 12.42f), wood);
                for (int post = 0; post < 6; post++)
                {
                    Box(root, "撑住上道边缘", new Vector3(x, .36f, 3.03f + post * 2.23f),
                        new Vector3(.2f, .81f, .22f), wood, false);
                }
            }

            for (int plank = 0; plank < 15; plank++)
            {
                float z = 2.84f + plank * .83f;
                Box(root, "上道木板拼缝", new Vector3(-5.1f, .012f, z), new Vector3(2.2f, .015f, .033f), woodCut, false);
            }
        }

        private void BuildDrain()
        {
            Ramp("车辙 · 入沟坡", NearEdge - .03f, 7.0f, .014f, DrainBottom, DrainLeft, DrainRight, mudTrack);
            Ramp("车辙 · 出沟坡", 10.42f, FarEdge + .034f, DrainBottom, 0.014f, DrainLeft, DrainRight, mudTrack);
            Strip(8f, 0, -.74f, NearEdge - .05f, 2.65f, mudTrack);
            Strip(8f, 0, FarEdge + .08f, 16.76f, 2.65f, mudTrack);
            for (int side = -1; side <= 1; side += 2)
            {
                float mark = 8f + side * .87f;
                Ramp("下坡双车辙", NearEdge, 7f, .027f, DrainBottom + .023f, mark - .19f, mark + .19f, wetTrack, false);
                Strip(mark, DrainBottom, 7f, 10.43f, .38f, wetTrack);
                Ramp("上坡双车辙", 10.42f, FarEdge, DrainBottom + .023f, .027f, mark - .19f, mark + .19f, wetTrack, false);
            }

            Box(root, "沟壁 · 西面", new Vector3(5.8f, -1.53f, 8.87f), new Vector3(.46f, 2.26f, 11.38f), stone);
            Box(root, "沟壁 · 东面", new Vector3(10.23f, -1.53f, 8.87f), new Vector3(.46f, 2.26f, 11.38f), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 8f + side * 1.83f;
                Box(root, "倒车外侧架", new Vector3(x, -1.60f, 8.96f), new Vector3(.35f, 2f, 2.08f), wood);
                Cylinder(root, "车架 · 悬空的旧轮", new Vector3(x, -.40f, 8.73f), new Vector3(1.18f, .08f, 1.18f),
                    Quaternion.Euler(0, 0, 90f), woodCut, false);
            }

            // The floor is at -2.60 m and the roof underside at -1.43 m.
            Box(root, "倒扣车架 · 低净空", new Vector3(8, -1.12f, 8.96f), new Vector3(3.45f, .62f, 1.55f), wood);
            for (int beam = 0; beam < 5; beam++)
            {
                Box(root, "倒车 · 底板", new Vector3(6.54f + beam * .73f, -.77f, 8.89f), new Vector3(.61f, .19f, 1.52f),
                    beam % 2 == 0 ? wood : woodCut, false);
            }
        }

        private void BuildWrongBranch()
        {
            Flag("城下支队 · 竖纹旗", new Vector3(-13.55f, 0, 1.37f), false);
            Strip(-13, 0, -6.1f, 1.98f, 2.18f, dryTrack);
            Box(root, "错入城下支路时能认出的折轮", new Vector3(-12.05f, .65f, -.2f), new Vector3(.22f, 1.3f, .52f),
                wood, false).localRotation = Quaternion.Euler(17f, 0, -29f);
            Box(root, "支路边倒伏的装料架", new Vector3(-11.8f, .34f, -1f), new Vector3(1.82f, .69f, .57f),
                wood, false).localRotation = Quaternion.Euler(0, -39f, 10f);

            Box(root, "从支路回到坡口的木铺面", new Vector3(-9.9f, .012f, -3.63f), new Vector3(5.62f, .019f, 1.46f),
                dryTrack, false).localRotation = Quaternion.Euler(0, -8f, 0);
            for (int post = 0; post < 2; post++)
            {
                Box(root, "回接坡口斜桩", new Vector3(-8.15f + post * 2.65f, .28f, -2.42f), new Vector3(.17f, .57f, .17f), wood)
                    .localRotation = Quaternion.Euler(6, 0, -24f);
            }

            // The instrument sits beside the return path, leaving the path itself open.
            var rack = Anchor(root, "回接坡口 · 友军鼓", new Vector3(-7.65f, 0, -4.25f));
            var instrument = Anchor(rack, "鼓源", new Vector3(0, 1.18f, 0));
            Drum = instrument;
            Cylinder(rack, "短桶鼓身", new Vector3(0, .99f, 0), new Vector3(.82f, .23f, .82f),
                Quaternion.Euler(90f, 0, 0), bronze, false);
            Cylinder(rack, "鼓皮", new Vector3(0, .99f, -.241f), new Vector3(.76f, .022f, .76f),
                Quaternion.Euler(90f, 0, 0), pale, false);
            Beam(rack, "鼓架", new Vector3(-.43f, .04f, .21f), new Vector3(.34f, .79f, .15f), .10f, wood);
            Beam(rack, "鼓架", new Vector3(.43f, .04f, .21f), new Vector3(-.34f, .79f, .15f), .10f, wood);
        }

        private void BuildRallyPoint()
        {
            CompanyFlag = Flag("运送队 · 宽横纹旗", new Vector3(-.48f, 0, 20.25f), true);
            Goal = Mark("吴成 · 应答点", 0, 0, 18);
            Figure("吴成", Goal.position + Vector3.left * .36f, 180f, companyCoat);
            Figure("运料兵甲", new Vector3(1.81f, .01f, 20.18f), 155f, companyCoat);
            Figure("运料兵乙", new Vector3(-1.75f, .01f, 19.88f), -154f, companyCoat);
            Box(root, "辎车底", new Vector3(2.65f, .64f, 21.75f), new Vector3(1.52f, .21f, 2.04f), wood);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 2.65f + side * .78f;
                Cylinder(root, "辎车实心灰盒轮", new Vector3(x, .39f, 21.85f), new Vector3(.78f, .08f, .78f),
                    Quaternion.Euler(0, 0, 90f), woodCut, false);
                Box(root, "辎车边栏", new Vector3(x - side * .12f, .83f, 21.78f), new Vector3(.14f, .48f, 2.14f), wood, false);
            }
        }

        private void BuildQueue()
        {
            QueueRoot = Anchor(root, "横穿窄口的抬料队", Vector3.zero);
            var occupied = QueueRoot.gameObject.AddComponent<BoxCollider>();
            occupied.center = new Vector3(0, .87f, 0);
            occupied.size = new Vector3(QueueLength, 1.74f, .91f);

            for (int member = 0; member < queueLeftLegs.Length; member++)
            {
                float x = (member - 5) * .98f;
                var actor = Figure("经过的士兵", Vector3.zero, -90f, member % 3 == 0 ? ochre : queueCoat, QueueRoot);
                actor.localPosition = new Vector3(x, 0f, member % 2 == 0 ? .073f : -.064f);
                queueLeftLegs[member] = actor.Find("左腿");
                queueRightLegs[member] = actor.Find("右腿");
            }

            for (int timber = 0; timber < 3; timber++)
            {
                Box(QueueRoot, "横穿窄口的长料", new Vector3(-3.25f + timber * 3.27f, 1.11f, -.27f),
                    new Vector3(3.02f, .15f, .16f), woodCut, false);
            }
            SetQueueProgress(0);
        }

        private void BuildHorizon()
        {
            var distant = Surface("远丘", 0x777B73);
            var wall = Surface("远墙", 0x8A877D);
            Box(root, "远处城墙体块", new Vector3(-9f, 2.8f, 91.7f), new Vector3(88f, 7f, 3.25f), wall, false);
            for (int tower = 0; tower < 3; tower++)
                Box(root, "远处城楼体块", new Vector3(-39f + 26 * tower, 7.2f, 91f), new Vector3(7.5f, 2.7f, 5), wall, false);
            Box(root, "西丘剪影", new Vector3(-41, .1f, 41), new Vector3(44, 5.2f, 29), distant, false)
                .localRotation = Quaternion.Euler(0, -17, 8);
            Box(root, "东丘剪影", new Vector3(32, -.4f, 43), new Vector3(29, 4.5f, 39), distant, false)
                .localRotation = Quaternion.Euler(0, 11, -13);
        }

        private Transform Flag(string title, Vector3 position, bool horizontal)
        {
            var banner = Anchor(root, title, position);
            float poleHeight = horizontal ? 4.2f : 3.7f;
            Cylinder(banner, "旗杆", new Vector3(0, poleHeight / 2f, 0), new Vector3(.076f, poleHeight / 2f, .076f),
                Quaternion.identity, wood, false);
            Box(banner, "贯木横杆", new Vector3(.85f, poleHeight - .08f, 0), new Vector3(1.9f, .095f, .098f), wood, false);
            Box(banner, "旗面", new Vector3(.87f, poleHeight - .73f, .001f), new Vector3(1.72f, 1.24f, .058f), flagInk, false);
            if (horizontal)
            {
                Box(banner, "宽横纹", new Vector3(.87f, poleHeight - .73f, .001f), new Vector3(1.732f, .44f, .066f), flagCloth, false);
            }
            else
            {
                for (int line = 0; line < 2; line++)
                    Box(banner, "窄竖纹", new Vector3(.60f + line * .43f, poleHeight - .73f, .001f),
                        new Vector3(.18f, 1.25f, .066f), flagCloth, false);
            }
            return banner;
        }

        private Transform Figure(string title, Vector3 point, float facing, Material coat, Transform parent = null)
        {
            var actor = Anchor(parent ?? root, title, point);
            actor.localRotation = Quaternion.Euler(0, facing, 0);
            Box(actor, "衣甲体块", new Vector3(0, 1.12f, 0), new Vector3(.46f, .53f, .28f), coat, false);
            Box(actor, "束腰", new Vector3(0, .87f, 0), new Vector3(.47f, .10f, .31f), wood, false);
            Box(actor, "头部体块", new Vector3(0, 1.57f, 0), new Vector3(.26f, .28f, .26f), pale, false);
            Box(actor, "包头", new Vector3(0, 1.72f, -.015f), new Vector3(.28f, .094f, .27f), coat, false);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = .16f * sign;
                var leg = Anchor(actor, sign < 0 ? "左腿" : "右腿", new Vector3(x, .77f, 0));
                Box(leg, "腿部体块", new Vector3(0, -.35f, 0), new Vector3(.16f, .70f, .18f), coat, false);
                Box(leg, "鞋", new Vector3(0, -.735f, .045f), new Vector3(.17f, .09f, .28f), wood, false);
                Box(actor, "袖口", new Vector3(sign * .30f, 1.11f, .055f), new Vector3(.14f, .44f, .17f), coat, false)
                    .localRotation = Quaternion.Euler(-26f, 0, -sign * 9f);
            }
            return actor;
        }

        private void Lip(float left, float right, float z, string title)
        {
            Box(root, title, new Vector3((left + right) / 2f, .38f, z), new Vector3(right - left, 1.36f, .29f), stone);
            for (int block = 0, count = Mathf.Max(1, Mathf.RoundToInt((right - left) / 1.85f)); block < count; block++)
            {
                float fraction = (block + .5f) / count;
                Box(root, "坡缘翻起的土块", new Vector3(Mathf.Lerp(left, right, fraction), .96f, z), new Vector3(.58f, .32f, .47f),
                    groundSide, false).localRotation = Quaternion.Euler(12f, block * 39f, -12f);
            }
        }

        private void Slab(string title, float left, float right, float first, float last, float top, Material material)
        {
            Box(root, title, new Vector3((left + right) / 2f, top - .47f, (first + last) / 2f),
                new Vector3(right - left, .94f, last - first), material);
        }

        private void Strip(float x, float y, float near, float far, float width, Material material)
        {
            Box(root, "车道表面", new Vector3(x, y + .019f, (near + far) / 2f), new Vector3(width, .015f, far - near), material, false);
        }

        private void Ramp(string title, float near, float far, float nearY, float farY, float left, float right,
            Material material, bool solid = true)
        {
            var ramp = Anchor(root, title, Vector3.zero).gameObject;
            var mesh = new Mesh { name = title };
            mesh.vertices = new[]
            {
                new Vector3(left, nearY, near), new Vector3(left, farY, far),
                new Vector3(right, nearY, near), new Vector3(right, farY, far)
            };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            mesh.RecalculateNormals();
            ramp.AddComponent<MeshFilter>().sharedMesh = mesh;
            ramp.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid)
                ramp.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static void SetLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.66f, .71f, .76f);
            RenderSettings.ambientEquatorColor = new Color(.49f, .44f, .38f);
            RenderSettings.ambientGroundColor = new Color(.29f, .32f, .30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.61f, .65f, .66f);
            RenderSettings.fogDensity = .0085f;
            var light = new GameObject("灰盒 · 斜向日光").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(39f, -45f, 0);
            light.intensity = 1.15f;
            light.color = new Color(1f, .9f, .76f);
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
        }

        private Transform Mark(string title, float x, float y, float z) => Anchor(root, title, new Vector3(x, y, z));

        private static Transform Anchor(Transform parent, string title, Vector3 position)
        {
            var anchor = new GameObject(title).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = position;
            return anchor;
        }

        private static Transform Box(Transform parent, string title, Vector3 local, Vector3 size, Material material, bool solid = true)
        {
            return Primitive(PrimitiveType.Cube, parent, title, local, size, Quaternion.identity, material, solid);
        }

        private static Transform Cylinder(Transform parent, string title, Vector3 local, Vector3 size, Quaternion rotation,
            Material material, bool solid)
        {
            return Primitive(PrimitiveType.Cylinder, parent, title, local, size, rotation, material, solid);
        }

        private static void Beam(Transform parent, string title, Vector3 start, Vector3 end, float width, Material material)
        {
            Vector3 offset = end - start;
            Primitive(PrimitiveType.Cube, parent, title, (start + end) / 2f,
                new Vector3(width, width, offset.magnitude), Quaternion.LookRotation(offset), material, false);
        }

        private static Transform Primitive(PrimitiveType type, Transform parent, string title, Vector3 local, Vector3 size,
            Quaternion rotation, Material material, bool solid)
        {
            var primitive = GameObject.CreatePrimitive(type);
            primitive.name = title;
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = local;
            primitive.transform.localRotation = rotation;
            primitive.transform.localScale = size;
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid)
                primitive.GetComponent<Collider>().enabled = false;
            return primitive.transform;
        }

        private static Material Surface(string name, uint rgb, float smoothness = .04f)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Unlit/Color");
            var material = new Material(shader) { name = name };
            material.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", smoothness);
            return material;
        }
    }
}
