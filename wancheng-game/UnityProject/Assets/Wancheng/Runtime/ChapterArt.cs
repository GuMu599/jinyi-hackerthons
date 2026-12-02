using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Wancheng
{
    public sealed class ChapterStage
    {
        public Transform WorldRoot;
        public Transform WakeCamera, WakeLook, Standing, HomeCamera, HomeLook;
        public Transform WuCheng, ZhaoPing, Corporal, CartSoldier, AnswerAnchor, CompanyFlag;
        public Transform WrongFlagA, WrongFlagB, WrongFlagC, WrongFlagD, PassingSoldier;
        internal Transform RouteFork, UpperRouteLookout, LowerRouteBend, CompanyDrum;
        internal Transform ForkDrum, LowerTrackDrum, RallyTurn, RallyView, ForwardDetachmentApproach;
        public GameObject Cart, PerspectiveHands;
        internal Transform CorporalGatherSpot, ZhaoGatherSpot, CartGatherSpot;

        public void SetReunited(bool reunited)
        {
            Cart.SetActive(reunited);
        }
    }

    public static class ChapterArt
    {
        public static ChapterStage Build()
        {
            var art = new ChapterArtBuilder();
            return art.Build();
        }
    }

    internal sealed partial class ChapterArtBuilder
    {
        internal const float WallFrontZ = 105f;
        internal const float GateCenterX = -17.5f;
        internal const float CompanyFlagPoleHeight = 7.2f;
        internal const float DetachmentFlagPoleHeight = 6.4f;
        private const float CompanyX = 13.75f;
        private const float CompanyZ = 55f;

        private readonly Random random = new Random(2140601);
        private readonly Dictionary<string, Material> surfaces = new Dictionary<string, Material>();
        private Transform battlefield, home;
        private Material timber, timberDark, rope, iron, earth, stone, khaki, reed, reedGold;
        private Material mudWater, smoke;
        private Texture2D clothGrain, woodGrain, soilGrain, paperGrain;

        internal ChapterStage Build()
        {
            var stage = new ChapterStage();
            var root = new GameObject("皖城 · 第一章美术");
            stage.WorldRoot = root.transform;
            battlefield = Group(root.transform, "城下 · 天明的战场", Vector3.zero);
            home = Group(root.transform, "吴县 · 旧居", new Vector3(0, 0, 500));

            Lighting();
            PrepareMaterials();
            ApplyPhotographicSurfaces();
            Terrain();
            Walls();
            Foreground();
            ArmyWeapon("BrokenPoleSpear", "滚落在车辙旁的断矛", battlefield, GroundPoint(-2.85f, -4.1f, .08f), Quaternion.Euler(4f, 28f, 88f));
            ArmyWeapon("BrokenPoleSpear", "摔断的矛杆", battlefield, GroundPoint(17.2f, 56.78f, .08f), Quaternion.Euler(-5f, -59f, 93f));
            HomeCourtyard(stage);

            stage.Standing = Group(battlefield, "陈安 · 站起", GroundPoint(0, -9f, .04f));
            stage.WakeCamera = Group(battlefield, "陈安 · 倒地镜头", GroundPoint(.13f, -9.78f, .34f));
            stage.WakeLook = Group(battlefield, "倒地视线", GroundPoint(-.33f, -4.3f, .70f));
            stage.RouteFork = Group(battlefield, "翻车旁的岔路", GroundPoint(0f, 7f));
            stage.UpperRouteLookout = Group(battlefield, "土埂 · 望旗处", GroundPoint(-11f, 29f));
            stage.LowerRouteBend = Group(battlefield, "低处车辙 · 弯道", GroundPoint(19f, 35f));
            stage.RallyTurn = Group(battlefield, "土垒南侧 · 回接缺口", GroundPoint(3.1f, 43.6f));
            stage.RallyView = Group(battlefield, "土垒东侧 · 再见旗处", GroundPoint(12.2f, 45f));
            stage.ForwardDetachmentApproach = Group(battlefield, "前列 · 竖纹旗下", GroundPoint(-4.7f, 54.8f));
            stage.CompanyDrum = BuildDrum(1.45f, 43.45f);
            stage.ForkDrum = BuildDrum(-4.5f, 8.8f);
            stage.LowerTrackDrum = BuildDrum(16.6f, 33.65f);

            stage.WuCheng = Soldier(battlefield, "吴成", GroundPoint(CompanyX, CompanyZ), -5f, Cloth("#30434e"), 1.04f, 0, true);
            stage.ZhaoPing = Soldier(battlefield, "赵平", GroundPoint(15.17f, 56.22f), 18f, Cloth("#665244"), 0.955f, 1);
            stage.Corporal = Soldier(battlefield, "伍长", GroundPoint(13.10f, 57.42f), -14f, Cloth("#4b5351"), 1.075f, 2);
            stage.CartSoldier = Soldier(battlefield, "推车兵", GroundPoint(16.59f, 57.52f), 19f, Cloth("#585548"), 1.025f, 3);
            stage.AnswerAnchor = Group(stage.WuCheng, "应答提示锚点", new Vector3(0.31f, 1.34f, -0.07f));
            stage.CorporalGatherSpot = Group(battlefield, "伍长 · 汇合位置", GroundPoint(12.85f, 56.45f));
            stage.ZhaoGatherSpot = Group(battlefield, "赵平 · 汇合位置", GroundPoint(15.09f, 55.60f));
            stage.CartGatherSpot = Group(battlefield, "推车兵 · 汇合位置", GroundPoint(16.21f, 56.76f));

            stage.CompanyFlag = Flag(battlefield, "运送队 · 宽横纹", GroundPoint(14.25f, 58.5f), CompanyFlagPoleHeight, 2.72f, 2.06f, "#29434f", 0, 0.13f);
            stage.WrongFlagA = DetachmentFlag("左翼 · 土赭斜纹旗", -13f, 19f, DetachmentFlagPoleHeight, "#8b6345", "#544839", 1, 0.87f, BannerMark.Diagonal);
            stage.WrongFlagB = DetachmentFlag("右翼 · 暗绛尾旗", 21f, 23f, 6.8f, "#63444c", "#b18b66", 2, 1.82f, BannerMark.Corner);
            stage.WrongFlagC = DetachmentFlag("前列 · 墨青竖纹旗", -4.7f, 57.1f, 6.6f, "#354e57", "#bbab89", 2, 1.41f, BannerMark.Vertical);
            stage.WrongFlagD = DetachmentFlag("城外 · 靛青竖纹旗", 30f, 43f, 6.3f, "#2e4453", "#c1b29a", 2, 2.28f, BannerMark.Vertical);
            FootTraffic(stage);
            stage.Cart = AssembleCart(battlefield, GroundPoint(15.45f, 58.15f)).gameObject;
            stage.Cart.SetActive(false);

            FieldHands();
            return stage;
        }

        private static void Lighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0108f;
            RenderSettings.fogColor = ColorOf("#7f8d96");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ColorOf("#9daebf");
            RenderSettings.ambientEquatorColor = ColorOf("#57565b");
            RenderSettings.ambientGroundColor = ColorOf("#473d36");
            RenderSettings.ambientIntensity = 0.72f;

            var skyShader = Shader.Find("Wancheng/ColdDawn");
            if (skyShader != null)
                RenderSettings.skybox = new Material(skyShader);

            var sunObject = new GameObject("天光 · 黎明");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ColorOf("#ffd1a5");
            sun.intensity = 1.22f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.84f;
            sun.shadowBias = 0.055f;
            sun.shadowNormalBias = 0.31f;
            sun.transform.rotation = Quaternion.Euler(12f, -53f, 0f);
            RenderSettings.sun = sun;

            var fillObject = new GameObject("天光 · 冷色漫射");
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = ColorOf("#a4b8d4");
            fill.intensity = 0.32f;
            fill.transform.rotation = Quaternion.Euler(34f, 121f, 0f);
        }

        private void PrepareMaterials()
        {
            clothGrain = Grain("衣料纤维", 96, 12f, 0.24f, 0.045f);
            woodGrain = Grain("湿木纹理", 128, 19f, 0.44f, 0.12f);
            soilGrain = Grain("湿润泥地", 384, 1.4f, 0.55f, 0.33f);
            paperGrain = Grain("土墙纹理", 96, 1.5f, 0.28f, 0.24f);
            timber = Surface("#685a49", woodGrain, 0.18f);
            timberDark = Surface("#463d34", woodGrain, 0.13f);
            rope = Surface("#8e7a58", clothGrain, 0.11f);
            iron = Surface("#42494c", paperGrain, 0.42f, 0.16f);
            earth = Surface("#786756", paperGrain, 0.15f);
            stone = Surface("#66665b", paperGrain, 0.15f);
            khaki = Cloth("#6e6756");
            reed = Surface("#666c58", null, 0.12f);
            reedGold = Surface("#9c896a", null, 0.13f);
        }

        private Texture2D Grain(string title, int size, float cross, float amount, float wide)
        {
            var result = new Texture2D(size, size, TextureFormat.RGBA32, true);
            result.name = title;
            result.wrapMode = TextureWrapMode.Repeat;
            result.filterMode = FilterMode.Bilinear;
            result.anisoLevel = 4;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float coarse = Mathf.PerlinNoise(x * 0.062f * cross, y * 0.045f) - 0.5f;
                float soft = Mathf.PerlinNoise(x * 0.026f, y * 0.026f) - 0.5f;
                float fleck = (float)random.NextDouble() - 0.5f;
                byte value = (byte)(Mathf.Clamp01(0.89f + coarse * amount + soft * wide + fleck * 0.18f) * 255f);
                pixels[y * size + x] = new Color32(value, value, value, 255);
            }
            result.SetPixels32(pixels);
            result.Apply(true, true);
            return result;
        }

        private void Terrain()
        {
            const int width = 212;
            const int depth = 184;
            const float step = 1.15f;
            var vertices = new Vector3[width * depth];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(width - 1) * (depth - 1) * 6];
            int triangle = 0;
            var trail = ColorOf("#8d7969");
            var rut = ColorOf("#4d443d");
            var verge = ColorOf("#756d5e");
            var dryEarth = ColorOf("#9c896f");
            var draggedClay = ColorOf("#514b46");
            var distantSoil = ColorOf("#696e5e");
            var ash = ColorOf("#463d36");
            for (int z = 0; z < depth; z++)
            for (int x = 0; x < width; x++)
            {
                float wx = (x - (width - 1) / 2f) * step;
                float wz = z * step - 27f;
                int index = z * width + x;
                vertices[index] = new Vector3(wx, Elevation(wx, wz), wz);
                uv[index] = new Vector2(wx * 0.43f, wz * 0.43f);
                float path = PathStrength(wx, wz);
                float t = Mathf.PerlinNoise(wx * 0.23f + 310f, wz * 0.16f + 44f);
                float damaged = DamageMeasure(wx, wz);
                float cartTrack = TrailBand(wx, LowerLane(wz), 2.3f, 2.6f) * RouteProgress(wz);
                float dryTrack = TrailBand(wx, UpperLane(wz), 1.75f, 2.4f) * RouteProgress(wz);
                float packedRuts = WheelTracks(wx, wz, .95f);
                float wet = Mathf.Clamp01(.10f + cartTrack * (.14f + t * .22f) + packedRuts * .54f) * (1f - damaged * .36f);
                Color tone = Color.Lerp(verge, Color.Lerp(trail, rut, wet), path * .74f);
                tone = Color.Lerp(tone, draggedClay, cartTrack * .18f + packedRuts * .56f);
                tone = Color.Lerp(tone, dryEarth, dryTrack * (.34f + t * .17f) * (1f - cartTrack));
                tone = Color.Lerp(tone, ash, Mathf.Clamp01(damaged * (.66f + t * .55f)));
                float farShoulder = Mathf.Max(Mathf.SmoothStep(0f, 1f, (Mathf.Abs(wx) - 36f) / 34f), Mathf.SmoothStep(0f, 1f, (wz - 114f) / 34f));
                tone = Color.Lerp(tone, distantSoil, farShoulder * (.42f + .23f * t));
                colors[index] = tone * (.80f + t * .36f);
                colors[index].a = wet;
                if (x == width - 1 || z == depth - 1)
                    continue;
                indices[triangle++] = index;
                indices[triangle++] = index + width;
                indices[triangle++] = index + 1;
                indices[triangle++] = index + 1;
                indices[triangle++] = index + width;
                indices[triangle++] = index + width + 1;
            }
            var terrain = MeshOf("地表", vertices, indices, uv);
            terrain.colors = colors;
            terrain.RecalculateTangents();
            var trailShader = Shader.Find("Wancheng/Trail");
            var trailSurface = trailShader ? new Material(trailShader) : earth;
            trailSurface.mainTexture = soilGrain;
            if (trailSurface.HasProperty("_BumpMap"))
                trailSurface.SetTexture("_BumpMap", photographicSoilNormal ?? TrailNormal(256));
            if (trailSurface.HasProperty("_Photographic"))
                trailSurface.SetFloat("_Photographic", photographicSoilNormal != null ? 1f : 0f);
            var floor = Model(battlefield, "起伏场地网格", terrain, trailSurface);
            floor.AddComponent<MeshCollider>().sharedMesh = terrain;

            AddWetPatches();
            CartTrackReeds();

            var bladeVertices = new List<Vector3>(14000);
            var goldVertices = new List<Vector3>(5000);
            for (int i = 0; i < 2800; i++)
            {
                float z = Between(-18f, 91f);
                float x = Between(-44f, 45f);
                float patch = Mathf.PerlinNoise(x * .21f + 5.5f, z * .17f + 7.1f);
                if (PathStrength(x, z) > .48f || DamageMeasure(x, z) > .31f || patch < .55f)
                    continue;
                int count = random.Next(3, 7);
                var buffer = i % 4 == 0 ? goldVertices : bladeVertices;
                for (int blade = 0; blade < count; blade++)
                {
                    float angle = Between(0, Mathf.PI * 2f);
                    var center = new Vector3(x + Between(-0.28f, 0.28f), Elevation(x, z), z + Between(-0.29f, 0.29f));
                    float h = Between(.08f, .32f);
                    var across = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Between(0.012f, 0.026f);
                    var tip = center + new Vector3(Between(-.22f, .26f), h, Between(-.13f, .24f));
                    buffer.Add(center - across);
                    buffer.Add(center + across);
                    buffer.Add(tip);
                    buffer.Add(center + across);
                    buffer.Add(center - across);
                    buffer.Add(tip);
                }
            }
            ScatterMesh(battlefield, "剩余的草桩", bladeVertices, reed);
            ScatterMesh(battlefield, "倒伏的枯草", goldVertices, reedGold);
        }

        private static float DamageMeasure(float x, float z)
        {
            float disruption = Mathf.PerlinNoise(x * .26f + 18.2f, z * .15f + 37.4f);
            float center = Mathf.Abs(x - Mathf.Sin(z * .12f) * 5.4f);
            float centerFalloff = 1f - Mathf.SmoothStep(0f, 1f, (center - 6f) / 23f);
            float field = centerFalloff * Mathf.SmoothStep(0f, 1f, (z + 5f) / 21f);
            float scar = 1f - Mathf.SmoothStep(0f, 1f, Vector2.Distance(new Vector2(x * .82f, z), new Vector2(1.6f, 9.7f)) / 5.5f);
            return Mathf.Clamp01(field * (.16f + Mathf.SmoothStep(0f, 1f, (disruption - .32f) / .36f) * .58f) + scar * .56f);
        }

        private static float UpperLane(float z)
        {
            if (z < 14f)
                return Mathf.SmoothStep(-.65f, -11f, (z - 1f) / 13f);
            if (z < 29f)
                return -11f;
            if (z < 42f)
                return Mathf.SmoothStep(-11f, -4f, (z - 29f) / 13f);
            if (z < 44f)
                return Mathf.SmoothStep(-4f, 3.1f, (z - 42f) / 2f);
            return Mathf.SmoothStep(3.1f, CompanyX, (z - 44f) / 11f);
        }

        private static float LowerLane(float z)
        {
            if (z < 15f)
                return Mathf.SmoothStep(0f, 17f, (z + 2f) / 17f);
            if (z < 35f)
                return Mathf.SmoothStep(17f, 19f, (z - 15f) / 12f);
            return Mathf.SmoothStep(19f, CompanyX, (z - 39f) / 16f);
        }

        private static float RouteProgress(float z)
        {
            return Mathf.SmoothStep(0f, 1f, (z + 13f) / 9f) * Mathf.SmoothStep(0f, 1f, (78f - z) / 15f);
        }

        private static float TrailBand(float x, float center, float halfWidth, float feather)
        {
            return 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x - center) - halfWidth) / feather);
        }

        private static float PathStrength(float x, float z)
        {
            float road = TrailBand(x, LowerLane(z), 1.75f, 2.2f);
            float crest = TrailBand(x, UpperLane(z), 1.35f, 1.7f) * .88f;
            float receiving = Mathf.Clamp01(1.2f - Vector2.Distance(new Vector2(x, z), new Vector2(CompanyX, CompanyZ)) * .15f);
            float forwardTrace = TrailBand(x, -4.7f, 1.5f, 2f) * Mathf.SmoothStep(0, 1, (z - 41f) / 7f) * 0.74f;
            float crossTrack = TrailBand(z, 43.6f, 1.15f, 1.5f) *
                Mathf.SmoothStep(0f, 1f, (x + 6f) / 3f) * (1f - Mathf.SmoothStep(0f, 1f, (x - 14f) / 4f));
            return Mathf.Max(Mathf.Max(Mathf.Max(road, crest), Mathf.Max(forwardTrace, crossTrack)) * RouteProgress(z), receiving);
        }

        private static float Elevation(float x, float z)
        {
            float smooth = Mathf.Clamp01(PathStrength(x, z) * 1.18f);
            float verge = (Mathf.PerlinNoise(x * .19f + 61f, z * .11f + 9f) - .46f) * (1f - smooth) * .91f;
            float rough = (Mathf.PerlinNoise(x * .47f + 44.3f, z * .39f + .77f) - .5f) * (1f - smooth * .71f) * .22f;
            float churn = (Mathf.PerlinNoise(x * .87f + 8.5f, z * .66f + 51.8f) - .53f) * DamageMeasure(x, z) * .16f;
            float hollows = BattleHollow(x, z, -.2f, -8.4f, 4.3f) + BattleHollow(x, z, 5.7f, 8.4f, 2.91f);
            float crest = TrailBand(x, UpperLane(z), 1.65f, 5.7f) *
                Mathf.SmoothStep(0f, 1f, (z - 5f) / 14f) * Mathf.SmoothStep(0f, 1f, (52f - z) / 15f);
            float drainage = TrailBand(x, LowerLane(z), 2.3f, 4.5f) *
                Mathf.SmoothStep(0f, 1f, (z - 6f) / 14f) * Mathf.SmoothStep(0f, 1f, (53f - z) / 11f);
            float ridge = Landform(x, z, 8.5f, 30f, 8f, 17f) * 2.15f;
            float outerShoulders = Landform(x, z, -30f, 31f, 9f, 37f) * 1.25f + Landform(x, z, 34f, 34f, 7f, 35f) * 1.35f;
            float eastFoot = Landform(x, z, 88f, 77f, 47f, 55f) * 7.7f + Landform(x, z, 107f, 111f, 39f, 51f) * 12.5f;
            float westFoot = Landform(x, z, -94f, 88f, 54f, 49f) * 9.6f + Landform(x, z, -105f, 111f, 34f, 46f) * 8.1f;
            float centralFolds = Landform(x, z, 1.3f, 19.8f, 4.8f, 6.1f) * 2.7f +
                Landform(x, z, 5.6f, 28.6f, 6.1f, 7.2f) * 2.2f +
                Landform(x, z, -1.5f, 35.2f, 4.1f, 5.4f) * 2.8f;
            float rallyBank = Landform(x, z, 7.25f, 54.3f, 3.6f, 10.45f) * 5.05f;
            float outerBank = Landform(x, z, 26.4f, 43f, 5.5f, 10.7f) * 2.85f;
            float depth = ridge + crest * 1.6f + outerShoulders + eastFoot + westFoot +
                centralFolds + rallyBank + outerBank - drainage * .73f;
            return verge + rough + churn + hollows + depth - RutDepth(x, z) * .078f;
        }

        private static Vector3 GroundPoint(float x, float z, float offset = 0f)
        {
            return new Vector3(x, Elevation(x, z) + offset, z);
        }

        private static float Landform(float x, float z, float centerX, float centerZ, float radiusX, float radiusZ)
        {
            float t = new Vector2((x - centerX) / radiusX, (z - centerZ) / radiusZ).magnitude;
            return 1f - Mathf.SmoothStep(0f, 1f, t);
        }

        private static float BattleHollow(float x, float z, float cx, float cz, float radius)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz)) / radius;
            float inside = 1f - Mathf.SmoothStep(0f, 1f, d);
            float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(d - .89f) / .35f);
            return edge * .105f - inside * .23f;
        }

        private static float RutDepth(float x, float z)
        {
            return WheelTracks(x, z, .57f);
        }

        private static float WheelTracks(float x, float z, float feather)
        {
            float channel = Mathf.Abs(Mathf.Abs(x - LowerLane(z)) - 1.05f);
            return (1f - Mathf.SmoothStep(0f, 1f, channel / feather)) * RouteProgress(z);
        }

        private void FenceBoundary(string title, Vector3 center, Vector3 scale)
        {
            var boundary = Group(battlefield, title, center).gameObject.AddComponent<BoxCollider>();
            boundary.size = scale;
        }

        private void ScatterMesh(Transform parent, string title, List<Vector3> vertices, Material surface)
        {
            var indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = i;
            var mesh = MeshOf(title, vertices.ToArray(), indices);
            var model = Model(parent, title, mesh, surface);
            model.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
