; Another Gamepad Plus - Inno Setup script
; Requires Inno Setup 6.3+ (https://jrsoftware.org/isinfo.php)
;
; Do not run this file directly. Use:
;   powershell -ExecutionPolicy Bypass -File Setup\build-installer.ps1
; The script publishes the app first and passes the version / publish folder in.

#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif

; Folder produced by "dotnet publish" (relative to this .iss file)
#ifndef AppPublishDir
  #define AppPublishDir "..\artifacts\publish"
#endif

#define MyAppName "Another Gamepad Plus"
#define MyAppExeName "agp.exe"

[Setup]
; Keep this AppId stable: it is how Windows identifies upgrades of the app.
AppId={{8F4C2E51-6D2B-4C1A-9E7F-3B5A0D6C7E21}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher=huazhiwan
AppPublisherURL=https://github.com/hua-zhi-wan/GamepadPlus
AppSupportURL=https://github.com/hua-zhi-wan/GamepadPlus
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir=..\artifacts\installer
OutputBaseFilename=agp-setup-{#MyAppVersion}
SetupIconFile=..\Resources\agp.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Per-user install: no UAC prompt, installs to %LOCALAPPDATA%\Programs
PrivilegesRequired=lowest
; The app is published for x64 only
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Ask Windows to close a running instance before replacing files
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Everything from the publish folder. ignoreversion makes upgrades overwrite old files.
; User .lua layouts are not shipped here, so they are left untouched on upgrade.
Source: "{#AppPublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{userdesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
