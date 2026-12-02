using System.Collections.Generic;
using UnityEngine;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private readonly Mesh[] shieldPlankMeshes = new Mesh[3];

        private Transform DressShield(Transform parent, string name, Vector3 center)
        {
            Transform shield = Group(parent, name, center);
            Material rim = Surface("#494541", paperGrain, .24f, .18f);
            Material bronze = Surface("#6d5d45", paperGrain, .28f, .30f);
            Material grip = Surface("#473e34", clothGrain, .14f);
            Material wood = Surface("#77634f", woodGrain, .15f);

            for (int column = -2; column <= 2; column++)
            {
                int edge = Mathf.Abs(column);
                if (shieldPlankMeshes[edge] == null)
                    shieldPlankMeshes[edge] = ShieldPlank(.093f, .834f - .025f * edge - .018f * edge * edge);

                Transform plank = Model(shield, "倒角盾板", shieldPlankMeshes[edge],
                    edge == 2 ? timberDark : column == 0 ? wood : timber).transform;
                plank.localPosition = new Vector3(column * .091f, 0f, .006f * edge * edge);
                plank.localRotation = Quaternion.Euler(0f, -column * 4.8f, 0f);

                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(plank, "盾面旧铆钉", new Vector3(.009f, side * .267f, -.030f),
                        new Vector3(.017f, .018f, .010f), edge == 1 ? bronze : rim);
                }
            }

            Rod(shield, "盾脐铁座", new Vector3(0f, .033f, -.028f), new Vector3(0f, .033f, -.053f), .157f, rim);
            Oval(shield, "盾脐", new Vector3(0f, .033f, -.060f), new Vector3(.125f, .123f, .074f), iron);
            for (int pin = 0; pin < 4; pin++)
            {
                float angle = Mathf.PI * (.25f + .5f * pin);
                Oval(shield, "盾脐扣钉", new Vector3(.066f * Mathf.Cos(angle), .033f + .066f * Mathf.Sin(angle), -.054f),
                    new Vector3(.013f, .013f, .011f), bronze);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float y = side * .267f;
                Beam(shield, "盾背横撑", new Vector3(-.209f, y - .006f, .032f), new Vector3(.209f, y + .006f, .032f),
                    new Vector2(.039f, .036f), timberDark);
            }
            Beam(shield, "盾背皮握带", new Vector3(-.103f, -.102f, .045f), new Vector3(.115f, -.102f, .045f),
                new Vector2(.047f, .025f), grip);
            Beam(shield, "盾背束带", new Vector3(-.090f, .160f, .041f), new Vector3(.111f, .190f, .041f),
                new Vector2(.037f, .022f), grip);
            return shield;
        }

        private static Mesh ShieldPlank(float width, float height)
        {
            const int corners = 8;
            var vertices = new Vector3[corners * 4];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>(180);
            for (int ring = 0; ring < 4; ring++)
            {
                bool face = ring == 0 || ring == 3;
                float x = width * .5f - (face ? .004f : 0f);
                float y = height * .5f - (face ? .004f : 0f);
                float z = (ring < 2 ? -1f : 1f) * (face ? .029f : .024f);
                const float corner = .012f;
                var outline = new[]
                {
                    new Vector2(-x + corner, -y), new Vector2(x - corner, -y),
                    new Vector2(x, -y + corner), new Vector2(x, y - corner),
                    new Vector2(x - corner, y), new Vector2(-x + corner, y),
                    new Vector2(-x, y - corner), new Vector2(-x, -y + corner)
                };
                for (int i = 0; i < corners; i++)
                {
                    int index = ring * corners + i;
                    vertices[index] = new Vector3(outline[i].x, outline[i].y, z);
                    uv[index] = new Vector2(outline[i].x / width + .5f, outline[i].y / height + .5f);
                    if (ring == 3)
                        continue;
                    int next = ring * corners + (i + 1) % corners;
                    triangles.Add(index);
                    triangles.Add(next);
                    triangles.Add(next + corners);
                    triangles.Add(index);
                    triangles.Add(next + corners);
                    triangles.Add(index + corners);
                }
            }
            int back = 3 * corners;
            for (int i = 1; i < corners - 1; i++)
            {
                triangles.Add(0);
                triangles.Add(i + 1);
                triangles.Add(i);
                triangles.Add(back);
                triangles.Add(back + i);
                triangles.Add(back + i + 1);
            }
            return MeshOf("微弧手盾板", vertices, triangles.ToArray(), uv);
        }
    }
}
