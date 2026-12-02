# 皖城之战

五章第一人称战役，交接版本为 v0.8.3。

## 打开工程

1. 用 GitHub Desktop 克隆团队仓库。
2. 在 Unity Hub 里从磁盘添加 `wancheng-game/UnityProject`，使用 Unity `2022.3.62f3c1`。首次打开时等待素材导入。[Unity 中国历史版本](https://unity.cn/tuanjie/releases)
3. 在 Unity 的 Project 面板双击 `Assets/Wancheng/Scenes/ChapterOne.unity`，点击 **Play** 测试。五个章节已加入 Build Settings。
4. 需要导出试玩版时，选择 **Wancheng → Build Campaign (Windows x64)**。导出 Windows 版需安装该编辑器的 Windows Build Support (Mono) 模块，产物在 `Builds/Campaign/Windows/`。

## 继续开发

- 章节流程与交互在 `UnityProject/Assets/Wancheng/Runtime/`。各章入口在同名场景，部分关卡内容由运行时代码生成。
- 素材在 `UnityProject/Assets/Wancheng/Art/`、`UnityProject/Assets/Wancheng/Resources/`。替换素材时保留已有的 `.meta` 文件，维持场景和代码的引用。
- 对白与演出见[完整剧情](docs/story/皖城之战-完整剧情与关卡章节.md)，操作见[玩法操作表](docs/levels/玩法操作表-草案.md)。
- 从 `main` 建自己的分支优化，试玩后发 Pull Request，附上改动和验证步骤。Unity 缓存和导出的试玩包由 `.gitignore` 排除。

## 城防样品

上传交接版使用工程内置的城墙和障碍模型。Han Siege & Fortress Kit 的样品说明要求从发行方渠道取得素材并遵守该渠道的条款。有授权时，可在本地导入样品并恢复 `Assets/SanGuoSiegeKit` 及本项目的 `Assets/Wancheng/Resources/WanchengKit` 适配资源。
