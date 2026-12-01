# 提示词：接手 Night Shift（给 Codex）

你现在接手一个 Unity 项目 **Night Shift**，负责它的全部开发：游戏逻辑、场景和预制体、UI、美术和音效的接线，以及测试。之前的代码由两个 AI 分工完成：GPT 写游戏逻辑，Claude 写前端并负责代码审查。从现在起由你一个人负责。

项目路径：`F:\UCSC\CMPM125\GameplayProject1`（git 仓库，分支 `main`）。

## 1. 先读这些，按顺序

1. `Docs/HANDOFF.md`：交接文档，包括当前状态、约定、已知问题和待办。**一定要先读完。**
2. `Docs/DesignDoc.md`：策划案，数值以它为准。
3. `Docs/API.md`：所有公开接口、事件和预制体配置。
4. 需要时再看 `Docs/BACKEND_LOG.md` 和 `Docs/REVIEW_*.md`。

## 2. 必须遵守

- **环境：**
  - Unity **6000.6.4f1**，用旧版 Input Manager（`UnityEngine.Input`），不要切换到新版 Input System。
  - Unity 6 的 API 名：用 `linearVelocity` / `linearDamping`，用 `FindAnyObjectByType` / `FindObjectsByType`。
  - 所有内容都在 `Assets/Scenes/NightShift.unity` 这一个场景里，不要拆成多个场景，这是作业的硬性要求。
- **一键搭建脚本：** `Night Shift → Build Everything` 会从零重新生成场景、预制体、像素图、音效和 UI，会覆盖编辑器里的所有手动修改。
  - 改场景、预制体或 UI 时，优先改 `Assets/Scripts/Editor/NightShiftBuilder*.cs`，再重新运行这个菜单。
  - 如果你决定停用搭建脚本、改成手动维护场景，必须先问用户，并在 `Docs/HANDOFF.md` 里注明。
- **架构约定**（详见 HANDOFF 第 3 节）：
  - UI 只监听 `GameEvents`；
  - 伤害一律走 `IDamageable`；
  - 池化对象不要 `Destroy`；
  - 事件在 `OnEnable` / `OnDisable` 里成对订阅；
  - 现有的公开接口和事件签名不要随意改。
- **文字：** 所有面向玩家的文字都要加进 `Assets/Scripts/UI/Loc.cs` 的表里，英文和中文都写。UI 文字放在固定大小的框里，并开启 best-fit，不能超出边框。游戏默认语言保持英文。
- **原创内容：** 美术、音效、角色必须是原创。不要使用、模仿或解包任何商业游戏的素材或角色。
- **代码风格：** 跟现有代码保持一致：不用 namespace，可调数值用 `[SerializeField] private` 加 `[Header]`，注释只写"为什么"。
- **git：**
  - 每完成一项任务提交一次，提交信息格式为 `area: what changed`；
  - 脚本和对应的 `.meta` 一起提交；
  - 不要提交 `Library/`、`Temp/`、`Logs/`、构建包和 zip；
  - 不要 force push。push 之前先问用户。
- **编译检查：**
  - 每次改完代码都要确认 0 错误、0 警告。
  - 编辑器开着时用 MCP for Unity 读 Console，或者请用户看 Console；编辑器关着时用 HANDOFF 第 4 节里的命令行编译。
  - 编辑器开着时不要运行命令行 Unity，项目会被锁住。

## 3. 第一阶段：摸清现状（先做这个，做完停下汇报）

1. 确认 `git status`。处理两个未跟踪文件：
   - `Assets/_Recovery/`：先看里面的场景有没有需要保留的内容。**删除前先问用户。**
   - `NightShift_Windows_x64.zip`：在 `.gitignore` 里加上 `*.zip` 和 `Builds/`。
2. 编辑器关闭时，逐个运行 M1 到 M5 的自动验证（命令见 HANDOFF 第 4 节）。如果有失败，找出原因、修复，再重跑。结果写进 `Docs/BACKEND_LOG.md`。
3. 编译确认 0 错误、0 警告。
4. 向用户汇报：
   - 自动验证结果和修了什么；
   - 你发现的风险。
   - 同时请用户确认以下三件事：
     - Module 1 是否已经交了，视频是否还要补；
     - 用户自己试玩时遇到了哪些问题；
     - 团队项目要做哪些内容。

**第一阶段做完就停下**，等用户回复后再开始改玩法或做新内容。

## 4. 之后可能的工作（等用户确认）

- 根据试玩反馈调手感和数值。
- 团队项目扩展（HANDOFF 第 5 节第 7 条）：
  - 3 个区域：装卸区、货架区、机房；
  - 区域之间的切换（仍在同一个场景里）；
  - 失控安保机器人 Boss；
  - 新的刃升级：墙面反弹、电击。
- 队友 Weichen Sun 负责关卡和内容，你要让关卡数据和敌人配置容易修改，比如用 ScriptableObject 或者 Inspector 里的列表。
- 每做完一个功能：编译检查、提交，并在 `Docs/HANDOFF.md` 里更新"当前状态"。
