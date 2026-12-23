# HybridTool / HybridBuilder 使用说明

本文介绍 `Assets/Editor/HybridEditor/` 下的 HybridTool 菜单和 Hybrid Builder 窗口，说明如何准备 DLL、选择构建模式和检查发布版本。

首次在编辑器运行请先看第 4 节。发布热更时，先按第 2.4 节判断改动属于哪个包，核对第 6 节的发布配置。涉及脚本 Raw 包时，还需按第 3.1 节准备校验文件。

---

## 1. 架构总览

| 模块 | 作用 |
|------|------|
| `HybridBuilderWindow` | 编辑器窗口：选择 `HybridBuilderSettings` / `HybridRuntimeSettings`，展示构建 UI并触发打包。 |
| `HybridBuilderSettings` | 构建配置：输出路径、版本号、YooAsset 包、脚本包、AOT/热更 DLL 收集目录、混合构建模式等。 |
| `HybridBuildPipeViewerBase` | UI Toolkit基类：输出目录、版本、加密/压缩、首包拷贝、AOT/热更文件夹、`HybridBuildOption`、Build 按钮。 |
| `HybridScriptableBuildPipelineViewer` | 实际执行构建：校验 → `StartBuild` → `BuildFinish`（写 `RuntimeSettings.json`、递增版本）。 |
| `HybrdiScriptableBuildPipeline` | 在 YooAsset 的 RawFile 任务链中插入 `XTaskBuildScript_SBP`。 |
| `XTaskBuildScript_SBP` | 在生成 BuildMap 前编译热更 DLL，将 AOT 补充 DLL 与热更 DLL 复制到收集目录。 |
| `BuildHelper` | `HybridTool/*` 菜单与 APK 构建、元数据校验、DLL 复制、link.xml 补全等工具方法。 |

---

## 2. Hybrid Builder 窗口（菜单：`HybridTool/Hybrid Builder`）

### 2.1 打开方式与前置条件

- **实现**：`HybridBuilderWindow.OpenWindow()` 注册为 `MenuItem("HybridTool/Hybrid Builder", false, 102)`。
- **前置**：
  - 工程中至少存在一个 **`HybridBuilderSettings`** 资源（`AssetDatabase.FindAssets("t:HybridBuilderSettings")`）。
  - 至少存在一个 **`HybridRuntimeSettings`** 资源。
  - YooAsset 的 **`AssetBundleCollectorSettingData`** 中配置的 **Package 数量 ≥ 2**；否则 `HybridBuildPipeViewerBase` 会因「少于两个包」直接 `return false`，界面无法完整创建（会显示 `PackageErrorLabel`）。

### 2.2 工具栏两个下拉菜单

1. **HybridBuilderSettings 选择**  
   - 切换当前使用的构建配置资产，切换后刷新下方管线视图。

2. **HybridRuntimeSettings 选择**  
   - 绑定到当前 `HybridBuilderSettings.RuntimeSettings`。成功构建后写回 `Packages` 和 `RuntimeSettings.json`，仅 `BuildApplication` 同步运行端的 `ReleaseBuildVersion`。

### 2.3 主界面「构建」按钮（内部流程）

1. 确认对话框后 `EditorApplication.delayCall += ExecuteBuild`。
2. **`HybridScriptableBuildPipelineViewer.ExecuteBuild()`** 按 `hybridBuildOption` 分支校验：
   - **BuildScript / BuildAll** 先调用 `BuildHelper.CheckAccessMissingMetadata()`。该检查早于构建任务中的编译，必须提前准备好本次 DLL（第 3.1 节）。
   - **BuildScript / BuildAll / BuildApplication** 调用 `CheckScriptPathExsist()`，要求脚本包中存在与 `PatchedAOTDLLFolder`、`HotUpdateDLLFolder` 的 GUID 分别一致的收集项。
   - **BuildAsset / BuildAll / BuildApplication** 要求 `AssetPackages` 非空。
3. **`StartBuild()`** 按下表执行。任一构建步骤返回失败即中止，成功走完才进入 `BuildFinish()`。
4. **`BuildFinish()`** 将参与构建的包名和本次包版本合并到 `RuntimeSettings.Packages`，按模式递增构建端计数并写出运行配置。下方第 2.5 节说明版本与目录的对应关系。

### 2.4 `HybridBuildOption` 何时选用

按 [YooAsset 收集配置](../Assets/AssetBundleCollectorSetting.asset) 选择构建模式。**仅改表或多语言也需要构建脚本 Raw 包。**

- `PackDemoAsset` 收集 UI、贴图、预制体等普通 AssetBundle（AB）资源。
- `PackMainScript` 收集 DLL 及清单、`Assets/HotAssets/Config/` 下的配置（含 `Luban/` 子目录里的 [Luban JSON](Luban配表管线说明.md)）、`Assets/HotAssets/Demo/Audio/Config/` 下的音频配置，以及 `Assets/HotAssets/Localization/` 下已配置的语言文件，均按 Raw 文件打包。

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

## 3. `HybridTool` 菜单项（`BuildHelper`）

### 3.1 `HybridTool/验证元数据是否需要补充`

`MissingMetadataChecker` 直接读取磁盘文件。**BuildScript / BuildAll 发布前**按以下顺序操作，即便只改 Raw 配置也会经过同一检查。

1. 出基包时按平台、发布版本留存完整的裁剪后 AOT DLL。热更时选定相同的目标平台，确认 `SettingsUtil.GetAssembliesPostIl2CppStripDir(target)` 使用该基包的留存结果。当前裁剪输出根目录为 `HybridCLRData/AssembliesPostIl2CppStrip/`。`Generate/All` 或重新生成 AOT 可能覆盖此目录，掩盖目标基包实际缺少的元数据。
2. 执行 `HybridTool/生成热更新Dll并复制进文件夹`，编译本次目标平台的热更 DLL。检查编译结果，避免校验读到旧文件。Builder 进入 `XTaskBuildScript_SBP` 后才会再次编译。
3. 执行本节菜单。校验器从 `SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target)` 读取 `HotUpdateAssemblyFilesExcludePreserved` 列出的 DLL，与上面的 AOT 对照。通过后再构建。失败时先核对两端输入，若确认引用了基包已裁掉的类型或方法，应调整热更代码或通过 `BuildApplication` 发布新基包。

### 3.2 `HybridTool/打APK包`

- `Debug_BuildAPK()` 调用 `BuildAPK`，输出目录固定为项目根下的 `Bundles/`，示例版本为 `9999`。`BuildAPK` 将构建目标设为 `BuildTarget.Android`，运行前请先切到 Android 平台。
- **内部要点**（`BuildAPK`）：
  - `Il2CppDefGeneratorCommand.GenerateIl2CppDef()`、`LinkGeneratorCommand.GenerateLinkXml()`；
  - `SupplementPrefabDependent()`（与「补全热更新预制体依赖」同源）；
  - `GetBuildScenes()` 收集 Build Settings 中启用的场景，还会创建 `DemoHotRoot` 实例并调用其实例方法 `DemoHotRoot.CallTestByBuildHelper()`。
  - 成功则 `GetPatchedAOTAssemblyListToHybridCLRSettings()`、`MethodBridgeGeneratorCommand.GenerateMethodBridgeAndReversePInvokeWrapper()`。
- 此菜单用于调试 APK。正式发版用 **Hybrid Builder → BuildApplication**，按 `HybridBuilderSettings` 的输出路径与版本构建，并继续生成 Raw 和 AB 包。

### 3.3 `HybridTool/获取需要补充元数据的Dll`

- **实现**：`CompileDllCommand.CompileDllActiveBuildTarget()` → `GetPatchedAOTAssemblyListToHybridCLRSettings()`（`AssemblyReferenceDeepCollector` + `Analyzer`，结果写入 `HybridCLRSettings.patchAOTAssemblies`）。
- **使用时机**：在**已能正确编译热更 DLL** 的前提下，刷新「需要补充元数据的 AOT 程序集列表」，供 link/出包或拷贝流程使用；**不**替代完整主包构建。

### 3.4 `HybridTool/生成AOT补充文件并复制进文件夹`

执行 `GenerateIl2CppDef` → `GenerateLinkXml` → `StripAOTDllCommand.GenerateStripedAOTDlls()`，再从裁剪产物中按 `patchAOTAssemblies` 复制到 `Assets/HotAssets/Dll_PatchedAOT/`，生成 `.bytes` 与 `AOTDLLs.txt`。适用于本地准备和调试。此操作会重新生成裁剪产物，先留存要发布热更的基包 AOT。

### 3.5 `HybridTool/生成热更新Dll并复制进文件夹`

执行 `CompileDllCommand.CompileDllActiveBuildTarget()`，再将热更 DLL 复制到 `Assets/HotAssets/Dll_HotUpdate/`，生成 `.bytes` 与 `HotUpdateDLLs.txt`。用于本地运行和第 3.1 节的校验准备。菜单本身不打 Raw 包。

### 3.6 `HybridTool/补全热更新预制体依赖`

- 扫描 `Assets/HotAssets` 下 Prefab 引用的 Unity/TMPro 类型，与 `Assets/HybridCLRData/Generated/link.xml` 合并，**输出到 `Assets/link.xml`** 并 `Refresh`。
- **使用时机**：热更资源里 Prefab 使用了易裁剪的 Unity 类型，需在 **打主包前** 扩充 link，减少 il2cpp 裁切导致的热更缺失元数据；`BuildAPK` 内也会调用 `SupplementPrefabDependent()`。

---

## 4. 首次运行与脚本 Raw 包准备

### 4.1 在编辑器首次运行

Git 忽略下表两个目录内的生成文件。Launcher 在 `EditorSimulateMode` 下跳过热更程序集的 `Assembly.Load`，仍会从 `PackMainScript` 读取两份清单和对应字节。请先检查 [收集配置](../Assets/AssetBundleCollectorSetting.asset) 中的分组、实际目录及清单。

| 收集分组 | 实际目录 | 需要的文件 |
|---|---|---|
| `PatchedAOTDLL` | `Assets/HotAssets/Dll_PatchedAOT/` | `AOTDLLs.txt` 和清单中各程序集的 `.bytes` |
| `HotUpdateDLL` | `Assets/HotAssets/Dll_HotUpdate/` | `HotUpdateDLLs.txt` 和清单中各程序集的 `.bytes` |

1. 确认已安装 HybridCLR、已选择目标平台，两处收集目录存在，并与 [AppConfig](../Assets/AOTScripts/AppConfig.cs) 中的路径一致。核对 `ProjectSettings/HybridCLRSettings.asset` 的 `patchAOTAssemblies` 与热更程序集配置。
2. 若缺少本地调试文件，按需执行第 3.4、3.5 节的菜单。如果已有需要维护的基包，请先留存其 AOT。发布已有基包的热更时按第 3.1 节准备，避免用新生成的裁剪结果替换发布基线。
3. 确认两份清单非空、涵盖预期程序集，清单里的每个名称都有对应的非空 `.bytes` 文件。`CopyDllFileToByte` 遇到缺失的源 DLL 会记录日志并跳过。只有成功复制了文件才会写清单，因此目录中可能仍有旧清单。核对无误后再运行启动场景。

### 4.2 构建任务 `XTaskBuildScript_SBP`

构建脚本包时，YooAsset 完成 `TaskPrepare_RFBP` 后，在 `TaskGetBuildMap_RFBP` 扫描文件前依次执行以下操作。

1. `CompileDllCommand.CompileDllActiveBuildTarget()` 编译当前目标平台的热更 DLL。
2. `BuildHelper.CopyPatchedAOTDllToCollectPath` 按 `HybridCLRSettings.patchAOTAssemblies` 从已裁剪的 AOT 中复制需要补充元数据的 DLL。
3. `BuildHelper.CopyHotUpdateDllToCollectPath` 复制本次编译的热更 DLL。

菜单按 `AppConfig` 拼接目录，构建任务使用 `HybridBuilderSettings` 引用的文件夹。两处应指向上表相同的目录，并与脚本包 Collector 的 GUID 对应。

---

## 5. 推荐工作流（简表）

| 场景 | 建议操作 |
|------|----------|
| 首次接入 / AOT 或基包变化 | 安装并配置 HybridCLR → 核对第 6 节 → Android **BuildApplication** → 检查 `patchAOTAssemblies` 与桥接生成结果，留存本次裁剪后的 AOT。调试用「打APK包」不会继续构建 Raw 和 AB。 |
| 仅普通 AB 资源变化 | 核对 `AssetPackages` 后执行 **BuildAsset**。 |
| 仅热更代码、Luban JSON 或多语言等 Raw 文件变化 | 使用目标基包 AOT → 编译本次热更 DLL → 校验元数据 → **BuildScript**。 |
| Raw 包和普通 AB 资源都变化 | 按第 3.1 节准备并校验 → **BuildAll**。 |
| 预制体大量引用 UnityEngine/TMPro | 发主包前执行 **补全热更新预制体依赖**，检查 `Assets/link.xml`。 |

---

## 6. 发布前核对

以下配置值取自 `cf490ca`，描述的是静态检查发现的风险。发布时以所选配置、目标基包和实际部署目录为准。

1. **核对脚本包和资源包是否重名。** [构建配置](../Assets/Editor/HybridEditor/HybridBuilderSettings.asset) 的 `scriptPackageName` 是 `PackMainScript`，`AssetPackages` 同时列有 `PackDemoAsset` 和 `PackMainScript`。界面仅从可选项移除脚本包，构建和版本写回仍遍历已保存的列表。请检查资源列表只包含要打 AB 的包，避免将脚本包也按 AB 处理，或让同名资源包版本覆盖脚本包版本。
2. **核对发布版本与 Host 路径。** 构建端 `ReleaseBuildVersion` 为 `1`，[运行配置](../Assets/AOTScripts/HybridRuntime/HybridRuntimeSettings.asset) 为 `30`。两者可能对应不同发布阶段。单独热更不会同步这两个值。请将构建产物与 [Launcher](../Assets/Launcher/States/LStateInitPackage.cs) 使用的 `HostServerIP/Bundles/<运行端发布版本>/<平台>/<包名>/<包版本>` 逐项对照，确认目标基包能找到对应的包。
3. **出 APK 前核对预置配置。** [启动场景](../Assets/Launcher/StartScene.unity) 已绑定运行配置。`BuildApplication` 先生成 APK，再构建 Raw 和 AB 包，全部成功后 `BuildFinish()` 才更新运行配置资产和 `RuntimeSettings.json`。这次写回不会更新已经生成的 APK。打包前就要核对场景绑定的发布版本和各包版本。

---

源码入口包括 [Builder 窗口](../Assets/Editor/HybridEditor/HybridBuilderWindow.cs)、[界面选项](../Assets/Editor/HybridEditor/HybridBuildPipeViewerBase.cs)、[输出与版本配置](../Assets/Editor/HybridEditor/HybridBuilderSettings.cs)、[构建分支与写回](../Assets/Editor/HybridEditor/HybridScriptableBuildPipelineViewer.cs)、[Raw 管线](../Assets/Editor/HybridEditor/ScriptableBuildPipeline/HybrdiScriptableBuildPipeline.cs)、[XTaskBuildScript_SBP](../Assets/Editor/HybridEditor/BuildPipelineTask/XTaskBuildScript_SBP.cs) 和 [菜单实现](../Assets/Editor/HybridEditor/BuildHelper.cs)。
