using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private Material curtainEarth, dressedStone, campaignTrack;
        private Material CurtainEarth => curtainEarth ?? (curtainEarth = Resources.Load<Material>("WanchengKit/HSK_Rampart") ?? earth);
        private Material DressedStone => dressedStone ?? (dressedStone = Resources.Load<Material>("WanchengKit/HSK_Stone") ?? stone);

        private void StoneWallFooting(Transform wall, Vector3 at, int bay)
        {
            float top = 1.04f + .14f * Mathf.Sin(bay * 1.23f);
            var pad = Group(wall, "夯土城垣 · 石基", at);
            var material = DressedStone;
            var points = new[]
            {
                new Vector3(-3.995f, .11f, -1.99f),
                new Vector3(3.995f, .11f, -1.99f),
                new Vector3(-3.995f, top, -1.46f),
                new Vector3(3.995f, top, -1.46f),
                new Vector3(-3.995f, top - .04f, -1.11f),
                new Vector3(3.995f, top - .04f, -1.11f)
            };
            var uv = new[]
            {
                new Vector2(0,0), new Vector2(4.8f,0), new Vector2(0, .72f), new Vector2(4.8f,.72f),
                new Vector2(0,.91f), new Vector2(4.8f,.91f)
            };
            Model(pad, "斜收的长石基", MeshOf("墙根石面", points, new[] { 0,2,1,1,2,3,2,4,3,3,4,5 }, uv), material);
            for (int pier = -1; pier <= 1; pier++)
            {
                float x = pier * 2.59f + .17f * Mathf.Sin(bay * 4.17f + pier);
                var sill = Box(pad, "墙基交错的压面石", new Vector3(x, .36f, -1.96f),
                    new Vector3(2.02f + .37f * Mathf.Cos(bay * 2.23f + pier), .45f + pier * .08f, .26f), material);
                sill.localRotation = Quaternion.Euler(4f, pier * 3f, Mathf.Sin(bay + pier) * 2f);
            }
        }

        private void HeavyGateJambs(Transform gate)
        {
            var material = DressedStone;
            for (int side = -1; side <= 1; side += 2)
            {
                var flank = Box(gate, "门洞斜立的灰石护壁", new Vector3(side * 5.45f, 2.53f, -.35f),
                    new Vector3(1.08f, 5.22f, 1.13f), material);
                flank.localRotation = Quaternion.Euler(-1.5f, 0f, side * 1.25f);
                for (int tier = 0; tier < 7; tier++)
                {
                    float y = .27f + tier * .66f;
                    float reach = tier % 2 == 0 ? .93f : 1.43f;
                    Box(gate, "交接的门台角石", new Vector3(side * (5.40f + (tier % 2) * .16f), y, -.93f),
                        new Vector3(reach, .32f, .29f), material);
                }
                Box(gate, "厚木门枕", new Vector3(side * 4.66f, .19f, -.81f),
                    new Vector3(1.49f, .39f, .49f), timberDark);
            }
            Beam(gate, "嵌入门楣的挑檐大梁", new Vector3(-5.94f, 5.81f, -.76f), new Vector3(5.94f, 5.81f, -.76f),
                new Vector2(.24f, .41f), timberDark);
        }

        private void TimberTower(Transform curtain, Vector3 at, float scale, bool gatehouse)
        {
            var tower = Group(curtain, gatehouse ? "皖城正门 · 重檐望楼" : "城垣 · 木构望棚", at);
            tower.localScale = Vector3.one * scale;
            float width = gatehouse ? 7.35f : 4.86f;
            float depth = gatehouse ? 4.32f : 3.57f;
            float postX = width * .405f;
            float postZ = depth * .393f;
            var varnish = Surface("#54433a", woodGrain, .12f);
            var tile = Surface("#4e514e", paperGrain, .14f);
            Box(tower, "城台上承楼的石券", new Vector3(0, .52f, 0), new Vector3(width, .68f, depth), DressedStone);
            Box(tower, "木楼基座", new Vector3(0, .94f, 0), new Vector3(width * 1.03f, .19f, depth * 1.06f), timberDark);

            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * postZ;
                for (int post = -2; post <= 2; post++)
                {
                    if (!gatehouse && post % 2 != 0)
                        continue;
                    float x = post * postX * .5f;
                    Beam(tower, "通高木柱", new Vector3(x, .87f, z), new Vector3(x, 3.33f, z),
                        new Vector2(.22f, .24f), post % 2 == 0 ? varnish : timberDark);
                    Box(tower, "木柱底下的石趺", new Vector3(x, 1.07f, z), new Vector3(.41f, .16f, .39f), DressedStone);
                    for (int seat = 0; seat < 3; seat++)
                    {
                        float y = 3.02f + seat * .132f;
                        Box(tower, "层挑横木", new Vector3(x, y, z + side * seat * .167f),
                            new Vector3(.27f + seat * .17f, .12f, .36f + seat * .19f), timber);
                    }
                }

                for (int batten = -7; batten <= 7; batten++)
                {
                    float x = batten * postX / 7.6f;
                    Beam(tower, "楼栏竖木", new Vector3(x, 1.06f, z + side * .045f),
                        new Vector3(x, 1.66f, z + side * .045f), new Vector2(.05f, .056f), timber);
                }
                Beam(tower, "临外通长栏杆", new Vector3(-postX - .12f, 1.68f, z), new Vector3(postX + .12f, 1.68f, z),
                    new Vector2(.125f, .15f), timberDark);
                Beam(tower, "檐下的枋", new Vector3(-postX - .12f, 2.79f, z), new Vector3(postX + .12f, 2.79f, z),
                    new Vector2(.18f, .19f), varnish);
                if (gatehouse)
                {
                    for (int bay = -1; bay <= 1; bay++)
                    {
                        float x = bay * postX * .64f;
                        Box(tower, "深处闭合的层板", new Vector3(x, 2.11f, z * .67f),
                            new Vector3(postX * .43f, .94f, .14f), timberDark);
                        for (int blind = -2; blind <= 2; blind++)
                            Box(tower, "窗棂的细格", new Vector3(x + blind * .19f, 2.11f, z * .75f),
                                new Vector3(.039f, .91f, .071f), timber);
                    }
                }
            }

            if (gatehouse)
            {
                TileEave(tower, new Vector3(0, 2.92f, 0), width + .75f, depth + 1.18f, .60f, tile);
                var upper = Group(tower, "上层望窗", new Vector3(0, 3.33f, 0f));
                Box(upper, "两层之间的木墙", new Vector3(0, .37f, 0),
                    new Vector3(width * .68f, .85f, depth * .59f), timberDark);
                for (int post = -4; post <= 4; post++)
                    Box(upper, "上层外侧木棂", new Vector3(post * width * .071f, .47f, -depth * .311f),
                        new Vector3(.07f, .66f, .078f), varnish);
                TileEave(upper, new Vector3(0, .88f, 0), width * .83f, depth * .80f, .86f, tile);
            }
            else
            {
                TileEave(tower, new Vector3(0, 3.29f, 0), width + .83f, depth + .93f, .82f, tile);
            }
        }

        private void TileEave(Transform parent, Vector3 offset, float width, float depth, float peak, Material tile)
        {
            var roof = Group(parent, "板瓦滴水与直脊", offset);
            const int across = 96;
            const int slope = 15;
            for (int side = -1; side <= 1; side += 2)
            {
                var vertices = new Vector3[(across + 1) * (slope + 1)];
                var uv = new Vector2[vertices.Length];
                var indices = new int[across * slope * 6];
                int cursor = 0;
                for (int row = 0; row <= slope; row++)
                for (int column = 0; column <= across; column++)
                {
                    float r = row / (float)slope;
                    float u = column / (float)across;
                    float acrossRoof = u * 2f - 1f;
                    float lift = Mathf.Pow(Mathf.Abs(acrossRoof), 7f) * r * r * .17f;
                    float tileRib = (.5f + .5f * Mathf.Cos(u * Mathf.PI * 64f)) * .037f;
                    int index = row * (across + 1) + column;
                    vertices[index] = new Vector3(acrossRoof * width * Mathf.Lerp(.387f, .5f, r),
                        peak * (1f - .56f * r - .44f * r * r) + lift + tileRib,
                        side * depth * .5f * r);
                    uv[index] = new Vector2(u * width * 2.1f, r * depth * 1.6f);
                    if (row == slope || column == across)
                        continue;

                    int next = index + across + 1;
                    indices[cursor++] = index;
                    indices[cursor++] = side > 0 ? next : index + 1;
                    indices[cursor++] = side > 0 ? index + 1 : next;
                    indices[cursor++] = next + 1;
                    indices[cursor++] = side > 0 ? index + 1 : next;
                    indices[cursor++] = side > 0 ? next : index + 1;
                }
                Model(roof, "重叠的瓦面", MeshOf("弧坡瓦面", vertices, indices, uv), tile);
                var underside = new[]
                {
                    new Vector3(-width * .387f, peak - .15f, 0f), new Vector3(width * .387f, peak - .15f, 0f),
                    new Vector3(-width * .5f, .002f, side * depth * .498f),
                    new Vector3(width * .5f, .002f, side * depth * .498f)
                };
                var undersideWinding = side > 0 ? new[] { 0, 1, 2, 2, 1, 3 } : new[] { 0, 2, 1, 2, 3, 1 };
                Model(roof, "瓦面下的暗木承板", MeshOf("檐下承板", underside, undersideWinding,
                    new[] { Vector2.zero, Vector2.right * 4f, Vector2.up * 2f, new Vector2(4f, 2f) }), timberDark);
                Beam(roof, "封下檐的长枋", new Vector3(-width * .49f, -.05f, side * depth * .482f),
                    new Vector3(width * .49f, -.05f, side * depth * .482f), new Vector2(.14f, .20f), timberDark);
                for (int edge = -1; edge <= 1; edge += 2)
                    Beam(roof, "斜脊护脊", new Vector3(edge * width * .379f, peak + .065f, 0f),
                        new Vector3(edge * width * .497f, .166f, side * depth * .498f),
                        new Vector2(.088f, .13f), tile);
            }
            Beam(roof, "屋脊顶压瓦", new Vector3(-width * .415f, peak + .074f, 0f),
                new Vector3(width * .415f, peak + .074f, 0f), new Vector2(.142f, .206f), tile);
        }

        private void DressFieldEdges()
        {
            AddVisualPalisade(-20.6f, 16.8f, -25f, .7f, -34f, fieldTerrain: true);
            AddVisualPalisade(22.2f, 34.1f, 52f, .83f, 48f, fieldTerrain: true);
            AddVisualPalisade(-26.7f, 48.7f, 17f, .91f, 28f, fieldTerrain: true);
            AddVisualPalisade(29.1f, 60.9f, 134f, .82f, -32f, fieldTerrain: true);
            AddVisualPalisade(-31.6f, 68.1f, 46f, .88f, 16f, fieldTerrain: true);
            AddVisualPalisade(31.3f, 79.4f, -16f, .89f, 29f, fieldTerrain: true);
            DressDroppedCargo(-4.22f, -1.7f, -39f, 1f, fieldTerrain: true);
            DressDroppedCargo(21.7f, 14.4f, 32f, .85f, fieldTerrain: true);
            DressDroppedCargo(15.9f, 60.9f, 67f, .82f, fieldTerrain: true);
        }

        private void AddVisualPalisade(float x, float z, float bearing, float size, float collapse, bool fieldTerrain)
        {
            float y = fieldTerrain ? Elevation(x, z) : 0f;
            var section = KitPiece(battlefield, "HSK_Palisade_8m", "局部断落的外障",
                new Vector3(x, y - .13f, z), bearing, new Vector3(size, .66f * size, .9f * size));
            if (section == null)
                return;
            section.localRotation = Quaternion.Euler(collapse, bearing, collapse * -.15f);
            TintKit(section, "#c0b4a1");
            foreach (var collider in section.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        private void DressDroppedCargo(float x, float z, float bearing, float size, bool fieldTerrain)
        {
            float y = fieldTerrain ? Elevation(x, z) : 0f;
            var pile = Group(battlefield, "未及收拾的辎料", new Vector3(x, y, z));
            pile.localRotation = Quaternion.Euler(0f, bearing, 0f);
            pile.localScale = Vector3.one * size;

            var cloth = Cloth("#746653");
            var binding = Cloth("#4c453c");
            for (int pack = 0; pack < 3; pack++)
            {
                var at = new Vector3(-.68f + pack * .48f, .19f + (pack % 2) * .06f, -.22f + pack * .14f);
                var sack = Oval(pile, "粗布裹的卷束", at, new Vector3(.62f, .43f, .36f), pack % 2 == 0 ? cloth : binding);
                sack.localRotation = Quaternion.Euler(6f, 19f + pack * 71f, -8f);
                Ring(pile, "束带贴着包裹", at + Vector3.up * .02f, .204f, .017f, rope, true, .83f);
            }
            FracturedTimber(pile, new Vector3(-1.02f, .045f, -.58f), new Vector3(.81f, .21f, -.58f),
                .13f, .25f, timberDark);
            LooseWheel(pile, new Vector3(.88f, .36f, .4f), .43f, new Vector3(61f, -12f, 35f));
        }

        private void CampaignOutskirts()
        {
            AddVisualPalisade(-18.5f, 18.2f, 22f, .83f, 38f, fieldTerrain: false);
            AddVisualPalisade(19.1f, 27.2f, 127f, .76f, -38f, fieldTerrain: false);
            AddVisualPalisade(-20.7f, 41.1f, -27f, .88f, 26f, fieldTerrain: false);
            AddVisualPalisade(18.5f, 54.5f, -8f, .91f, 29f, fieldTerrain: false);
            AddVisualPalisade(-17.7f, 66.9f, 38f, .81f, 37f, fieldTerrain: false);
            FallenTent(-21.7f, 31.3f, -32f);
            DressDroppedCargo(-17.6f, 21f, 77f, .94f, fieldTerrain: false);
            DressDroppedCargo(12.4f, 60.1f, -125f, 1.05f, fieldTerrain: false);
            ImpactField(-19.5f, 14.3f, 4f, 8f, 27, .43f);
            ImpactField(17.4f, 28.1f, 3f, 10f, 32, .54f);
            ImpactField(-18.7f, 69.3f, 6f, 9f, 36, .65f);
            BurningRemnant(-15.3f, 35.5f, 1.20f, 14.65f);
            BurningRemnant(17.4f, 53f, 1.11f, 23.80f);
            AddAir(new Vector3(-13f, .1f, 38.1f), 13.1f, 1.8f, .28f, 12.2f, false);
            AddAir(new Vector3(15.1f, .1f, 57.3f), 15.9f, 1.82f, .31f, 10.64f, false);
        }

        internal void CampaignWheelApproach(bool continuous)
        {
            DressDroppedCargo(-2.98f, -1.65f, -27f, .76f, fieldTerrain: false);
            DressDroppedCargo(3.52f, -2.26f, 71f, .86f, fieldTerrain: false);
            AddVisualPalisade(-6.43f, 4.1f, 19f, .65f, 28f, fieldTerrain: false);
            AddVisualPalisade(8.44f, 6.5f, -28f, .88f, 38f, fieldTerrain: false);
            if (continuous)
                return;
            BurningRemnant(10.3f, 12.46f, .97f, 9.45f);
            BurningRemnant(-11.5f, 17.93f, 1.13f, 3.31f);
            CampaignTrack(new Vector3(-.15f, 0, -8.7f), new Vector3(.08f, 0, .86f), 2.53f, ColorOf("#55514a"), .018f);
            CampaignTrack(new Vector3(.08f, 0, .86f), new Vector3(.42f, 0, 7.6f), 2.41f, ColorOf("#675f51"), .019f);
            AddWetRuts(-.67f, -4.7f);
            AddWetRuts(.89f, -2.9f);
        }

        private void AddWetRuts(float x, float z)
        {
            var shader = Shader.Find("Wancheng/MudWater");
            if (shader == null)
                return;
            mudWater ??= new Material(shader) { name = "车轮旁残存的泥水" };
            var vertices = new Vector3[16];
            var uv = new Vector2[vertices.Length];
            var indices = new int[42];
            int cursor = 0;
            for (int row = 0; row < 8; row++)
            {
                float t = row / 7f;
                float half = .28f * Mathf.Lerp(.4f, 1f, Mathf.Sin(t * Mathf.PI));
                float drift = x + .11f * Mathf.Sin(t * 5.6f);
                vertices[row * 2] = new Vector3(drift - half, .027f, z + t * 2.62f);
                vertices[row * 2 + 1] = new Vector3(drift + half, .027f, z + t * 2.62f);
                uv[row * 2] = new Vector2(.14f, t);
                uv[row * 2 + 1] = new Vector2(.86f, t);
                if (row == 7)
                    continue;
                indices[cursor++] = row * 2;
                indices[cursor++] = row * 2 + 2;
                indices[cursor++] = row * 2 + 1;
                indices[cursor++] = row * 2 + 1;
                indices[cursor++] = row * 2 + 2;
                indices[cursor++] = row * 2 + 3;
            }
            Model(battlefield, "轮痕里的窄水坑", MeshOf("顺轮痕积下的水面", vertices, indices, uv), mudWater)
                .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        internal void CampaignTrack(Vector3 from, Vector3 to, float width, Color tint, float height,
            System.Func<Vector3, float> groundHeight = null)
        {
            var shader = Shader.Find("Wancheng/CampaignTrack");
            if (shader == null)
                return;
            if (campaignTrack == null)
                campaignTrack = new Material(shader) { name = "车辙 · 泥地的渐变边", mainTexture = soilGrain };
            const int columns = 11;
            float length = Vector3.Distance(from, to);
            int rows = Mathf.Max(4, Mathf.CeilToInt(length / .9f) + 1);
            var right = Vector3.Cross(Vector3.up, (to - from).normalized);
            var vertices = new Vector3[rows * columns];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(rows - 1) * (columns - 1) * 6];
            int slot = 0;
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                float time = row / (rows - 1f);
                float across = col / (columns - 1f) * 2f - 1f;
                float edge = Mathf.Pow(1f - Mathf.Abs(across), .46f);
                float edgeDrift = width * .10f * Mathf.Sin((1f + from.x) * 6.2f + time * 11.1f);
                float side = across * (width * .67f + edgeDrift);
                var point = Vector3.Lerp(from, to, time) + right * side + Vector3.up * height;
                if (groundHeight != null)
                    point.y = groundHeight(point) + height;
                float grain = Mathf.PerlinNoise(point.x * 1.24f + 145f, point.z * 1.7f + 23.2f);
                float ruts = width > 1.3f ? Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(across) - .41f) * 7f) : 0f;
                var wet = Color.Lerp(tint, ColorOf("#383331"), ruts * (.26f + .21f * grain));
                wet *= .83f + grain * .27f;
                wet.a = edge * (.32f + grain * .38f + ruts * .21f) * Mathf.SmoothStep(.22f, 1f, Mathf.Min(time, 1f - time) * 9f);
                int index = row * columns + col;
                vertices[index] = point;
                colors[index] = wet;
                uv[index] = new Vector2(point.x * .48f, point.z * .47f);
                if (row == rows - 1 || col == columns - 1)
                    continue;
                indices[slot++] = index;
                indices[slot++] = index + columns;
                indices[slot++] = index + 1;
                indices[slot++] = index + 1;
                indices[slot++] = index + columns;
                indices[slot++] = index + columns + 1;
            }
            var mesh = MeshOf("随泥地散开的轮印", vertices, indices, uv);
            mesh.colors = colors;
            Model(battlefield, "压实的车轨与松散的泥边", mesh, campaignTrack)
                .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        internal void CampaignBank(Transform core)
        {
            var renderer = core.GetComponent<Renderer>();
            var tint = renderer.sharedMaterial;
            renderer.enabled = false;
            var dimensions = core.localScale;
            int rows = Mathf.Clamp(Mathf.CeilToInt(dimensions.z * 2f), 6, 40);
            const int columns = 10;
            var vertices = new Vector3[rows * columns];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(rows - 1) * (columns - 1) * 6];
            int slot = 0;
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                float u = col / (columns - 1f);
                float v = row / (rows - 1f);
                float x = u - .5f;
                float z = v - .5f;
                float height = Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(x) * 2f) * 2.2f) *
                    Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(z) * 2f) * Mathf.Max(2.2f, dimensions.z * .85f));
                float stoneGrain = Mathf.PerlinNoise(48.8f + u * dimensions.x * 1.72f, core.position.z + v * dimensions.z * 1.19f);
                float crest = Mathf.Pow(height, .67f) * (.79f + stoneGrain * .26f);
                float ripple = (stoneGrain - .5f) * .14f;
                int index = row * columns + col;
                vertices[index] = new Vector3(x * (1.12f + ripple), -.51f + crest, z * (1.05f + ripple));
                uv[index] = new Vector2(u * dimensions.x * .57f, v * dimensions.z * .64f);
                if (row == rows - 1 || col == columns - 1)
                    continue;
                indices[slot++] = index;
                indices[slot++] = index + columns;
                indices[slot++] = index + 1;
                indices[slot++] = index + 1;
                indices[slot++] = index + columns;
                indices[slot++] = index + columns + 1;
            }
            var material = dimensions.y < .67f ? DressedStone : Surface("#6b5e50", soilGrain, .11f);
            Model(core, "远近错落的塌土表面", MeshOf(core.name + " · 断面", vertices, indices, uv), material ?? tint);
        }

        internal void CampaignTimberStack(Transform core)
        {
            core.GetComponent<Renderer>().enabled = false;
            var size = core.localScale;
            var joint = Group(core, "带劈裂断面的散木", Vector3.zero);
            joint.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            bool lengthAlongX = size.x >= size.z;
            float span = lengthAlongX ? size.x : size.z;
            float width = lengthAlongX ? size.z : size.x;
            var logs = Group(joint, "木料的纵向", Vector3.zero);
            logs.localRotation = Quaternion.Euler(0f, lengthAlongX ? 0f : 90f, 0f);
            if (span >= 2.65f && width <= .8f)
            {
                FracturedTimber(logs, new Vector3(-.48f * span, -.08f, -.021f),
                    new Vector3(.50f * span, .085f, .022f), width * .98f, size.y * 1.08f, timberDark);
                return;
            }
            for (int layer = 0; layer < 4; layer++)
            {
                float y = size.y * Mathf.Lerp(-.36f, .33f, layer / 3f);
                float offset = (layer % 2 == 0 ? -1f : 1f) * width * .24f;
                var start = new Vector3(-span * (.48f - layer * .03f), y - .07f, offset);
                var end = new Vector3(span * (.48f - ((layer + 1) % 3) * .035f), y + .06f, offset * .39f);
                FracturedTimber(logs, start, end, width * .41f, size.y * .32f, layer % 3 == 0 ? timberDark : timber);
            }
        }
    }
}
