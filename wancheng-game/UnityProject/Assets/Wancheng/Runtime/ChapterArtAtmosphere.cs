using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private static readonly int Density = Shader.PropertyToID("_Density");
        private static readonly int Plume = Shader.PropertyToID("_Plume");
        private static readonly int Seed = Shader.PropertyToID("_Seed");

        private Texture2D TrailNormal(int size)
        {
            var normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "泥地细颗粒法线", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4
            };
            var pixels = new Color32[size * size];
            float SurfaceHeight(int x, int z)
            {
                float large = Mathf.PerlinNoise(x * .087f + 81.1f, z * .093f + 2.6f);
                float fine = Mathf.PerlinNoise(x * .231f + 17.2f, z * .247f + 37.6f);
                return large * .76f + fine * .24f;
            }

            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                float dx = (SurfaceHeight(x + 1, z) - SurfaceHeight(x - 1, z)) * 2.6f;
                float dz = (SurfaceHeight(x, z + 1) - SurfaceHeight(x, z - 1)) * 2.6f;
                Vector3 n = new Vector3(-dx, -dz, 1f).normalized;
                pixels[z * size + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1f);
            }
            normal.SetPixels32(pixels);
            normal.Apply(true, true);
            return normal;
        }

        private void AddWetPatches()
        {
            var shader = Shader.Find("Wancheng/MudWater");
            if (shader == null)
                return;
            mudWater = new Material(shader) { name = "雨后积水" };

            for (int i = 0; i < 57; i++)
            {
                float z = Between(-4f, 60.5f);
                float x = LowerLane(z) + (i % 2 == 0 ? -1.05f : 1.05f) + Between(-.21f, .21f);
                float width = Between(.22f, .76f);
                float length = Between(.38f, 1.83f);
                var vertices = new Vector3[29];
                var uv = new Vector2[vertices.Length];
                var triangles = new int[84];
                float center = Elevation(x, z);
                vertices[0] = new Vector3(0f, .025f, 0f);
                uv[0] = new Vector2(.5f, .5f);
                for (int point = 0; point < 28; point++)
                {
                    float angle = point * Mathf.PI * 2f / 28f;
                    float edge = 0.78f + Mathf.Sin(angle * 3f + i) * .09f + Mathf.Sin(angle * 6f + i * .84f) * .055f;
                    float u = Mathf.Cos(angle) * edge;
                    float v = Mathf.Sin(angle) * edge;
                    float px = u * width;
                    float pz = v * length;
                    int index = point + 1;
                    vertices[index] = new Vector3(px, Elevation(x + px, z + pz) - center + .035f, pz);
                    uv[index] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .5f + Vector2.one * .5f;
                    triangles[point * 3] = 0;
                    triangles[point * 3 + 1] = (point + 1) % 28 + 1;
                    triangles[point * 3 + 2] = index;
                }
                var patch = Model(battlefield, "车辙中积水", MeshOf("磨蚀的湿边", vertices, triangles, uv), mudWater);
                patch.transform.localPosition = new Vector3(x, center, z);
                patch.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void CartTrackReeds()
        {
            var clumps = new System.Collections.Generic.List<Vector3>(3000);
            var randomReeds = new System.Random(631);
            float Range(float min, float max) => min + (max - min) * (float)randomReeds.NextDouble();
            for (int clump = 0; clump < 112; clump++)
            {
                float z = Range(11.2f, 48.6f);
                if (Mathf.PerlinNoise(12.3f, z * .20f) < .39f)
                    continue;

                float side = clump % 2 == 0 ? -1f : 1f;
                float x = LowerLane(z) + side * Range(2.28f, 3.47f);
                int leafCount = randomReeds.Next(4, 9);
                for (int leaf = 0; leaf < leafCount; leaf++)
                {
                    var root = GroundPoint(x + Range(-.18f, .18f), z + Range(-.27f, .27f), -.02f);
                    float heading = Range(0f, Mathf.PI * 2f);
                    var width = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading)) * Range(.015f, .035f);
                    var bend = new Vector3(Range(-.16f, .23f), Range(.30f, .68f), Range(-.15f, .17f));
                    var knee = root + bend * .56f - Vector3.right * .10f;
                    var tip = root + bend;
                    clumps.Add(root - width); clumps.Add(root + width); clumps.Add(knee + width);
                    clumps.Add(knee + width); clumps.Add(knee - width); clumps.Add(root - width);
                    clumps.Add(knee - width); clumps.Add(knee + width); clumps.Add(tip);
                    clumps.Add(knee + width); clumps.Add(knee - width); clumps.Add(tip);
                }
            }
            ScatterMesh(battlefield, "低处车辙旁的荒芦", clumps, reedGold);
        }

        private void AddAir(Vector3 at, float width, float height, float opacity, float seed, bool plume)
        {
            if (smoke == null)
            {
                var shader = Shader.Find("Wancheng/CampAir");
                if (shader == null)
                    return;
                smoke = new Material(shader) { name = "湿雾与炊烟" };
            }

            var vertices = new[] { new Vector3(-width*.5f, 0f, 0f), new Vector3(width*.5f,0f,0f), new Vector3(-width*.5f,height,0f), new Vector3(width*.5f,height,0f) };
            var uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            var drift = Model(battlefield, plume ? "炭火余烟" : "贴地湿雾", MeshOf("柔边空气", vertices, new[] {0,2,1,2,3,1}, uv), smoke);
            drift.transform.localPosition = at;
            drift.AddComponent<ChapterAirBillboard>();
            var renderer = drift.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat(Density, opacity);
            properties.SetFloat(Plume, plume ? 1f : 0f);
            properties.SetFloat(Seed, seed);
            renderer.SetPropertyBlock(properties);
        }

        private enum BannerMark { Diagonal, Corner, Edge, Vertical }

        private Transform DetachmentFlag(string title, float x, float z, float height, string cloth, string ink, int shape, float phase, BannerMark mark)
        {
            var flag = Flag(battlefield, title, new Vector3(x, Elevation(x, z), z), height, 2.15f, 1.70f, cloth, shape, phase);
            const int size = 128;
            var dye = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = title + "染色", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4
            };
            var pixels = new Color32[size * size];
            Color weave = ColorOf(cloth);
            Color pigment = ColorOf(ink);
            for (int y = 0; y < size; y++)
            for (int sx = 0; sx < size; sx++)
            {
                float u = sx / (size - 1f);
                float v = y / (size - 1f);
                bool stencil;
                switch (mark)
                {
                    case BannerMark.Diagonal: stencil = Mathf.Abs(v - u * .68f - .20f) < .075f; break;
                    case BannerMark.Corner: stencil = u < .36f && v > .65f; break;
                    case BannerMark.Edge: stencil = u < .13f || (v < .085f && u < .85f); break;
                    default: stencil = Mathf.Abs(u - .29f) < .06f || Mathf.Abs(u - .54f) < .045f; break;
                }
                float age = .76f + Mathf.PerlinNoise(sx * .135f + 13.4f, y * .125f) * .19f + Between(-.05f, .075f);
                Color c = (stencil ? pigment : weave) * age;
                c.a = 1f;
                pixels[y * size + sx] = c;
            }
            dye.SetPixels32(pixels);
            dye.Apply(true, true);
            flag.GetComponentInChildren<ChapterBannerWind>().GetComponent<MeshRenderer>().sharedMaterial = Surface("#ffffff", dye, .11f);
            return flag;
        }
    }
}
