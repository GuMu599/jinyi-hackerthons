using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wancheng
{
    internal sealed class ChapterDistantRanks : MonoBehaviour
    {
        private readonly struct Part
        {
            internal readonly Mesh Mesh;
            internal readonly Matrix4x4 Local;
            internal readonly float Stride;

            internal Part(Mesh mesh, Matrix4x4 local, float stride)
            {
                Mesh = mesh;
                Local = local;
                Stride = stride;
            }
        }

        private static readonly Vector3[] GroupOrigins =
        {
            new Vector3(-16f, .31f, -23f),
            new Vector3(29f, .31f, -15.5f),
            new Vector3(56f, .31f, -28f),
        };

        private const int MenPerGroup = 8;
        private readonly Matrix4x4[] poses = new Matrix4x4[GroupOrigins.Length * MenPerGroup];
        private readonly Matrix4x4[] draw = new Matrix4x4[GroupOrigins.Length * MenPerGroup];
        private readonly float[] gait = new float[GroupOrigins.Length * MenPerGroup];
        private List<Part> parts;
        private Material material;

        private void Start()
        {
            var source = Resources.Load<GameObject>("ArmySoldiers/LineInfantry");
            var atlas = Resources.Load<Texture2D>("ArmySoldiers/FriendlyAtlas");
            var shader = Shader.Find("Standard");
            if (source == null || atlas == null || shader == null || !SystemInfo.supportsInstancing)
            {
                enabled = false;
                return;
            }

            material = new Material(shader)
            {
                name = "城外远处队列",
                mainTexture = atlas,
                color = new Color(.73f, .75f, .71f),
                enableInstancing = true,
            };
            material.SetFloat("_Glossiness", .12f);
            parts = new List<Part>(14);
            Matrix4x4 sourceSpace = source.transform.worldToLocalMatrix;
            foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.name == "Crest")
                    continue;
                float stride = filter.name.Contains("Right") ? 1f : filter.name.Contains("Left") ? -1f : 0f;
                parts.Add(new Part(filter.sharedMesh, sourceSpace * filter.transform.localToWorldMatrix, stride));
            }
        }

        private void LateUpdate()
        {
            if (parts == null || parts.Count == 0)
                return;

            Matrix4x4 parent = transform.localToWorldMatrix;
            float time = Time.time;
            for (int group = 0; group < GroupOrigins.Length; group++)
            {
                float pace = time * .24f + group * .71f;
                var travel = new Vector3(Mathf.Sin(pace) * 2.0f, 0f, Mathf.Sin(pace * .66f) * 1.1f);
                float yaw = group == 0 ? 28f : group == 1 ? -31f : -46f;
                for (int member = 0; member < MenPerGroup; member++)
                {
                    int offset = group * MenPerGroup + member;
                    int row = member / 4;
                    int column = member % 4;
                    float phase = time * 5.5f + member * .59f + group * 2.1f;
                    gait[offset] = Mathf.Sin(phase);
                    Vector3 stance = GroupOrigins[group] + travel + new Vector3(
                        (column - 1.5f) * .97f + row * .24f,
                        .027f * Mathf.Abs(gait[offset]),
                        row * 1.8f + .18f * Mathf.Sin(member * 2.07f));
                    poses[offset] = parent * Matrix4x4.TRS(stance, Quaternion.Euler(0f, yaw + 10f * Mathf.Cos(pace), 0f),
                        Vector3.one * (.94f + member * .012f));
                }
            }

            foreach (Part part in parts)
            {
                for (int member = 0; member < poses.Length; member++)
                {
                    var shift = Matrix4x4.Translate(new Vector3(0f, 0f, gait[member] * .017f * part.Stride));
                    draw[member] = poses[member] * shift * part.Local;
                }

                for (int slice = 0; slice < part.Mesh.subMeshCount; slice++)
                    Graphics.DrawMeshInstanced(part.Mesh, slice, material, draw, draw.Length, null, ShadowCastingMode.Off, false);
            }
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
