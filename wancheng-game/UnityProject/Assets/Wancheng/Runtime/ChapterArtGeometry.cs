using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }

        private Material Surface(string hex, Texture2D texture = null, float gloss = 0.2f, float metal = 0f)
        {
            string key = hex + "/" + (texture == null ? "" : texture.name) + "/" + gloss + "/" + metal;
            if (surfaces.TryGetValue(key, out var material))
                return material;

            var shader = Shader.Find("Standard");
            if (shader == null || !shader.isSupported)
                shader = Shader.Find("Legacy Shaders/Diffuse");
            if (shader == null || !shader.isSupported)
                shader = Shader.Find("Unlit/Color");

            material = new Material(shader);
            material.name = key;
            material.color = ColorOf(hex);
            if (texture != null && material.HasProperty("_MainTex"))
                material.mainTexture = texture;
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", gloss);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metal);
            surfaces.Add(key, material);
            return material;
        }

        private Material Cloth(string color) { return Surface(color, clothGrain, 0.16f); }

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        private static GameObject Model(Transform parent, string name, Mesh mesh, Material material)
        {
            var obj = Group(parent, name, Vector3.zero).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return obj;
        }

        private static Transform Primitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
                                           Material material, bool solid = false)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            var tr = obj.transform;
            tr.SetParent(parent, false);
            tr.localPosition = position;
            tr.localScale = scale;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid)
            {
                var collider = obj.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
            }
            return tr;
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool solid = false)
        {
            return Primitive(parent, name, PrimitiveType.Cube, position, scale, material, solid);
        }

        private static Transform Oval(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            return Primitive(parent, name, PrimitiveType.Sphere, position, scale, material);
        }

        private static Transform Rod(Transform parent, string name, Vector3 from, Vector3 to, float diameter, Material material,
                                     bool solid = false)
        {
            var tr = Primitive(parent, name, PrimitiveType.Cylinder, (from + to) * 0.5f,
                               new Vector3(diameter, Vector3.Distance(from, to) * 0.5f, diameter), material, solid);
            tr.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            return tr;
        }

        private static Transform Beam(Transform parent, string name, Vector3 from, Vector3 to, Vector2 section, Material material,
                                      bool solid = false)
        {
            var model = Box(parent, name, (from + to) * 0.5f, new Vector3(section.x, Vector3.Distance(from, to), section.y), material, solid);
            model.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            return model;
        }

        private static Mesh MeshOf(string name, Vector3[] vertices, int[] triangles, Vector2[] uv = null)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Length > 65534)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            if (uv != null)
                mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Lathe(Transform parent, string name, Vector3 position, float[] heights, Vector2[] radii, Material material,
                           float irregular = 0, int segments = 24)
        {
            var vertices = new Vector3[(segments + 1) * heights.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(heights.Length - 1) * segments * 6];
            int cursor = 0;
            int stride = segments + 1;
            for (int ring = 0; ring < heights.Length; ring++)
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.PI * 2f * i / segments;
                float shape = 1f + Mathf.Sin(angle * 7 + ring * 0.3f) * irregular;
                var rad = radii[ring];
                int j = ring * stride + i;
                vertices[j] = new Vector3(Mathf.Cos(angle) * rad.x * shape, heights[ring], Mathf.Sin(angle) * rad.y * shape);
                uv[j] = new Vector2(i / (float)segments, ring / (float)(heights.Length - 1));
                if (ring == heights.Length - 1 || i == segments)
                    continue;
                triangles[cursor++] = j;
                triangles[cursor++] = j + stride;
                triangles[cursor++] = j + 1;
                triangles[cursor++] = j + 1;
                triangles[cursor++] = j + stride;
                triangles[cursor++] = j + stride + 1;
            }
            var item = Model(parent, name, MeshOf(name, vertices, triangles, uv), material);
            item.transform.localPosition = position;
        }

        private void Ring(Transform parent, string name, Vector3 center, float radius, float width, Material surface,
                          bool vertical = false, float ellipse = 1f)
        {
            const int sides = 26;
            const int section = 5;
            var vertices = new Vector3[(sides + 1) * (section + 1)];
            var indices = new int[sides * section * 6];
            var uv = new Vector2[vertices.Length];
            int cursor = 0;
            for (int i = 0; i <= sides; i++)
            for (int j = 0; j <= section; j++)
            {
                float a = i * Mathf.PI * 2f / sides;
                float b = j * Mathf.PI * 2f / section;
                float r = radius + Mathf.Cos(b) * width;
                var p = new Vector3(Mathf.Cos(a) * r * ellipse, Mathf.Sin(b) * width, Mathf.Sin(a) * r);
                int index = i * (section + 1) + j;
                vertices[index] = center + (vertical ? new Vector3(p.z, p.x, p.y) : p);
                uv[index] = new Vector2(i / (float)sides, j / (float)section);
                if (i == sides || j == section)
                    continue;
                indices[cursor++] = index;
                indices[cursor++] = index + 1;
                indices[cursor++] = index + section + 1;
                indices[cursor++] = index + section + 1;
                indices[cursor++] = index + 1;
                indices[cursor++] = index + section + 2;
            }
            Model(parent, name, MeshOf(name, vertices, indices, uv), surface);
        }

        private float Between(float lower, float upper)
        {
            return lower + (upper - lower) * (float)random.NextDouble();
        }
    }
}
