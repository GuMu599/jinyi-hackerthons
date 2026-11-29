# 锦衣 · 长矛动作包

一套可**直接套用**的第三人称长矛动作资源：模型 + 12 个键位动作预设 + 控制器 + 脚本 + 演示视频。

在 Unity / Tuanjie **2022.3.61t15（URP 14.1.0）** 上验证通过。人形骨骼用 Humanoid 重定向，理论上 2021.3+ 都能用。

---

## 一、三步用起来

1. **合并资源**：把本包里的 `Assets/` 整个合并进你的 Unity 工程 `Assets/`（保持同名目录，`.meta` 一定要一起拷——GUID 引用靠它，漏了就全断）。
2. **打开预设**：`Assets/AnimLab/Keys/` 下有 12 个预设，每个对应一个按键动作。双击任意一个看层级，直接拖进场景 **Play** 就能看到动作（预设自带演示脚本，会自动演示「静→动→静」）。
3. **看效果**：先放 `Videos/K00_全部键位总览.mp4`，12 个动作依次播放，54 秒看完。

> 预设里没有相机和灯，需要你在场景里自己放一个 Camera 和 Directional Light。地面随便给个 Plane 即可。

---

## 二、目录与文件用途

```
anim-pack/
├─ README.md                  ← 本文件
├─ LICENSE.md                 ← 素材许可与出处
├─ Docs/
│  └─ 14-键位动作与录屏清单.md ← 完整设计记录（24 节）
├─ Assets/                    ← 合并进你的工程
│  ├─ AnimLab/Keys/           ← 12 个键位预设（入口）
│  ├─ Animations/
│  │  ├─ KeyControllers/      ← 12 个 AnimatorController + 1 个录制用
│  │  └─ KeyClips/            ← 循环副本、握持层、格挡保持等片段
│  ├─ Models/                 ← 人物模型、长矛、动作素材
│  ├─ Prefabs/                ← 已配好握持的士兵预设（持矛 / 持盾）
│  ├─ Scripts/AnimLab/        ← 运行时脚本（演示、脚贴地、录制）
│  ├─ Editor/                 ← 编辑器脚本（重建预设、录制、握点自动贴合）
│  └─ Terrain/                ← 录制用的棋盘地面材质
└─ Videos/                    ← 12 条动作视频 + 总览 + 握持特写
```

> `Docs/14-键位动作与录屏清单.md` 是**按键方案 / 移动方案 / 步态数据 / 握持算法**的完整设计记录，共 24 节，包括每一步的实测数字与踩坑原因。想知道「为什么这么调」，看它。

### `Assets/AnimLab/Keys/` — 12 个键位预设（主要入口）

每个预设 = 一个 `Soldier_Spear` 实例 + 专属 Animator + `KeyActionDemo` + `FootGrounder`。
把它们拖进场景 Play 就会自动演示，不需要写代码。

| 文件 | 按键 | 演示的状态 |
|---|---|---|
| `K01_W_前进.prefab` | W / A / S / D | 走（静→动→静） |
| `K02_ASD_四向.prefab` | A / S / D | 四向平移 |
| `K03_Shift_疾走.prefab` | 左 Shift | 走→跑→回落 |
| `K04_E_互动.prefab` | E | 开箱互动 |
| `K05_Space_持续用力.prefab` | Space（按住） | 推 |
| `K06_LMB_推挡.prefab` | 鼠标左键 | 盾击推挡 |
| `K07_RMB_格挡.prefab` | 鼠标右键（按住） | 持盾格挡 |
| `K08_Ctrl_闪避.prefab` | Ctrl | 滑步闪避 |
| `K09_综合.prefab` | 连招 | 推挡 / 闪避 / 格挡串起来 |
| `K10_上架.prefab` | 上架 | 双臂高位格挡 |
| `K11_下压.prefab` | 下压 | 双臂低位格挡 |
| `K12_盾冲.prefab` | 盾冲 | 持盾冲刺 |

### `Assets/Animations/KeyControllers/` — Animator 控制器

每个键位一个控制器，结构都一样：

- **Layer 0 `Base`**：`Locomotion` 混合树 + 该键位的动作状态。混合树按 `Speed` 浮点参数混合四段：
  | 阈值 | 片段 | 对应速度 |
  |---|---|---|
  | 0 | `Loop_loco_Idle_Loop` | 站 |
  | 1.0 | `Loop_loco_Walk_Loop` | 1.0 m/s |
  | 2.4 | `Loop_loco_Jog_Fwd_Loop` | 2.4 m/s |
  | 3.3 | `Loop_loco_Sprint_Loop` | 3.3 m/s |
- **Layer 1 `Grip`**：只作用于右手手指的握持层（`AvatarMask` = RightFingers，Override，权重 1），让手指始终是握拳。
- `_PackPlay.controller`：录制素材预览用的单状态控制器，可忽略。

### `Assets/Animations/KeyClips/` — 片段

| 文件 | 用途 |
|---|---|
| `Loop_loco_*.anim` | **循环副本**。原始 FBX 里的片段 `loopTime=false`，直接用会「播一次就定格」，所以把它们复制出来只改 `loopTime=true`。 |
| `Loop_exert_*.anim` / `Loop_block_*.anim` | 按住类动作（推、格挡）的循环副本 |
| `GripFingers.anim` + `GripMask.mask` | 右手指节弯曲（握持层用），`Stretched=-0.95` |
| `GuardHold.anim` / `Loop_block_GuardHold.anim` | 手搓的格挡保持姿态 |
| `WristCarry.anim` / `WristMask.mask` | 早期尝试的手腕偏移，最终方案没用到，可删 |

### `Assets/Models/`

| 路径 | 是什么 |
|---|---|
| `Animations/UAL1_Standard.fbx` | 人物模型 + 44 条基础动作（Idle/Walk/Jog/Sprint/Sword/Punch…），Humanoid，65 根骨 |
| `Animations/UAL2_Standard.fbx` | 第二套动作（开箱 `Chest_Open`、滑步 `Slide_Start` 等） |
| `Animations/KinemIQ/*.fbx` | 8 条单条动捕片段（盾击、格挡、盾冲、双臂格挡） |
| `Spear/Spear.obj` + 贴图 | 长矛网格，**26.4 万顶点**，长 **1.197 m**，本地长轴为 **Y** |

### `Assets/Prefabs/`

| 文件 | 用途 |
|---|---|
| `Soldier_Spear.prefab` | 士兵 + 已绑好的长矛（`hand_r/SpearInHand`）。12 个键位预设都是它的实例。 |
| `Soldier_Shield.prefab` | 士兵 + 盾（`hand_l/ShieldInHand`），推挡/格挡/盾冲用 |

### `Assets/Scripts/AnimLab/` — 运行时

| 文件 | 用途 | 关键参数 |
|---|---|---|
| `KeyActionDemo.cs` | 预设自带的演示脚本：按模式自动走「静→动→静」并驱动位移与 `Speed` | `walkSpeed=1.0` `runSpeed=3.3` |
| `FootGrounder.cs` | 脚部贴地：`OnAnimatorIK` 里按脚踝离地高度做 IK 锁地 | `soleOffset=0.075` `lockHeight=0.16` |
| `KeyVideoRecorder.cs` | 逐帧录制（PNG 序列 + `timeline.json`） | `1920×1080 @ 60fps` |
| `KeyVideoDirector.cs` | 批量录制 12 个键位 | — |
| `KeyVideoCam.cs` | 录制机位（软跟随，前侧 3/4） | `offset (3.4, 1.45, 2.8)` |
| `PackVideoDirector.cs` | 把一整个素材包逐条录成预览视频 | — |

### `Assets/Editor/` — 编辑器工具

| 文件 | 菜单 | 用途 |
|---|---|---|
| `KeyPrefabBuilder.cs` | `AnimLab/1` | **重建 12 个控制器与预设**。改了模型/片段/握持后跑这个 |
| `KeyVideoRun.cs` | `AnimLab/3` | 录制 12 条键位视频 |
| `PackVideoRun.cs` | `AnimLab/4a/4b` | 录制 UAL1 / UAL2 全量动作预览 |
| `GripSetup.cs` | `AnimLab/5` | 生成握持层片段与遮罩 |
| `GripAutoFit.cs` | `AnimLab/6` | **自动把长矛贴到手上**：掌内质心 + 掌面法线 −4 mm + 矛头朝前 |

### `Videos/`

| 文件 | 内容 |
|---|---|
| `K00_全部键位总览.mp4` | 12 个动作拼接，59.6 s，1920×1080 / 60fps |
| `K01`–`K12_*.mp4` | 单条动作，每条 3–8 s |
| `K01_握持特写.mp4` | 手部放大 2 倍，用来看握持细节 |

---

## 三、想改的话，看这几处

| 想改什么 | 改哪里 |
|---|---|
| 走/跑速度 | `KeyActionDemo.walkSpeed / runSpeed`，同时要和混合树阈值一致（1.0 / 2.4 / 3.3）否则脚会打滑 |
| 长矛握的位置/角度 | `GripAutoFit.OffsetAlongPalmNormal`（−0.004 = 沿掌面法线内 4 mm），然后跑菜单 `AnimLab/6` |
| 脚离地高度 | `FootGrounder.soleOffset`（踝骨到脚底的距离） |
| 转头幅度 | `KeyPrefabBuilder.DampBodyTwist` 里 `Neck/Head Turn` 的系数 |
| 躯干扭转幅度 | 同上，`RedistributeTwist(总系数, 25%, 45%, 30%)` |
| 换动作片段 | `KeyPrefabBuilder.Keys[]` 表里的 `ClipName / ClipFbx` |
| 加新键位 | 复制 `Keys[]` 里一项，跑 `AnimLab/1` 重建 |

**重要**：`LoopCopy` 每次都会从源片段重新生成循环副本（避免重复缩放）。所以你**永远不要手动改 `Loop_*.anim`**——下次重建就被覆盖了。

---

## 四、素材许可（分享前请务必看）

| 素材 | 许可 | 出处 |
|---|---|---|
| `UAL1_Standard.fbx`、`UAL2_Standard.fbx` | **CC0 1.0**（可商用、可再分发） | Quaternius · Universal Animation Library |
| `KinemIQ/*.fbx`（盾击/格挡/盾冲/双臂格挡等） | 导出文件标注为 KinemIQ 素材；其中 ACCAD 动捕片段为 **CC BY 3.0**（需署名） | KinemIQ / ACCAD |
| `Spear.obj` + PBR 贴图 | **未知** —— 工程里没有附带许可文件 | 来源不明，**对外分发前请先确认授权**，或换成你自己的长矛模型 |

人物模型本体（`Mannequin` 网格）来自 Quaternius 的同一套资源，CC0。

---

## 五、已知限制

1. **走/跑没有根运动**：位移由脚本按「步幅 ÷ 周期」算出的速度驱动（Walk 1.0 / Jog 2.4 / Sprint 3.3 m/s），不是动画带着走。想要真根运动，用 UAL1 的 `_RM` 版本并改模型为 Generic。
2. **骨盆摆幅偏大**：原素材骨盆 yaw ≈ 45°（人体 3–5°），我把整身旋转压到 50%、扭转沿脊柱重分配，但没有重写片段，所以跑起来仍比真人幅度大。
3. **手是实心拳头**：手指没有真实的握持孔，长矛穿进掌心时会有部分嵌入网格。
4. **`E` 互动没有可交互物件**：只有开箱动作，没有箱子。
5. **侧闪缺素材**：`K08` 用的是滑步（`Slide_Start`），不是侧身闪。

---

## 六、常见问题

**Q：拖进场景 Play 了，人不动？**
预设的演示脚本挂在根节点，Play 后 0.6 秒开始动。若完全不动，检查 `KeyActionDemo` 是否被禁用、Animator 的 `Speed` 参数是否被别的脚本覆盖。

**Q：动作播一次就不动了？**
控制器里用的必须是 `Animations/KeyClips/Loop_*.anim`（循环副本），不是 `Models/` 里 FBX 内的原始片段。

**Q：长矛位置不对？**
跑一遍菜单 `AnimLab/6 · 自动贴合握点`，它会按手部网格重算。

**Q：没有菜单 `AnimLab/…`？**
`Assets/Editor/` 里的脚本要在编辑器里编译完成后才出现。
