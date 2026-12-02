using UnityEngine;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private void Walls(bool campaign = false)
        {
            var wall = Group(battlefield, "皖城 · 守御城垣", new Vector3(GateCenterX, -.3f, WallFrontZ));
            var wallEarth = CurtainEarth;
            for (int side = -1; side <= 1; side += 2)
            {
                int bayCount = side < 0 ? 10 : 14;
                for (int bay = 0; bay < bayCount; bay++)
                {
                    var at = new Vector3(side * (9.12f + bay * 8f), 0f, 0f);
                    Transform intactSection = KitPiece(wall, "HSK_Wall_Straight_8m", "完整城垣", at, 0f, new Vector3(1f, .43f, .32f));
                    if (intactSection == null)
                        Box(wall, "夯土基墙", at + Vector3.up * 3.35f, new Vector3(8f, 6.70f, 2.8f), wallEarth, true);
                    else if (Mathf.Abs(at.x) < 60f)
                        StoneWallFooting(wall, at, bay * side);
                }
            }

            ClosedCityGate(wall, wallEarth);
            TimberTower(wall, new Vector3(-40.2f, 5.75f, .13f), 1.05f, false);
            TimberTower(wall, new Vector3(0f, 6.09f, -.63f), 1.37f, true);
            TimberTower(wall, new Vector3(39.8f, 5.75f, .16f), 1.01f, false);
            TimberTower(wall, new Vector3(77.8f, 5.75f, .28f), .87f, false);
            Group(wall, "城墙前各自推进的远处队伍", Vector3.zero).gameObject.AddComponent<ChapterDistantRanks>();
            PlaceEngagements(campaign);
            Ridge(battlefield, "雾后的连绵山脊", new Vector3(0, -3f, 151f), 318f);
            Ridge(battlefield, "东面的荒丘剪影", new Vector3(122f, -4.2f, 102f), 182f, 62f, .84f, 40f);
            Ridge(battlefield, "西面的丘陵剪影", new Vector3(-119f, -4.8f, 106f), 174f, -60f, .79f, 104f);
            FenceBoundary("皖城城墙边界", new Vector3(0f, 2.7f, WallFrontZ), new Vector3(192f, 8f, 1f));
        }

        private void PlaceEngagements(bool campaign)
        {
            var backdrop = Group(battlefield, "城外 · 可见的双方交锋", Vector3.zero)
                .gameObject.AddComponent<ChapterBattlefieldEngagements>();
            if (campaign)
            {
                backdrop.Configure(new[]
                {
                    new ChapterBattlefieldEngagements.Station(new Vector3(-14.9f, .02f, 26.3f), 92f),
                    new ChapterBattlefieldEngagements.Station(new Vector3(13.5f, .02f, 43.1f), -68f),
                    new ChapterBattlefieldEngagements.Station(new Vector3(7.65f, .02f, 76f), 104f),
                });
                return;
            }

            backdrop.Configure(new[]
            {
                new ChapterBattlefieldEngagements.Station(GroundPoint(-16.9f, 14.65f, .05f), 97f),
                new ChapterBattlefieldEngagements.Station(GroundPoint(7.4f, 71.7f, .05f), 86f),
                new ChapterBattlefieldEngagements.Station(GroundPoint(26.8f, 65.4f, .05f), -63f),
            });
        }

        private void ClosedCityGate(Transform wall, Material wallEarth)
        {
            var gate = Group(wall, "皖城 · 合拢的双扇城门", new Vector3(0f, 0f, -2.71f));
            var blocker = gate.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, 2.84f, .52f);
            blocker.size = new Vector3(10.48f, 5.84f, 2.0f);
            Box(gate, "封合门洞的背板", new Vector3(0f, 2.73f, .48f), new Vector3(10.5f, 5.66f, 1.71f), timberDark);
            Box(gate, "门楼夯土横梁", new Vector3(0f, 6.17f, .86f), new Vector3(10.58f, 1.28f, 3.32f), wallEarth);
            Box(gate, "门楼地台", new Vector3(0f, 6.86f, .47f), new Vector3(10.58f, .20f, 3.69f), timberDark);

            var seasonedOak = Surface("#68503d", woodGrain, .12f);
            var agedIron = Surface("#51483b", paperGrain, .24f, .18f);
            for (int side = -1; side <= 1; side += 2)
            {
                var leaf = Group(gate, side < 0 ? "西扇 · 已闭合" : "东扇 · 已闭合", Vector3.zero);
                for (int plank = 0; plank < 7; plank++)
                {
                    float x = side * (.405f + plank * .676f);
                    Box(leaf, "深色门板", new Vector3(x, 2.75f, -.393f), new Vector3(.658f, 5.37f, .18f),
                        plank % 3 == 0 ? seasonedOak : timberDark);
                }
                float centerX = side * 2.63f;
                Box(leaf, "下沿护木", new Vector3(centerX, .62f, -.49f), new Vector3(4.89f, .32f, .164f), seasonedOak);
                Box(leaf, "门板中横档", new Vector3(centerX, 2.3f, -.49f), new Vector3(4.92f, .31f, .176f), agedIron);
                Box(leaf, "门板上横档", new Vector3(centerX, 4.56f, -.49f), new Vector3(4.90f, .27f, .176f), agedIron);
                Box(leaf, "门框", new Vector3(side * 5.04f, 2.76f, -.51f), new Vector3(.29f, 5.62f, .29f), timberDark);
                var knocker = Group(leaf, "门环", new Vector3(side * .56f, 2.06f, -.57f));
                knocker.localRotation = Quaternion.Euler(0f, 90f, 0f);
                Ring(knocker, "铁环", Vector3.zero, .201f, .032f, agedIron, true);
                for (int stud = 0; stud < 6; stud++)
                {
                    float x = side * (.66f + stud * .76f);
                    Box(leaf, "横档铆钉", new Vector3(x, 2.31f, -.592f), new Vector3(.11f, .104f, .065f), seasonedOak);
                    Box(leaf, "横档铆钉", new Vector3(x, 4.56f, -.592f), new Vector3(.11f, .104f, .065f), seasonedOak);
                }
            }

            Beam(gate, "完整门楣", new Vector3(-5.28f, 5.59f, -.49f), new Vector3(5.28f, 5.59f, -.49f),
                 new Vector2(.36f, .41f), timberDark);
            HeavyGateJambs(gate);
        }

        private static Transform KitPiece(Transform parent, string asset, string caption, Vector3 at, float yaw, Vector3 scale)
        {
            var source = Resources.Load<GameObject>("WanchengKit/" + asset);
            if (source == null)
                return null;
            var placed = Object.Instantiate(source, parent, false);
            placed.name = asset + " · " + caption;
            placed.transform.localPosition = at;
            placed.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            placed.transform.localScale = scale;
            return placed.transform;
        }

        private void Roof(Transform parent, Vector3 offset, float wide, float deep, float peak, Material surface)
        {
            var roof = Group(parent, "垂脊与檐", offset);
            Vector3[] verts =
            {
                new Vector3(-wide/2, 0,-deep/2), new Vector3(wide/2, 0,-deep/2),
                new Vector3(-wide/2, 0,deep/2), new Vector3(wide/2, 0,deep/2),
                new Vector3(-wide*0.38f, peak, 0), new Vector3(wide*0.38f, peak, 0)
            };
            int[] indices = { 0,4,1, 4,5,1, 3,5,2, 5,4,2, 2,4,0, 1,5,3, 0,1,2, 1,3,2 };
            var uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one, new Vector2(0.12f, 0.5f), new Vector2(.88f, .5f) };
            Model(roof, "四坡瓦顶", MeshOf("四坡瓦顶", verts, indices, uv), surface);
            Beam(roof, "顶脊", verts[4], verts[5], new Vector2(0.15f, 0.17f), timberDark);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int rafters = -8; rafters <= 8; rafters++)
                {
                    float x = wide / 19f * rafters;
                    Beam(roof, "细瓦垄", new Vector3(x * 1.17f, -0.025f, side * (deep * 0.52f)),
                         new Vector3(x * 0.88f, peak + 0.02f, 0), new Vector2(0.037f, 0.045f), surface);
                }
                Beam(roof, "前檐", new Vector3(-wide/2, -0.04f, side * deep/2), new Vector3(wide/2, -0.04f, side * deep/2),
                     new Vector2(0.09f, 0.11f), timberDark);
            }
        }

        private void Ridge(Transform parent, string title, Vector3 at, float width, float bearing = 0f, float scale = 1f, float seed = 0f)
        {
            const int steps = 91;
            var from = new Vector3[steps*2];
            var triangles = new int[(steps-1)*6];
            for (int i = 0; i < steps; i++)
            {
                float step = i / (steps - 1f);
                float x = width * (step - .5f);
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(step, 1f - step) * 7f);
                float height = 6.5f + 14.5f * Mathf.PerlinNoise((x + 73f) * .039f, 31.87f + seed)
                    + 4.5f * Mathf.PerlinNoise((x + 76f) * .12f, 12.76f + seed);
                from[i*2] = new Vector3(x, height * scale * fade, Mathf.Sin(i * 1.4f));
                from[i*2+1] = new Vector3(x, 0, 0);
                if (i == steps - 1)
                    continue;
                int j = i*6;
                triangles[j] = i*2;
                triangles[j+1] = i*2+2;
                triangles[j+2] = i*2+1;
                triangles[j+3] = i*2+1;
                triangles[j+4] = i*2+2;
                triangles[j+5] = i*2+3;
            }
            var ridge = Model(parent, title, MeshOf(title, from, triangles), Surface("#88908b", null, 0f));
            ridge.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, bearing, 0f));
            ridge.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Foreground()
        {
            ImpactField(-3.8f, -4f, 3.0f, 2.3f, 13, .25f);
            ImpactField(6.6f, 3.8f, 4.5f, 2.0f, 24, .46f);
            ImpactField(-17f, 18.9f, 4.2f, 4.3f, 25, .46f);
            ImpactField(13.2f, 22.1f, 5.7f, 4.1f, 37, .57f);
            ImpactField(-5.4f, 24.2f, 3.6f, 3.5f, 21, .41f);
            ImpactField(10.6f, 35.2f, 5.5f, 5.3f, 34, .62f);
            ImpactField(-15.1f, 43.4f, 5.7f, 4.3f, 26, .47f);
            ImpactField(4.0f, 59.5f, 10.5f, 5.4f, 42, .57f);

            CentralWreck(1.65f, 9.69f);
            FallenPalisade("翻车旁扑倒的木栅", -2.2f, 10.32f, -8f, -24f, -12f, new Vector3(.45f, .85f, .80f));
            FallenPalisade("西侧坡肩的伏倒木栅", -18.4f, 18.3f, 45f, -68f, 7f, new Vector3(.65f, .71f, .75f));
            FallenPalisade("低洼外侧的残栅", 25.1f, 24.5f, -30f, 66f, -15f, new Vector3(.43f, .77f, .63f));
            FallenPalisade("泥沟左岸的断栅", 14.4f, 34.5f, 75f, -15f, -13f, new Vector3(.82f, .93f, .64f));
            FallenPalisade("接应点前的木障", 10.4f, 60.1f, 18f, -52f, -5f, new Vector3(.59f, .81f, .75f));
            FallenTent(-20.9f, 25.8f, 24f);

            OverturnedStores(-4.22f, -1.85f, -33f, 4);
            OverturnedStores(6.4f, 8.3f, 42f, 5);
            OverturnedStores(23.2f, 19.5f, -17f, 6);
            OverturnedStores(-14.5f, 32.2f, 14f, 4);
            OverturnedStores(16.5f, 35.4f, 51f, 6);
            OverturnedStores(18.6f, 58.8f, 69f, 5);

            LooseWreckage(-2.1f, -6f, .8f);
            LooseWreckage(4.3f, -3.2f, 1.0f);
            LooseWreckage(-3.6f, 5.0f, 1.06f);
            LooseWreckage(10.3f, 13.1f, 1.14f);
            LooseWreckage(-14.1f, 22.1f, 1.23f);
            LooseWreckage(9.4f, 39.9f, .89f);
            LooseWreckage(17.5f, 48.1f, 1.22f);
            BrokenBankSupports();

            BurningRemnant(-6.57f, .7f, 1.10f, 13.5f);
            BurningRemnant(3.65f, 10.02f, 1.28f, 3.8f);
            BurningRemnant(10.4f, 24.3f, 1.22f, 5.1f);
            BurningRemnant(-21.5f, 36.6f, 1.37f, 7.4f);
            BurningRemnant(14.75f, 38.2f, 1.43f, 10.1f);
            BurningRemnant(-7.3f, 58.0f, 1.57f, 19.4f);
            BurningRemnant(23.4f, 74.6f, 1.16f, 22.2f);

            AddAir(GroundPoint(-2.3f, 13.8f, .1f), 18.2f, 1.8f, .27f, 6.28f, false);
            AddAir(GroundPoint(17.1f, 33.2f, .12f), 13.8f, 2.45f, .56f, 10.25f, false);
            AddAir(GroundPoint(-13.2f, 51.3f, .50f), 25.8f, 2.4f, .30f, 23.50f, false);
            AddAir(GroundPoint(6.95f, 53.7f, .10f), 10.8f, 2.2f, .28f, 17.4f, false);
            AddAir(GroundPoint(-.85f, 76.3f, .30f), 48.8f, 3.4f, .45f, 22.51f, false);
            DressFieldEdges();
        }

        private void BrokenBankSupports()
        {
            var supports = Group(battlefield, "断路内侧 · 坍塌的挡土木", Vector3.zero);
            var cut = Surface("#776553", woodGrain, .20f);
            for (int segment = 0; segment < 15; segment++)
            {
                float z = 47.3f + segment * .9f;
                float x = 5.57f + Mathf.Sin(segment * 1.13f) * .34f;
                var footing = GroundPoint(x, z, -.12f);
                float height = 1.05f + Mathf.Sin(segment * .8f) * .25f;
                var tip = footing + new Vector3(-.19f, height, .13f);
                Beam(supports, "断裂的挡土木桩", footing, tip, new Vector2(.22f, .26f),
                    segment % 3 == 0 ? cut : timberDark, true);
                if (segment % 4 == 2)
                    Beam(supports, "压入泥土的横料", footing + Vector3.up * .14f,
                        GroundPoint(x - .53f, z + 1.22f, .34f), new Vector2(.18f, .25f), timber);
            }

            Beam(supports, "横在土肩脚下的折轴",
                GroundPoint(6.9f, 45.9f, .24f), GroundPoint(9.4f, 46.3f, .35f),
                new Vector2(.27f, .31f), timber, true);
            Ring(supports, "回接缺口旁的折轮", GroundPoint(1.75f, 42.55f, .45f), .54f, .065f, timberDark, true);
        }

        private Transform BuildDrum(float x, float z)
        {
            var stand = Group(battlefield, "友军 · 路口传讯鼓", GroundPoint(x, z));
            stand.localRotation = Quaternion.Euler(0f, 18f, 0f);
            var shell = Surface("#674338", woodGrain, .19f);
            var rawhide = Surface("#9b8668", clothGrain, .22f);
            for (int side = -1; side <= 1; side += 2)
            {
                float depth = side * .35f;
                Beam(stand, "鼓架斜脚", new Vector3(-.49f, .02f, depth), new Vector3(.39f, .75f, depth), new Vector2(.073f, .081f), timberDark);
                Beam(stand, "鼓架斜脚", new Vector3(.49f, .02f, depth), new Vector3(-.39f, .75f, depth), new Vector2(.073f, .081f), timberDark);
            }
            var barrel = Group(stand, "蒙皮短鼓", new Vector3(0f, .83f, 0f));
            barrel.localRotation = Quaternion.Euler(78f, 0f, 0f);
            Lathe(barrel, "鼓身木片", Vector3.zero, new[] { -.28f, -.22f, 0f, .21f, .28f },
                new[] { new Vector2(.32f, .32f), new Vector2(.37f, .37f), new Vector2(.41f, .41f),
                    new Vector2(.37f, .37f), new Vector2(.32f, .32f) }, shell, 0f, 20);
            for (int side = -1; side <= 1; side += 2)
            {
                var head = new Vector3(0f, side * .283f, 0f);
                Oval(barrel, "旧皮鼓面", head, new Vector3(.646f, .034f, .646f), rawhide);
                Ring(barrel, "箍住鼓面的一圈绳", head, .314f, .023f, rope, false);
                for (int tack = 0; tack < 14; tack++)
                {
                    float angle = tack * Mathf.PI * 2f / 14f;
                    var rim = new Vector3(Mathf.Cos(angle) * .321f, side * .253f, Mathf.Sin(angle) * .321f);
                    Oval(barrel, "鼓钉", rim, Vector3.one * .026f, iron);
                }
            }
            return barrel;
        }

        private Transform AssembleCart(Transform parent, Vector3 at)
        {
            var cart = Group(parent, "卡住的器材车", at);
            cart.localRotation = Quaternion.Euler(0f, -18f, 2.7f);
            for (int plank = -2; plank <= 2; plank++)
                Box(cart, "车底板", new Vector3(plank*.22f, .63f, 0.20f), new Vector3(.209f,.10f,1.65f), plank % 2 == 0 ? timber : timberDark);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.74f;
                float wheelHeight = 0.47f;
                Ring(cart, "木车轮", new Vector3(x,wheelHeight,.28f), .43f, .047f, timberDark, true);
                Ring(cart, "车轮外缘", new Vector3(x-0.07f,wheelHeight,.28f), .431f, .017f, iron, true);
                for (int spoke = 0; spoke < 8; spoke++)
                {
                    float a = Mathf.PI * 2f * spoke/8f;
                    var rimPoint = new Vector3(x,wheelHeight + Mathf.Cos(a)*.414f, .28f + Mathf.Sin(a)*.414f);
                    Beam(cart, "木辐", new Vector3(x,wheelHeight,.28f), rimPoint, new Vector2(.073f,.048f), timber);
                }
                Rod(cart, "轴毂", new Vector3(x-.13f,wheelHeight,.28f), new Vector3(x+.13f,wheelHeight,.28f), .20f, timberDark);
                Box(cart, "载物侧板", new Vector3(side*.55f,.83f,.2f), new Vector3(.09f,.28f,1.66f), timber);
                Beam(cart, "把手", new Vector3(side*.50f,.62f,.59f), new Vector3(side*.52f,.92f,-1.57f), new Vector2(.107f,.09f), timberDark);
                for (int strap = -1; strap <= 1; strap++)
                {
                    float z = .22f + strap * .68f;
                    Beam(cart, "托住侧板的短木带", new Vector3(side * .59f, .60f, z),
                        new Vector3(side * .60f, .95f, z + .04f), new Vector2(.061f, .105f), timberDark);
                    Box(cart, "木带上的锻钉", new Vector3(side * .632f, .77f, z + .03f), new Vector3(.025f, .05f, .05f), iron);
                }
            }
            Lathe(cart, "布裹器材", new Vector3(-.04f,.83f,.18f),
                  new[] { -.0f,.04f,.23f,.30f }, new[] { new Vector2(.50f,.91f),new Vector2(.53f,.98f),new Vector2(.50f,.95f),new Vector2(.10f,.52f) },
                  Cloth("#82776b"), .07f);
            for (int i = 0; i < 2; i++)
            {
                float z = -.38f + i*.89f;
                Rod(cart, "器材束绳", new Vector3(-.54f,.94f,z), new Vector3(-.12f,1.127f,z), .037f, rope);
                Rod(cart, "器材束绳", new Vector3(-.12f,1.127f,z), new Vector3(.55f,.94f,z), .037f, rope);
            }
            return cart;
        }

        private void SimpleFire(Transform parent, Vector3 spot, float intensity, bool castLight)
        {
            var flame = Group(parent, "微火", spot);
            var shader = Shader.Find("Unlit/Color");
            var material = new Material(shader == null ? Shader.Find("Standard") : shader);
            material.color = new Color(1f,.54f,.23f,1f);
            Oval(flame, "余焰", new Vector3(0,.16f,0), new Vector3(.15f,.36f,.16f)*Mathf.Clamp(intensity,.5f,1.4f), material);
            if (!castLight)
                return;
            var light = flame.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = ColorOf("#ffbb74");
            light.range = 4f;
            light.intensity = intensity;
        }

        private void HomeCourtyard(ChapterStage stage)
        {
            stage.HomeCamera = Group(home, "旧居 · 记忆镜头", new Vector3(.3f, 1.25f, 0.95f));
            stage.HomeLook = Group(home, "竹筐与父亲", new Vector3(.1f, 1.10f, 4.71f));
            var wam = Surface("#a08a6c", paperGrain, 0.15f);
            var darkWam = Surface("#7d6b51", paperGrain, 0.17f);
            Box(home, "夯土地面", new Vector3(0,-0.12f,3.2f), new Vector3(18f,.21f,17), earth, true);
            Box(home, "后壁", new Vector3(0,1.62f,7.3f), new Vector3(8.8f,3.2f,.25f), wam);
            Box(home, "左侧土壁", new Vector3(-4.36f,1.62f,4.2f), new Vector3(.23f,3.2f,6.1f), darkWam);
            Box(home, "门侧小壁", new Vector3(3.94f,1.62f,6.36f), new Vector3(.22f,3.2f,1.7f), wam);
            for (int i = -3; i <= 3; i++)
                Beam(home, "旧居木梁", new Vector3(i*1.15f,.1f,7.08f), new Vector3(i*1.15f,3.36f,7.08f), new Vector2(.16f,.14f), timberDark);
            Box(home, "门洞暗部", new Vector3(-.48f,1.16f,7.132f), new Vector3(1.80f,2.34f,.04f), timberDark);
            Box(home, "门额", new Vector3(-.48f,2.38f,6.99f), new Vector3(2.06f,.16f,.22f), timberDark);
            Roof(home, new Vector3(0,3.27f,5.92f), 9.9f, 3.9f, 1.04f, Surface("#685643", woodGrain));

            for (int x = 0; x < 22; x++)
            {
                float z = 4.46f + x*.26f;
                Rod(home, "室外竹篱", new Vector3(4.17f,0f,z), new Vector3(4.19f,Between(1.4f,1.85f),z), .10f, rope);
            }
            Beam(home, "篱笆横档", new Vector3(4.16f, .87f, 4.12f), new Vector3(4.16f, .88f, 10.2f),
                 new Vector2(.13f,.13f), timber);
            Box(home, "竹筐案", new Vector3(-.26f,.74f,3.36f), new Vector3(1.51f,.145f,.72f), timberDark);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Beam(home,"案脚",new Vector3(-.26f+x*.59f,.04f,3.36f+z*.28f),new Vector3(-.26f+x*.59f,.74f,3.36f+z*.28f),
                     new Vector2(.11f,.11f),timberDark);

            Basket(home, new Vector3(-.2f,.82f,3.37f), 0.39f, .32f);
            Basket(home, new Vector3(-1.46f,0.01f,4.8f), .30f, .34f);
            Basket(home, new Vector3(1.45f,0.01f,6.38f), .24f, .37f);
            var parent = Person(home, "父亲", new Vector3(-.64f,0,3.89f), -28f, Cloth("#716050"), 1.03f, 4, false);
            parent.GetComponent<ChapterFigureMotion>().SetWorking();
            Person(home, "母亲", new Vector3(.61f,0,6.69f), 15f, Cloth("#6a7161"), .92f, 5, false);
            var sister = Person(home, "妹妹", new Vector3(1.26f,0,4.68f), 27f, Cloth("#87634f"), .71f, 6, false);
            sister.GetComponent<ChapterFigureMotion>().SetGreeting();

            Box(home, "矮凳", new Vector3(1.9f,.30f,4.59f), new Vector3(.86f,.12f,.52f), timber);
            for (int side = -1; side <= 1; side += 2)
                Box(home, "凳脚", new Vector3(1.9f+side*.31f,.14f,4.59f), new Vector3(.11f,.27f,.42f), timberDark);

            var lamp = Group(home, "堂屋余光", new Vector3(-1.9f,.48f,6.35f));
            Lathe(lamp, "粗陶灯台", Vector3.zero, new[] {0f,.06f,.12f,.20f},
                  new[] { new Vector2(.25f,.25f), new Vector2(.23f,.23f), new Vector2(.13f,.13f), new Vector2(.14f,.14f) }, earth);
            SimpleFire(lamp, new Vector3(0,.21f,0), .83f, true);
            Point(home, "庭院暖光", new Vector3(-2.9f,3.45f,3.9f), "#ffe2b0", 1.45f, 10.5f);
            Point(home, "室内漫反射", new Vector3(1.6f,2.85f,4.9f), "#ffd398", .69f, 8.4f);
            Hand(home, new Vector3(.045f,1.13f,3.06f), new Vector3(.65f,.49f,2.10f), Cloth("#544b43"), Surface("#aa8063", paperGrain));
        }

        private void Basket(Transform parent, Vector3 at, float radius, float height)
        {
            var craft = Group(parent, "竹编筐", at);
            var bamboo = Surface("#a2865c", woodGrain, 0.2f);
            var shade = Surface("#877052", woodGrain, 0.15f);
            Lathe(craft, "编织筐壁", Vector3.zero, new[] {0f,height*.22f,height*.81f,height*.98f},
                  new[] {new Vector2(radius*.72f,radius*.66f),new Vector2(radius*.75f,radius*.69f),new Vector2(radius*.97f,radius*.91f),new Vector2(radius,radius*.92f)},
                  shade, .029f);
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                Ring(craft, "环编竹篾", Vector3.up * height * t, radius * Mathf.Lerp(.66f,.94f,t), i == 10 ? .019f : .011f,
                     i % 3 == 0 ? shade : bamboo, false, 1.083f);
            }
            for (int i = 0; i < 17; i++)
            {
                float a = i*Mathf.PI*2f/17f;
                var ring = new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius*.92f);
                Rod(craft,"竖竹条",ring*.74f,new Vector3(ring.x,height,ring.z),.018f,bamboo);
            }
        }

        private static void Point(Transform parent, string name, Vector3 at, string color, float intensity, float radius)
        {
            var fill = Group(parent,name,at).gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = radius;
            fill.color = ColorOf(color);
            fill.intensity = intensity;
            fill.renderMode = LightRenderMode.ForcePixel;
        }
    }
}
