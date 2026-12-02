using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private Material charredWood;
        private Mesh debrisChip;

        private Material CharredWood => charredWood ?? (charredWood = Surface("#352a23", woodGrain, .08f));

        private static void TintKit(Transform item, string color)
        {
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_Color", ColorOf(color));
            foreach (var renderer in item.GetComponentsInChildren<Renderer>())
                renderer.SetPropertyBlock(tint);
        }

        private void FallenPalisade(string title, float x, float z, float yaw, float pitch, float cant, Vector3 scale)
        {
            var at = new Vector3(x, Elevation(x, z) - .09f, z);
            var part = KitPiece(battlefield, "HSK_Palisade_8m", title, at, yaw, scale);
            if (part == null)
                return;
            part.localRotation = Quaternion.Euler(pitch, yaw, cant);
            TintKit(part, "#74614e");
            foreach (var collider in part.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        private void FallenTent(float x, float z, float yaw)
        {
            var at = new Vector3(x, Elevation(x, z) - .095f, z);
            var part = KitPiece(battlefield, "HSK_Tent_Soldier", "塌入碎石的弃帐", at, yaw, new Vector3(1.13f, .47f, .74f));
            if (part == null)
                return;
            part.localRotation = Quaternion.Euler(-11f, yaw, 20f);
            TintKit(part, "#858075");
            foreach (var collider in part.GetComponentsInChildren<Collider>())
                collider.enabled = false;
            FracturedTimber(part, new Vector3(-1.55f, .04f, -2.8f), new Vector3(.45f, .76f, 2.5f), .14f, .16f, CharredWood);
        }

        private void CentralWreck(float x, float z)
        {
            var wreck = Group(battlefield, "岔路 · 倒转的车与断木", GroundPoint(x, z));
            wreck.localRotation = Quaternion.Euler(-8f, -7f, -7f);
            float[] profile = { 1.93f, 2.21f, 2.96f, 3.27f, 3.43f, 3.13f, 3.28f, 2.90f, 2.77f, 2.67f, 2.53f };
            for (int plank = 0; plank < profile.Length; plank++)
            {
                float boardX = -2.24f + plank * .48f;
                FracturedTimber(wreck, new Vector3(boardX, .06f, Between(-.08f, .18f)),
                                new Vector3(boardX + Between(-.13f, .12f), profile[plank], Between(-.1f, .24f)),
                                Between(.42f, .51f), .19f, plank % 3 == 1 ? timberDark : CharredWood);
            }

            var obstruction = Group(wreck, "岔路 · 散落木料与车辆残部的碰撞", new Vector3(.13f, 1.39f, .03f)).gameObject.AddComponent<BoxCollider>();
            obstruction.size = new Vector3(5.56f, 2.79f, 1.13f);
            FracturedTimber(wreck, new Vector3(-2.62f, .32f, -.38f), new Vector3(2.80f, 1.44f, -.46f), .31f, .36f, timberDark);
            FracturedTimber(wreck, new Vector3(-2.15f, .37f, -.48f), new Vector3(1.99f, 2.61f, -.43f), .25f, .27f, CharredWood);
            FracturedTimber(wreck, new Vector3(3.11f, .06f, .55f), new Vector3(.95f, 2.54f, -.46f), .31f, .34f, timberDark);
            LooseWheel(wreck, new Vector3(-1.27f, .88f, -.96f), .92f, new Vector3(8f, 82f, 14f));
            LooseWheel(wreck, new Vector3(2.89f, .42f, .46f), .64f, new Vector3(21f, 14f, 74f));
            ImpactField(x - .55f, z - .69f, 3.8f, 2.25f, 34, .46f);
        }

        private void LooseWheel(Transform parent, Vector3 at, float radius, Vector3 angles)
        {
            var wheel = Group(parent, "断车轮", at);
            wheel.localRotation = Quaternion.Euler(angles);
            Ring(wheel, "轮箍", Vector3.zero, radius, .068f, CharredWood, true);
            Rod(wheel, "空轴", -.22f * Vector3.right, .22f * Vector3.right, .25f, timberDark);
            for (int spoke = 0; spoke < 8; spoke++)
            {
                if (spoke == 1 || spoke == 5)
                    continue;
                float angle = spoke * Mathf.PI * .25f;
                var end = new Vector3(0f, Mathf.Cos(angle), Mathf.Sin(angle)) * (radius - .04f);
                Beam(wheel, "残存的辐条", Vector3.zero, end, new Vector2(.094f, .073f), timberDark);
            }
        }

        private void FracturedTimber(Transform parent, Vector3 from, Vector3 to, float width, float depth, Material material)
        {
            float y = (to - from).magnitude;
            float w = width * .5f;
            float d = depth * .5f;
            var verts = new[] {
                new Vector3(-w, 0f, -d), new Vector3(w, 0f, -d), new Vector3(w, 0f, d), new Vector3(-w, 0f, d),
                new Vector3(-w, y * .96f, -d), new Vector3(w * .71f, y, -d), new Vector3(w, y * .85f, d),
                new Vector3(-w * .77f, y * .92f, d), new Vector3(w * .05f, y * .89f, -.014f)
            };
            int[] faces = { 0,4,1, 1,4,5, 1,5,2, 2,5,6, 2,6,3, 3,6,7, 3,7,0, 0,7,4,
                            4,8,5, 5,8,6, 6,8,7, 7,8,4, 0,1,2, 0,2,3 };
            var uv = new[] { Vector2.zero, Vector2.right, Vector2.zero, Vector2.right, new Vector2(0f, y), new Vector2(1f,y),
                             new Vector2(0f,y), new Vector2(1f,y), new Vector2(.5f,y) };
            var timberPiece = Model(parent, "折裂的木料", MeshOf("折裂的断面", verts, faces, uv), material).transform;
            timberPiece.SetLocalPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, to - from));
        }

        private void ImpactField(float x, float z, float radiusX, float radiusZ, int count, float maxSize)
        {
            RubbleField(x, z, radiusX, radiusZ, count, maxSize);
            for (int i = 0; i < 4; i++)
            {
                float dx = x + Between(-radiusX * .56f, radiusX * .56f);
                float dz = z + Between(-radiusZ * .68f, radiusZ * .68f);
                float bearing = Between(0f, Mathf.PI * 2f);
                float length = Between(.3f, 1.45f);
                var at = new Vector3(dx, Elevation(dx, dz) + .04f, dz);
                var end = at + new Vector3(Mathf.Cos(bearing) * length, Between(.01f, .31f), Mathf.Sin(bearing) * length);
                FracturedTimber(battlefield, at, end, Between(.09f, .23f), Between(.065f, .14f), i % 2 == 0 ? timber : CharredWood);
            }
        }

        private void RubbleField(float x, float z, float radiusX, float radiusZ, int count, float maxSize)
        {
            if (debrisChip == null)
            {
                var verts = new[] { new Vector3(-.53f, -.34f, -.39f), new Vector3(.48f, -.26f, -.51f), new Vector3(.57f, -.36f, .35f),
                    new Vector3(-.38f, -.30f, .46f), new Vector3(-.43f, .17f, -.52f), new Vector3(.32f, .33f, -.24f),
                    new Vector3(.33f, .22f, .36f), new Vector3(-.32f,.34f,.41f), new Vector3(-.12f,.51f,-.05f) };
                int[] faces = { 0,4,1, 1,4,5, 1,5,2, 2,5,6, 2,6,3, 3,6,7, 3,7,0, 0,7,4, 4,8,5, 5,8,6, 6,8,7, 7,8,4 };
                debrisChip = MeshOf("错落的夯土与碎石", verts, faces);
            }

            var tone = Surface("#645046", null, .08f);
            var dark = Surface("#3d3832", null, .12f);
            for (int i = 0; i < count; i++)
            {
                float angle = Between(0f, Mathf.PI * 2f);
                float radius = Mathf.Sqrt((float)random.NextDouble());
                float dx = x + Mathf.Cos(angle) * radius * radiusX;
                float dz = z + Mathf.Sin(angle) * radius * radiusZ;
                float size = Between(.071f, maxSize) * Mathf.Lerp(1.10f, .74f, radius);
                var chip = Model(battlefield, "散落的夯土与碎石", debrisChip, i % 4 == 0 ? tone : i % 4 == 1 ? dark : stone);
                chip.transform.SetLocalPositionAndRotation(new Vector3(dx, Elevation(dx, dz) + size * .08f, dz),
                    Quaternion.Euler(Between(-26f, 26f), Between(0f, 360f), Between(-25f, 25f)));
                chip.transform.localScale = new Vector3(size * Between(.91f, 1.92f), size * Between(.45f, .93f), size);
                if (size < .30f)
                    chip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void LooseWreckage(float x, float z, float scale)
        {
            var site = Group(battlefield, "散落的铁木", new Vector3(x, Elevation(x, z), z));
            site.localRotation = Quaternion.Euler(0f, Between(0f, 360f), -4f);
            site.localScale = Vector3.one * scale;
            FracturedTimber(site, new Vector3(-.9f,.03f,-.18f), new Vector3(1.05f,.23f,.09f), .17f, .14f, CharredWood);
            FracturedTimber(site, new Vector3(-.71f,.04f,.45f), new Vector3(.88f,.16f,-.64f), .18f, .16f, timber);
            Ring(site, "松开的系带", new Vector3(-.2f,.05f,.48f), .19f, .022f, rope, false, 1.54f);
        }

        private void OverturnedStores(float x, float z, float yaw, int count)
        {
            var stores = Group(battlefield, "破裂货箱与散落包裹", new Vector3(x, Elevation(x, z), z));
            stores.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var sacking = Cloth("#62554a");
            var box = Box(stores, "掀翻的货箱", new Vector3(-.6f, .27f, .12f), new Vector3(.83f, .53f, .63f), timberDark);
            box.localRotation = Quaternion.Euler(29f, -15f, -23f);
            for (int i = 0; i < count; i++)
            {
                var at = new Vector3(Between(-1.25f, 1.5f), Between(.09f, .24f), Between(-.94f, .75f));
                if (i % 3 == 0)
                    Oval(stores, "摔落的包裹", at, new Vector3(Between(.45f,.8f), .3f, Between(.44f,.6f)), sacking);
                else
                    FracturedTimber(stores, at, at + new Vector3(Between(.23f,.81f), Between(-.08f,.14f), Between(-.38f,.36f)), .19f, .095f, timber);
            }
        }

        private void BurningRemnant(float x, float z, float scale, float seed)
        {
            var at = new Vector3(x, Elevation(x, z), z);
            var fire = Group(battlefield, "未熄的残骸", at);
            for (int piece = 0; piece < 7; piece++)
            {
                var left = new Vector3(Between(-.63f,-.14f), Between(.05f,.13f), Between(-.46f,.32f)) * scale;
                var right = new Vector3(Between(.14f,.69f), Between(.20f,.52f), Between(-.38f,.42f)) * scale;
                FracturedTimber(fire, left, right, .16f * scale, .15f * scale, CharredWood);
            }
            for (int flame = 0; flame < 4; flame++)
                SimpleFire(fire, new Vector3(Between(-.37f,.36f), Between(.01f,.21f), Between(-.31f,.35f)) * scale, Between(.60f,1.30f) * scale, false);
            if (z < 17f)
                Point(fire, "火光在泥地上的反照", new Vector3(0f, .55f, -.14f), "#f69755", 1.01f * scale, 3.9f * scale);
            AddAir(at + Vector3.up * .19f, 4.15f * scale, 5.6f * scale, .85f, seed, true);
        }
    }
}
