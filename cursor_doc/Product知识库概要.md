# Product 知识库概要

路径相对 `Assets/HotScripts/Product/`。Unity 下 Product 与 Framework 同属 `HotUpdate`，查 `partial` 时要搜两侧。下文以 `MainWorldTest` 为准。

## 快速查找

| 任务 | 入口 | 接着查 |
|---|---|---|
| 新增状态、服务或模块 | [GameEnv](#gameenv) | 状态和服务查 [GEnvProduct](../Assets/HotScripts/Product/GameEnv/GEnvEx.Product.cs)，模块查 `[ModuleAutoRegister]` |
| 改开战、返回或失败恢复 | [Interactions](#interactions) | `FlowInteraction.Submit` → `EnvBattleState.Enter` / `Leave` |
| 查世界创建、系统执行顺序 | [MainWorlds](#mainworlds) | `WorldsConfig.Main.cs` 的 `CreateRootSystems` |
| 新增玩法、按 ID 找配置 | [Logic](#logic) | `LogicContainerKey` → `AddConfigContainers` → 对应域的 `Configs/` |
| 改刷怪、开火或扣血 | [Demo 战斗](#demo-战斗中的两类实体) | `DemoModePlaying` → `DemoStateIdle` → `DemoSubobject` |
| 改序列帧、拳脚判定 | [ActKit](#actkit) | `FrameSequenceInit` → `FrameSequenceContacts` |
| 新增面板、排查绑定 | [UIScripts](#uiscripts) | 预制体名 → `UIName.cs` → 手写 `Panel` / `View` |
| 查生成物、资源包 | [Gen](#gen)、[HotAssets](#hotassets) | `G.Tables`、`ModelPointGetterGen`、`AssetBundleCollectorSetting.asset` |

## GameEnv

`ES_EnvInit`（`EnvInitState`）→ `ES_Login`（`EnvLoginState`）→ `ES_Main`（`EnvMainState`）⇄ `ES_Battle`（`EnvBattleState`）。

- **状态**　实现放 `GameEnv/EnvStates/`，在 `GameEnv/EnvStatesID.Ex.cs` 扩展 `EnvStateID`，由 `GEnvProduct.Inner_CreateManagers` 登记。
- **服务**　实现放 `Services/`，由 `GEnvProduct.Inner_CreateServices` 调用 `AddService_*`。Unity 专用服务用 `*.Unity/` 并在 `!CONSOLE_CLIENT` 分支注册。
- **模块**　`Modules/` 下用同名 `partial` 扩展框架模块。新模块按需标注 `[ModuleAutoRegister]`。

| 目录 | 项目侧职责 |
|---|---|
| `Services/SvcInput.Unity` | `IInputService`、`G.Input`，键鼠、虚拟轴和按钮 |
| `Services/SvcLocalizationEx` | `LocalizationLanguageTable` 映射系统语言到 `Language` |
| `Services/SvcCustomLogicEx` | `CustomLogicService` 两端登记容器，仅 Unity 调用 `BaseWarmup` 预热节点池 |
| `Modules/ModuleGMEx` | 在 [ModuleGM.RegisterCatalogBlocks](../Assets/HotScripts/Product/Modules/ModuleGMEx/ModuleGM.Catalog.cs) 登记倍速、静态动作等 GM 块 |
| `Modules/ModuleDebugEx`、`Modules/ModuleDemo` | 前者扩展 `ModuleDebug`，后者是未自动注册的示例 |

## Interactions

首个状态进入前，`Inner_CreateManagers` 创建 [FlowInteraction](../Assets/HotScripts/Product/Content/Interactions/FlowInteraction.cs)，传入 `EnvStateManager` 和 `ModuleWorlds`。Unity 登录用临时“开始”按钮，主页和战斗态分别管理 `UIMain`、`UIBattle`。

| 动作 | Unity 入口 | 终端命令 | 提交条件 |
|---|---|---|---|
| `StartBattle` | `UIMainPanel.OnClickStartBtnBtn` | `battle.start` | 在 `ES_Main`，无主世界且世界模块未激活 |
| `ExitBattle` | `UIBattlePanel.OnClickExitBtn` | `battle.exit` | 在 `ES_Battle`，主世界存在且世界模块已激活 |

- 新增动作时，在 `Content/Interactions/FlowInteraction.cs` 扩展 `FlowAction`、`FlowSnapshot` 和 `Submit`。面板用 `G.LogWarning` 报告失败，终端由 [HostCommands](../PureCsproj/PureGameEnv/src/HostCommands.cs) 输出结果与原因。
- 面板与终端 `show` / `actions` 用 `Read()` 查快照。`Submit` 校验不通过返回 `Rejected`，切换后根据目标状态和反向动作条件返回 `Applied` 或 `Failed`。若开战失败且仍在战斗态，会尝试退回主页，恢复失败查 `RecoveryFailed`。
- [EnvBattleState](../Assets/HotScripts/Product/GameEnv/EnvStates/EnvBattleState.cs) 进入时按 `MainWorldTest` 创建世界，成功后激活。离开时先停用再销毁，也清理未完成初始化的世界。

## MainWorlds

`Content/MainWorlds/` 下的 `MainWorlds` 继承 `LiteUnityWorlds`。[WorldsConfig.Main.cs](../Assets/HotScripts/Product/Content/MainWorlds/Configs/WorldsConfig.Main.cs) 把 `MainWorldTest` 绑定到 `ModeLogicID = 1900001`。新增系统时，在 `CreateRootSystems` 中用 `systems.Add` 注册。

### 系统与执行顺序

主世界激活后，`ModuleWorlds.EnvUpdate` 先调 `Update`，再调 `Execute`。各阶段按注册顺序分发。`Execute` 前四项为反应式系统，按收集到的实体处理。`System/Profiler.Unity/` 下的 `SysDebugProfiler` 仅 Unity 注册。

| 阶段 | 系统 |
|---|---|
| 初始化 | `SysInitializeBasePack` → `SysInitializeLiteUnityPack` → `SysSubobject` → `SysDebugDemo` → `SysDebugProfiler` → `SysGameplayInitialize_Main` |
| `Update` | `SysGameModeUpdate` → `SysMainFSM` → `SysSubobject` → `SysLife` → `SysDeathProcess` → `SysDebugProfiler` |
| `Execute` | `SysCommandSend` → `SysCommandReceive` → `SysViewLoader` → `SysSyncViewTransform` → `SysDebugDemo` → `SysDebugProfiler` |

- `SysSubobject` 先建子物体仓库，[SysGameplayInitialize_Main](../Assets/HotScripts/Product/Content/MainWorlds/System/SysGameplayInitialize_Main.cs) 再设置默认逻辑容器、安装 `DemoHitSink` 并创建模式逻辑。
- `System/Debug/` 的 `SysDebugDemo.Execute` 首次执行会启动配表、协程、LitMotion、子物体等冒烟检查。
- **未注册**　`CreateRootSystems` 中已注释掉 `SysSupplyProcess`、`SysAI`、`SysSkillProcess`、`SysLocomotion`、`SysCollision`、`SysBuff`、`SysSyncViewAnimator`、`UnitTestSystems_Base`。

### 组件与扩展

| 路径 | 用途 |
|---|---|
| `Configs/`、`CreationInfo/` | `WorldsConfig`、`EntityConfigs`、`MainWorldCreationInfo` |
| `CreationInfo/PlayerInfo/` | `InGamePlayerInfo`、`PlayerFeaturesContext`、`StdPropertySnapshot`、`CategoryStatsVolume` |
| `LogicComponent/ModifyValuesEx/` | `ModifyValuesComponent` 冷改值读写（`GetAttribute*` / `ModifyAttribute`）。面板属性用 `StatComponent`，旧 `ImmuneComponent` / `ImmuneEx` 已移除 |
| `LogicComponent/CommandEx/` | `EntityCmdType`（`Op_*` / `Nt_*`）、`AnyValve`、`EntityCmdPreHandler_CmdState` |
| `LogicComponent/ViewWrapperEx/` | `FrameSequenceViewWrapper` 管理播放器与判定体登记，Unity 分部绑定图集并显示当前帧 |
| `MetaComponent/` | `InGamePlayerInfo` 分部，`ETimeSlowFlag` 扩展 `SF_GamePause`、`SF_GameOver`、`SF_Dialogue` |
| `Extension/`、`Debug.Unity/` | `EntityExtension`、`WorldExtension`，AI、主状态机与黑板调试 |

## Logic

`Content/Logic/<域>/Configs/` 放 `LogicConfigBase` 子类，`Nodes/` 放逻辑和节点。新增域在 [LogicContainerKey](../Assets/HotScripts/Product/Content/Logic/LogicContainerKey.cs) 定义容器名与 ID 段，再到 [AddConfigContainers](../Assets/HotScripts/Product/Services/SvcCustomLogicEx/CustomLogicService.Config.cs) 登记。已有域用 `AddConfig` 或域专用方法登记。

下表容器均已登记。段起点是约定，实际 ID 查 `Configs/`。

| 域 | 容器 | 段起点 | 默认逻辑类型 | 当前 Demo |
|---|---|---|---|---|
| `GameMode` | `CCN_GameMode` | 1000000 | `LogicGameMode` | `1900001` 使用 `ModeStates.Demo` |
| `GameLevel` | `CCN_Level` | 2000000 | `GameLevelLogic` | 无已登记关卡 |
| `GameLevel` 事件 | `CCN_LevelEvent` | 2900000 | `CustomLogic` | 无已登记事件 |
| `EntityFSM` | `CCN_EntityFSM` | 3000000 | `EntityMainFSMLogic` | 普通敌人与序列帧角色，`ActorStates` 为占位 |
| `Skill` | `CCN_EntitySkill` | 4000000 | `SkillLogic` | 仅模板 |
| `AI` | `CCN_EntityAI` | 5000000 | `AILogic` | 仅模板 |
| `Subobject` | `CCN_EntitySubobject` | 6000000 | `SubobjectLogic` | `6900001` 用于冒烟检查 |
| `Buff` | `CCN_Buff` | 7000000 | `BuffLogic` | `AddBuff` 模板及上身策略，未驱动框架 `BuffComponent` |
| `Supply` | `CCN_Supply` | 8000000 | `SupplyLogic` | 仅模板 |

- 静态配置用 `CustomLogicCfg`，运行时固定参数用 `CustomLogicGenInfo` 子类，可变值用黑板 `VarEnv`。约定键见 `LogicVarKey.cs` 的 `CvKey`。
- `CustomNodeExtensions.Base.cs` 的 `CustomNodeContextExtensions` 提供 `GetLogicWorld`、`GetMetaWorld`、`GetOwnerEntity`、`GetSourceEntity`、`GetOwnerPlayerInfo`。
- `Subassembly/CustomLogic.GamePlay` 提供 `EntityVarCfg`、`PosVarCfg`、`AssetVarCfg`。配置样例见 `Subassembly/CustomLogic.UnitTest` 的 `TestCustomLogic`。

### Demo 战斗中的两类实体

[模式 1900001](../Assets/HotScripts/Product/Content/Logic/GameMode/Configs/LogicConfigGameMode.Demo.cs) 从 `GST_Loading` 经 `GST_InitGame` 进入 `GST_Playing`。Unity 预热见 `DemoModeLoading.PrewarmRes.cs`。

[DemoModePlaying.Enter](../Assets/HotScripts/Product/Content/Logic/GameMode/Nodes/ModeStates.Demo/DemoModePlaying.cs) 先创建 10 只普通敌人，再由 `CreateFrameSequencePair` 按实体 ID 复用或创建对练双方。Unity 空格（`GameMode/Nodes/Bhv.Demo/DemoTouchInputBhv.cs`）或终端 `space` 触发 `EvtDemoSpacePressed`，只补刷普通敌人。

| 主状态机 ID | `Content/Logic/EntityFSM/Nodes/` | 行为 |
|---|---|---|
| `3900001` | `DemoStates` | 出生、待机开火、移动、死亡 |
| `3900002` | `FrameSequenceStates` | 演示角色循环行走、奔跑、出拳、踢腿 |
| `3900003` | `FrameSequenceStates` | 陪练站立，收到 `Nt_OnHurt` 后播放受击动作，再回到站立 |

- **普通子弹**　`DemoStateIdle` → [DemoSubobject.Fire](../Assets/HotScripts/Product/Content/Logic/Subobject/DemoSubobject.cs) → `SysSubobject` → `DemoHitSink` 扣血，归零时向主状态机发 `Nt_ForceDeath`。
- **冒烟检查**　配置 `6900001` 用 `SubobjectHitCallBhv` 接收命中，`SubobjectLogic` 定义在框架 `ECWorld.LiteUnity`。

### ActKit

[LogicConfigEntityFSM.FrameSequence.cs](../Assets/HotScripts/Product/Content/Logic/EntityFSM/Configs/LogicConfigEntityFSM.FrameSequence.cs) 指定动作、朝向和资源。`FrameSequenceInit` 加载帧包，挂载 `FrameSequenceViewWrapper` 并登记判定体。

`DemoModePlaying.Update` 调用 [FrameSequenceContacts.Advance](../Assets/HotScripts/Product/Content/Logic/GameMode/Nodes/ModeStates.Demo/FrameSequenceContacts.cs)。双方共用固定节拍，每拍先推进动作，再由 `ContactWorld` 检测 `attack` 与 `hurt` 框。目标主状态机接受 `Nt_OnHurt` 后，同段连续攻击帧不再派发。此路径独立于子弹扣血和 `SysCollision`。

| `Subassembly/ActKit/` | 类型 |
|---|---|
| `Data/` | `FramePack.Parse` 读帧包，`FrameAnimation`、`FrameBox` 描述动作与判定框 |
| `Playback/` | `FrameAnimator`、`FixedTickClock` 推进动作与播放事件 |
| `Sensing/` | `ContactWorld`、`BoxBody` 按通道检测接触 |

## UIScripts

仅 Unity 编译 `Content/UIScripts/`。预制体放在 `Assets/HotAssets/Demo/UI/UIPrefab/{面板}/{面板}.prefab`。预制体名、YooAsset 地址、脚本目录名及 [UIPanelName](../Assets/HotScripts/Product/Content/UIScripts/UIName.cs) 常量值一致。处理类用 `[UIBaseHandler]` 登记。打开主页用 `G.UI.Show(UIPanelName.UIMain)`。

选中预制体，调用 [ViewGenerator](../Assets/HotScripts/Framework/Services/SvcUI.Unity/Impl/Editor/UIGenerator/ViewGenerator.cs) 的 `Assets/一键生成UI脚本`。已有手写文件保留，`Gen/` 下的同名 `partial` 绑定会重写。默认路径相对 `Content/UIScripts/`。

| 类型 | 手写逻辑 | 生成绑定 |
|---|---|---|
| Panel | `UI/{面板}/Panel/{面板}Panel.cs` | `Gen/Panel/{面板}PanelGen.cs` |
| View | `UI/{面板}/View/{视图}View.cs` | `Gen/View/{视图}ViewGen.cs` |

- 节点 `t_` 绑定当前类的控件，`v_` 去前缀后生成子 View，`c_` 标记容器。`SwitchClickButton` 等共用控件在 `ComponentEx/`。
- `UIMain`、`UIBattle` 位于 `UILayerId.Panel`。主页含 `MainTop`、`MainBottom` 两个视图。`UIMainPanel.OnClickTestBtn` 打开 `UIMsgList`（`UILayerId.Pop`），手写格子 `UI/UIMsgList/UIMsgItem.cs` 与 `Panel/` 平级。
- `UILogin/UIDemoLogin.prefab` 只有预制体，未登记到 `UIPanelName`。

## Gen

`Content/Gen/` 随工具重写。`Luban/` 生成表类型，运行时从 `G.Tables` 读取 `Tbitem`、`TDropConfig`、`TDropPoolConfig`。`ModelPoints/` 生成挂点表 `ModelPointGetter.Gen.cs`。

## HotAssets

资源根为 `Assets/HotAssets/`（[AppConfig.HotAssetFolderName](../Assets/AOTScripts/AppRuntime/AppConfig.cs)）。收集范围见 [AssetBundleCollectorSetting](../Assets/AssetBundleCollectorSetting.asset)。

普通模式和启用 HybridCLR 后都需要 `PackMainScript` 的配置、文本与音频数据。[XeaseHybridDllGroup](../Assets/Editor/AppBuilder/HybridCLR/XeaseHybridDllGroup.cs#L12) 只控制两个 DLL 分组。普通模式、Editor Play 及准备进入 Play 时均跳过它们。使用远端资源时，下载内容仍取决于已发布的清单。

| 资源包 | 路径与内容 |
|---|---|
| `PackMainScript` 仅热更构建收集 | `Dll_HotUpdate/`、`Dll_PatchedAOT/` 下的热更程序集和 AOT 元数据字节、`HotUpdateDLLs.txt` 和 `AOTDLLs.txt` |
| `PackMainScript` 配置 | `Config/App/language.json`、`Config/Engine/DeviceProfile/`、`Config/Luban/` 表 JSON |
| `PackMainScript` 文本 | `Localization/{en,zh_cn,zh_tw}/str_main/` 下的 `battle.json`、`common.json`、`item.json` |
| `PackMainScript` 音频配置 | `Demo/Audio/Config/Bank/*.kab`、`Demo/Audio/Config/Meta/AudioMeta.json` |
| `PackDemoAsset` 默认包 | `Demo/` 下的 `Scenes/`（`DemoHotScene`）、`Prefabs/`、`Materials/`、`Textures/`（含 VFX）、`UI/`（UIPrefab、Sprite、Animation）、`Audio/Res/`（Clip、Mixer） |

- `Demo/Textures/ActKitRes/` 包含 `player-style.json`、`partner-style.json` 和配套的 `player-poses.png`、`partner-poses.png`。Unity 从默认包加载帧描述与图集，终端直接读磁盘 JSON 推进逻辑。
- `Main/Prefabs/Actors/` 有角色预制体，当前未列为收集路径。

## 相关文档

[框架知识库概要](框架知识库概要.md) 查底层接口与生命周期 · [项目说明第 3 层](项目说明文档.md#第三层开机到能玩) 查启动与状态转换 · [PureGameEnv 构建说明](PureGameEnv-构建说明.md) 查终端登录和开战条件 · [Luban 配表管线](Luban配表管线说明.md) 查改表流程 · [XTools 构建与热更新指南](HybridTool%20使用说明.md) 查构建模式。
