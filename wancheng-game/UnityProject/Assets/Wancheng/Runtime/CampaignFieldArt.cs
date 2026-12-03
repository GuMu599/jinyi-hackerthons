using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    public sealed class CampaignFieldArt
    {
        private readonly ChapterArtBuilder builder = new ChapterArtBuilder();
        public Transform Root { get; }
        public Material Wood => builder.CampaignWood;
        public Material DarkWood => builder.CampaignDarkWood;
        public Material Iron => builder.CampaignIron;
        public Material Stone => builder.CampaignStone;
        public Material Soil => builder.CampaignSoil;
        public Material Rope => builder.CampaignRope;

        internal CampaignFieldArt(Transform parent, string title, bool withBackdrop)
        {
            Root = builder.BuildCampaignField(parent, title, withBackdrop);
        }

        public Material Tint(string hex, float gloss = .2f) => builder.CampaignTint(hex, gloss);

        public Transform Group(string name, Vector3 position, Transform parent = null) =>
            ChapterArtBuilder.CampaignGroup(parent ? parent : Root, name, position);

        public Transform Box(string name, Vector3 position, Vector3 size, Material material, bool solid = false, Transform parent = null) =>
            ChapterArtBuilder.CampaignBox(parent ? parent : Root, name, position, size, material, solid);

        public Transform Beam(string name, Vector3 from, Vector3 to, Vector2 size, Material material, bool solid = false, Transform parent = null) =>
            ChapterArtBuilder.CampaignBeam(parent ? parent : Root, name, from, to, size, material, solid);

        internal Transform Figure(string name, Vector3 position, float yaw, string hex, int identity,
            bool shield = false, bool defender = false) => builder.CampaignFigure(name, position, yaw, hex, identity, shield, defender);

        internal Transform Civilian(string name, Vector3 position, float yaw, string hex, int identity, float height) =>
            builder.CampaignCivilian(name, position, yaw, hex, identity, height);

        internal Transform Shield(Transform parent, string name, Vector3 position) => builder.CampaignShield(parent, name, position);

        internal Transform Weapon(string key, string name, Transform parent, Vector3 position, Quaternion rotation) =>
            ChapterArtBuilder.ArmyWeapon(key, name, parent != null ? parent : Root, position, rotation);

        public Transform Flag(string name, Vector3 position, bool company = true) => builder.CampaignFlag(name, position, company);
        public Transform Cart(string name, Vector3 position) => builder.CampaignCart(name, position);
        internal void DressBank(Transform core) => builder.CampaignBank(core);
        internal void DressTimberStack(Transform core) => builder.CampaignTimberStack(core);
        internal void DressTrack(Vector3 a, Vector3 b, float width, Material tint, float height = .018f,
            System.Func<Vector3, float> groundHeight = null) =>
            builder.CampaignTrack(a, b, width, tint.color, height, groundHeight);
        internal void DressWheel(bool continuous) => builder.CampaignWheelApproach(continuous);
    }

    internal sealed partial class ChapterArtBuilder
    {
        internal Material CampaignWood => timber;
        internal Material CampaignDarkWood => timberDark;
        internal Material CampaignIron => iron;
        internal Material CampaignStone => stone;
        internal Material CampaignSoil => earth;
        internal Material CampaignRope => rope;

        internal Transform BuildCampaignField(Transform parent, string title, bool withBackdrop)
        {
            battlefield = Group(parent, title, Vector3.zero);
            PrepareMaterials();
            ApplyPhotographicSurfaces();
            if (!withBackdrop)
                return battlefield;
            Lighting();
            CampaignGround();
            Walls(campaign: true);
            CampaignOutskirts();
            for (int index = 0; index < 15; index++)
            {
                float distance = 8f + index * 5.8f;
                float side = index % 2 == 0 ? -1 : 1;
                float x = side * (25f + index % 3 * 3.1f);
                LooseWreckage(x, distance, .86f + index % 4 * .16f);
                if (index % 3 == 0)
                    BurningRemnant(x + side * 2.1f, distance + 1.2f, 1.05f, 17f + index * 3.3f);
                if (index % 4 == 0)
                    AddAir(new Vector3(x, .16f, distance + 2.3f), 17f, 1.45f, .19f, 3f + index, false);
            }
            return battlefield;
        }

        private void CampaignGround()
        {
            const int rows = 66;
            const int columns = 87;
            const float spacing = 3.25f;
            var vertices = new Vector3[rows * columns];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(rows - 1) * (columns - 1) * 6];
            int triangle = 0;
            Color wetSoil = ColorOf("#574d40");
            Color packedSoil = ColorOf("#8b7b66");
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                int index = z * columns + x;
                float wx = (x - (columns - 1) * .5f) * spacing;
                float wz = z * spacing - 34f;
                float tone = Mathf.PerlinNoise(wx * .095f + 12.4f, wz * .13f + 64.7f);
                float outer = Mathf.SmoothStep(0f, 1f, Mathf.Max((Mathf.Abs(wx) - 39.5f) / 27f, (wz - 94f) / 26f));
                float shoulder = Landform(wx, wz, 91f, 106f, 51f, 53f) * 10f + Landform(wx, wz, -87f, 82f, 56f, 56f) * 8.3f;
                float terrainY = outer * (shoulder + (Mathf.PerlinNoise(wx * .042f, wz * .064f) - .44f) * 2.6f);
                vertices[index] = new Vector3(wx, terrainY, wz);
                uv[index] = new Vector2(wx * .41f, wz * .41f);
                float churn = Mathf.PerlinNoise(wx * .28f + 32.4f, wz * .26f);
                colors[index] = Color.Lerp(wetSoil, packedSoil, tone * .71f + churn * .29f);
                colors[index].a = .09f + tone * churn * .45f;
                if (x == columns - 1 || z == rows - 1)
                    continue;
                indices[triangle++] = index;
                indices[triangle++] = index + columns;
                indices[triangle++] = index + 1;
                indices[triangle++] = index + 1;
                indices[triangle++] = index + columns;
                indices[triangle++] = index + columns + 1;
            }

            Mesh mesh = MeshOf("城外车道地表", vertices, indices, uv);
            mesh.colors = colors;
            mesh.RecalculateTangents();
            var shader = Shader.Find("Wancheng/Trail");
            Material material = shader != null ? new Material(shader) : earth;
            material.mainTexture = soilGrain;
            if (material.HasProperty("_BumpMap"))
                material.SetTexture("_BumpMap", photographicSoilNormal ?? TrailNormal(256));
            if (material.HasProperty("_Photographic"))
                material.SetFloat("_Photographic", photographicSoilNormal != null ? 1f : 0f);
            var floor = Model(battlefield, "车道底土", mesh, material);
            floor.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            floor.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        internal Material CampaignTint(string hex, float gloss) => Surface(hex, paperGrain, gloss);
        internal static Transform CampaignGroup(Transform parent, string name, Vector3 position) => Group(parent, name, position);
        internal static Transform CampaignBox(Transform parent, string name, Vector3 position, Vector3 size, Material mat, bool solid) =>
            Box(parent, name, position, size, mat, solid);
        internal static Transform CampaignBeam(Transform parent, string name, Vector3 from, Vector3 to, Vector2 size, Material mat, bool solid) =>
            Beam(parent, name, from, to, size, mat, solid);

        internal Transform CampaignFigure(string name, Vector3 position, float yaw, string hex, int identity, bool shield, bool defender) =>
            Soldier(battlefield, name, position, yaw, Cloth(hex), 1f, identity, shield, defender);

        internal Transform CampaignCivilian(string name, Vector3 position, float yaw, string hex, int identity, float height) =>
            Person(battlefield, name, position, yaw, Cloth(hex), height, identity, false);

        internal Transform CampaignShield(Transform parent, string name, Vector3 position) => DressShield(parent, name, position);

        internal Transform CampaignFlag(string name, Vector3 position, bool company)
        {
            if (company)
                return Flag(battlefield, name, position, CompanyFlagPoleHeight, 2.72f, 2.06f, "#29434f", 0, .43f);
            Transform banner = DetachmentFlag(name, position.x, position.z, DetachmentFlagPoleHeight, "#394653", "#b7aa91", 2, 1.9f, BannerMark.Vertical);
            banner.localPosition = position;
            return banner;
        }

        internal Transform CampaignCart(string name, Vector3 position)
        {
            Transform cart = AssembleCart(battlefield, position);
            cart.name = name;
            return cart;
        }
    }
}
