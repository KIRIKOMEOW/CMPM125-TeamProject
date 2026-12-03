# Night Shift 美术资产清单

本清单对应原项目的正式关卡 `Assets/Scenes/NightShift.unity`。相机以 960×540、48 PPU 显示 20×11.25 单位的世界。美术依据见[定稿规范](ART_DIRECTION.md)，游戏实机画面见[验收截图](ArtDirection/final/)。

## 生产素材

下表尺寸均为原生像素。角色和道具以脚底或占地底边中央为轴，飞羽、子弹、金币和血包以画布中央为轴。每项底图对应的 `_emissive.png` 与底图具有相同尺寸、轴心、朝向和位置。Unity 的 SpriteRenderer 子物体通过 Unlit 材质叠加指定亮部。

| 所在目录，均相对于 `Assets/Art/Sprites48/` | 底图与画布 | 正式场景或预制体中的用途 |
| --- | --- | --- |
| `Characters/` | `kestrel_idle`、`kestrel_hover`，各 48×48 | `Kestrel/Body` 的日常和悬停姿势，含手电镜片亮部。 |
| `Enemies/` | `rusher`、`guardbot` 48×48；`brute` 72×72 | 三个同名敌人预制体的 Body，分别带护目镜、扫描器及面罩缝亮部。 |
| `Enemies/` | `overseer_p1`、`overseer_p2`、`overseer_p3`，各 120×120 | 第七晚由 Brute 预制体通过序列化的三阶段图和对应亮部显示机甲。中央红眼是每一阶段校准光束的基准。 |
| `Weapons/` | `feather_flight` 30×10、`feather_planted` 14×22、`bolt` 13×13 | Blade 预制体飞行／回收／插地状态与 GuardBolt 预制体。飞羽和敌方子弹全图发光，插地羽只亮钢尖。 |
| `Pickups/` | `coin` 15×15、`medkit` 21×21 | Coin、Medkit 预制体。高光和绿色医疗十字独立发光。 |
| `Props/` | `crate` 48×54、`barrel` 36×48、`pallet_rack` 108×147、`server_rack` 54×126 | 可推箱和油桶预制体、仓储区货架、机房机柜。长排由原生模块组成，机柜另有 LED 层。 |
| `Props/` | `console`、`workbench` 各 144×72；`tool_cabinet`、`pillar`、`pallet` 各 72×72 | 机房和安保区的监控台、维修台与工具柜，承重柱及装卸托盘。监控屏独立发光。 |
| `Props/` | `security_barrier` 384×48、`loading_platform` 576×48、`vent` 96×48、`cable_run` 48×48、`traffic_cone` 21×27 | 安保栏与红色警示灯、装卸平台、十处刷怪通风口、机柜线槽及路锥。 |

这 27 项底图与 16 张亮部图来自会话 ImageGen 的 108 个候选。6 倍放大的四选一比较图可在[候选图目录](ArtDirection/progress/candidates/)中查看。每项的提示词、参考图、筛选编号、导出文件和发光色可查[生产清单](../Tools/ArtPipeline/assets.json)。

## 代码绘制的资产

| 目录 | 文件与用途 |
| --- | --- |
| `Sprites48/Environment/` | `floor`、`storage_floor`、`server_floor`、`dock_floor`、`security_floor`。每张 96×96 地面含四个 48×48 分块，沿用场景的平铺渲染。 |
| `Sprites48/Environment/` | `wall_front` 提供顶面和朝下立面、灯具、管道、卷帘门、侧门和墙号；`wall_top` 用于侧墙等顶面。 |
| `Sprites48/Environment/` | `floor_hazard`、`floor_arrow`、`floor_label`、`lane_dash`、`parking_outline`、`tire_marks`、`spill`、`service_pad`、`crack`，用于警示线、箭头编号、车道和物流痕迹。 |
| `Sprites48/Environment/` | `label_{storage,server,loading,security,exit}_{en,zh}` 是双语区域名和出口牌。英文使用原仓库的 5×7 字模，中文使用微软雅黑 UI，翻译来源为 `Loc.cs`。 |
| `Sprites48/Environment/` | `pool_cookie` 是 192×192 的分档 Bayer 灯形，供 Environmental Lighting 的 39 个 Sprite Light 使用。 |
| `Sprites48/Environment/` | `aim` 9×9、`marker` 24×24、`pixel` 3×3，以及 `contact_shadow` 6×6、`shadow` 36×12、`shadow_big` 60×18，分别用于瞄准、调试标记、粒子与占地阴影。 |
| `Sprites48/HUD/` | 17 张图标与进度部件。心、羽刃、回收、悬停、金币、敌人、月与日为 13×13。5 个日程格状态为 14×7，2 个充能格状态为 8×7，血量与回收填充条分别为 2×6、2×5。 |

环境和 HUD 的画布索引分别见[环境清单](../Tools/ArtPipeline/environment.json)与[HUD 清单](../Tools/ArtPipeline/hud.json)。这些素材与生产精灵均使用 NightShift32、二值透明、Point、无压缩、无 Mipmap。角色和道具执行轮廓检查，平铺背景、文字和光形保留各自的边缘设计。

## 渲染、特效、字体与声音

- 项目中使用 `Assets/Settings/NightShift/NightShiftURP.asset`、`Warehouse2D.asset`、`WarehouseVolume.asset`。场景的 Global Light 为 0.17，仓储区使用琥珀、机房使用屏幕青、装卸区使用月光白、安保区使用警报红。手电和个人光圈在 Kestrel 层级内。
- `Assets/Materials/HitFlash.mat` 在受击时闪白，`BladeTrail.mat` 用于羽刃拖尾，`HoverOutline.mat` 和 `OverseerBeam.mat` 分别绘制悬停时的 1 像素外描边与机甲光束。专用着色器位于 `Assets/Shaders/`。受击粒子、落地灰尘、悬停羽环和爆炸等由游戏组件驱动。
- 游戏界面通过 `Loc` 选用原版字体。英文用 Unity 内置 LegacyRuntime，中文优先用系统微软雅黑 UI。Fusion Pixel 保留在 `Assets/Fonts/Editor/`，供评审对照图的图注使用，许可文件位于 `Assets/Fonts/`。
- `Assets/Audio/` 保留 1 首程序生成音乐和 9 个 WAV 音效。悬停起跳与撒羽的原创音效由 AudioManager 的运行时合成器生成；按 `UltLeap`、`UltRelease` 查找对应音色。

## 原像素图的去向

基线 `bd68660` 的 `Assets/Art/Sprites/` 含 83 个 PNG。最终 47 张原图及其 GUID 保存在 [Legacy 归档](../Assets/Art/Legacy/)，36 张继续使用的旧菜单绘制资源留在[原目录](../Assets/Art/Sprites/)，包括按钮三态、勾选与滑杆、面板九宫格、商店升级图标、教学页进度点、结算图标及菜单光晕。未引用的原图随原 GUID 移入 `Assets/Art/Legacy/`，原黑暗叠层着色器也保存在该目录。可以按同名文件比对替换前后的角色、子弹、敌人、道具、区域标识和地面。旧仓库货架名为 `storage_shelf`，其现役素材名为 `pallet_rack`。

[旧角色／道具图集](ArtAudit/sheet_characters_items.png)、[旧环境图集](ArtAudit/sheet_environment.png)、[旧 UI 图集](ArtAudit/sheet_ui.png)与[旧仓库实机截图](ArtAudit/ingame_warehouse.png)保留了基线的视觉参照。

## 查找与验证

在 Unity 的 Project 窗口以 `t:Sprite` 加文件名检索，再从 SpriteRenderer 或 UI Image 的 Sprite 字段反查所属物体。Boss 和主角的姿势切换通过各自组件的序列化字段接线。旧菜单 `Build Everything` 和 `Generate Art Only` 已停用。

从工作树根目录执行以下检查，可分别复核资产像素和关卡几何。

```powershell
python Tools/ArtPipeline/validate.py
python Tools/ArtPipeline/verify_scene.py --base bd68660
```

