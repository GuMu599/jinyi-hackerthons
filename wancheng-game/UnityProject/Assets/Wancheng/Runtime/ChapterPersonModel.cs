using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Wancheng
{
    [DefaultExecutionOrder(150)]
    internal sealed class ChapterPersonModel : MonoBehaviour
    {
        private sealed class JointPose
        {
            internal Transform Driver, Bone;
            internal Quaternion DriverRest, BoneRest;
            internal Vector3 DriverAxis, BoneAxis;
        }

        private readonly List<JointPose> poses = new List<JointPose>();
        private Transform visual, waist;
        private Vector3 visualRest;
        private float waistHeight;

        internal Renderer[] VisibleRenderers { get; private set; }
        internal string AssetKey { get; private set; }
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        internal static void Attach(Transform actor, string key, Color coat, Transform torso, Transform head,
                                    Transform[] arms, Transform[] forearms = null, Transform[] legs = null)
        {
            var model = Resources.Load<GameObject>("RevisedPeople/" + key);
            if (model == null)
                return;

            Renderer[] original = actor.GetComponentsInChildren<Renderer>();
            var mount = new GameObject("人物模型 · " + key).transform;
            mount.SetParent(actor, false);
            mount.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var instance = Instantiate(model, mount, false);
            foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            Transform[] nodes = instance.GetComponentsInChildren<Transform>(true);
            foreach (Transform node in nodes)
            {
                string name = node.name.Replace("-", "").Replace("_", "");
                if (name.StartsWith("attachrighthand", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("attachlefthand", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("garmentquiver", StringComparison.OrdinalIgnoreCase))
                    node.gameObject.SetActive(false);
            }

            Renderer[] replacement = instance.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(renderer => renderer.sharedMesh != null && renderer.bones.Length > 0).Cast<Renderer>().ToArray();
            Transform Find(string name) => Array.Find(nodes, node => node.name == name || node.name.EndsWith(":" + name, StringComparison.Ordinal));
            var spine = Find("Spine");
            var skull = Find("Head");
            if (replacement.Length == 0 || spine == null || skull == null || Find("RightArm") == null || Find("LeftArm") == null)
            {
                mount.gameObject.SetActive(false);
                Destroy(mount.gameObject);
                return;
            }

            // The source rigs are already authored in metres with their boot soles at the origin.
            TintClothing(replacement, coat);
            var binding = actor.gameObject.AddComponent<ChapterPersonModel>();
            binding.AssetKey = key;
            binding.visual = mount;
            binding.visualRest = mount.localPosition;
            binding.waist = torso;
            binding.waistHeight = torso.localPosition.y;
            binding.VisibleRenderers = replacement;
            binding.Link(torso, spine);
            binding.Link(head, skull);
            for (int side = 0; side < 2; side++)
            {
                // The gameplay actor faces local -Z. Anatomical right is on its negative-X side.
                string name = side == 0 ? "Right" : "Left";
                float outward = side == 0 ? -1f : 1f;
                var upperArm = Find(name + "Arm");
                var lowerArm = Find(name + "ForeArm");
                var hand = Find(name + "Hand");
                Vector3 upperAxis = forearms == null ? new Vector3(outward * .095f, -.239f, -.015f) : forearms[side].localPosition;
                Vector3 lowerAxis = new Vector3(outward * .006f, -.16f, -.11f);
                binding.Link(arms[side], upperArm, upperAxis, lowerArm);
                binding.Link(forearms == null ? arms[side] : forearms[side], lowerArm, lowerAxis, hand);
                if (legs != null)
                {
                    Transform shin = legs[side].GetChild(1);
                    var calf = Find(name + "Leg");
                    binding.Link(legs[side], Find(name + "UpLeg"), shin.localPosition, calf);
                    binding.Link(shin, calf, Vector3.down, Find(name + "Foot"));
                }
            }

            foreach (Renderer renderer in original)
                renderer.enabled = false;
            binding.ApplyPose();
        }

        private void Link(Transform driver, Transform bone, Vector3 driverAxis = default, Transform end = null)
        {
            if (driver == null || bone == null)
                return;

            Quaternion inverse = Quaternion.Inverse(transform.rotation);
            poses.Add(new JointPose
            {
                Driver = driver,
                Bone = bone,
                DriverRest = inverse * driver.rotation,
                BoneRest = inverse * bone.rotation,
                DriverAxis = driverAxis.normalized,
                BoneAxis = end == null ? Vector3.zero : bone.InverseTransformDirection(end.position - bone.position).normalized
            });
        }

        private void LateUpdate()
        {
            if (VisibleRenderers[0].enabled)
                ApplyPose();
        }

        private void ApplyPose()
        {
            visual.localPosition = visualRest + Vector3.up * (waist.localPosition.y - waistHeight);
            Quaternion actorRotation = transform.rotation;
            foreach (JointPose pose in poses)
            {
                Quaternion rest = actorRotation * pose.BoneRest;
                pose.Bone.rotation = pose.BoneAxis == Vector3.zero
                    ? pose.Driver.rotation * Quaternion.Inverse(pose.DriverRest) * pose.BoneRest
                    : Quaternion.FromToRotation(rest * pose.BoneAxis, pose.Driver.TransformDirection(pose.DriverAxis)) * rest;
            }
        }

        private static void TintClothing(Renderer[] renderers, Color coat)
        {
            var dye = new MaterialPropertyBlock();
            Color toned = Color.Lerp(coat, new Color(.48f, .45f, .40f), .32f);
            foreach (Renderer renderer in renderers)
            {
                string name = renderer.name.ToLowerInvariant();
                if (!name.Contains("tunic") && !name.Contains("cloth") && !name.Contains("sleeve") && !name.Contains("sash"))
                    continue;
                Material[] materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    Material material = materials[slot];
                    if (material == null || !material.HasProperty(ColorProperty))
                        continue;
                    dye.SetColor(ColorProperty, Color.Lerp(material.color, toned, name.Contains("sash") ? .54f : .29f));
                    renderer.SetPropertyBlock(dye, slot);
                }
            }
        }
    }
}
