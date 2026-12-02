using UnityEngine;

namespace Wancheng
{
    internal sealed class ChapterBannerWind : MonoBehaviour
    {
        private const int Wide = 20;
        private const int Tall = 12;
        private const int SideCount = (Wide + 1) * (Tall + 1);
        private float width, height, phase;
        private int shape;
        private Mesh mesh;
        private Vector3[] vertices;
        private Vector3[] normals;

        internal void Configure(float wide, float tall, float windOffset, int pattern, Material cloth)
        {
            width = wide;
            height = tall;
            phase = windOffset;
            shape = pattern;
            vertices = new Vector3[SideCount*2];
            normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[Wide * Tall * 12];
            int ptr = 0;
            for (int y = 0; y <= Tall; y++)
            for (int x = 0; x <= Wide; x++)
            {
                int id = y * (Wide + 1) + x;
                uv[id] = uv[id + SideCount] = new Vector2(x / (float)Wide, 1f - y / (float)Tall);
                if (x == Wide || y == Tall) continue;
                int right = id + 1;
                int down = id + Wide + 1;
                indices[ptr++] = id; indices[ptr++] = right; indices[ptr++] = down;
                indices[ptr++] = right; indices[ptr++] = down + 1; indices[ptr++] = down;
                indices[ptr++] = id+SideCount; indices[ptr++] = down+SideCount; indices[ptr++] = right+SideCount;
                indices[ptr++] = right+SideCount; indices[ptr++] = down+SideCount; indices[ptr++] = down+SideCount+1;
            }
            mesh = new Mesh { name = "随风变形的双面旌旗" };
            mesh.MarkDynamic();
            SampleVertices(0);
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.bounds = new Bounds(new Vector3(wide * .5f,-tall*.5f,0),new Vector3(wide + .8f,tall + 1f,1.8f));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = cloth;
        }

        private void SampleVertices(float time)
        {
            for (int y = 0; y <= Tall; y++)
            for (int x = 0; x <= Wide; x++)
            {
                float u = x / (float)Wide;
                float v = y / (float)Tall;
                float taper = shape == 1 ? Mathf.Lerp(1f,.06f,u) : 1f;
                float cut = shape == 2 ? Mathf.Pow(u,11f)*(1f - Mathf.Abs(v-.5f)*2f)*.40f : 0;
                float theta = u*7.7f - time*3.2f + v*.83f + phase;
                float displacement = Mathf.Sin(theta)*u*.32f + Mathf.Sin(u*15.3f + time*2.15f - v*1.23f + phase)*u*.10f;
                float sag = Mathf.Sin(theta+.8f)*.083f*u - u*u*.26f;
                var position = new Vector3((u-cut)*width,-(v-.5f)*height*taper-height*.5f+sag,displacement);
                var front = new Vector3(Mathf.Cos(theta)*u,0,-1).normalized;
                int id = y*(Wide+1)+x;
                vertices[id] = vertices[id+SideCount] = position;
                normals[id] = front;
                normals[id+SideCount] = -front;
            }
        }

        private void Update()
        {
            SampleVertices(Time.time);
            mesh.vertices = vertices;
            mesh.normals = normals;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
