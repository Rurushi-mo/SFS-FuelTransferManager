# FuelTransferManager

简体中文 | [English](README.md)

FuelTransferManager 是面向 **《Spaceflight Simulator》（航天模拟器）Steam
版**的非官方多路径燃料转移代码 Mod。

它在尽量保留本体交互和视觉表现的基础上，将原版单一路径燃料转移扩展为：

- 单个源箱同时向多个目标箱转移燃料；
- 多条互不影响的燃料路径同时运行；
- 继续使用本体风格的百分比圆盘、连线和方向箭头；
- 在分级 `+` 按钮上方加入本体式确认按钮；
- 使用固定物理步门控，在大型世界中保持正确速率。

> [!IMPORTANT]
> V1.0 针对 Windows 上的 Spaceflight Simulator Steam `1.6.00.16`。它不是
> Android `.pack`，也不能直接转换成 `.pack`。

![大型空间站上的多条独立燃料路径](docs/images/multi-route-overview.png)

## 转移模型

每条路径包含一个源箱和一个或多个目标箱：

```text
A -> B, C, D
```

单目标保持本体 `transferRate`。多目标路径使用有上限的总效率曲线：

```text
E(1) = 1
E(n) = 2 - 2/(n + 2)，n >= 2
```

目标数与总速率的对应关系为：`1 -> 1.0x`、`2 -> 1.5x`、`3 -> 1.6x`、
`4 -> 1.667x`，曲线始终小于 `2x`。某个目标空间不足时，未使用额度会重新
分配给其他目标。调度器先计算所有目标实际接收量，再从源箱扣除相同总量，保证
燃料守恒。

![一个源箱同时向多个目标箱转移](docs/images/one-to-many-detail.png)

## 操作方式

1. 单击未占用燃料箱，将其设为草稿源箱并显示对号按钮。
2. 单击一个或多个兼容燃料箱加入目标；燃料立即开始转移。
   草稿状态下转移已经生效；单击对号只是锁定路径，防止后续误触修改。
3. 再次单击草稿目标可将其移除。
4. 单击对号保存路径；没有目标时单击对号会取消草稿。
5. 单击已确认路径的源箱会停止整条路径。
6. 单击已确认路径的目标会重新进入编辑状态，移除该目标，同时保留原源箱和其他
   目标。

移动、缩放视角和显示地图不会取消路径。切换受控火箭、离开飞行场景或燃料箱
失效时，相关会话路径会被清理。源箱为空或目标已满时自动暂停，条件恢复后继续。

## 安装

从对应 GitHub Release 下载 `FuelTransferManager.dll`，并严格放入：

```text
Spaceflight Simulator Game/
└─ Mods/
   └─ FuelTransferManager/
      └─ FuelTransferManager.dll
```

Mod Loader 中应只显示并启用一个 `FuelTransferManager 1.0.0`。删除 DLL 即可
卸载。本 Mod 的路径只存在于当前飞行会话，不写入世界存档。

## 从源码构建

需要：

- Windows；
- .NET Framework 4.8 构建工具或 Windows 自带的 .NET Framework C# 编译器；
- 用户合法安装的 Spaceflight Simulator Steam `1.6.00.16`。

仓库不分发游戏或 Unity 程序集。使用自己的安装进行构建：

```powershell
.\build\Build-Desktop.ps1 -SteamGameRoot "<Steam游戏根目录>"
```

无需游戏文件的检查：

```powershell
.\build\Test-PublicRepository.ps1
.\build\Test-Core.ps1
.\build\Test-UiLogic.ps1
.\build\Test-Desktop-Syntax.ps1
```

真实游戏绑定检查：

```powershell
.\build\Test-Desktop-Bindings.ps1 `
  -SteamGameRoot "<Steam游戏根目录>" `
  -ModAssemblyPath "<FuelTransferManager.dll路径>"
```

详细内容见[开发说明](docs/DEVELOPMENT.md)、
[架构说明](docs/ARCHITECTURE.md)和[验证说明](docs/VALIDATION.md)。

## V1.0 限制

- 一个燃料箱最多属于一条路径。
- 不支持 `A -> B` 与 `B -> C` 同时存在的桥接路径。
- 不支持 `A, B -> C` 形式的多源汇入。
- 不跨场景或存档保存路径。
- 不提供 Android 代码 Mod 包。

## 兼容与安全

桌面适配层会验证预期的 SFS 类型和方法签名。不支持的游戏版本会安全停用功能，
而不是猜测绑定。Mod 不修改发动机燃料流，也不包含游戏程序集、贴图、APK、存档
或蓝图。

参见 [COMPATIBILITY.md](docs/COMPATIBILITY.md) 和
[ANDROID.md](docs/ANDROID.md)。

## 项目治理

参与者须遵守[行为准则](CODE_OF_CONDUCT.md)与[贡献指南](CONTRIBUTING.md)。
安全问题按 [SECURITY.md](SECURITY.md) 私下报告，代码所有权记录在
[CODEOWNERS](.github/CODEOWNERS)，远程 `main` 分支的必需保护规则见
[BRANCH_PROTECTION.md](.github/BRANCH_PROTECTION.md)。

## 许可证与声明

原创源码和文档使用 [MIT License](LICENSE)。截图和第三方游戏内容不在 MIT
授权范围内，详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

本项目是非官方社区 Mod，与 Spaceflight Simulator 的开发者或发行方没有隶属、
授权或背书关系。
