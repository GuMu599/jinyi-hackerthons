# 皖城之战地形模型（Unity）

这是一份**实地高程模型**，用于观察建安十九年（214 年）皖城一带的山地、丘陵与河谷平地。它不是经过考古验证的 214 年战场复原。模型没有虚构古城墙、军队、道路、当年的河道或天气。

## 模型范围与精度

- 现代参照点：安徽潜山市梅城镇中心，北纬 30.63588°、东经 116.57264°。黄色标记对应此点，并**不表示汉代城门或城墙的精确位置**。
- 范围：东经 116.455078°–116.718750°，北纬 30.524413°–30.751278°，约 25.3 × 25.2 公里。
- 高程来源：Tilezen/Mapzen Terrain Tiles（AWS 开放数据），Terrarium 格式，zoom 12。该区域瓦片使用全球 SRTM 等高程源；瓦片像素约 33 米。模型采用约 66 米（九块细网格）或约 131 米（单块网格）的采样间距。
- 高度为米，未作夸张。Unity 坐标：X 向东、Y 向上、Z 向北；`(0, 0, 0)` 位于上述现代参照点的水平位置，高程基准约为海平面。
- 源数据一个孤立的 -16 米异常像素，经周围高程中位数替换。原始瓦片保留在 `source_tiles/`。

## 导入 Unity

1. 将整个 `unity_asset/` 文件夹复制到 Unity 项目的 `Assets/` 下。
2. 最简单：把 `WanchengTerrain_Combined.obj` 拖进场景。它是单块、约 3.7 万顶点的完整地形。
3. 若要较细的网格，改用全部九个 `WanchengTerrain_0_0.obj` 至 `WanchengTerrain_2_2.obj`。**不要与 Combined 版本同时启用**。九个对象的 Transform 均设为 Position `(0,0,0)`、Rotation `(0,0,0)`、Scale `(1,1,1)`，网格会拼合。
4. 可将 `Meicheng_reference_marker.obj` 放在同一位置，用作现代梅城参照点；不需要时直接隐藏。
5. 模型的 Import Scale Factor 设为 `1`。Unity 相机的 Far Clipping Plane 建议设为 `30000` 米以上，以看见完整 25 公里地形。
6. 如果导入后是白色或粉色，将 `WanchengRelief.png` 指定为地形材质的 Base Map / Albedo；URP 项目使用 `Universal Render Pipeline/Lit` 材质。贴图是**高程配色和阴影渲染**，不是卫星影像或古代植被图。

## 文件

- `unity_asset/WanchengTerrain_Combined.obj`：直接导入的单块模型。
- `unity_asset/WanchengTerrain_*.obj`：九块较细模型。
- `unity_asset/WanchengRelief.png`、`WanchengTerrain.mtl`：地形贴图和 OBJ 材质说明。
- `unity_asset/Meicheng_reference_marker.obj`：可单独关闭的现代梅城位置标记。
- `oblique_preview.png`：斜视预览；`preview.png`：俯视预览。
- `metadata.json`：边界、坐标、采样间距和原始瓦片网址。
- `build_terrain.py`、`source_tiles/`：可复现的制作脚本和原始公开高程瓦片。

## 史实边界与资料来源

《三国志·吴主传》将战事记在建安十九年；《吕蒙传》及裴注提到吴军“乘雨水以入”，但没有留下可靠的古城墙坐标、当日河道、水位或天气记录。现代高程可帮助理解区域地势，不能直接证明 214 年每一处地表形态。

- 《三国志·吴主传》：https://zh.wikisource.org/wiki/三國志/卷47
- 《三国志·吕蒙传》：https://zh.wikisource.org/wiki/三國志/卷54
- 潜山地形研究：https://www.progressingeography.com/CN/abstract/article/1007-6301/51697
- Tilezen 数据格式：https://github.com/tilezen/joerd/blob/master/docs/formats.md
- Tilezen 数据源与分辨率：https://github.com/tilezen/joerd/blob/master/docs/data-sources.md
- Tilezen 数据来源署名：https://github.com/tilezen/joerd/blob/master/docs/attribution.md

高程瓦片：Tilezen/Mapzen Terrain Tiles，取自 AWS Open Data；全球 SRTM 和 GMTED2010 地形数据由美国地质调查局（USGS）提供。将模型用于发布时，请保留这些来源说明。
