using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Wancheng.Editor
{
    public static class TeammateLocomotionBake
    {
        private const string SourceAsset = "Assets/Wancheng/Art/TeammateLocomotion/UAL1_Standard.fbx";
        private const string OutputAsset = "Assets/Wancheng/Resources/TeammateLocomotion.json";
        private const string SourceCommit = "d782d96cd4a4ea97e75de6c28fc8e480f198892e";
        private const int SamplesPerSecond = 30;
        private const int FloatsPerFrame = 27;
        private static readonly Take[] Takes =
        {
            new Take("Idle_Loop", true), new Take("Walk_Loop", true, 1f),
            new Take("Jog_Fwd_Loop", true, 2.4f), new Take("Sprint_Loop", true, 3.3f),
            new Take("Walk_Formal_Loop", true, 1.35f), new Take("Idle_Talking_Loop", true),
            new Take("Push_Loop", true, 1.1f), new Take("Fixing_Kneeling", false),
            new Take("Sword_Idle", true), new Take("Sword_Attack", false), new Take("Hit_Chest", false)
        };

        private readonly struct Take
        {
            internal readonly string Name;
            internal readonly bool Loop;
            internal readonly float Speed;

            internal Take(string name, bool loop, float speed = 0f)
            {
                Name = name;
                Loop = loop;
                Speed = speed;
            }
        }

        [Serializable]
        private sealed class BakeData
        {
            public string sourceCommit;
            public ClipData[] clips;
        }

        [Serializable]
        private sealed class ClipData
        {
            public string name;
            public float duration;
            public float stride;
            public bool looping;
            public float[] samples;
        }

        [MenuItem("Wancheng/Bake Teammate Locomotion")]
        public static void Bake()
        {
            ConfigureImport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SourceAsset);
            var clips = AssetDatabase.LoadAllAssetsAtPath(SourceAsset).OfType<AnimationClip>().ToArray();
            if (!model)
                throw new InvalidOperationException("The CC0 locomotion model could not be imported.");

            var actor = UnityEngine.Object.Instantiate(model);
            try
            {
                var output = new BakeData { sourceCommit = SourceCommit, clips = new ClipData[Takes.Length] };
                Transform[] rig = actor.GetComponentsInChildren<Transform>(true);
                var bindPositions = rig.Select(bone => bone.localPosition).ToArray();
                var bindRotations = rig.Select(bone => bone.localRotation).ToArray();
                var bindScales = rig.Select(bone => bone.localScale).ToArray();
                Transform Bone(string name) => rig.Single(bone => bone.name == name);
                Vector3 up = (Bone("neck_01").position - Bone("pelvis").position).normalized;
                Vector3 toes = (Bone("ball_l").position - Bone("foot_l").position) +
                               (Bone("ball_r").position - Bone("foot_r").position);
                Vector3 forward = Vector3.ProjectOnPlane(toes, up).normalized;
                Vector3 positiveX = Vector3.Cross(forward, up).normalized;
                if (up.sqrMagnitude < .99f || forward.sqrMagnitude < .99f || positiveX.sqrMagnitude < .99f)
                    throw new InvalidOperationException("The source rig has no usable bind-pose basis.");

                Vector3 leftOffset = Bone("upperarm_l").position - Bone("upperarm_r").position;
                string negativeSide = Vector3.Dot(leftOffset, positiveX) < 0f ? "l" : "r";
                string positiveSide = negativeSide == "l" ? "r" : "l";
                var from = new Transform[FloatsPerFrame / 3];
                var to = new Transform[FloatsPerFrame / 3];

                void BindSide(string side, int index)
                {
                    from[index] = Bone("thigh_" + side);
                    to[index] = from[index + 1] = Bone("calf_" + side);
                    to[index + 1] = Bone("foot_" + side);
                    from[index + 2] = Bone("upperarm_" + side);
                    to[index + 2] = from[index + 3] = Bone("lowerarm_" + side);
                    to[index + 3] = Bone("hand_" + side);
                }

                from[0] = Bone("pelvis");
                to[0] = Bone("neck_01");
                BindSide(negativeSide, 1);
                BindSide(positiveSide, 5);
                Vector3 negativeArm = (to[3].position - from[3].position).normalized;
                Vector3 positiveArm = (to[7].position - from[7].position).normalized;
                if (Vector3.Dot(negativeArm, positiveX) > -.3f || Vector3.Dot(positiveArm, positiveX) < .3f)
                    throw new InvalidOperationException("The source rig does not agree with the inferred actor sides.");

                Debug.Log($"WANCHENG_LOCOMOTION_BASIS X={positiveX:F4} Y={up:F4} F={forward:F4} " +
                          $"negative-X={negativeSide} positive-X={positiveSide}");

                for (int index = 0; index < Takes.Length; index++)
                {
                    Take take = Takes[index];
                    string name = take.Name;
                    var clip = clips.Single(source => source.name == name);
                    if (clip.humanMotion || clip.isLooping != take.Loop || clip.length <= 0f)
                        throw new InvalidOperationException($"{name} must be imported as a Generic clip with loopTime={take.Loop}.");

                    for (int bone = 0; bone < rig.Length; bone++)
                    {
                        rig[bone].localPosition = bindPositions[bone];
                        rig[bone].localRotation = bindRotations[bone];
                        rig[bone].localScale = bindScales[bone];
                    }

                    int intervals = Mathf.Max(1, Mathf.CeilToInt(clip.length * SamplesPerSecond));
                    int frames = take.Loop ? Mathf.Max(2, intervals) : intervals + 1;
                    var samples = new float[frames * FloatsPerFrame];
                    for (int frame = 0; frame < frames; frame++)
                    {
                        float time = frame * clip.length / (take.Loop ? frames : frames - 1);
                        clip.SampleAnimation(actor, time);
                        for (int pair = 0; pair < from.Length; pair++)
                        {
                            Vector3 direction = (to[pair].position - from[pair].position).normalized;
                            if (direction.sqrMagnitude < .99f)
                                throw new InvalidOperationException($"{name} has an invalid bone direction at frame {frame}.");
                            int offset = frame * FloatsPerFrame + pair * 3;
                            samples[offset] = Vector3.Dot(direction, positiveX);
                            samples[offset + 1] = Vector3.Dot(direction, up);
                            samples[offset + 2] = -Vector3.Dot(direction, forward);
                        }
                    }

                    output.clips[index] = new ClipData
                    {
                        name = name,
                        duration = clip.length,
                        stride = clip.length * take.Speed,
                        looping = take.Loop,
                        samples = samples
                    };
                    Debug.Log($"WANCHENG_LOCOMOTION_CLIP {name} {clip.length:F3}s / {frames} frames");
                }

                Directory.CreateDirectory(Path.GetDirectoryName(OutputAsset));
                File.WriteAllText(OutputAsset, JsonUtility.ToJson(output));
                AssetDatabase.ImportAsset(OutputAsset, ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        private static void ConfigureImport()
        {
            var importer = AssetImporter.GetAtPath(SourceAsset) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException($"No model importer for {SourceAsset}.");

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            var sourceTakes = importer.defaultClipAnimations;
            var locomotion = new ModelImporterClipAnimation[Takes.Length];
            for (int index = 0; index < Takes.Length; index++)
            {
                string name = Takes[index].Name;
                var take = sourceTakes.Single(clip => clip.takeName == name || clip.takeName.EndsWith("|" + name, StringComparison.Ordinal));
                take.name = name;
                take.loopTime = Takes[index].Loop;
                locomotion[index] = take;
            }
            importer.clipAnimations = locomotion;
            importer.SaveAndReimport();
        }
    }
}
