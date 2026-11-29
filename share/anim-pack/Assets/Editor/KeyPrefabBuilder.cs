// 按键动作交付：每个键位一个 prefab，每个 prefab 里一个人物模型 + 只属于它的 Animator。
// 菜单：AnimLab / 构建 9 个键位 prefab
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace JinYi.AnimLab.EditorTools
{
    public static class KeyPrefabBuilder
    {
        const string FbxPath = "Assets/Models/Animations/UAL1_Standard.fbx";
        const string ModelPath = "Assets/Prefabs/Soldier_Spear.prefab";
        const string CtrlFolder = "Assets/Animations/KeyControllers";
        const string KeyFolder = "Assets/AnimLab/Keys";
        const string GuardClipPath = "Assets/Animations/KeyClips/GuardHold.anim";

        class KeyDef
        {
            public string Id;
            public KeyActionDemo.Mode Mode;
            public string ClipName;    // 该键位动作片段名（空则用下表默认）
            public string ClipFbx;     // 片段所在 FBX
            public bool Interact, Exert, Block, Shove, Dodge;
            public bool Shield;        // 该 prefab 是否亮出左手盾
            public string Note;
        }

        const string Ual2 = "Assets/Models/Animations/UAL2_Standard.fbx";
        const string Kq = "Assets/Models/Animations/KinemIQ/";

        static readonly KeyDef[] Keys =
        {
            new KeyDef { Id = "K01_W_前进",        Mode = KeyActionDemo.Mode.Walk,     Note = "静 → 走 → 静" },
            new KeyDef { Id = "K02_ASD_四向",      Mode = KeyActionDemo.Mode.Strafe,   Note = "A/D 转向移动" },
            new KeyDef { Id = "K03_Shift_疾走",    Mode = KeyActionDemo.Mode.Run,      Note = "走 → 跑" },
            new KeyDef { Id = "K04_E_互动",        Mode = KeyActionDemo.Mode.Interact, Interact = true, ClipName = "Armature|Chest_Open", ClipFbx = Ual2, Note = "开箱互动（UAL2 Chest_Open）" },
            new KeyDef { Id = "K05_Space_持续用力", Mode = KeyActionDemo.Mode.Exert,   Exert = true,    Note = "按住持续用力" },
            new KeyDef { Id = "K06_LMB_推挡",      Mode = KeyActionDemo.Mode.Shove,    Shove = true, ClipName = "Shield_-_bash_unity", ClipFbx = Kq + "Shield_-_bash_unity.fbx", Shield = true, Note = "盾击＝推挡（KinemIQ / CC0）" },
            new KeyDef { Id = "K07_RMB_格挡",      Mode = KeyActionDemo.Mode.Block,    Block = true, ClipName = "Block_-_with_the_shield_unity", ClipFbx = Kq + "Block_-_with_the_shield_unity.fbx", Shield = true, Note = "持盾格挡（KinemIQ / CC0）" },
            new KeyDef { Id = "K08_Ctrl_闪避",     Mode = KeyActionDemo.Mode.Dodge,    Dodge = true, ClipName = "Armature|Slide_Start", ClipFbx = Ual2, Note = "侧下滑步闪避（UAL2 Slide_Start）" },
            new KeyDef { Id = "K09_综合",          Mode = KeyActionDemo.Mode.Combo,    Block = true, Shove = true, Dodge = true, Note = "走→跑→格挡→盾击" },
            // 以下三条是下载素材里多出来的防守/冲刺动作，单独成 prefab 方便逐个验收
            new KeyDef { Id = "K10_上架",          Mode = KeyActionDemo.Mode.Block,    Block = true, ClipName = "Block_-_both_arms_high_unity", ClipFbx = Kq + "Block_-_both_arms_high_unity.fbx", Note = "双手上架（KinemIQ / ACCAD CC BY 3.0）" },
            new KeyDef { Id = "K11_下压",          Mode = KeyActionDemo.Mode.Block,    Block = true, ClipName = "Block_-_both_arms_low_unity", ClipFbx = Kq + "Block_-_both_arms_low_unity.fbx", Note = "双手下压（KinemIQ / ACCAD CC BY 3.0）" },
            new KeyDef { Id = "K12_盾冲",          Mode = KeyActionDemo.Mode.Shove,    Shove = true, ClipName = "Shield_-_dash_unity", ClipFbx = Kq + "Shield_-_dash_unity.fbx", Shield = true, Note = "盾冲（KinemIQ / CC0）" }
        };

        [MenuItem("AnimLab/构建 9 个键位 prefab", false, 0)]
        public static void BuildAll()
        {
            EnsureFolder("Assets/AnimLab");
            EnsureFolder(KeyFolder);
            EnsureFolder("Assets/Animations");
            EnsureFolder(CtrlFolder);

            int built = 0;
            for (int i = 0; i < Keys.Length; i++)
            {
                KeyDef k = Keys[i];
                string ctrlPath = CtrlFolder + "/" + k.Id + ".controller";
                AnimatorController ctrl = BuildController(ctrlPath, k);
                CreatePrefab(k, ctrl);
                built++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[KeyPrefab] built " + built + " key prefabs -> " + KeyFolder);
        }

        // ———————— 控制器 ————————

        static AnimatorController BuildController(string path, KeyDef key)
        {
            AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            if (key.Interact) ctrl.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            if (key.Exert) ctrl.AddParameter("Exert", AnimatorControllerParameterType.Bool);
            if (key.Block) ctrl.AddParameter("Block", AnimatorControllerParameterType.Bool);
            if (key.Shove) ctrl.AddParameter("Shove", AnimatorControllerParameterType.Trigger);
            if (key.Dodge) ctrl.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            sm.name = "Base Layer";

            // 移动：静 → 走 → 快走 → 跑，Speed 连续驱动
            AnimatorState loco = sm.AddState("Locomotion", new Vector3(300, 120, 0));
            BlendTree tree = new BlendTree();
            tree.name = "LocomotionBlend";
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            AnimationClip idleLoop = LoopCopy(Clip("Armature|Idle_Loop"), "loco", true);
            AnimationClip walkLoop = LoopCopy(Clip("Armature|Walk_Loop"), "loco", true);
            tree.AddChild(idleLoop, 0f);
            tree.AddChild(walkLoop, 1.0f);
            AnimationClip jogLoop = LoopCopy(Clip("Armature|Jog_Fwd_Loop"), "loco", true);
            AnimationClip sprintLoop = LoopCopy(Clip("Armature|Sprint_Loop"), "loco", true);
            DampBodyTwist(jogLoop, 1.0f);
            DampBodyTwist(sprintLoop, 0.6f);
            // 扭转总量保留 40%，沿脊柱按 25/45/30 铺开（Sprint）；Jog 更小
            RedistributeTwist(jogLoop, 0.55f, 0.25f, 0.45f, 0.30f);
            RedistributeTwist(sprintLoop, 0.40f, 0.25f, 0.45f, 0.30f);
            // 骨盆/整身旋转偏差压到 50%（Sprint）与 65%（Jog）
            DampRootRotation(jogLoop, 0.65f);
            DampRootRotation(sprintLoop, 0.50f);
            // 手腕常量偏置：让枪从「尖朝地」抬起来，而矛仍贴在握杆轴上
            float wristDeg = 0f;   // 不做手腕偏移：矛严格贴握杆轴，方向与手一致
            OffsetHandRotation(idleLoop, wristDeg);
            OffsetHandRotation(walkLoop, wristDeg);
            OffsetHandRotation(jogLoop, wristDeg);
            OffsetHandRotation(sprintLoop, wristDeg);
            tree.AddChild(jogLoop, 2.4f);
            tree.AddChild(sprintLoop, 3.3f);
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            loco.motion = tree;
            sm.defaultState = loco;

            if (key.Interact) AddAction(sm, ctrl, loco, "Interact", ActionClip(key, "Armature|Interact"), 0.10f, 0.15f, true);
            if (key.Exert) AddAction(sm, ctrl, loco, "Exert", LoopCopy(ActionClip(key, "Armature|Push_Loop"), "exert"), 0.18f, 0.22f, false);
            if (key.Shove) AddAction(sm, ctrl, loco, "Shove", ActionClip(key, "Armature|Sword_Attack"), 0.08f, 0.15f, true);
            if (key.Dodge) AddAction(sm, ctrl, loco, "Dodge", ActionClip(key, "Armature|Roll"), 0.06f, 0.18f, true);
            if (key.Block)
            {
                AnimationClip guard = ActionClip(key, null);
                if (guard == null) guard = AssetDatabase.LoadAssetAtPath<AnimationClip>(GuardClipPath);
                AddAction(sm, ctrl, loco, "Block", LoopCopy(guard, "block"), 0.15f, 0.20f, false);
            }

            AddGripLayer(ctrl);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>加一个动作状态，并接「Locomotion ↔ 动作」两条过渡。</summary>
        static void AddAction(AnimatorStateMachine sm, AnimatorController ctrl, AnimatorState loco,
            string name, AnimationClip clip, float inDur, float outDur, bool oneShot)
        {
            AnimatorState s = sm.AddState(name, new Vector3(560, 120 + sm.states.Length * 70, 0));
            s.motion = clip;

            AnimatorStateTransition into = loco.AddTransition(s);
            into.hasExitTime = false;
            into.exitTime = 0f;
            into.duration = inDur;
            into.hasFixedDuration = true;
            into.AddCondition(oneShot ? AnimatorConditionMode.If : AnimatorConditionMode.If, 0f, name);

            AnimatorStateTransition back = s.AddTransition(loco);
            if (oneShot)
            {
                back.hasExitTime = true;
                back.exitTime = 1.0f;
                back.duration = outDur;
                back.hasFixedDuration = true;
            }
            else
            {
                back.hasExitTime = false;
                back.exitTime = 0f;
                back.duration = outDur;
                back.hasFixedDuration = true;
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, name);
            }
        }

        /// <summary>
        /// 给右手手腕加一个旋转偏移（绕手骨本地 Y 轴，也就是前臂轴，即「拧腕」）。
        ///
        /// 矛必须贴在「握杆轴」上（指根连线），否则看着像穿过手；而素材里手腕下垂会让枪尖朝地。
        /// Unity 人形没有 "Hand Front-Back" 这条肌肉，手腕是 `RightHandQ` 四元数，
        /// 所以这里把每条采样乘上一个固定的偏移四元数再写回。
        /// </summary>
        static void OffsetHandRotation(AnimationClip clip, float angleDeg)
        {
            if (clip == null || Mathf.Approximately(angleDeg, 0f)) return;
            AnimationCurve cx = CurveOf(clip, "RightHandQ.x");
            AnimationCurve cy = CurveOf(clip, "RightHandQ.y");
            AnimationCurve cz = CurveOf(clip, "RightHandQ.z");
            AnimationCurve cw = CurveOf(clip, "RightHandQ.w");
            if (cx == null || cy == null || cz == null || cw == null) return;

            Quaternion offset = Quaternion.AngleAxis(angleDeg, Vector3.up);
            const int N = 64;
            float len = clip.length;
            Keyframe[] kx = new Keyframe[N + 1];
            Keyframe[] ky = new Keyframe[N + 1];
            Keyframe[] kz = new Keyframe[N + 1];
            Keyframe[] kw = new Keyframe[N + 1];
            for (int s = 0; s <= N; s++)
            {
                float t = len * s / N;
                Quaternion q = new Quaternion(cx.Evaluate(t), cy.Evaluate(t), cz.Evaluate(t), cw.Evaluate(t));
                Quaternion nq = offset * q;
                kx[s] = new Keyframe(t, nq.x);
                ky[s] = new Keyframe(t, nq.y);
                kz[s] = new Keyframe(t, nq.z);
                kw[s] = new Keyframe(t, nq.w);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RightHandQ.x"), new AnimationCurve(kx));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RightHandQ.y"), new AnimationCurve(ky));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RightHandQ.z"), new AnimationCurve(kz));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RightHandQ.w"), new AnimationCurve(kw));
            EditorUtility.SetDirty(clip);
        }

        /// <summary>第三层：只作用于右手手腕的偏移层（Additive，权重 1）。</summary>
        static void AddWristLayer(AnimatorController ctrl)
        {
            AnimationClip offset = EditorTools.GripSetup.BuildWristClip(0.55f);
            AvatarMask mask = EditorTools.GripSetup.BuildWristMask();
            if (offset == null || mask == null) return;

            ctrl.AddLayer("Wrist");
            AnimatorControllerLayer layer = ctrl.layers[ctrl.layers.Length - 1];
            layer.name = "Wrist";
            layer.avatarMask = mask;
            layer.blendingMode = AnimatorLayerBlendingMode.Additive;
            layer.defaultWeight = 1f;
            AnimatorStateMachine sm = layer.stateMachine;
            AnimatorState st = sm.AddState("Wrist");
            st.motion = offset;
            sm.defaultState = st;
        }
        /// <summary>第二层：只作用于右手手指的握持层（Override，权重 1）。</summary>
        static void AddGripLayer(AnimatorController ctrl)
        {
            AnimationClip grip = EditorTools.GripSetup.BuildClip();
            AvatarMask mask = EditorTools.GripSetup.BuildMask();
            if (grip == null || mask == null) return;

            ctrl.AddLayer("Grip");
            AnimatorControllerLayer layer = ctrl.layers[ctrl.layers.Length - 1];
            layer.name = "Grip";
            layer.avatarMask = mask;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            layer.defaultWeight = 1f;

            AnimatorStateMachine sm = layer.stateMachine;
            AnimatorState st = sm.AddState("Grip");
            st.motion = grip;
            sm.defaultState = st;
        }

        static AnimationClip Clip(string clipName)
        {
            return ClipFrom(FbxPath, clipName);
        }

        /// <summary>
        /// 生成「循环副本」。FBX 里的片段是只读子资产、且 loopTime=false，
        /// 直接在状态机里用会导致播一次就停在末帧（看起来只交替一次、剩下时间在滑）。
        /// 这里把曲线与设置复制出来，只把 loopTime 改成 true，存成工程内资产。
        /// </summary>
        static AnimationClip LoopCopy(AnimationClip src, string tag, bool rebuild = false)
        {
            if (src == null) return null;
            string safe = src.name.Replace("Armature|", "").Replace("/", "_");
            string assetPath = "Assets/Animations/KeyClips/Loop_" + tag + "_" + safe + ".anim";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (existing != null && !rebuild) return existing;
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);

            AnimationClip dst = new AnimationClip();
            dst.name = "Loop_" + tag + "_" + safe;
            dst.frameRate = src.frameRate;

            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(src);
            for (int i = 0; i < bindings.Length; i++)
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(src, bindings[i]);
                if (curve != null) AnimationUtility.SetEditorCurve(dst, bindings[i], curve);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(src);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(dst, settings);
            dst.wrapMode = WrapMode.Loop;

            AssetDatabase.CreateAsset(dst, assetPath);
            AssetDatabase.SaveAssets();
            return dst;
        }

        /// <summary>
        /// 压低「核心摆动 / 转头」曲线。
        ///
        /// 疾跑片段里 `UpperChest Twist Left-Right` 的幅度是 2.422（肌肉量程满格 ±1.2），
        /// 上胸两侧都拧到极限，跑起来整个躯干在甩；`Head/Neck Turn` 再叠加 ±0.4 的转头。
        /// 这里按曲线名分别缩放，作用在循环副本上（运行时改骨骼会被动画覆盖，实测无效）。
        /// </summary>
        static void DampBodyTwist(AnimationClip clip, float factor)
        {
            if (clip == null) return;
            // 名称 -> 该曲线的缩放系数（乘在 factor 上做二次微调）
            string[] names =
            {
                "UpperChest Left-Right",
                "Chest Left-Right",
                "Spine Left-Right",
                "Neck Turn Left-Right",
                "Head Turn Left-Right",
                "Left Upper Leg Twist In-Out",
                "Right Upper Leg Twist In-Out",
                "Left Lower Leg Twist In-Out",
                "Right Lower Leg Twist In-Out",
                "Left Foot Twist In-Out",
                "Right Foot Twist In-Out"
            };
            float[] scale =
            {
                0.30f,   // UpperChest 侧倾
                0.30f,   // Chest 侧倾
                0.60f,   // Spine 侧倾
                0.45f,   // Neck 转头
                0.45f,   // Head 转头
                0.08f,   // 左大腿内旋（腿要直着往前）
                0.08f,   // 右大腿内旋
                0.15f,   // 左小腿内旋
                0.15f,   // 右小腿内旋
                0.12f,   // 左脚内旋
                0.12f    // 右脚内旋
            };

            for (int n = 0; n < names.Length; n++)
            {
                EditorCurveBinding b = EditorCurveBinding.FloatCurve("", typeof(Animator), names[n]);
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, b);
                if (curve == null) continue;
                float k = factor * scale[n];
                Keyframe[] keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    Keyframe kf = keys[i];
                    kf.value *= k;
                    keys[i] = kf;
                }
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(keys));
                EditorUtility.SetDirty(clip);
            }
        }

        /// <summary>
        /// 躯干扭转重新分配。
        ///
        /// 源片段把整段躯干扭转全堆在 `UpperChest`（幅度 2.42，肌肉量程 ±1.2 顶满），
        /// 而 `Spine` / `Chest` 的 twist 是 0 —— 扭转集中在一个关节上，视觉上就是「上下半天拧」。
        /// 人体是沿脊柱分段的：这里把三段合成一个总量，再按 spine/chest/upper 的份额重新铺开，
        /// 总量乘 totalScale 控制幅度。
        /// </summary>
        static void RedistributeTwist(AnimationClip clip, float totalScale, float spineShare, float chestShare, float upperShare)
        {
            if (clip == null) return;
            string[] names = { "Spine Twist Left-Right", "Chest Twist Left-Right", "UpperChest Twist Left-Right" };
            AnimationCurve[] src = new AnimationCurve[3];
            for (int i = 0; i < 3; i++)
                src[i] = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), names[i]));

            const int N = 64;
            float len = clip.length;
            float[] total = new float[N + 1];
            for (int s = 0; s <= N; s++)
            {
                float t = len * s / N;
                float sum = 0f;
                for (int i = 0; i < 3; i++)
                {
                    if (src[i] != null) sum += src[i].Evaluate(t);
                }
                total[s] = sum * totalScale;
            }

            float[] share = { spineShare, chestShare, upperShare };
            for (int i = 0; i < 3; i++)
            {
                Keyframe[] keys = new Keyframe[N + 1];
                for (int s = 0; s <= N; s++) keys[s] = new Keyframe(len * s / N, total[s] * share[i]);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), names[i]), new AnimationCurve(keys));
            }
            EditorUtility.SetDirty(clip);
        }

        static AnimationCurve CurveOf(AnimationClip clip, string name)
        {
            return AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), name));
        }

        /// <summary>
        /// 阻尼整身旋转（RootQ）。
        ///
        /// 骨盆的左右甩来自 `RootQ`（Humanoid 的 body rotation）：Sprint_Loop 里骨盆 yaw 摆 ±20–25°、
        /// roll 摆 ±25°，人体跑步大约是 yaw 8–15°、roll 5–8°。这里把 RootQ 相对「周期平均值」的
        /// 偏差角按 k 缩放，再写回四元数四条曲线。
        /// </summary>
        static void DampRootRotation(AnimationClip clip, float k)
        {
            if (clip == null) return;
            AnimationCurve cx = CurveOf(clip, "RootQ.x");
            AnimationCurve cy = CurveOf(clip, "RootQ.y");
            AnimationCurve cz = CurveOf(clip, "RootQ.z");
            AnimationCurve cw = CurveOf(clip, "RootQ.w");
            if (cx == null || cy == null || cz == null || cw == null) return;

            const int N = 64;
            float len = clip.length;
            Quaternion[] q = new Quaternion[N + 1];
            for (int s = 0; s <= N; s++)
            {
                float t = len * s / N;
                q[s] = new Quaternion(cx.Evaluate(t), cy.Evaluate(t), cz.Evaluate(t), cw.Evaluate(t));
            }

            // 对齐双覆盖，再求平均作为参考姿态
            for (int s = 0; s <= N; s++)
            {
                if (Quaternion.Dot(q[s], q[0]) < 0f) q[s] = new Quaternion(-q[s].x, -q[s].y, -q[s].z, -q[s].w);
            }
            Vector4 sum = Vector4.zero;
            for (int s = 0; s <= N; s++) sum += new Vector4(q[s].x, q[s].y, q[s].z, q[s].w);
            Quaternion refQ = new Quaternion(sum.x, sum.y, sum.z, sum.w).normalized;
            Quaternion invRef = Quaternion.Inverse(refQ);

            Keyframe[] kx = new Keyframe[N + 1];
            Keyframe[] ky = new Keyframe[N + 1];
            Keyframe[] kz = new Keyframe[N + 1];
            Keyframe[] kw = new Keyframe[N + 1];
            for (int s = 0; s <= N; s++)
            {
                Quaternion d = q[s] * invRef;
                if (d.w < 0f) d = new Quaternion(-d.x, -d.y, -d.z, -d.w);
                float ang;
                Vector3 axis;
                d.ToAngleAxis(out ang, out axis);
                if (ang > 180f) ang -= 360f;
                Quaternion dn = Quaternion.AngleAxis(ang * k, axis);
                Quaternion nq = dn * refQ;

                float t = len * s / N;
                kx[s] = new Keyframe(t, nq.x);
                ky[s] = new Keyframe(t, nq.y);
                kz[s] = new Keyframe(t, nq.z);
                kw[s] = new Keyframe(t, nq.w);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ.x"), new AnimationCurve(kx));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ.y"), new AnimationCurve(ky));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ.z"), new AnimationCurve(kz));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ.w"), new AnimationCurve(kw));
            EditorUtility.SetDirty(clip);
        }

        /// <summary>按 prefab 的配置找片段：优先用 KeyDef 指定的 FBX/片段名。</summary>
        static AnimationClip ActionClip(KeyDef key, string fallbackName)
        {
            string fbx = string.IsNullOrEmpty(key.ClipFbx) ? FbxPath : key.ClipFbx;
            string name = string.IsNullOrEmpty(key.ClipName) ? fallbackName : key.ClipName;
            if (string.IsNullOrEmpty(name)) return null;
            return ClipFrom(fbx, name);
        }

        static AnimationClip ClipFrom(string fbx, string clipName)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(fbx);
            for (int i = 0; i < all.Length; i++)
            {
                AnimationClip c = all[i] as AnimationClip;
                if (c != null && c.name == clipName) return c;
            }
            Debug.LogError("[KeyPrefab] " + fbx + " 里找不到片段 " + clipName);
            return null;
        }

        // ———————— prefab ————————

        static void CreatePrefab(KeyDef key, AnimatorController ctrl)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError("[KeyPrefab] 模型缺失: " + ModelPath);
                return;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = key.Id;
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;

            Animator anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.GetComponentInChildren<Animator>();
            if (anim == null)
            {
                Debug.LogError("[KeyPrefab] " + key.Id + " 上找不到 Animator");
            }
            else
            {
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
            }

            if (inst.GetComponent<FootGrounder>() == null)
            {
                Animator footAnim = inst.GetComponentInChildren<Animator>();
                if (footAnim != null && footAnim.avatar != null && footAnim.avatar.isHuman)
                {
                    inst.AddComponent<FootGrounder>();
                }
            }

            KeyActionDemo demo = inst.GetComponent<KeyActionDemo>();
            if (demo == null) demo = inst.AddComponent<KeyActionDemo>();
            demo.mode = key.Mode;

            // 用盾的键位：亮出左手盾，并把右手矛收掉（矛挂在 hand_r 下）
            Transform handL = inst.transform.Find("Armature/root/pelvis/spine_01/spine_02/spine_03/clavicle_l/upperarm_l/lowerarm_l/hand_l");
            if (handL != null)
            {
                Transform shield = handL.Find("ShieldInHand");
                if (shield != null)
                {
                    shield.gameObject.SetActive(key.Shield);
                }
            }
            if (key.Shield)
            {
                Transform handR = inst.transform.Find("Armature/root/pelvis/spine_01/spine_02/spine_03/clavicle_r/upperarm_r/lowerarm_r/hand_r");
                if (handR != null)
                {
                    Transform spear = handR.Find("SpearInHand");
                    if (spear != null)
                    {
                        spear.gameObject.SetActive(false);
                    }
                }
            }

            string path = KeyFolder + "/" + key.Id + ".prefab";
            // 覆盖已存在的 prefab 会保留旧的嵌套覆盖（控制器引用会悬空），必须先删
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                UnityEditor.AssetDatabase.DeleteAsset(path);
            }
            PrefabUtility.SaveAsPrefabAsset(inst, path);
            Object.DestroyImmediate(inst);
            Debug.Log("[KeyPrefab] " + path + "  (" + key.Mode + ")");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
