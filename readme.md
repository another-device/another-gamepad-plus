# Another-Gamepad-Plus

![agp.webp](Resources/agp.webp)

Turn your game controller into a mouse controller!

## Overview

Another-Gamepad-Plus is a tool designed to bridge your gamepad and mouse functionality, allowing you to control your computer's mouse using your game controller. Whether you need an alternative input method or want to navigate your system more comfortably, this tool provides intuitive mapping between gamepad buttons/joysticks and mouse actions.

## Usage Guide

### Basic Controls

- **Joystick**: Controls mouse movement

- **A Button / Press Joystick**: Left mouse click

- **B Button**: Right mouse click

- **X Button**: Middle mouse click

- **Left Shoulder Button (LB)**: Hold to enable _Precision Mode_ (slower, more accurate movement)

- **Right Shoulder Button (RB)**: Hold to enable _Fast Mode_ (faster movement)

- **Left Trigger (LT)**: Mouse wheel scroll up

- **Right Trigger (RT)**: Mouse wheel scroll down

- **Back Button + Start Button**: Pause / Resume

- **DPad**: Arrow Keys

### Customization

The tool supports adjustments for:

- **Sensitivity**: Tweak the responsiveness of mouse movement to match your preference.

- **Deadzone**: Adjust the deadzone of the joystick to avoid unintended cursor movement.

## Building & Packaging

One-time prerequisite: [Inno Setup](https://jrsoftware.org/isinfo.php) 6.3 or newer.

```powershell
winget install JRSoftware.InnoSetup
```

To build the installer, run this from the repository root:

```powershell
.\pack.cmd
```

The script reads the version from `Helpers/VersionInfo.cs`, publishes the app to `artifacts\publish`, and writes the installer to `artifacts\installer\agp-setup-<version>.exe`.

Options (passed through `pack.cmd`):

- `-FrameworkDependent` — smaller installer, but the user must install the .NET Desktop Runtime.
- `-InnoCompiler <path>` — use a specific `ISCC.exe`.

In VS Code, `Ctrl+Shift+B` runs the same packaging task.

> Upgrading from the old MSI: uninstall it once manually first, because the Inno Setup installer uses a different product identity.

### Running during development

The app manifest requires administrator rights, so `dotnet run` from a normal terminal fails with error 740 (`ERROR_ELEVATION_REQUIRED`). Use:

```powershell
.\run.cmd
```

It builds the Debug configuration and launches the executable elevated (UAC prompt). Alternatively, start your terminal/IDE as administrator and use `dotnet run` directly.

## Project Structure

The repository includes the following key directories and files for development and deployment:

- `Helpers`: Utility classes and helper functions.

- `Services`: Core service implementations for input handling.

- `Views`: UI components and layout files.

- `agp.csproj` / `agp.sln`: Project and solution files for build management.

## Notes

For the latest updates and detailed setup instructions, refer to the project's source code and documentation.

Enjoy seamless control with your gamepad! 🎮🖱️
