# Local-only dependencies

此目录只用于本地验证，不得放入发行包或提交到源码仓库。

## Desktop

桌面构建直接从用户提供的 Steam 游戏根目录读取：

- `0Harmony.dll`
- `Assembly-CSharp.dll`
- `UnityEngine.dll`
- `UnityEngine.CoreModule.dll`
- `UnityEngine.UI.dll`
- `UnityEngine.UIModule.dll`
- `UnityEngine.IMGUIModule.dll`
- `UnityEngine.InputLegacyModule.dll`
- `UnityEngine.TextRenderingModule.dll`
- `netstandard.dll`
- `Mono.Cecil.dll`（只用于离线签名检查，不进入发行包）

## Android feasibility

若以后继续 Android 分支，只接受从用户自己合法安装的同版本游戏中导出的：

- `base.apk` 或 split APK 集合
- `lib/arm64-v8a/libil2cpp.so`
- `global-metadata.dat`

不得使用或重新分发第三方修改 APK。
