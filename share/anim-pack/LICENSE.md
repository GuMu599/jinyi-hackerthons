# 素材许可与出处

本包内素材来自多个来源，许可不同。**对外分发前请逐项确认**，尤其是长矛模型。

## 1. 人物模型与基础动作（CC0 1.0）

| 文件 | 说明 |
|---|---|
| `Assets/Models/Animations/UAL1_Standard.fbx` | Quaternius · Universal Animation Library（Standard），44 条动作 |
| `Assets/Models/Animations/UAL2_Standard.fbx` | Quaternius · Universal Animation Library 2（Standard） |

- 许可：**CC0 1.0 Universal（公有领域贡献）**
- 原文见同目录 `LICENSE-ANIMATIONS.txt`
- 作者：Quaternius（https://quaternius.com，https://www.patreon.com/quaternius）
- CC0 允许商用、修改、再分发，无需署名（署名仍是礼貌做法）

## 2. 单条动捕片段（KinemIQ / ACCAD）

| 文件 | 说明 |
|---|---|
| `Assets/Models/Animations/KinemIQ/Shield_-_bash_unity.fbx` | 盾击 |
| `.../Shield_-_dash_unity.fbx` | 盾冲 |
| `.../Block_-_with_the_shield_unity.fbx` | 持盾格挡 |
| `.../Block_-_with_the_sword_unity.fbx` | 持剑格挡（本包未挂到键位） |
| `.../Block_-_both_arms_high_unity.fbx` | 双臂高位格挡 |
| `.../Block_-_both_arms_low_unity.fbx` | 双臂低位格挡 |
| `.../Idle_-_with_a_shield_unity.fbx` | 持盾待机（未挂键位） |
| `.../Run_-_sprint_with_a_shield_unity.fbx` | 持盾冲刺（未挂键位） |

- 来源：KinemIQ 打包的动捕资源；其中 ACCAD（Advanced Computing Center for the Arts and Design，俄亥俄州立大学）片段为 **CC BY 3.0**
- 导出文件内自带原始署名，**转发时请保留**
- CC BY 3.0 要求：署名 + 标明是否修改；本项目对片段做了重定向、循环化、扭转/转头曲线调整，属于「已修改」

## 3. 长矛模型（许可未知）

| 文件 | 说明 |
|---|---|
| `Assets/Models/Spear/Spear.obj` | 26.4 万顶点 |
| `Assets/Models/Spear/texture_pbr_20250901*.png` | PBR 贴图（albedo / normal / roughness / metallic） |

- **工程内没有附带任何许可文件，来源不明。**
- 对外分发（公开仓库 / 发给第三方）前，请先确认其授权；否则建议替换为自建或明确 CC0 的长矛模型。
- 替换后跑一遍菜单 `AnimLab/6 · 自动贴合握点` 即可重新对齐握持。

## 4. 本项目自建内容

| 文件 | 说明 |
|---|---|
| `Assets/Scripts/AnimLab/*.cs` | 运行时脚本（演示、脚贴地、录制） |
| `Assets/Editor/*.cs` | 编辑器工具（重建预设、录制、握点贴合） |
| `Assets/Animations/KeyClips/*.anim` | 循环副本、握持层、格挡保持等派生片段 |
| `Assets/Animations/KeyControllers/*.controller` | 12 个键位控制器 |
| `Assets/AnimLab/Keys/*.prefab` | 12 个键位预设 |
| `Videos/*.mp4` | 演示视频 |

这些是本次工作产物，随本包一并提供，未单独声明许可——如需在他人项目里使用，按你与项目方的约定处理。
