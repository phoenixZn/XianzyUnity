# Luban 配表管线说明

本工程用 Luban 将表源生成 C# 代码与 JSON 数据。Unity 从 YooAsset RawFile 包读表，命令行从磁盘读表，业务统一通过 `G.Tables` 访问。

当前导出目标：`cs-simple-json` + `json`。官方文档：[datable.cn](https://www.datable.cn/)。工具版本：仓库内 `Tools/Luban`（Luban v5.1.0）。

---

## 1. 操作手册

### 1.1 环境

- 生成脚本用 `dotnet` 运行已编译的 `Tools/Luban/Luban.dll`。`Tools/Luban/Luban.runtimeconfig.json` 指定 `net8.0`，用 `dotnet --list-runtimes` 确认有 `Microsoft.NETCore.App 8.0.x`。单独导表无需编译工具源码。
- 需要编译 .NET 项目时，另用 `dotnet --list-sdks` 检查 SDK。命令行宿主的要求见 [PureGameEnv 构建说明](PureGameEnv-构建说明.md)。
- Unity 2022.3；Package Manager 能拉取 `com.code-philosophy.luban`（`Packages/manifest.json` 中 Gitee Git URL）。
- 首次打开工程若编译报找不到 `Luban` / `Luban.SimpleJSON`，等 UPM 完成 `luban_unity` 克隆后再刷新。

### 1.2 改表后重新生成

任选其一：

1. **Unity 菜单**：`HybridTool / 生成 Luban 配置`  
   [该菜单](../Assets/Editor/Luban/LubanGenMenu.cs#L16) 在普通模式和启用 HybridCLR 后均可用。它执行 `DataTables/gen_client.bat`，成功后 `AssetDatabase.Refresh`。失败时 Console 会打出 Luban 退出码与 stderr。
2. **命令行**（仓库根目录）：

```bat
DataTables\gen_client.bat
```

生成写入：

| 产物 | 路径 |
|------|------|
| C# 代码 | `Assets/HotScripts/Product/Content/Gen/Luban/` |
| JSON 数据 | `Assets/HotAssets/Config/Luban/` |

生成代码与 JSON **需要提交**（其它同学不必本机跑 Luban 也能编过）。表源在 `DataTables/Data/`（Excel 或 CSV）。

根目录 `p4ignore.txt` 含 `**.xlsx`。Git 不忽略 xlsx。若走 Perforce，需给 `DataTables/` 开例外，否则表源进不了库。

### 1.3 运行时读取

`GEnvProduct` 通过 `AddService_Config()` 注册配表服务。Unity 在注册 Asset 服务后调用，命令行在注册协程服务后调用。`TableConfigService.Init()` 同步构造 `cfg.Tables`。各宿主的加载器按构造器传入的名称读取并解析 JSON，所有表加载后再由 `ResolveRef()` 解析表间引用。

- 两种代码模式下，Unity 都用 `G.Asset.LoadAssetRawFileSync(name)` 读 **PackMainScript** 的 RawFile，在 `finally` 中调用 `G.Asset.Release(name)`。
- 命令行从 `AppContext.BaseDirectory` 向上查找 `Assets/HotAssets/Config/Luban/`，读取 `<name>.json`。

服务注册后，`G.TableConfig` 提供 `ITableConfigService`，可用 `G.TableConfig.Initialized` 查看初始化状态。`G.Tables` 是 `G.TableConfig.Tables` 的快捷入口。下例按主键查询道具名称。

```csharp
var row = G.Tables.Tbitem.GetOrDefault(1001);
if (row != null)
{
    G.Log(row.Name);
}
```

- `Tbitem.GetOrDefault(id)` 在缺少主键时返回 `null`，`Get(id)` 则会抛出异常。遍历用 `G.Tables.Tbitem.DataList`。
- `Tables.cs` 中的 `loader("demo_tbitem")` 对应 `demo_tbitem.json`。Unity 的 `AddressByFileName` 地址为 `demo_tbitem`，不带扩展名。

### 1.4 新增一张表（概要）

两条路径任选；嵌套结构、程序维护的类型优先 XML + CSV。

**A. XML schema + CSV**

1. 在 `DataTables/Defines/` 增加或改 XML：定义 bean / table，`input` 指向 CSV，`group` 含 `c`。
2. 在 `DataTables/Data/` 增加 CSV。第一列是行标记（`##var` / `##` / 数据行留空），其后才是字段；含逗号的单元格加引号。
3. 跑 `gen_client`。
4. 核对生成的 `Tables.cs` 中的属性名后，通过 `G.Tables` 读取。例如 `DataTables/Defines/drop.xml` 定义的掉落表可用 `G.Tables.TDropConfig.GetOrDefault(1)` 查询。不要手改 `Gen/Luban`。

**B. Excel 元表 + `#` 文件**

1. 在 `DataTables/Data/` 增加 `#模块.表.xlsx`（`#` 前缀会自动登记表，不必手写 `__tables__` 行）。
2. 需要单独 bean / enum 时改 `__beans__.xlsx` / `__enums__.xlsx`。
3. 跑 `gen_client`。

Excel / CSV 列约定以 [Luban 文档](https://www.datable.cn/docs/beginner/quickstart) 为准：`##` 开头行为标记或注释。

同一模块内的表名与行 bean 不要同名，以免在同一命名空间内生成重名类。表类用 `Get` / `GetOrDefault` / `DataList`，行类型由 schema 的 `value` 决定。

### 1.5 日后切二进制（预留，当前不要默认跑）

**试验前先隔离代码和数据输出目录。** `DataTables/gen_client_bin.bat` 与 `gen_client.bat` 共用 `outputCodeDir` 和 `outputDataDir`。直接运行二进制脚本可能覆盖现有生成代码，或让两种格式的数据混入同一收集目录。

1. 用 `-c cs-bin -d bin` 在独立目录生成，核对新 `Tables` 构造器的加载器签名和数据文件扩展名。
2. 当前 `Tables.cs` 和手写的 `SvcConfig/Impl/TableConfigService.cs` 都依赖 `Func<string, JSONNode>`。切换生成目标时，将服务的加载器字段和构造参数同步改为新签名（`Func<string, ByteBuf>`）。
3. 同步调整 `SvcConfig/InstallSvc.cs` 的两端加载器。Unity 从 RawFile 取 `GetRawFileData()`，保留句柄释放逻辑。命令行按实际文件名读取字节。两端都用字节构造 `ByteBuf`，并核对输出路径、资源地址和收集规则。

### 1.6 常见问题

| 现象 | 处理 |
|------|------|
| `dotnet` 找不到或提示缺少框架 | 检查 PATH，运行 `dotnet --list-runtimes` 核对 .NET 8 运行时。仅检查 SDK 版本无法确认运行时是否可用。 |
| 生成报 schema / 表定义错误 | 先看 `Defines/*.xml` 或 `__tables__.xlsx` 与 CSV/xlsx 是否对齐；看 Console 里 Luban 日志 |
| 编译找不到 `Luban` 命名空间 | 确认 `com.code-philosophy.luban` 已导入；`HotUpdate.asmdef` 已引用 `Luban.Runtime`（GUID `2a81c6962524d424a8ef5072bd3b0fa0`） |
| Play 时 load failed / empty | 检查 `Assets/HotAssets/Config/Luban/` 下的 JSON 是否存在且非空。核对 `PackMainScript` 的 `Config` 分组收集根目录 `Assets/HotAssets/Config`，资源地址须与 `Tables.cs` 中的加载名一致。模拟模式下刷新资源后重新进入 Play。 |
| PureCsproj 编不过 Gen 代码 | 确认本机 `Library/PackageCache` 已有 `com.code-philosophy.luban`；`PureGameEnv.csproj` 编入该包 `Runtime` 与 `Gen/Luban` |

---

## 2. 目录结构与目录说明

表源和工具放在 **Assets 外**，避免 Unity 导入 xlsx。生成的 C# 编入 `HotUpdate`，JSON 由 `PackMainScript` 收集。Editor Play 直接使用 Unity 编译的业务程序集，无需生成或复制热更 DLL。

```text
XianzyUnity/
├── Tools/Luban/                          # Luban 可执行目录（入口 Luban.dll）
├── DataTables/                           # 表工程：配置、schema、数据、生成脚本
│   ├── luban.conf
│   ├── Defines/                          # XML schema
│   ├── Data/                             # __tables__ / __beans__ / __enums__ / Excel 或 CSV
│   ├── gen_client.bat / gen_client.sh    # 客户端 JSON（默认）
│   └── gen_client_bin.bat / .sh          # 客户端二进制（预留）
├── Assets/
│   ├── Editor/Luban/                     # HybridTool 生成菜单
│   ├── HotScripts/
│   │   ├── HotUpdate.asmdef              # 引用 Luban.Runtime
│   │   ├── Framework/Services/SvcConfig/         # 运行时加载服务（Unity / CLI）
│   │   └── Product/Content/Gen/Luban/            # 生成的 C#（勿手改）
│   └── HotAssets/Config/Luban/           # 生成的 JSON，打进 PackMainScript
└── Packages/manifest.json                # com.code-philosophy.luban
```

| 路径 | 说明 |
|------|------|
| `Tools/Luban/` | 官方 Release 解压物。升级时替换此目录后重跑 `gen_client`。 |
| `DataTables/` | 唯一表工程根。`luban.conf` 的 `dataDir` 为 `Data`，`topModule` 为 `cfg`。 |
| `DataTables/Defines/` | XML schema。可与 Excel 元表并存。 |
| `DataTables/Data/` | 表数据与 Excel 元表。`__*.xlsx` 为 table/bean/enum 登记；业务数据为 xlsx 或 csv。 |
| `Assets/Editor/Luban/` | 仅 Editor；调用 `gen_client.bat`。 |
| `Assets/HotScripts/Framework/Services/SvcConfig/` | 配表服务。`TableConfigService` 只接收 loader；Unity 走 `G.Asset`，CLI 读 JSON 文件。 |
| `Assets/HotScripts/Product/Content/Gen/Luban/` | 生成代码，进 `HotUpdate`。与 `UIScripts/Gen` 同属 Product 生成物。 |
| `Assets/HotAssets/Config/` | `Assets/AssetBundleCollectorSetting.asset` 中 `PackMainScript` 的 `Config` 分组收集此目录。使用 `AddressByFileName` + `PackRawFile`，分组和该收集器的 `AssetTags` 均为空。 |
| `Assets/HotAssets/Config/Luban/` | 存放生成的 JSON。普通模式下也要保留 `Config` 分组。热更发布改表内容时需构建脚本 Raw 包 `PackMainScript`，单独执行 `BuildAsset` 不会运行这条 Raw 管线。模式和前置检查见 [HybridTool 使用说明](HybridTool%20使用说明.md)。 |
| `Packages` 中 `com.code-philosophy.luban` | 运行时 `ByteBuf`、`Luban.SimpleJSON`、`BeanBase`。 |

数据流：

```text
DataTables Excel/CSV  --gen_client-->  Gen/Luban C#  +  Config/Luban JSON
                                         |                    |
                                         v                    v
                                   HotUpdate / PureGameEnv    RawFile 或磁盘 JSON
                                         \                         /
                                          --> TableConfigService --> G.Tables
```

---

## 3. 关键文件说明

### 3.1 `DataTables/luban.conf`

- `groups`：`c` 客户端 / `s` 服务端 / `e` 编辑器；当前生成 `-t client`，只导出带 `c` 的表。
- `schemaFiles`：`Defines` + 三张 `__*.xlsx`。
- `targets.client`：`manager=Tables`，`topModule=cfg` → 生成 `cfg.Tables`。

### 3.2 `DataTables/Defines/`

XML 适合稳定类型（公共 bean、嵌套结构、业务表定义）。根模块可空，类型进入 `cfg`。

`builtin.xml` 定义的值类型均用逗号分隔分量。`Base.Vector2`、`Base.Vector3`、`Base.Vector4` 的分量为 `float`，`Base.IVector2` 的分量为 `int`。

### 3.3 `DataTables/Data/`

| 文件 | 作用 |
|------|------|
| `__tables__.xlsx` | 表登记（可空）。`#` 前缀数据文件会自动登记，不必手写行。 |
| `__beans__.xlsx` | bean 元表（可空）。也可全部写在 `Defines/*.xml`。 |
| `__enums__.xlsx` | 枚举定义。无枚举时也可留空表，文件需保留。 |
| 其它 xlsx / csv | 表数据。`#模块.名.xlsx` 由文件名推断模块与表；显式登记的表由 XML/`__tables__` 的 `input` 指向文件。 |

改数据：只改对应数据文件再生成。改字段：先改 schema（XML 或 `__beans__`），再改数据文件，再生成。

CSV 第一列是行标记，数据行该列留空；含逗号的单元格必须加引号。list / 嵌套 bean 可用 `sep` 写在一格内，写法见 [Luban 文档](https://www.datable.cn/docs/excel/nested-and-collections)。

### 3.4 生成代码与 JSON

| 产物 | 作用 |
|------|------|
| `Tables.cs` | 总入口。每张表一个属性；构造时 `loader("输出名")` 再 `ResolveRef`。 |
| 表类 | `DataList` / `DataMap` / `Get` / `GetOrDefault`。 |
| 行 bean / 嵌套 bean | 字段只读。`#ref` 会生成 `字段_Ref`，在 `ResolveRef` 后赋值。 |
| `*.json` | 与 `loader` 名同名（无扩展名）。有模块时一般为 `模块_表名` 小写；空模块一般为表名小写。 |

不要手改 `Gen/Luban`。YooAsset 地址等于该输出名。

### 3.5 运行时接入

| 文件 | 作用 |
|------|------|
| `SvcConfig/Standard/ITableConfigService.cs` | 提供 `Tables`、`Initialized` 和 `Init()`，与数据来源无关。 |
| `SvcConfig/Impl/TableConfigService.cs` | 构造时注入 loader，`new Tables(loader)`。 |
| `SvcConfig/InstallSvc.cs` | 定义 `G.TableConfig`、`G.Tables` 和 `AddService_Config()`。`CONSOLE_CLIENT` 读 JSON 文件，否则走 `G.Asset`。 |
| `Product/GameEnv/GEnvEx.Product.cs` | `GEnvProduct` 在 `AddService_Asset()` 之后调用 `AddService_Config()`；命令行则在协程服务之后调用。 |

实际读表与跨表引用示例见 [SysDebugDemo.Config.cs](../Assets/HotScripts/Product/Content/MainWorlds/System/Debug/SysDebugDemo.Config.cs)。
