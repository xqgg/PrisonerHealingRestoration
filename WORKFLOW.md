# PrisonerHealingRestoration 工作流说明

> **重要：动手前必须先请示用户，得到明确确认后才能操作。**
> 任何写入操作包括但不限于：修改任何代码、脚本或 XML、改名/移动/删除文件、运行 `.ps1` 脚本、编译、生成或删除发布包、本地 `git commit`。
> 本文件只用于说明现状，不代表操作授权；用户可能正在游戏、Vortex、Visual Studio 或编辑器中操作。
> **每次上下文被压缩（compaction/总结）后，必须先重新读一遍本文件，再继续操作。**

## 项目定位

- **DLL 功能模组仓库**：C# 工程，需要在 Visual Studio 中编译出 `PrisonerHealingRestoration.dll`。
- **模块信息**：自带 `SubModule.xml`（模块 Id 为 `PrisonerHealingRestoration`）；包含 MCM 设置（`Settings.cs`）和语言包（`ModuleData\Languages\CNs\`、`ModuleData\Languages\EN\`）。模块版本、依赖与加载顺序以 `SubModule.xml` 为准。

## 目录与路径

| 项 | 路径 |
|---|---|
| 开发目录 | `<开发目录>`（本仓库根目录） |
| 内层模块目录（源码/打包对象） | `PrisonerHealingRestoration\` |
| 模块定义与工程 | `PrisonerHealingRestoration\SubModule.xml`、`PrisonerHealingRestoration\PrisonerHealingRestoration.csproj` |
| 主要源码 | `PrisonerHealingRestoration\SubModule.cs`、`PatchPrisonerHealingRestoration.cs`、`PatchPrisonerHealingXpBehavior.cs`、`Settings.cs` |
| 资源 | `PrisonerHealingRestoration\ModuleData\Languages\CNs\`、`ModuleData\Languages\EN\` |
| 编译产物 | Debug：`bin\x64\Debug\PrisonerHealingRestoration.dll`（或 `bin\Debug\`）；Release：`bin\x64\Release\PrisonerHealingRestoration.dll` |
| 游戏根目录 | `<游戏根目录>` |
| 游戏副本位置（同步目标，整个模块） | `<游戏根目录>\Modules\PrisonerHealingRestoration` |
| 同步来源（开发侧） | `<开发目录>\PrisonerHealingRestoration` |
| 本地副本标记 | 游戏副本模块目录下的 `.local-copy` |
| 发布包 | `PrisonerHealingRestoration.zip`（zip 顶层是 `PrisonerHealingRestoration\`） |

发布包内容：`SubModule.xml`、`bin\Win64_Shipping_Client\PrisonerHealingRestoration.dll`（Release 编译产物）、`ModuleData\`。

## 脚本（由用户手动运行，AI 不要执行）

- `同步到游戏.ps1`：把 `SubModule.xml`、`ModuleData\`（`GUI\` 若存在也会一并复制）以及最新的 Debug 编译产物复制到游戏内本地副本 `Modules\PrisonerHealingRestoration`（副本同步，不直接链接开发目录）。
  - 参数 `-GameRoot`：可按本机环境指定游戏根目录；不传时使用脚本内的默认值。
  - 需要先在 Visual Studio 用 Debug 配置编译；优先取 `bin\x64\Debug\PrisonerHealingRestoration.dll`，其次 `bin\Debug\PrisonerHealingRestoration.dll`，找不到会报错且不动已有副本。
  - 同步时写入 `.local-copy` 标记（空文件，不影响游戏）。目标目录带标记才会被清空重建；目标已存在但没有标记时直接报错，提示“若已在 Vortex 中安装该模组，请先卸载或禁用后再同步”。
  - 不编译、不备份、不修改源码。
- `生成发布包并清理游戏副本.ps1`：以 Release|x64 编译（优先 VS 的 MSBuild，找不到则用 dotnet），把发布所需文件组装为 `.zip`（同名旧包自动覆盖），打包成功后清理游戏内带 `.local-copy` 标记的本地副本目录。
  - 编译或打包失败会直接报错退出，不会清理本地副本。
  - 参数 `-GameRoot`：同同步脚本；编译时作为工程属性 `BannerlordGameRoot` 传给 MSBuild/dotnet，使编译与清理使用同一游戏目录。
- `清理游戏副本.ps1`：只清理游戏内带 `.local-copy` 标记的本地副本目录，不编译、不打包；只想清掉副本时使用。
  - 目标存在但没有标记（可能是 Vortex 部署）时不删除，输出提示跳过。
  - 参数 `-GameRoot`：同同步脚本。

## 用户工作流

1. **本地开发**：在 Visual Studio 修改源码，用 Debug 配置编译。
2. **本地测试**：先在 Vortex 中卸载/禁用从 N 网安装的同款模组 → 手动运行 `.\同步到游戏.ps1` → 启动游戏验证。
3. **发布前打包**：通过后手动运行 `.\生成发布包并清理游戏副本.ps1`，脚本完成 Release 编译、生成 `.zip` 并自动清理游戏内本地副本（仅清理不打包可运行 `.\清理游戏副本.ps1`）；把生成的 `.zip` 发布到 N 网。
4. **用户流程验证**：从 N 网用 Vortex 安装刚发布的版本，按普通用户流程再验证一遍。此时若要重新测试本地版，需先在 Vortex 卸载该模组、重新 Debug 编译，再运行 `.\同步到游戏.ps1`。

## 约定与禁区

- **所有改动先请示**：改代码/脚本/XML、删改文件、编译、生成或删除 zip、提交等都要先问用户；改完先给用户审查，不要自动提交。对话里用户明确说“提交”时才可以本地 commit。
- **不要执行 `.ps1`、不要擅自编译**：脚本由用户手动运行，可能正在 VS 调试或游戏占用文件；编译失败直接告知，不反复重试或杀进程。
- **保持脚本精简**：同步只做复制同步，发布只做编译打包并清理本地副本，清理脚本只做本地副本清理。不要添加备份目录（如 `_backup`）、额外校验、启动器加载顺序提示或解压说明。
- **工程依赖路径**：csproj 中游戏程序集引用统一写 `$(BannerlordGameRoot)\...`，游戏根目录由属性 `BannerlordGameRoot` 提供（默认本机安装路径，可用 `-p:BannerlordGameRoot=...` 覆盖，不使用环境变量）；发布脚本编译时会把 `-GameRoot` 作为该属性传给 MSBuild/dotnet，使编译与清理路径一致。新建项目沿用此写法。
- **只用副本同步**：本地与游戏之间用副本隔离，不要改成让游戏直接读取开发目录的链接方式。
- **`.local-copy` 标记**：仅用于脚本识别本地副本；不要在游戏副本中手工删除它，也不要把它加入开发仓库或发布包。
- **Harmony 挂载写法（防 Release 优化下崩溃）**：`SubModule.OnSubModuleLoad` 必须标 `[MethodImpl(MethodImplOptions.NoInlining)]`，并写成 `new Harmony(id).PatchAll(typeof(SubModule).Assembly)` 显式传入程序集；不要用无参 `PatchAll()`——它靠 `new StackTrace()` 反推调用方程序集，Release 优化下 `OnSubModuleLoad` 被内联后拿不到程序集会抛空引用导致加载崩溃（NoWaterEscape `39cac37` 同款问题）。
- **源文件行尾**：仓库用 `.editorconfig` + `.gitattributes` 固定文本文件为 UTF-8 无 BOM + CRLF（`.cs`/`.csproj`/`.slnx`/`.xml`/`.ps1` 均 `eol=crlf`，入库自动归一为 LF），编辑或新建文件时保持 CRLF，避免 Visual Studio 弹出“行尾不一致”提示；新建项目时同样带上这两个文件（参考 ExpandCombatUI `66f9f8b`）。
- **不要擅自改模块标识**：`SubModule.xml` 的 Id/Name/依赖/加载顺序、类名/命名空间/文件名改动前先请示；版本号以 `SubModule.xml` 为准，改版本时同步检查 `Properties\AssemblyInfo.cs` 并保持两处一致。
- **格式**：按仓库现有编码和缩进格式修改，不做无意义的整文件格式化。
- **Git**：提交信息用中文；本地 commit 也需用户明确要求；push、tag 等操作由用户自行执行；需要时加 `-c safe.directory='*'`。
- **不碰其他项目**：只操作本仓库；不要改动本仓库以外的项目、模组或文件，除非用户明确要求。

## 新会话接手步骤

1. 先读本文件，再查看 `git status --short` 和 `git log -1 --oneline` 了解当前状态。上下文压缩后也要重新读一遍本文件，不要只依赖总结里的转述。
2. 用户提出改动需求时，先列出将要修改的文件和内容并请示；得到确认后再动。
3. 改动完成后报告改了什么、如何校验，等待用户确认或自行测试，不要擅自提交。
