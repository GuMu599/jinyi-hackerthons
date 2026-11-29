// 手指握持层：生成「手指弯曲」片段与只作用于右手手指的 AvatarMask。
// 菜单：AnimLab / 5 · 生成握持层（片段 + 遮罩）
using UnityEditor;
using UnityEngine;

namespace JinYi.AnimLab.EditorTools
{
    public static class GripSetup
    {
        public const string ClipPath = "Assets/Animations/KeyClips/GripFingers.anim";
        public const string MaskPath = "Assets/Animations/KeyClips/GripMask.mask";

        static readonly string[] Fingers =
        {
            "RightHand.Index.1 Stretched", "RightHand.Index.2 Stretched", "RightHand.Index.3 Stretched",
            "RightHand.Middle.1 Stretched", "RightHand.Middle.2 Stretched", "RightHand.Middle.3 Stretched",
            "RightHand.Ring.1 Stretched", "RightHand.Ring.2 Stretched", "RightHand.Ring.3 Stretched",
            "RightHand.Little.1 Stretched", "RightHand.Little.2 Stretched", "RightHand.Little.3 Stretched"
        };

        static readonly string[] Thumb =
        {
            "RightHand.Thumb.1 Stretched", "RightHand.Thumb.2 Stretched", "RightHand.Thumb.3 Stretched"
        };

        public const string WristClipPath = "Assets/Animations/KeyClips/WristCarry.anim";
        public const string WristMaskPath = "Assets/Animations/KeyClips/WristMask.mask";

        /// <summary>
        /// 手腕偏移片段：给右手加一个恒定的手腕旋转，让「握杆轴」从下垂变成朝上，
        /// 这样矛既能贴着手握（对齐指根连线），又能立起来。
        /// 用加法层应用（只作用于 RightHand），不改原片段的其它动作。
        /// </summary>
        public static AnimationClip BuildWristClip(float frontBack)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(WristClipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                clip.name = "WristCarry";
                AssetDatabase.CreateAsset(clip, WristClipPath);
            }
            clip.frameRate = 30f;
            SetConstant(clip, "Right Hand Front-Back", frontBack);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        public static AvatarMask BuildWristMask()
        {
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(WristMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, WristMaskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        [MenuItem("AnimLab/5 · 生成握持层（片段 + 遮罩）", false, 5)]
        public static void Build()
        {
            BuildClip();
            BuildMask();
            AssetDatabase.SaveAssets();
            Debug.Log("[Grip] clip=" + ClipPath + " mask=" + MaskPath);
        }

        public static AnimationClip BuildClip()
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                clip.name = "GripFingers";
                AssetDatabase.CreateAsset(clip, ClipPath);
            }
            clip.frameRate = 30f;

            // 弯曲 = 负值（Stretched 正值是伸展）
            for (int i = 0; i < Fingers.Length; i++)
                SetConstant(clip, Fingers[i], -0.95f);
            for (int i = 0; i < Thumb.Length; i++)
                SetConstant(clip, Thumb[i], -0.75f);
            // 拇指稍微内收，抱住杆
            SetConstant(clip, "RightHand.Thumb.Spread", -0.4f);
            SetConstant(clip, "RightHand.Index.Spread", -0.2f);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void SetConstant(AnimationClip clip, string property, float value)
        {
            EditorCurveBinding binding = EditorCurveBinding.FloatCurve("", typeof(Animator), property);
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, value),
                new Keyframe(1f, value));
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        public static AvatarMask BuildMask()
        {
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, MaskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            EditorUtility.SetDirty(mask);
            return mask;
        }
    }
}
