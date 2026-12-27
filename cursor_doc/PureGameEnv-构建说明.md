# PureGameEnv 构建说明

## 1. 用途与工程位置

PureGameEnv 在终端中运行 Unity 工程的共享 C# 逻辑。准备好本机依赖后，无需启动 Unity 编辑器即可编译代码、手动操作游戏流程，或自动检查登录、开战和返回主页。

终端直接编译共享源码，跳过 Unity 的启动器和 YooAsset 补丁流程。普通模式和启用 HybridCLR 的工程都可沿用下列步骤，无需安装 HybridCLR 工具链或复制热更 DLL。第 3 节列出的 Unity 托管引用和 Luban 依赖仍需准备。

主工程 [PureGameEnv.csproj](../PureCsproj/PureGameEnv/PureGameEnv.csproj) 通过项目引用构建 [UniTask](../PureCsproj/UniTask/UniTask.csproj) 和 [LitMotion](../PureCsproj/LitMotion/LitMotion.csproj) 子集。用 IDE 时可打开 [PureGameEnv.sln](../PureCsproj/PureGameEnv.sln)。目录组织约定见 [PureCsproj 总览](../PureCsproj/Readme.md)。

## 2. 快速开始

首次使用请先完成[环境准备](#3-环境准备)。在**仓库根目录**打开 PowerShell，按需选择一条命令。`dotnet run` 会自动构建项目。遇到错误可直接查阅[常见问题与排查](#5-常见问题与排查)。

**编译 Debug 版本**

```powershell
dotnet build PureCsproj/PureGameEnv/PureGameEnv.csproj -c Debug
```

**自动验收主流程**　执行完毕后进程自行退出。通过时输出 `FLOW_SMOKE PASS`，退出码为 `0`。详见[验收步骤](#主流程验收)。

```powershell
dotnet run --project PureCsproj/PureGameEnv/PureGameEnv.csproj -- --cli --smoke-flow
```

**手动运行**　在交互终端收到登录提示后输入 `login`，进入主页后依次输入 `battle.start`、`battle.exit`、`quit`，每条命令按回车提交。更多操作见[交互命令](#交互命令)。

```powershell
dotnet run --project PureCsproj/PureGameEnv/PureGameEnv.csproj
```

## 3. 环境准备

### .NET SDK 与运行时

三个项目的目标框架均为 `net5.0`。安装新版 SDK 不会自动改变项目的目标框架。

| 阶段 | 检查命令 | 需要的环境 |
|---|---|---|
| 编译 | `dotnet --list-sdks` | 支持 `net5.0` 的 SDK，还需相应的目标框架引用包 |
| 运行 | `dotnet --list-runtimes` | 默认需要 `Microsoft.NETCore.App 5.0.x`，可与新版 SDK 共存 |

### Unity 托管引用（refs）

按 [ProjectSettings/ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) 中的 `m_EditorVersion` 选择 Unity 安装目录。从该目录的 `Editor/Data/Managed/UnityEngine/` 复制以下文件到 `PureCsproj/PureGameEnv/refs/`。

- `UnityEngine.CoreModule.dll`
- `UnityEngine.SharedInternalsModule.dll`
- `UnityEngine.dll`

[PureCsproj/.gitignore](../PureCsproj/.gitignore) 忽略这些 DLL，每个工作区都需自行准备。PureGameEnv 与 LitMotion 共用这些引用。构建时会将 DLL 复制到输出目录（`Private=true`），供运行时反射解析 `UnityEngine` 类型。依赖 Unity 原生引擎的 API（如 `Resources.Load`）仍不可用。

### 编译依赖

- **Luban**　确认 Unity 已导入 `com.code-philosophy.luban` 包。主工程直接编入 `Library/PackageCache/com.code-philosophy.luban@*/Runtime/**/*.cs`，供 `Assets/HotScripts/Product/Content/Gen/Luban/` 下的生成代码使用。包缓存不进 Git，新工作区缺少缓存时先用 Unity 打开工程，等待包导入完成。
- **Newtonsoft.Json**　确认仓库中有 `Assets/Plugins/Newtonsoft.Json.dll`。
- **Terminal.Gui**　首次构建时需能从本机缓存或 NuGet 包源还原依赖，版本由 [PureGameEnv.csproj](../PureCsproj/PureGameEnv/PureGameEnv.csproj) 指定。

### 运行数据

宿主从程序输出目录（`AppContext.BaseDirectory`）逐级向上查找仓库中的 `Assets`。单独把 `bin/` 拷到仓库外会破坏这层目录关系。下表中的路径相对 `Assets/HotAssets/`。

| 使用时机 | 读取的磁盘数据 |
|---|---|
| 注册配表服务 | `Config/Luban/*.json`，生成步骤见 [Luban 配表管线说明](Luban配表管线说明.md#12-改表后重新生成) |
| 加载本地化 | `Config/App/language.json`（如存在）和 `Localization/<语言>/str_main/*.json` |
| 战斗中初始化序列帧对练角色 | `Demo/Textures/ActKitRes/<帧包地址>.json`，使用逻辑播放器，无需加载 Unity 图集 |

## 4. 构建与运行

### 主流程验收

执行[快速开始](#2-快速开始)中带 `--cli --smoke-flow` 的命令。**只有输出 `FLOW_SMOKE PASS` 且退出码为 `0` 才算通过。** 在 PowerShell 中可紧接着输入 `$LASTEXITCODE` 查看退出码。

验收模式禁用普通 CLI 的自动登录和开战。[FlowSmokeSession](../PureCsproj/PureGameEnv/src/FlowSmokeSession.cs) 通过与交互模式相同的命令队列执行以下检查。

1. 在登录页执行 `show`、`actions`，登录后在主页重复查询，确认查询不会改变状态。
2. 从主页开战，确认主世界已激活。重复开战应返回 `Rejected`，并保留原世界实例。
3. 返回主页，确认主世界已释放。重复返回应被拒绝。再次开战应创建新实例，随后再次退出战斗。

[Program](../PureCsproj/PureGameEnv/Program.cs) 在游戏环境清理成功后才输出通过标记。验收覆盖主流程状态与世界生命周期，不覆盖 Unity 画面或序列帧命中效果。

### CLI 与 TUI 选择

普通运行时，[HostModeSelector](../PureCsproj/PureGameEnv/src/HostModeSelector.cs) 根据标准输入和输出选择全屏界面（TUI）或流式输出（CLI）。

| 重定向情况 | 默认宿主 | 登录与开战 |
|---|---|---|
| 输入、输出均未重定向 | TUI | 在命令框手动登录，进入主页后等待开战命令 |
| 仅输出重定向 | CLI | 仍从键盘接收命令，需手动登录和开战 |
| 输入重定向，无论输出去向 | CLI | 自动登录，首次满足开战条件时将 `battle.start` 入队一次，之后持续运行 |

在交互运行命令末尾加 `-- --cli` 或 `-- --tui` 可显式选择宿主。两个选项互斥。输入或输出重定向时，强制选择 TUI 会报错退出。

**普通 CLI 不会逐行执行管道输入，也不会在管道结束时自动退出。** 脚本需要自动结束并检查退出码时，请使用[主流程验收](#主流程验收)。

### 交互命令

CLI 和 TUI 共用 [HostCommands](../PureCsproj/PureGameEnv/src/HostCommands.cs)。`show` 和 `actions` 只查询状态，不触发登录或状态切换。

| 命令或按键 | 预期结果 |
|---|---|
| `login` | 从登录页进入主页 `ES_Main`。登录页也接受未被宿主命令占用的非空文本 |
| `show` | 显示当前状态（`state`）、主世界是否存在（`world`）和世界模块是否激活（`active`） |
| `actions` | 列出开战和返回主页是否可用，以及不可用的原因 |
| `battle.start` | 从主页进入 `ES_Battle`，创建并激活主世界 |
| `space` 或空格键 | 在 Demo 战斗进行中补刷一个普通敌人 |
| `battle.exit` | 释放主世界并返回 `ES_Main` |
| `help` | 显示命令列表 |
| `quit` 或 Ctrl+C | 退出宿主。TUI 还支持 Esc 或 Ctrl+Q |

终端与 Unity 面板都通过 `FlowInteraction.Submit` 提交开战和返回请求，提交时会重新校验条件。`Applied` 表示切换生效，`Rejected` 表示条件不满足，`Failed` 表示执行失败。具体原因见 `reason` 和[开战和返回主页](项目说明文档.md#33-开战和返回主页)。

战斗中，终端推进动作和接触判定。TUI 用 [ASCII 网格](../PureCsproj/PureGameEnv/src/EntityCanvas.cs) 显示逻辑实体位置，`e` 代表单个实体，数字代表同格实体数，`*` 代表同格至少 10 个实体。网格不渲染 Unity 角色或序列帧动画。实体行为见 [Demo 战斗中的两类实体](Product知识库概要.md#demo-战斗中的两类实体)。

## 5. 常见问题与排查

| 现象 | 可能原因 | 排查方法 |
|---|---|---|
| 编译时找不到 `UnityEngine.CoreModule` 等程序集 | 本机缺少 Unity 托管引用 | 按[环境准备](#3-环境准备)核对 `refs/` 中的三份 DLL 及其来源版本 |
| 生成代码找不到 `Luban` 或 `Luban.SimpleJSON` | 本机缺少 Luban 运行时源码 | 检查 `Library/PackageCache/com.code-philosophy.luban@*/Runtime/`，缺失时用 Unity 导入包 |
| 编译成功，启动时提示缺少 `Microsoft.NETCore.App` | 缺少目标运行时 | 执行 `dotnet --list-runtimes`，确认已安装 .NET 5 运行时 |
| `[Config] Luban json dir not found` | 从程序输出目录向上找不到配表目录 | 确认 `Assets/HotAssets/Config/Luban/` 存在，并使用仓库内的构建产物运行 |
| `[Config] missing` 或 `[Config] empty` | 配表文件缺失或为空 | 按日志中的路径或表名检查 JSON，必要时[重新生成配表](Luban配表管线说明.md#12-改表后重新生成) |
| 管道结束后进程仍在运行 | 普通 CLI 持续推进逻辑帧 | 自动化脚本改用[快速开始](#2-快速开始)中的 `--cli --smoke-flow` 命令 |
| `FLOW_SMOKE FAIL` | 初始化、流程检查或清理失败 | 先看 `step` 确定失败阶段，再对照 `expected`、`actual` 和 `error` 中的异常 |

排查配表时，`AddService_Config` 表示开始注册服务，`[Config] Tables ready` 表示已完成表对象构造。即使 `Tbitem` 为空也会输出 `Tables ready`，需要核对数据时请继续查看同一行的 `count` 或 `empty`。

## 6. 实现原理与兼容性

### 源码范围与排除规则

[PureGameEnv.csproj](../PureCsproj/PureGameEnv/PureGameEnv.csproj) 编入本工程的 `Program.cs`、`src/**/*.cs` 和 Luban 运行时源码。对 `Assets/HotScripts/Framework/` 与 `Assets/HotScripts/Product/` 下的 C# 源码，按以下规则筛选。

- 排除名称以 `.Unity` 结尾的目录及 `*.Unity.cs` 文件，与 `XEditor.UnityPartingTool` 的分层规则一致。
- 排除所有名为 `Editor` 的目录。终端工程不引用 `UnityEditor.dll`，无法使用 `CustomEditor`、`MenuItem` 等编辑器 API。
- 排除 `Product/Content/UIScripts/`，这些脚本依赖 `SvcUI.Unity` 和 `UnityEngine.UI`。

[GameEntry](../Assets/HotScripts/Framework/GameEntry.cs) 和 [GEnvProduct](../Assets/HotScripts/Product/GameEnv/GEnvEx.Product.cs) 通过 `CONSOLE_CLIENT` 区分宿主。终端保留配表、本地化和共享池，跳过 Unity 资源、输入、GameObject 池和 UI 等专用服务。无参 `AddService_Coroutine()` 注册的协程由 `IEnvUpdate` 驱动，支持等待一帧（`null`）、嵌套 `IEnumerator` 和等待其他 `CoroutineHandler` 结束。

### 入口与计时

[Program](../PureCsproj/PureGameEnv/Program.cs) 先调用宿主的 `Install` 绑定输入输出，再调用 `GameEntry.GameEntryInit()` 完成 `Awake` 和 `Start`。退出时在 `finally` 中调用 `entry?.DestroyEntry()` 释放游戏环境。

- [GameSession.Tick](../PureCsproj/PureGameEnv/src/GameSession.cs) 每次最多处理一条命令，转发空格事件，再依次调用 `FixedUpdate`、`Update` 和 `LateUpdate`。命令返回的状态快照早于本次逻辑更新。
- [TimeService_Console](../Assets/HotScripts/Framework/Services/SvcTickTime/Impl/TickTimeService.Console.cs) 的未缩放步长 `CLI_TickDt` 为 0.02 秒。`deltaTime` 和 `fixedDeltaTime` 均为 `CLI_TickDt × timeScale`。
- 宿主独立控制调用频率。[普通 CLI](../PureCsproj/PureGameEnv/src/CliSession.cs) 每轮结束后等待 20 毫秒，[TUI](../PureCsproj/PureGameEnv/src/TuiSession.cs) 使用 50 毫秒的定时器，验收模式直接推进逻辑帧。实际经过的时间还受处理耗时和调度影响。

### ViewWrapper 命令行占位

[ViewWrapper 目录](../Assets/HotScripts/Framework/Subassembly/ECWorld.LiteUnity/LogicComponent/ViewComponent/ViewWrapper/) 下的 `AsyncAssetViewWrapper` 与 `PooledAssetViewWrapper` 都是分部类。共享部分满足 `RequestViewLoad` 的泛型约束，加载、实例化和还池逻辑放在 `*.Unity.cs` 中。

PureGameEnv 排除这些 Unity 文件后，编译器会移除没有实现的 `partial void` 调用。终端不进入 `SysViewLoader`，不依赖 YooAsset，也不加载真实视图资源。

### UniTask 支持范围

[UniTask.csproj](../PureCsproj/UniTask/UniTask.csproj) 从 `Assets/Plugins/UniTask/Runtime/` 选取不依赖 Unity 的源码，定义 `UNITASK_NETCORE`。`Yield` 和 `IAsyncEnumerable` 互转补丁放在 [NetCore 目录](../PureCsproj/UniTask/NetCore/)，无需修改插件。

- **支持**　`async UniTask`、`UniTaskVoid`、`WhenAll`、`WhenAny`、`UniTaskCompletionSource`、`SwitchToThreadPool`、`Run`、`Yield()` 和 LINQ（不含 `Linq/UnityExtensions`）。`Yield()` 通过线程池或同步上下文恢复执行。
- **不支持**　终端主循环不驱动 Unity PlayerLoop，无法使用 `Delay`、`WaitUntil`、`Yield(PlayerLoopTiming)`、`SwitchToMainThread` 和 Triggers 等依赖它的 API。

### LitMotion 支持范围

[LitMotion.csproj](../PureCsproj/LitMotion/LitMotion.csproj) 引用 `Assets/AOTScripts/ThirdParty/LitMotion/Runtime/`，用 [src/shim/](../PureCsproj/LitMotion/src/shim/) 下的托管 `UpdateRunner` 和编译桩替代原生依赖。编译期适配代码保留在子工程内，不写回 `Assets/`。

`GameEntry` 在 `Awake` 中将 `MotionScheduler.DefaultScheduler` 设为 `MotionScheduler.Manual`，在 `Update` 中调用 `ManualMotionDispatcher.Default.Update(G.deltaTime)`。进入战斗并创建世界后，[SysDebugDemo](../Assets/HotScripts/Product/Content/MainWorlds/System/Debug/SysDebugDemo.cs) 首次执行 `Execute` 时启动示例。

- **支持**　`LMotion.Create`、`WithEase(Ease)`、`Bind` 和 `WithOnComplete` 等数值补间操作。
- **不支持**　PlayerLoop 默认调度、`WithEase(AnimationCurve)`、`AddTo(GameObject)`、Extensions 绑定、Punch、Shake、FixedString 和原生 Job。
