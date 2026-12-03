# Night Shift 1.0.0 发布验收

Windows x64 和 WebGL 上传包已生成。构建源为 `release/icon-window-itch` 的 `d21b43b`，基线为 `main` 的 `4afca78`。M1 至 M8 全部通过。现有双语 HUD 文本校验有两条基线失败，详见下文。

## 交付文件

上传目录为 `F:\UCSC\CMPM125\NightShift-Release\itch-upload\`。其中的两个 ZIP 与下表的原件逐字节一致。

| 构建文件 | 字节 | SHA-256 |
| --- | ---: | --- |
| `F:\UCSC\CMPM125\NightShift-Release\d21b43b\NightShift-Windows-x64.zip` | 42,697,291 | `cf54e0dac270012d98a9d4b7bd2bfa8999897792d45c467a1440dd80e7176ed8` |
| `F:\UCSC\CMPM125\NightShift-Release\d21b43b\NightShift-WebGL.zip` | 16,013,492 | `d0333e3a83cf679d6725611249a59a8cdc646c63a165a538a5a3963d08663abd` |

Windows 包含 186 个文件，网页包含 5 个文件，根目录有 `index.html`。两个 ZIP 都通过 CRC 全检，已排除 BackUpThisFolder、DoNotShip 和测试程序集。网页包低于 30 MB。上传目录另有封面、5 张原有截图、2 张原有 GIF、两种尺寸的头像与两份文案，共 14 个文件。512 像素头像与最近邻放大的 256 像素图逐像素相同。[中文上传清单](itch/UPLOAD.md) · [双语页面](itch/page.md) · [封面](itch/cover.png)

## Windows 图标与设置

从新旧 exe 分别调用 `System.Drawing.Icon.ExtractAssociatedIcon`。新图为 Kestrel 侧面头像，旧图为 Unity 方块。发布配置日志为 `splash=False`，项目版本为 1.0.0。包内 `NightShift_Data/app.info` 的两行依次为 `Night Shift Team`、`Night Shift`。[新 exe 图标](evidence/icon-d21b43b.png) · [旧 exe 图标](evidence/icon-4afca78.png)

主菜单和暂停菜单都能打开同一设置面板。显示模式从窗口切到显示器原生的 2560 × 1440 无边框全屏，再切回时实际客户区恢复至 640 × 360。切为中文后，向窗口发送 Alt+Enter 系统按键，读到的模式与面板上的“全屏”一致。[主菜单设置](evidence/win-main-options.png) · [暂停菜单设置](evidence/win-pause-options.png) · [全屏](evidence/win-fullscreen.png) · [恢复窗口](evidence/win-restored.png) · [中文窗口](evidence/win-chinese-windowed.png) · [Alt+Enter 后](evidence/win-alt-enter.png)

用命令行指定 1280 × 720 窗口进入第一晚，再用 SetWindowPos 修改客户区。逐张扫描 RGB 像素确定边界。带黑边时，画幅外像素全部为纯黑。相机读数和仓库地砖、障碍物、警戒线用于核对视野。HUD 的生命、波次、资源和技能提示在可见画幅内，640 × 360 的暂停设置也能操作。[基准画面](evidence/win-play-1280x720.png)

| 客户区及原图 | 有效画面（像素） | 每侧黑边 | 相机视野（世界单位） |
| --- | --- | --- | --- |
| [1600 × 900](evidence/win-play-1600x900.png) | 1600 × 900 | 0 | 20 × 11.25 |
| [1280 × 960](evidence/win-play-1280x960.png) | 1280 × 720 | 上下 120 | 20 × 11.25 |
| [2400 × 1000](evidence/win-play-2400x1000.png) | 1778 × 1000 | 左右 311 | 19.9975 × 11.25 |
| [800 × 600](evidence/win-play-800x600.png) | 800 × 450 | 上下 75 | 20 × 11.25 |
| [640 × 360](evidence/win-play-640x360.png) | 640 × 360 | 0 | 20 × 11.25 |

超宽客户区的理论画幅宽度为 1777.78 像素。实际画幅取整至 1778；相机投影宽度读数相差 0.0025 个世界单位。五种画幅均在要求的 2 像素容差内。

Windows 互动截图使用真实发布 exe、场景、资源和游戏程序集。为在独立桌面点击 UI，仅在临时副本中新增测试程序集和两个加载清单条目。按坐标发出的点击经过游戏的 UI 命中检测和按钮处理逻辑。窗口大小、Alt+Enter 和截图取自 Win32，Alt+Enter 也在原始解压包上单独核验。干净 ZIP 的 启动前将本游戏主音量置零。原包独立运行 65 秒后正常退出，退出码 0，Player 日志未检出异常。随后恢复了测试前的音量值。[验收记录](evidence/verification.txt)

## WebGL

Chrome 从本地 HTTP 服务打开上传 ZIP 的解压内容。主菜单能载入，切换简体中文后可读到“夜班”“开始值班”和“设置”。设置面板隐藏了显示模式行，点击“开始值班”后可见游戏画面和 HUD。没有页面异常、Unity 异常、控制台 error 或失败请求。日志仍有缓存响应头、持久化同步和未启用的 FSR 着色器警告。保留中文切换功能。[英文主菜单](evidence/web-menu.png) · [中文主菜单](evidence/web-chinese.png) · [网页设置](evidence/web-options.png) · [中文游戏画面](evidence/web-play.png)

## 批处理验证

| 检查 | 结果 |
| --- | --- |
| 初次导入、脚本编译、NightShiftRelease.Configure | 通过 |
| M1、M2、M3、M4 | 全部 PASS |
| M5、M6、M7 | 全部 PASS |
| M8 | PASS，覆盖双语词条、行与按钮绑定、平台显示规则、三档预设、窗口尺寸存取及无效尺寸 |
| ArtUiVerification | 新旧版本同样失败。100 × 19 的 Hover Ready 标签在 2 倍缩放下，英文长提示可容纳 10/18 个字符，中文可容纳 8/11 个字符。在全新 `4afca78` 工作树复现，未新增失败项 |
| NightShiftRelease.Windows、NightShiftRelease.Web | 两个 StrictMode 非开发构建均成功，构建汇总各为 0 错误、0 警告 |
| git 路径范围 | 对照允许列表核验 `git diff --name-only main..HEAD`，提交全部在范围内 |

部分 M1–M7 的 Unity 编辑器启动日志在测试开始前出现搜索索引异常，验证入口随后给出 PASS 与退出码 0。第一次 WebGL 构建因 E 盘编辑器缺少模块退出，随后使用同版本完整工具链成功。此次保留了基线 HUD 和玩法，其他取舍见[发布决定记录](DECISIONS_RELEASE_FIX.md)。

## 留给项目负责人

1. 合并前先处理主仓库检出中已暂存的改动，再将 `release/icon-window-itch` 合并到 `main` 并推送。
2. 打开 `F:\UCSC\CMPM125\NightShift-Release\itch-upload\UPLOAD.md`，按清单上传并预览，最后由负责人选择 **Public** 并发布。
3. 如果 GitHub 上已经提供 `4afca78` 的旧 ZIP，请替换成上表中的两个新包。
