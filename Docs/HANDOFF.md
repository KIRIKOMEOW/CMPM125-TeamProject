# Night Shift 交接文档

更新于 2026-12-02。交接对象：Codex（接手全部代码和前端工作）。

## 1. 项目概况

| 项目 | 内容 |
| --- | --- |
| 游戏 | **Night Shift**：2D 俯视角像素风波次生存。主角 Kestrel 是夜班保安，用会留在地上、可一键召回的飞刃战斗，守住仓库六晚，第七晚击败最终 Boss |
| 课程 | UCSC CMPM 125。Module 1 单人 Gameplay Project（截止 2026-11-04）；之后是与 **Weichen Sun** 组队的 5 周团队项目 |
| 引擎 | Unity **6000.6.4f1**，2D，内置渲染管线，**旧版 Input Manager**（`activeInputHandler: 0`） |
| 路径 | `F:\UCSC\CMPM125\GameplayProject1` |
| 仓库 | `https://github.com/KIRIKOMEOW/CMPM125-TeamProject`，分支 `main`，第一阶段提交保存在本地 |
| 唯一场景 | `Assets/Scenes/NightShift.unity`（作业要求所有功能在同一场景） |
| 包 | `com.unity.ugui` 2.6.0、`com.unity.2d.pixel-perfect` 6.0.0、MCP for Unity（git 包，用于 AI 操作编辑器） |

策划案：`Docs/DesignDoc.md`（数值以它为准）。所有接口与预制体配置：`Docs/API.md`。

## 2. 当前状态

### 早期提交记录（2026-11-03）

| 提交 | 内容 |
| --- | --- |
| 26fe065 | 初始 Unity 项目、策划案、后端提示词 |
| 166ae28 → 29b4cdd | 后端 M1–M5 及每轮审查修复（GPT 写，Claude 审查） |
| 7ff35a5 | 前端：一键搭建脚本、场景、预制体、生成的像素图和音效、UI |
| c558660 | 修复：按钮收不到点击 |
| 483296b | UI 重新设计（控制台风格）、5 页教学、第一波分步提示、EN / 中文切换 |

12 月 1 日接手后修复了低血掉落的 40% 边界（`dbb0f9c`），并修正 M3 验证中移动木箱和玩家后的坐标同步（`3523019`）。

12 月 2 日，本地 `main` 合入远端主线 PR #1 及 `feature/warehouse-redesign` 最后一笔提交 `44005c4`。正式场景默认从第 1 波开始，Inspector 的 Boss Test Mode 已关闭。后续开发以合并后的主线为准。

### 已完成

- **战斗音效：** 油桶连爆、Boss 震地和轰炸共用新的低频爆炸。场景根对象 `AudioManager` 的 `Explosion` 分组可调音量、音高和低通截止频率。`Boss Attacks` 可调激光蓄力、扫射脉冲、冲撞、齐射和轰炸锁定的音量。日常调音在编辑模式下保存场景即可。
- **玩法：** 移动、鼠标瞄准、左键投刃（5 把，穿透，落地或钉墙）、E/空格回收（4 秒冷却，回程伤害，3 次命中定身 1 秒）、解锁后右键扇形投 3 把。
- **团队版内容：** 42×30 仓库在同一场景内划分为仓储区、机房、装卸区、安保区。F 切换手电，可贴近拾回停刃。第六晚结束后可最后补给一次，第七晚直接挑战三阶段 Security Overseer，击败后进入胜利过渡。
- **敌人：** Rusher（追击）、Guard Bot（射线视线 + 巡逻/追击/攻击/搜索状态机，5 秒未见玩家会主动调查）、Brute（蓄力冲锋）。
- **系统：** 前六晚预算刷怪（离玩家 ≥8 单位）、自适应掉落（低血多掉血包、无伤下一波金币 ×1.5）、商店 6 种升级、可推木箱、连锁爆炸油桶。
- **范式：** 单例管理器、对象池、协程、C# 事件驱动的只读 HUD。
- **手感：** 震屏、命中停顿、闪白、击退、无敌帧、像素粒子、刃拖尾；F1 开关手感效果（录视频对比用）。
- **UI：** 主菜单、设置、教学、暂停、商店、Game Over、胜利、HUD；F2 调试显示（刷怪点和敌人状态标签）。
- **语言：** English / 中文，默认英文，存在 PlayerPrefs `NightShift.Language`。

### 验证情况（重要）

2026-12-02 在正式场景静音验证了七晚流程。通过脚本清敌并缩短刷怪和结算等待，前六晚各进入一次商店，第七晚入场时普通敌人预算为 0、场上只有 Boss。击败后进入 Victory，结算显示 `7/7`。六次补给下的实战难度仍待真人试玩。

| 项目 | 状态 |
| --- | --- |
| 编译 | 2026-12-02，仓库重做合并后，Unity 6000.6.4f1 独立编译退出 0，C# 编译错误 0、警告 0 |
| 后端自动验证 M1–M5（`Assets/Scripts/Core/Editor/M*Verification.cs`） | 2026-12-02 在合并后的代码 `dad53d8` 上复验，五项均有 PASS 标记且退出 0。静音验证环境和 M4 重跑原因见 `Docs/BACKEND_LOG.md` 文末 |
| UI 布局 | 中英文所有界面都离屏渲染检查过，文字不超框 |
| 实际试玩 | 旧版仓库分支 Windows 测试包已自动验证十波、商店、Boss 三阶段、胜负和重开。流程测试使用脚本清怪与推进血量，真人难度和手感待验 |
| Windows 构建 | `NightShift_Windows_x64.zip` 于 11-04 20:20 生成，**未进 git**。Module 1 视频与提交情况没有记录，需要向用户确认 |

## 3. 代码结构

```
Assets/Scripts/
  Core/          GameManager, GameEvents, GameState, PoolManager, AudioManager, CameraShake, HitStop, GameFeel
  Core/Editor/   M1–M5Verification（只能在 batchmode 运行的自动测试）
  Gameplay/      PlayerController, Health, Blade, BladeRecall, Pickup, DropTable, ExplosiveBarrel, Crate, UpgradeSystem, IDamageable
  AI/            EnemyBase, RusherAI, GuardBotAI, BruteAI, EnemyProjectile, WaveSpawner
  Presentation/  CameraFollow, CharacterVisual, BladeVisual, PixelVfx, DebugOverlay, EnemyStateLabel
  UI/            UIManager, HUDController, ShopController, ShopItemView, OptionsController, HowToPlayController,
                 TutorialHints, Loc, LocalizedText, LanguageNameLabel
  Editor/        NightShiftBuilder(.cs / UI.cs), PixelArt, SfxSynth
```

当初的"后端 / 前端"分工只是两个 AI 并行时为了避免冲突，现在由一方接手，不再需要遵守，但下面的分层约定要保留。

### 核心约定

- **UI 只听事件：** HUD 和菜单只订阅 `GameEvents`，不直接改游戏状态。按钮调用 `GameManager` 或 `UpgradeSystem` 的公开方法。
- **状态和时间：** `GameManager` 掌管 `GameState`。除 Playing 外 `timeScale = 0`；HitStop 不会抢占暂停或商店的 `timeScale`。
- **伤害：** 一律走 `IDamageable.TakeDamage(DamageInfo)`，不靠 Tag。
- **池化对象：** 刃、敌人、子弹、拾取物都从 `PoolManager` 取用和归还，不要 `Destroy`。
- **订阅配对：** 事件在 `OnEnable` / `OnDisable` 里成对订阅和取消。静态事件在进入 Play Mode 时会清空。
- **Unity 6 API 名：** 用 `linearVelocity` / `linearDamping`，用 `FindAnyObjectByType` / `FindObjectsByType`。
- **Layers：** 6 Player、7 Enemy、8 Blade、9 World、10 Prop、11 Pickup、12 EnemyProjectile。刃和子弹靠 CircleCast 判定，碰撞矩阵里它们与所有层都忽略；Pickup 只与 Player 碰撞。
- **像素规范：** PPU 32，Point 过滤，Pixel Perfect Camera 参考分辨率 640×360、`upscaleRT` 开启。UI 画布参考分辨率 640×360，用 ScaleWithScreenSize。
- **镜头：** 镜头支架挂 `CameraFollow`，子物体 Main Camera 挂 `CameraShake`。不要让别的脚本改 Camera 的 `localPosition`。
- **新增文字：** 必须加进 `Loc.cs` 的表里，中英文两份都要写。UI 文字放在固定大小的框里，并开启 best-fit。

### ⚠️ 一键搭建脚本会覆盖场景

`Night Shift → Build Everything`（`NightShiftBuilder`）会**从零重新生成**以下内容：Layers 和碰撞矩阵、`Assets/Art/Sprites` 全部 PNG、`Assets/Audio` 全部 WAV、`Assets/Prefabs` 全部预制体、`Assets/Materials`、`NightShift.unity` 场景和全部 UI。

- 在编辑器里手动改过场景、预制体或 Inspector 数值后，再跑一次这个菜单，改动会**全部丢失**。
- **仓库重做已知差异：** 搭建脚本尚未复现正式场景的全局黑暗、手电与环境光接线、区域地面标识及敌人碰撞体。改生成器时先在临时副本重建对照，避免覆盖主场景里的团队成果。
- 两种做法二选一：
  - **继续用它：** 改动写进搭建脚本（推荐，可重复生成）；
  - **不再用它：** 从此在编辑器里手动维护，并在本文件里注明"已停用搭建脚本"。
- 像素图和音效都是代码生成的原创内容（`PixelArt.cs`、`SfxSynth.cs`），可以直接替换 PNG / WAV，但搭建脚本会把它们覆盖回去。

## 4. 运行、构建与验证

- **运行：** Unity Hub 用 6000.6.4f1 打开项目，打开 `Assets/Scenes/NightShift.unity`，点 Play，再点 START SHIFT。
- **操作：**
  - WASD 移动，鼠标瞄准；
  - 左键投刃，解锁后右键扇形投掷；
  - E 或空格回收；
  - Esc 暂停，F1 开关手感效果，F2 开关调试显示。
- **编译检查：**
  - **编辑器开着时：** 用 MCP for Unity 读 Console（Unity 里 Window → MCP for Unity → Start Server，HTTP，端口 8080），或者让用户看 Console。
  - **编辑器关着时：** 用下面的命令行，然后在 `Logs/compile.log` 里搜 `error CS`：
    ```
    "E:\Unity\6000.6.4f1\Editor\Unity.exe" -batchmode -quit -projectPath "F:\UCSC\CMPM125\GameplayProject1" -logFile "F:\UCSC\CMPM125\GameplayProject1\Logs\compile.log"
    ```
- **自动验证：** 必须先关闭编辑器，然后逐个运行，**不要加 `-quit`**。日志里出现 `M1_VERIFY PASS` 这类字样、并且退出码为 0，才算通过：
  ```
  "E:\Unity\6000.6.4f1\Editor\Unity.exe" -batchmode -projectPath "F:\UCSC\CMPM125\GameplayProject1" -executeMethod M1Verification.Run -logFile "F:\UCSC\CMPM125\GameplayProject1\Logs\m1-verification.log"
  ```
  M2 到 M5 同理，替换方法名和日志名即可。
- **Windows 构建：** 用 File → Build Profiles → Windows 打包，输出放在仓库外，或者加进 `.gitignore`。构建包只用于提交作业，不进 git。

## 5. 待办与已知问题

1. **M1–M5 自动验证已通过。** 后续玩法改动可按第 4 节复跑。
2. **完整试玩一遍：** 打完七晚，覆盖商店购买、Game Over 后重来、胜利、暂停 → 设置 / 教学 → 回主菜单、中英文切换。数值都是暂定的，要重点看这几项：
   - 刃的飞行速度 18、回收速度 24、投掷间隔 0.3；
   - Rusher 移速 3.5；
   - Brute：冲锋速度 12，接触伤害 20；
   - 金币吸附范围 12；
   - 血包回复量 25。
3. **恢复场景待用户确认删除。** 已核对 `Assets/_Recovery/0.unity` 的序列化内容：无场景对象，根列表为空，四组全局设置与正式场景一致。目录及对应的 `.meta` 均保留。已验证 Git 会忽略 Windows ZIP 及根目录 `Builds/`。
4. **中文字体：** 中文用的是系统字体（微软雅黑等）。没有中文字体的电脑上会显示成方框，需要的话可以导入一个开源中文字体（如思源黑体）放进项目。
5. **动画：** 角色只有单帧精灵，用代码做了走路晃动。策划案里的 4 帧待机、6 帧奔跑动画没有做。
6. **Run In Background 是关的。** 录屏时如果切换窗口，游戏会暂停。
7. **最终 Boss 结算与平衡。** 在仓库分支的 Windows 测试包中，已验证第十波小怪 → Boss 三阶段 → 胜利 → 重开。也复现了 Boss 死亡后已发出的弹幕能在 3 秒过渡内击杀玩家，令结局转为 Game Over。这个边界和真人难度仍待处理。墙面反弹、电击仍是候选升级。
8. `Docs/PROMPT_GPT_Backend.md` 和 `REVIEW_*.md` 都是历史记录，只供参考。

## 6. 文档索引

| 文件 | 用途 |
| --- | --- |
| `Docs/HANDOFF.md` | 本文件，接手第一份要读的 |
| `Docs/DesignDoc.md` | 策划案与数值 |
| `Docs/API.md` | 所有公开接口、事件、预制体配置（GPT 写，最详细） |
| `Docs/BACKEND_LOG.md` | 后端开发日志和验证状态 |
| `Docs/REQUESTS.md` | 前后端互提需求的历史记录 |
| `Docs/REVIEW_M1.md` / `REVIEW_M2.md` / `REVIEW_M3_M5.md` | 历次代码审查意见 |
| `Docs/PROMPT_GPT_Backend.md` | 当初给 GPT 的后端提示词 |
| `Docs/PROMPT_Codex.md` | 给 Codex 的接手提示词 |
