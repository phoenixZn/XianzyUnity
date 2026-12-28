# XTools 构建与热更新指南

**新工程默认使用普通模式。** 用 [Unity 2022.3.62f3](../ProjectSettings/ProjectVersion.txt#L1) 打开项目，等常规依赖恢复、脚本编译完成，在 [StartScene](../Assets/Launcher/StartScene.unity#L169) 保留 `EditorSimulateMode` 并点 Play。两种代码模式的编辑器运行都不需要安装 HybridCLR 本地工具链、生成 AOT 或复制 DLL。

工程通过安装或移除 HybridCLR 官方插件切换代码模式。适配源码保留在 `Assets/Integrations/HybridCLR/`，由 Unity 按条件编译。普通 Player 的构建与裁剪适配、热更基包准备及发布校验自动化仍待完成。

日常开发和切换见[第 4 节](#4-首次运行与脚本-raw-包准备)。下文的构建操作适用于已启用 HybridCLR 的项目。发布前先按第 2.4 节选择包，再核对第 6 节的配置。制作旧主包的补丁时，先按第 3.1 节准备校验文件。

---

## 1. 架构总览

Unity 的 `XTools` 菜单按以下顺序排列。前三项在两种代码模式下都可见。

1. `XTools/App Builder` 打开构建窗口。
2. `XTools/代码运行模式` 提供 `普通模式` 和 `启用 HybridCLR` 两个选项。
3. [XTools/Luban/生成 Luban 配置](../Assets/Editor/Luban/LubanGenMenu.cs#L16) 运行配表生成脚本。
4. `XTools/HybridCLR` 仅在安装插件并编译成功后出现，提供第 3 节的工程构建命令。插件自己的 `HybridCLR` 顶级菜单仍提供安装工具链、编译和生成等操作。

| 模块 | 作用 |
|------|------|
| [CodeModeSwitcher](../Assets/Editor/AppBuilder/HybridCLR/CodeModeSwitcher.cs#L52) | 常驻菜单只安装或移除 `com.code-philosophy.hybridclr`，等脚本重载后检查结果。 |
| [AppConfig.HybridClrEnabled](../Assets/AOTScripts/AppRuntime/AppConfig.cs#L7) | [AOTPublic 的版本定义](../Assets/AOTScripts/AOTPublic.asmdef#L16) 在检测到官方插件时定义 `XEASE_HYBRIDCLR`，此时该属性返回 `true`。仅修改插件设置中的启用开关不会切换代码模式。 |
| [XeaseHybridDllGroup](../Assets/Editor/AppBuilder/HybridCLR/XeaseHybridDllGroup.cs#L12) | 控制两个 DLL 收集组。普通模式或进入、运行 Play 时关闭，保留 Raw 包中的配置及语言文件。 |
| [AppBuilderWindow](../Assets/Editor/AppBuilder/AppBuilderWindow.cs#L32) | 常驻编辑器窗口。普通模式显示启用说明，热更模式选择两份设置并展示构建 UI。 |
| [IHybridBuildTools](../Assets/Editor/AppBuilder/HybridCLR/IHybridBuildTools.cs#L2) | 常驻编辑器与可选 [HybridBuildTools](../Assets/Integrations/HybridCLR/Editor/HybridBuildTools.cs#L5) 的接口，由窗口使用 `TypeCache` 查找唯一实现，负责读取安装状态、同步开关和调用专用构建步骤。 |
| `AppBuildSettings` | 保存输出路径、版本号、YooAsset 包、AOT 和热更 DLL 收集目录及构建选项。 |
| `AppBuildPipeViewerBase` | 显示输出目录、版本、加密、压缩、内置文件复制策略、DLL 目录与构建选项。 |
| `AppScriptableBuildPipelineViewer` | 执行预检、`StartBuild` 和 `BuildFinish`，写 `RuntimeSettings.json` 并递增相应版本。 |
| `HybrdiScriptableBuildPipeline` | 在 YooAsset 的 RawFile 任务链中插入 `XTaskBuildScript_SBP`。 |
| `XTaskBuildScript_SBP` | 在生成 BuildMap 前编译热更 DLL，将 AOT 补充 DLL 与热更 DLL 复制到收集目录。 |
| `BuildHelper` | 提供可选的 APK 构建、元数据校验、DLL 复制和 link.xml 补全菜单。 |

`Assets/Editor/AppBuilder/` 存放构建窗口、配置和 UXML。子目录 `HybridCLR/` 中的模式切换菜单、DLL 收集规则、构建接口和脚本包参数同属常驻的 [HybridEditor 程序集](../Assets/Editor/EditorSet.asmdef)。[Xease.HybridCLR.Editor](../Assets/Integrations/HybridCLR/Editor/Xease.HybridCLR.Editor.asmdef) 承接表内最后三项及插件、dnlib 依赖。[Xease.HybridCLR.Runtime](../Assets/Integrations/HybridCLR/Runtime/Xease.HybridCLR.Runtime.asmdef) 提供两个加载状态。两个程序集各自用 `versionDefines` 检测官方插件，通过 `defineConstraints` 限制编译。普通模式下两者都不参与编译，常驻 `Launcher`、`HotUpdate` 和 `HybridEditor` 都不直接引用插件。

---

## 2. App Builder 窗口

### 2.1 打开方式与前置条件

选择 `XTools/App Builder`。普通模式下，窗口只显示启用方式。要使用热更构建功能，请选择 `XTools/代码运行模式/启用 HybridCLR` 并等待编译完成。

启用热更新后，若窗口出现“热更构建待准备”，说明本机工具链未安装或版本不匹配。此提示不影响 Play。窗口会查找以下资产。
- 至少一份 [AppBuildSettings](../Assets/Editor/AppBuilder/AppBuildSettings.asset) 构建设置。
- 至少一份 [AppRuntimeSettings](../Assets/AOTScripts/AppRuntime/AppRuntimeSettings.asset) 运行设置，供启动器在两种代码模式下读取服务器地址、发行版本和各包版本。
- [YooAsset 收集设置](../Assets/AssetBundleCollectorSetting.asset#L18) 中至少两个包，否则界面显示 `PackageErrorLabel`，不会完整创建。

### 2.2 工具栏两个下拉菜单

1. 选择 **AppBuildSettings**
   - 切换当前使用的构建配置资产，切换后刷新下方管线视图。

2. 选择 **AppRuntimeSettings**
   - 绑定到当前 `AppBuildSettings.RuntimeSettings`。成功构建后写回 `Packages` 和 `RuntimeSettings.json`，仅 `BuildApplication` 同步运行端的 `ReleaseBuildVersion`。

### 2.3 主界面「构建」按钮（内部流程）

1. 确认对话框后 `EditorApplication.delayCall += ExecuteBuild`。
2. [ExecuteBuild](../Assets/Editor/AppBuilder/AppScriptableBuildPipelineViewer.cs#L22) 拒绝在即将进入 Play、Play 运行中或热更新构建已停用时执行。其余情况按 `appBuildOption` 分支校验。
   - **BuildScript / BuildAll** 通过 `IHybridBuildTools` 调用 `BuildHelper.CheckAccessMissingMetadata()`。该检查早于管线内编译，须先准备本次 DLL，见第 3.1 节。
   - **BuildScript / BuildAll / BuildApplication** 调用 `CheckScriptPathExsist()`，要求脚本包中存在与 `PatchedAOTDLLFolder`、`HotUpdateDLLFolder` 的 GUID 分别一致的收集项。
   - **BuildAsset / BuildAll / BuildApplication** 要求 `AssetPackages` 非空。
3. **`StartBuild()`** 按下表执行。任一构建步骤返回失败即中止，成功走完才进入 `BuildFinish()`。
4. **`BuildFinish()`** 将参与构建的包名和本次包版本合并到 `RuntimeSettings.Packages`，按模式递增构建端计数并写出运行配置。下方第 2.5 节说明版本与目录的对应关系。

### 2.4 `AppBuildOption` 何时选用

启用热更新后按 [YooAsset 收集配置](../Assets/AssetBundleCollectorSetting.asset#L19) 在窗口的 `App Build Option` 中选择构建选项。**仅改表或多语言也要构建 Raw 包。**

- `PackDemoAsset` 收集 UI、贴图、预制体等普通 AssetBundle（AB）资源。
- `PackMainScript` 在热更构建时额外收集 DLL 及清单。其余内容包括`Assets/HotAssets/Config/` 下的配置（含 `Luban/` 子目录里的 [Luban JSON](Luban配表管线说明.md)）、`Assets/HotAssets/Demo/Audio/Config/` 下的音频配置，以及 `Assets/HotAssets/Localization/` 下已配置的语言文件，均按 Raw 文件打包。

| 选项 | 构建顺序 | 适用改动 |
|------|------|----------------|
| **None** | `ExecuteBuild` 直接返回 | 仅查看配置。 |
| **BuildAsset** | 对 `AssetPackages` 中每个包调用 `BuildAsset(package)`，走 YooAsset `ScriptableBuildPipeline` | 仅普通 AB 资源变化。 |
| **BuildScript** | 仅 `BuildScriptPackage()`，走含 `XTaskBuildScript_SBP` 的 Raw 管线 | 仅热更代码或脚本包内 Raw 文件变化，且元数据校验通过。 |
| **BuildAll** | 对每个资源包先 `BuildScriptPackage()` 再 `BuildAsset(package)`，有多个资源包时会重复构建脚本包 | 热更代码或 Raw 文件与 AB 资源一起变化，且元数据校验通过。不会生成 APK。 |
| **BuildApplication** | `BuildHelper.BuildAPK(...)` → 构建一次脚本包 → 逐个构建资源包 | 首次发布、换基包或需更新 HybridCLR / IL2CPP 裁剪结果。当前仅支持 Android，其他平台 `BuildApplication()` 返回 `false`。 |

### 2.5 版本写回与输出目录

- `BuildAsset` 递增 `AssetBuildVersion`，`BuildScript` 递增 `ScriptBuildVersion`，`BuildAll` 和 `BuildApplication` 各递增这两项一次。包版本记录的是递增前用于本次构建的值。
- 只有 `BuildApplication` 会把本次 `ReleaseBuildVersion` 写到运行端，再递增构建端的发布版本。界面「自增版本」开关切换计数值和日期加分钟数的显示，`BuildFinish()` 不读取该开关，关闭后仍按模式递增。
- 当前 `buildOutputPath` 配置为 `../XianzyOuput/Bundles`（沿用配置拼写）。`RuntimeSettings.json` 直接写在此根目录。APK 和 YooAsset 包的输出根目录由 `GetBuildOutputPath()` 拼上**本次构建端发布版本**。`BuildApplication` 结束时 `RevealInFinder` 使用的是递增后的路径，查找本次产物时以构建时的版本为准。

---

## 3. `XTools/HybridCLR` 菜单项（`BuildHelper`）

### 3.1 `XTools/HybridCLR/验证元数据是否需要补充`

`MissingMetadataChecker` 直接读取磁盘文件。**BuildScript / BuildAll 发布前**按以下顺序操作，即便只改 Raw 配置也会经过同一检查。

1. 出基包时按平台、发布版本留存完整的裁剪后 AOT DLL。热更时选定相同的目标平台，确认 `SettingsUtil.GetAssembliesPostIl2CppStripDir(target)` 使用该基包的留存结果。当前裁剪输出根目录为 `HybridCLRData/AssembliesPostIl2CppStrip/`。`Generate/All` 或重新生成 AOT 可能覆盖此目录，掩盖目标基包实际缺少的元数据。
2. 执行 `HybridCLR/CompileDll/ActiveBuildTarget` 或 `XTools/HybridCLR/生成热更新 DLL 并复制`，先编译本次目标平台的热更 DLL。核对编译结果，避免校验读到旧文件。Builder 进入 `XTaskBuildScript_SBP` 后才会再次编译。
3. 执行本节菜单。校验器从 `SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target)` 读取 `HotUpdateAssemblyFilesExcludePreserved` 列出的 DLL，与上面的 AOT 对照。通过后再构建。失败时先核对两端输入，若确认引用了基包已裁掉的类型或方法，应调整热更代码或通过 `BuildApplication` 发布新基包。

### 3.2 `XTools/HybridCLR/获取需要补充元数据的 DLL`

- [分析命令](../Assets/Integrations/HybridCLR/Editor/BuildHelper.cs#L183) 编译热更 DLL，再用 `AssemblyReferenceDeepCollector` 和 `Analyzer` 分析泛型依赖，将结果赋给 `HybridCLRSettings.patchAOTAssemblies`。
- 裁剪后 AOT 就绪时可用它刷新补充程序集列表。此方法没有显式保存插件配置，核对设置和重载后的值。制作旧基包补丁时先核对该基包的归档列表和裁剪结果。

### 3.3 `XTools/HybridCLR/生成 AOT 补充文件并复制`

执行 `GenerateIl2CppDef` → `GenerateLinkXml` → `StripAOTDllCommand.GenerateStripedAOTDlls()`，再从裁剪产物中按 `patchAOTAssemblies` 复制到 `Assets/HotAssets/Dll_PatchedAOT/`，生成 `.bytes` 与 `AOTDLLs.txt`。适用于新基包准备或检查构建输入。此操作会重新生成裁剪产物，先留存要发布热更的基包 AOT。

### 3.4 `XTools/HybridCLR/生成热更新 DLL 并复制`

执行 `CompileDllCommand.CompileDllActiveBuildTarget()`，再将热更 DLL 复制到 `Assets/HotAssets/Dll_HotUpdate/`，生成 `.bytes` 与 `HotUpdateDLLs.txt`。用于热更构建和第 3.1 节的校验准备。菜单本身不打 Raw 包。

### 3.5 `XTools/HybridCLR/补全热更新预制体依赖`

- 扫描 `Assets/HotAssets` 下 Prefab 引用的 Unity/TMPro 类型，与 `Assets/HybridCLRData/Generated/link.xml` 合并，**输出到 `Assets/link.xml`** 并 `Refresh`。
- 发布主包前若热更预制体使用容易被裁剪的类型，检查该文件的差异。命令会覆盖受版本管理的 `Assets/link.xml`，`BuildAPK` 内也会执行。还需手工核对未激活子节点、缺失脚本和反射依赖。

### 3.6 `XTools/HybridCLR/打 APK 包`

- `Debug_BuildAPK()` 调用 `BuildAPK`，输出目录固定为项目根下的 `Bundles/`，示例版本为 `9999`。`BuildAPK` 将构建目标设为 `BuildTarget.Android`，运行前请先切到 Android 平台。
- [BuildAPK](../Assets/Integrations/HybridCLR/Editor/BuildHelper.cs#L85) 按以下顺序执行。
  - 生成 `Il2CppDef` 和 `LinkXml`。
  - 调用 `SupplementPrefabDependent()` 补全热更新预制体依赖。
  - `GetBuildScenes()` 收集 Build Settings 中启用的场景。
  - 成功则 `GetPatchedAOTAssemblyListToHybridCLRSettings()`、`MethodBridgeGeneratorCommand.GenerateMethodBridgeAndReversePInvokeWrapper()`。
- 此命令只生成调试 APK。`BuildApplication` 使用构建设置的输出路径和版本，并继续构建两个资源包。两者都在 `BuildPlayer` 完成后才重新生成方法桥，不能据此判断已生成的 APK 使用了新桥接。首次制作基包要先按第 4.3 节准备。

---

## 4. 首次运行与脚本 Raw 包准备

### 4.1 在编辑器首次运行

在默认启动场景直接点 Play。普通模板的 [manifest](../Packages/manifest.json#L2) 和 [锁文件](../Packages/packages-lock.json#L2) 不包含 HybridCLR 插件，仍需正常恢复 YooAsset、Luban 等依赖。无需创建 DLL 目录、下载 Installer 或执行生成菜单。

[启动器](../Assets/Launcher/MonoLauncher.Ex.cs#L128) 在所有编辑器资源模式下直接使用已编译的 `HotUpdate`。仅热更 Player 通过 [HybridClrStateRegistrar](../Assets/Integrations/HybridCLR/Runtime/HybridClrStateRegistrar.cs#L17) 注册 AOT 补充和热更 DLL 加载状态。两者最后都会[检查唯一的业务程序集](../Assets/Launcher/States/LStateStartGame.cs#L25)并调用 `Xease.GameEntry.GameEntryInit`。切换 YooAsset 的 `EPlayMode` 只会改变资源来源。

### 4.2 通过菜单切换工程

**升级旧工作区。** 若旧版已启用 HybridCLR，建议更新前先用原菜单切回普通模式，更新后按需重新启用。若更新后 `Packages/manifest.json` 仍引用旧路径的本地适配包，只移除该本地依赖条目，再让 UPM 重新解析。

退出 Play 并等待 Unity 完成编译、导入或当前构建。选择 `XTools/代码运行模式` 下的目标项。菜单会在切换期间禁用，等 UPM 解析、脚本重载结束，再看勾选项与 Console。

- **启用 HybridCLR**。菜单通过 [Client.Add](../Assets/Editor/AppBuilder/HybridCLR/CodeModeSwitcher.cs#L67) 从 Gitee 安装 `com.code-philosophy.hybridclr`，锁定到[指定提交](../Assets/Editor/AppBuilder/HybridCLR/CodeModeSwitcher.cs#L18) `59a3c3974a6e435e0ed57fb9af61fbbc6d17a8b7`。首次拉取需要可访问 Gitee。[重载后](../Assets/Editor/AppBuilder/HybridCLR/CodeModeSwitcher.cs#L141)核对插件安装状态、编译模式、提交、唯一构建工具实现及 `HotUpdate` 配置，补建收集目录、启用插件并报告工具链状态。此命令不安装本地工具链、不生成 DLL、不打包。
- **普通模式**。先停用插件构建回调，再通过 [Client.Remove](../Assets/Editor/AppBuilder/HybridCLR/CodeModeSwitcher.cs#L78) 移除官方插件。清理指向本项目工具链的进程级 `UNITY_IL2CPP_PATH`，保留适配源码、缓存与本地生成文件。编辑器会继续关闭两组 DLL 收集。旧产物仍可能留在 `StreamingAssets`，普通 Player 的出包流程尚未完成。

若提示切换未完成，在 Package Manager 核对官方插件的安装状态，并检查 Console 中的包解析或脚本编译错误。手动安装同名插件也会触发条件编译。再次选择当前项会复核模式与配置，不会自动替换已安装的插件版本。切换可能修改 `Packages/manifest.json`、`Packages/packages-lock.json` 和 `ProjectSettings/HybridCLRSettings.asset`，不会改变已发布 Player 的加载方式。

### 4.3 仅为热更构建准备 DLL

两种模式都需要 `PackMainScript` 的配表、音频配置与本地化。只有热更 Raw 包构建需要下表的文件。联机资源下载内容仍由服务器清单决定。

| 收集分组 | 实际目录 | 需要的文件 |
|---|---|---|
| `PatchedAOTDLL` | `Assets/HotAssets/Dll_PatchedAOT/` | `AOTDLLs.txt` 和清单中各程序集的 `.bytes` |
| `HotUpdateDLL` | `Assets/HotAssets/Dll_HotUpdate/` | `HotUpdateDLLs.txt` 和清单中各程序集的 `.bytes` |

1. 为新主包选择目标平台，核对 IL2CPP 和 Development 设置，运行 `HybridCLR/Installer...` 安装匹配的本地工具链。当前 Android 入口使用 `BuildOptions.None`。若维护已有基包，先归档 `HybridCLRData/AssembliesPostIl2CppStrip/<平台>/`，避免后续裁剪覆盖。
2. 首次准备新主包时，执行 `HybridCLR/Generate/All`，生成热更 DLL、Il2CppDef、link、裁剪 AOT、方法桥和泛型参考。核对 [插件设置](../ProjectSettings/HybridCLRSettings.asset#L19) 中的程序集与 `patchAOTAssemblies`。**旧基包补丁直接按第 3.1 节准备，使用已发布基包留存的裁剪结果。**
3. 核对两处收集目录、原 `.meta`、[AppConfig 路径](../Assets/AOTScripts/AppRuntime/AppConfig.cs#L19) 与 Collector 的 GUID。第 3.3、3.4 节的复制菜单可用于单独核对输入，其中第 3.3 节会重新裁剪。
4. 逐项比对两份清单与配置，确认对应 `.bytes` 均为本次目标平台的非空文件。[CopyDllFileToByte](../Assets/Integrations/HybridCLR/Editor/BuildHelper.cs#L190) 遇到缺失的 DLL 会记录并跳过，可能写出不完整清单，全部失败时还可能遗留旧清单。

### 4.4 构建任务 `XTaskBuildScript_SBP`

构建脚本包时，YooAsset 完成 `TaskPrepare_RFBP` 后，在 `TaskGetBuildMap_RFBP` 扫描文件前依次执行以下操作。

1. `CompileDllCommand.CompileDllActiveBuildTarget()` 编译当前目标平台的热更 DLL。
2. `BuildHelper.CopyPatchedAOTDllToCollectPath` 按 `HybridCLRSettings.patchAOTAssemblies` 从已裁剪的 AOT 中复制需要补充元数据的 DLL。
3. `BuildHelper.CopyHotUpdateDllToCollectPath` 复制本次编译的热更 DLL。

菜单按 `AppConfig` 拼接目录，构建任务使用 `AppBuildSettings` 引用的文件夹。两处应指向上表相同的目录，并与脚本包 Collector 的 GUID 对应。

---

## 5. 推荐工作流（简表）

| 场景 | 建议操作 |
|------|----------|
| 首次或日常编辑器运行 | 保留默认场景设置并点 Play，无需 DLL。 |
| 热更模式首次接入、AOT 或基包变化 | 按第 4.3 节准备工具链和生成文件，核对第 6 节，再选择 Android **BuildApplication**。核查 APK 与首包资源、桥接和 `patchAOTAssemblies`，归档本次裁剪后的 AOT。 |
| 仅普通 AB 资源变化 | 核对 `AssetPackages` 后执行 **BuildAsset**。 |
| 仅热更代码、Luban JSON 或多语言等 Raw 文件变化 | 使用目标基包 AOT → 编译本次热更 DLL → 校验元数据 → **BuildScript**。 |
| Raw 包和普通 AB 资源都变化 | 按第 3.1 节准备并校验 → **BuildAll**。 |
| 预制体大量引用 UnityEngine/TMPro | 发主包前执行 `XTools/HybridCLR/补全热更新预制体依赖`，检查 `Assets/link.xml`。 |

---

## 6. 发布前核对

以下为 `7b0721a` 加本地改造后复核的配置。发布时以所选设置、目标基包与实际部署目录为准。

1. **核对脚本包和资源包是否重名。** [构建配置](../Assets/Editor/AppBuilder/AppBuildSettings.asset) 的 `scriptPackageName` 是 `PackMainScript`，`AssetPackages` 同时列有 `PackDemoAsset` 和 `PackMainScript`。界面仅从可选项移除脚本包，构建和版本写回仍遍历已保存的列表。请检查资源列表只包含要打 AB 的包，避免将脚本包也按 AB 处理，或让同名资源包版本覆盖脚本包版本。
2. **核对发布版本与 Host 路径。** 构建端 `ReleaseBuildVersion` 为 `1`，[运行配置](../Assets/AOTScripts/AppRuntime/AppRuntimeSettings.asset) 为 `30`。两者可能对应不同发布阶段。单独热更不会同步这两个值。请将构建产物与 [Launcher](../Assets/Launcher/States/LStateInitPackage.cs) 使用的 `HostServerIP/Bundles/<运行端发布版本>/<平台>/<包名>/<包版本>` 逐项对照，确认目标基包能找到对应的包。
3. **出 APK 前核对预置配置。** [启动场景](../Assets/Launcher/StartScene.unity) 默认使用 `EditorSimulateMode`，已绑定运行配置。热更 Player 构建前应选定实际离线或联机模式。`BuildApplication` 先生成 APK，再构建 Raw 和 AB 包，全部成功后 `BuildFinish()` 才更新运行配置资产和 `RuntimeSettings.json`。这次写回不会更新已经生成的 APK。打包前就要核对场景绑定的发布版本和各包版本。
4. **核对离线文件和回滚产物。** 离线包在最终构建 Player 前要准备好本次 `StreamingAssets/yoo/`，避免混入旧文件。当前 [清理构建缓存已开启](../Assets/Editor/AppBuilder/AppBuildSettings.asset#L27)，YooAsset 准备任务可能删除该包输出目录里的旧版本。先另存版本、裁剪 DLL、主包和配置。切换菜单与 Builder 均不会上传、部署或自动回滚。

**验证范围。** 改用程序集条件编译后，已在 Unity 2022.3.62f3 的独立副本中验证未安装 HybridCLR 时的首次脚本编译、普通模式菜单和 Windows x64 Player 脚本编译。编辑器从 `StartScene` 进入登录界面，业务入口只调用了一次，未加载 HybridCLR 适配程序集。插件双向切换、热更模式运行、完整 Player 构建及正式热更发布仍待验证。

---

源码入口包括 [模式切换](../Assets/Editor/AppBuilder/HybridCLR/CodeModeSwitcher.cs)、[App Builder 窗口](../Assets/Editor/AppBuilder/AppBuilderWindow.cs#L24)、[界面选项](../Assets/Editor/AppBuilder/AppBuildPipeViewerBase.cs#L279)、[输出与版本配置](../Assets/Editor/AppBuilder/AppBuildSettings.cs#L100)、[构建分支与写回](../Assets/Editor/AppBuilder/AppScriptableBuildPipelineViewer.cs#L198)、[Raw 管线](../Assets/Integrations/HybridCLR/Editor/HybrdiScriptableBuildPipeline.cs#L24)、[XTaskBuildScript_SBP](../Assets/Integrations/HybridCLR/Editor/BuildPipelineTask/XTaskBuildScript_SBP.cs#L10) 和 [菜单实现](../Assets/Integrations/HybridCLR/Editor/BuildHelper.cs#L47)。
