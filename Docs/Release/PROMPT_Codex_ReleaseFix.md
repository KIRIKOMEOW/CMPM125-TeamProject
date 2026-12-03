# Codex 任务：游戏图标、窗口模式与 itch.io 发布包

用户正在录课程展示视频，没空回答问题。本任务**从头到尾不要停下来问用户**。

- 遇到本文没写到的情况，选更保守、更容易撤回的做法，把选择和理由记进 `Docs/Release/DECISIONS_RELEASE_FIX.md`，然后继续。
- 第一个提交只做一件事：把本文件原样复制到工作树的 `Docs/Release/PROMPT_Codex_ReleaseFix.md`。

## 1. 任务

按优先级排列。时间不够时，先保证 P0 全部完成并打好包。

| 优先级 | 任务 |
| --- | --- |
| P0 | Windows 版 exe 使用 Kestrel 图标，不再是 Unity 默认图标。产品名、公司名、关闭启动画面这些品牌设置一并生效 |
| P0 | 游戏内可以切换全屏和窗口。窗口可以用鼠标自由拖动改变大小，任何大小下画面比例都保持不变 |
| P0 | 做好 itch.io 上传包。用户登录 itch.io 以后，只需要照着清单拖文件、粘贴文字、点发布 |
| P1 | 网页版切到中文后文字会消失。修好它，或者按第 4 节的退路处理 |

## 2. 已核实的事实（2026-12-02）

**仓库和分支**
- 主仓库是 `F:\UCSC\CMPM125\GameplayProject1`。`main` 指向 `4afca78`，已推送到 `origin/main`（`https://github.com/KIRIKOMEOW/CMPM125-TeamProject`）。
- 用户在主仓库的检出里有已暂存、未提交的改动。**不要碰这个检出。**
- 本地分支 `art/pixel-overhaul`（最新 `155228e`，工作树在 `F:\UCSC\CMPM125\NightShift-ArtOverhaul`）上有 main 没有的发布素材：
  - `Assets/Art/AppIcons/`：8 个尺寸的 `Kestrel-*.png` 和各自的 `.meta`，外加 `Assets/Art/AppIcons.meta`。
  - `ProjectSettings/ProjectSettings.asset`：比 main 多了提交 `45ba48d` 的改动。已核实两者的差异**恰好就是** `45ba48d` 这一个提交的内容：公司名 Night Shift Team，产品名 Night Shift，关闭启动画面，网页默认高度 540，各平台图标。
  - `Assets/WebGLTemplates/Itch/`（含 `.meta`）和 `Assets/WebGLTemplates.meta`。
  - `Assets/Scripts/Editor/NightShiftRelease.cs` 和它的 `.meta`。这个脚本提供 `Configure`、`Windows`、`Web` 三个入口，用 `-releaseOut <绝对路径>` 指定输出位置。
  - `Docs/Release/itch/`：`UPLOAD.md`、`page.md`、`cover.png`（630×500）、`screenshots/` 下 5 张截图、`gifs/` 下 2 个 GIF。
  - `Tools/ArtPipeline/release_media.py` 和 `web_benchmark.py`。
- 玩法代码和场景这两样，main 比美术分支新。`Blade.cs`、`PlayerController.Hover.cs`、`HUDController.cs`、`Loc.cs`、`UIManager.cs`、`BruteAI.cs`、`NightShift.unity` 等文件**一律不要从分支拿**。

**GitHub 上那份包**
- 位置：`F:\UCSC\CMPM125\NightShift-Release\4afca78\`，从 `4afca78` 构建。
- `app.info` 里已经是 Night Shift Team / Night Shift。
- 但 `Windows\NightShift.exe` 用的是 Unity 默认图标，在 Windows 下提取出来的图标就是默认的 Unity 方块。美术分支打出的 `F:\UCSC\CMPM125\NightShift-Release\NightShift-Windows-x64.zip` 里的 exe 则是 Kestrel 头像。
- 打包脚本 `package.py` 和网页冒烟测试 `web-smoke2.cjs`（Playwright 加本机 Chrome）都在这个文件夹里，可以照着用。

**窗口相关的现状**
- 项目设置：`resizableWindow: 0`，`fullscreenMode: 1`（无边框全屏），`allowFullscreenSwitch: 1`。
- 游戏里没有显示模式选项。设置面板只有音量滑条和三个开关：手感、调试、教学提示。代码在 `Assets/Scripts/UI/OptionsController.cs`。
- 场景里的 URP 像素完美相机：参考分辨率 960×540，`m_CropFrame: 4`（Stretch Fill）。
- UI 的 Canvas Scaler：参考分辨率 960×540，宽高匹配 0.5。

**网页版中文**
- `Loc.ChineseFont` 用 `Font.CreateDynamicFontFromOSFont` 取微软雅黑等系统字体，浏览器里取不到，所以切到中文后字会消失。
- 现在的 `UPLOAD.md` 把这当成平台限制写了说明。

**环境**
- Unity 是 `E:\Unity\6000.6.4f1\Editor\Unity.exe`。
- 显示器 2560×1440，显卡 RTX 4080。

## 3. 硬性规则

- **工作树：** 新建工作树 `F:\UCSC\CMPM125\NightShift-ReleaseFix`，分支 `release/icon-window-itch`，从 `main`（`4afca78`）切出。已经存在就接着用。
- **不能碰的地方：**
  - `F:\UCSC\CMPM125\GameplayProject1` 里的任何文件和 git 状态都不要改：不暂存、不提交、不 stash、不 reset、不切分支。
  - `art/pixel-overhaul` 和它的工作树只读。
  - 不要关闭或结束用户已经打开的 Unity 编辑器。批处理模式的 Unity 只对新工作树运行。
- **不对外发布：** 不推送，不合并到 main，不强推，不打标签，不建 GitHub Release，不登录也不上传 itch.io。仓库里不放任何密钥。
- **关卡不动：** 不移动、不增删任何碰撞体、地面、墙、道具和灯光物体。
- **HUD 不动：** HUD 的布局和字体不改，只有第 4 节规定的网页版中文字体例外。
- **玩法不动：** 数值和时机都不改。
- **UI 改动范围：** 只能在设置面板加一行显示模式。面板可以为此加高，其他元素跟着下移。
- **代码风格：** 新代码沿用现有风格，每个新类和公开方法写一行注释说明用途。
- **只能改这些路径：**

  ```
  Assets/Art/AppIcons/**、Assets/Art/AppIcons.meta
  ProjectSettings/ProjectSettings.asset
  Assets/WebGLTemplates/**、Assets/WebGLTemplates.meta
  Assets/Scripts/Editor/**
  Assets/Scripts/UI/**
  Assets/Scripts/Presentation/**（仅限黑边需要时）
  Assets/Scenes/NightShift.unity（仅限设置面板的新行，以及黑边所需的相机和画布设置）
  Assets/Fonts/Runtime/**
  Docs/Release/**
  Tools/ArtPipeline/release_media.py、Tools/ArtPipeline/web_benchmark.py、Tools/Release/**
  ```

  收尾时用 `git diff --name-only main..HEAD` 核对，超出这个列表的改动要还原。

## 4. 已经替用户定好的决定

| 问题 | 决定 |
| --- | --- |
| 发布素材怎么拿过来 | 用 `git checkout art/pixel-overhaul -- <路径>`，只拿第 2 节列出的那几样，单独提交一次 |
| 品牌设置 | 产品名 `Night Shift`，公司名 `Night Shift Team`，关闭 Unity 启动画面，版本号 `1.0.0`。打包前先跑 `NightShiftRelease.Configure` |
| 显示模式选项 | 设置面板加一行：英文 `Display`，中文 `显示模式`。值在 `Fullscreen` / `全屏` 和 `Windowed` / `窗口` 之间切换，样式照现有的开关或按钮行做。主菜单和暂停菜单打开的是同一个设置面板，两处都要能用。文字走 `Loc`，中英文都要有 |
| 全屏是哪种 | 无边框全屏（FullScreenWindow），用显示器的原生分辨率，跟现在的默认一样 |
| 首次启动 | 保持全屏，跟现在一样 |
| 切到窗口时多大 | 有上次窗口大小就恢复上次的，存在 PlayerPrefs 的 `NightShift.WindowWidth` 和 `NightShift.WindowHeight`。没有就从 1920×1080、1440×810、960×540 里挑能放进显示器可用区域 90% 的最大一个，窗口居中 |
| Alt+Enter | 保留。按完以后，设置面板里显示的状态要跟实际一致 |
| 自由拖动大小 | 设 `resizableWindow: 1`。窗口拖成任何大小、任何比例都可以 |
| 比例怎么保持 | 游戏画面始终是 16:9，看到的世界范围始终是 20×11.25 个单位，不拉伸、不裁掉内容，多出来的地方补黑边。HUD 和所有菜单都要待在 16:9 画面以内，不能跑进黑边。不用 Win32 钩子，也不去强制窗口比例 |
| 最小窗口 | 不设硬性下限。拖到 640×360 时不能崩溃，UI 等比缩小，不能错位 |
| 网页版的显示模式行 | 网页版里隐藏这一行，因为 itch 页面自带全屏按钮 |
| 网页版中文 | 把 `Assets/Fonts/Editor/fusion-pixel-12px-monospaced-zh_hans.ttf` **复制**到 `Assets/Fonts/Runtime/`（原文件不动，授权文件已经在 `Assets/Fonts/`），只在网页版当中文字体用。Windows 版继续用系统的微软雅黑。验收标准是网页版主菜单切到中文后能看见中文。两次尝试都不过，就退回到网页版隐藏语言按钮、强制英文，同时改写 `page.md` 和 `UPLOAD.md` 里的说明。网页版 ZIP 不能超过 30 MB |
| itch 截图和 GIF | 直接沿用 `Docs/Release/itch/` 里现成的 5 张截图和 2 个 GIF，不重新拍 |
| 致谢署名 | 用 `page.md` 里现有的：Zhizhuo Xu（玩法、音频、美术）、Weichen Sun（Boss 战与场景设计） |
| itch 页面的“图标”要求 | 课程要求页面上有游戏名、截图、制作人员和图标。itch 没有单独的图标栏位，所以三处一起做：exe 本身带图标；简介最上面插一张 `icon-256.png`；封面图照常上传 |
| 页面可见性 | 课程要求公开发布，所以清单里写明最后选 **Public**。发布这一步由用户自己点 |

## 5. 步骤

1. **建工作树并保存本文件。** 建好工作树，提交本文件的副本。
2. **拿发布素材。** 从 `art/pixel-overhaul` 拿第 2 节列出的发布素材，提交，提交信息写 `release: bring app icons, branding and itch template from art/pixel-overhaul`。在批处理模式下打开项目，确认能正常导入、没有编译错误。
3. **显示模式和可调整大小的窗口。**
   - 新增一个组件（例如 `DisplayModeController`），负责切换、记住窗口大小和同步 Alt+Enter 后的状态。
   - 在 `OptionsController` 里接上设置面板的新行，补上 `Loc` 词条。
   - 实现黑边：相机方面先确认 Stretch Fill 在非 16:9 窗口下能不能保持比例，不行再加处理；UI 方面把画布内容限制在 16:9 区域里。
   - 加一个批处理验证（命名为 `M8Verification`，或者沿用仓库现有的验证命名）。它要检查：
     - 中英文两套词条都在；
     - 设置面板里有显示模式这一行；
     - 网页版构建会隐藏这一行；
     - 窗口大小的存取逻辑正确。
   - 提交。
4. **网页版中文**，按第 4 节的决定和退路处理，然后提交。
5. **跑全部验证。** 把仓库里现有的批处理验证（M1 到 M7，以及 main 上其他 `*Verification`）全部跑一遍，再加上 M8。结果写进报告。原本就失败的项要先在 `main` 上复现，确认不是这次改坏的，再如实写明。
6. **打包。**
   - 用 `NightShiftRelease` 的 `Configure`、`Windows`、`Web` 三个入口打 Windows x64 和 WebGL 两个非开发版。
   - 输出到 `F:\UCSC\CMPM125\NightShift-Release\<当前提交短哈希>\`，参照 `4afca78\package.py` 打成 `NightShift-Windows-x64.zip` 和 `NightShift-WebGL.zip`。
   - 两个 ZIP 都不能带 `*_BackUpThisFolder_ButDontShipItWithYourGame` 和 `DoNotShip` 目录。网页版 ZIP 的根目录要直接是 `index.html`。
7. **在真实的 Windows 包上验收。** 证据图放 `Docs/Release/evidence/`。
   1. **图标：** 用 `System.Drawing.Icon.ExtractAssociatedIcon` 提取新 exe 的图标，必须和 `F:\UCSC\CMPM125\NightShift-Release\4afca78\Windows\NightShift.exe` 的图标不同，而且看上去是 Kestrel 头像。把两张都存下来对比。`NightShift_Data/app.info` 要是 `Night Shift Team` 和 `Night Shift`。
   2. **窗口：**
      - 用 `-screen-fullscreen 0 -screen-width 1280 -screen-height 720` 启动。
      - 进一局游戏，用 Win32 `SetWindowPos` 把窗口依次改成 1600×900、1280×960、2400×1000、800×600、640×360，每种大小各截一张窗口图。
      - 每张都检查：游戏画面的比例是 16:9，误差 2 像素以内；多出来的地方是纯黑；HUD 的四个角落元素都在画面以内；看到的世界范围和 1280×720 时一样，可以用同一处的墙、货架做参照。
   3. **切换：**
      - 打开设置，点显示模式切到全屏，截图；
      - 再切回窗口，截图，确认恢复到了上次的大小；
      - 用 Alt+Enter 再切一次，打开设置看显示的状态对不对。
      - 驱动游戏可以用你之前做 Windows 实机截图的那套办法，或者 `SendInput` 加窗口坐标。
   4. **日志：** 游戏跑满 60 秒，`Player.log` 里不能有异常。
8. **在网页包上验收。**
   - 照 `4afca78\web-smoke2.cjs` 的做法，起本地静态服务器，用无头 Chrome 打开。
   - 检查以下几点并截图：
     - 能进主菜单；
     - 点 Start Shift 能开始游戏；
     - 设置面板里没有显示模式这一行；
     - 切到中文能看见中文字（或者语言按钮已经按退路隐藏）；
     - 没有报错。
9. **做 itch 上传包。** 放在 `F:\UCSC\CMPM125\NightShift-Release\itch-upload\`：
   - 两个 ZIP；
   - `cover.png`、`screenshots/`、`gifs/`；
   - `icon-256.png`，以及用最近邻放大的 `icon-512.png`；
   - `page.md`，开头加上图标，网页版说明按第 4 步的结果改；
   - `UPLOAD.md`：用中文写，一步一个点击。从 itch.io 的 Dashboard → Create new project 开始，每个栏位写明要填的值，包括：
     - 标题；
     - Kind of project 选 HTML；
     - 上传网页版 ZIP，勾选 played in the browser，画面 960×540，打开全屏按钮；
     - Windows 版 ZIP 标成 Windows；
     - 简介和 Short description；
     - 封面和截图；
     - 类型选 Action；
     - 生成式 AI 披露；
     - 可见性选 Public；
     - 可选：把 Weichen Sun 的 itch 账号加为合作者，界面名称以 itch 当时为准。

   同时把 `UPLOAD.md` 和 `page.md` 的最新版本同步回工作树的 `Docs/Release/itch/`，然后提交。
10. **写报告并提交。** 报告是 `Docs/Release/REPORT_RELEASE_FIX.md`，用中文写，内容包括：
    - 改了什么，每项附证据图链接；
    - 两个 ZIP 的路径、字节数和 SHA-256；
    - 所有验证的结果；
    - 走了哪些退路；
    - 留给用户做的事：
      - 把 `release/icon-window-itch` 合并到 main 并推送。合并前先处理主仓库检出里已暂存的改动；
      - 照 `itch-upload\UPLOAD.md` 上传并公开；
      - 如果 GitHub 上放过 `4afca78` 那两个 ZIP，换成新的。

## 6. 完成标准

以下全部满足才算完成。做不到的项在报告里写明原因和当前状态。

- [ ] 新 exe 的图标是 Kestrel，而且和 `4afca78` 那份不一样。产品名和公司名正确，没有 Unity 启动画面。
- [ ] 设置面板能在全屏和窗口之间切换，中英文都正确。Alt+Enter 切换后，面板显示的状态也同步。
- [ ] 窗口能自由拖动大小。5 种窗口大小的截图里都是 16:9 画面加黑边，HUD 和菜单都在画面里面，看到的世界范围不变。
- [ ] 网页版能玩，没有显示模式这一行，中文能显示或者已经按退路处理。
- [ ] 现有验证没有因为这次改动新增失败，M8 通过。
- [ ] `git diff --name-only main..HEAD` 没有超出第 3 节列出的路径。
- [ ] `itch-upload\` 里的东西齐全，用户照 `UPLOAD.md` 操作就能发布。
- [ ] 报告写好，所有改动都提交在 `release/icon-window-itch` 上。没有推送，也没有合并。
