# Another Gamepad Plus

<p align="center">
  <img src="Resources/agp.webp" width="96" alt="Another Gamepad Plus">
</p>

<p align="center">
  在 Windows 上把手柄当作鼠标使用
</p>

<p align="center">
  <a href="readme.md">English</a> · <strong>简体中文</strong>
</p>

<p align="center">
  <a href="https://github.com/another-device/another-gamepad-plus/releases/latest"><img src="https://img.shields.io/github/v/release/another-device/another-gamepad-plus?label=release" alt="最新版本"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6" alt="Windows 10 / 11">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/another-device/another-gamepad-plus" alt="MIT License"></a>
</p>

用任意摇杆移动光标，用按键完成点击，用扳机滚动滚轮，所有输入都可以用 Lua 重映射

## 下载

**[下载最新安装包](https://github.com/another-device/another-gamepad-plus/releases/latest)** · [所有版本](https://github.com/another-device/another-gamepad-plus/releases)

- Windows 10 / 11，64 位
- Xbox 或兼容 XInput 的手柄
- 需要管理员权限，用于全局鼠标和键盘输入

安装后连接手柄并启动应用，随时按 **Back + Start** 暂停或继续

## 功能

- **光标控制** — 左右摇杆均可移动光标，灵敏度和死区可调
- **精确 / 快速模式** — 按住 LB 降至 1/3 速度，按住 RB 提升至 3 倍
- **点击与滚动** — A/B/X、L3/R3 以及左右扳机
- **Lua 方案** — 重映射按键、摇杆和扳机，方案之间的状态相互隔离
- **托盘常驻** — 暂停、切换方案、切换语言或主题、隐藏窗口
- **浅色 / 深色主题** — 界面支持中文和英文

## 默认按键

| 输入 | 动作 |
| --- | --- |
| 左 / 右摇杆 | 移动光标 |
| A / L3 / R3 | 左键单击 |
| B | 右键单击 |
| X | 中键单击 |
| LB（按住） | 精确模式（1/3 速度） |
| RB（按住） | 快速模式（3 倍速度） |
| LT / RT | 滚轮上 / 下 |
| 十字键 | 方向键 |
| Back + Start | 暂停 / 继续 |
| Y | 留给 Lua |

## Lua 脚本

方案是存放在 `%APPDATA%\AnotherGamepadPlus\Profiles` 的 `.lua` 文件，可在设置或托盘菜单中选择。定义 `OnAButton` 这类回调会覆盖默认行为，每个方案运行在独立的 Lua 状态中

完整 API 和示例见 [LUA_SCRIPTING.md](LUA_SCRIPTING.md)（英文）

## 开发

需要 .NET 8 SDK。打包还需要 [Inno Setup](https://jrsoftware.org/isinfo.php) 6.3 或更高版本：

```powershell
winget install JRSoftware.InnoSetup
```

从源码运行。应用清单要求管理员权限，直接执行 `dotnet run` 会报 740 错误：

```powershell
.\run.cmd
```

构建安装包：

```powershell
.\pack.cmd
```

`pack.cmd` 会读取 `agp.csproj` 中的 `<Version>`，输出到 `artifacts\installer\agp-setup-<version>.exe`。使用 `-FrameworkDependent` 可生成更小、但需要 .NET Desktop Runtime 的安装包；`-InnoCompiler <path>` 可指定 `ISCC.exe`。在 VS Code 中，`Ctrl+Shift+B` 执行相同的打包任务

> 从旧 MSI 升级？请先手动卸载一次，Inno Setup 安装包使用不同的产品标识

## 许可证

MIT，详见 [LICENSE](LICENSE)

---

发现问题或有想法？[提交 Issue](https://github.com/another-device/another-gamepad-plus/issues)
