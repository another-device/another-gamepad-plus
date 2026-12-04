# Another Gamepad Plus

<p align="center">
  <img src="Resources/agp.webp" width="96" alt="Another Gamepad Plus">
</p>

<p align="center">
  Use an Xbox-style controller as a mouse on Windows.
</p>

<p align="center">
  <strong>English</strong> · <a href="readme.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <a href="https://github.com/another-device/another-gamepad-plus/releases/latest"><img src="https://img.shields.io/github/v/release/another-device/another-gamepad-plus?label=release" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6" alt="Windows 10 / 11">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/another-device/another-gamepad-plus" alt="MIT License"></a>
</p>

A tray app that turns an Xbox-style controller into a mouse on Windows, with Lua-based remapping.

## Download

**[Download the latest installer](https://github.com/another-device/another-gamepad-plus/releases/latest)** · [All releases](https://github.com/another-device/another-gamepad-plus/releases)

- Windows 10 / 11, 64-bit
- Xbox or XInput-compatible controller
- Administrator rights, required for global mouse and keyboard input

## Features

- **Cursor control** — smooth analog movement with adjustable sensitivity and deadzone
- **Precision and fast modes** — two extra cursor speeds for fine or fast movement
- **Mouse actions** — left, right, and middle clicks, plus wheel scrolling
- **Lua profiles** — remap buttons, sticks, and triggers with per-profile state
- **Tray-first workflow** — pause, switch profiles, change language or theme, hide the window
- **Light and dark themes** — plus English and Chinese UI

## Lua scripting

Profiles are plain `.lua` files stored in `%APPDATA%\AnotherGamepadPlus\Profiles`. Defining a callback such as `OnAButton` replaces the default behavior, and each profile runs in its own Lua state.

See the [Lua scripting reference](docs/guide/lua-scripting-reference.md) for the full API.

## Development

Requires the .NET 8 SDK. Packaging also requires [Inno Setup](https://jrsoftware.org/isinfo.php) 6.3 or newer:

```powershell
winget install JRSoftware.InnoSetup
```

Run from source. The app manifest requires elevation, so plain `dotnet run` fails with error 740:

```powershell
.\run.cmd
```

Build the installer:

```powershell
.\pack.cmd
```

`pack.cmd` reads `<Version>` from `agp.csproj` and writes `artifacts\installer\agp-setup-<version>.exe`. Pass `-FrameworkDependent` for a smaller installer that requires the .NET Desktop Runtime, or `-InnoCompiler <path>` to use a specific `ISCC.exe`. In VS Code, `Ctrl+Shift+B` runs the same packaging task.

## License

MIT. See [LICENSE](LICENSE).

---

Found a bug or have an idea? [Open an issue](https://github.com/another-device/another-gamepad-plus/issues).
