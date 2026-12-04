<#
.SYNOPSIS
    Publishes the app and builds the Inno Setup installer.

.DESCRIPTION
    Steps:
      1. Read the version from Helpers\VersionInfo.cs
      2. dotnet publish into artifacts\publish
      3. Compile Setup\installer.iss with ISCC.exe

    Requires Inno Setup 6.3+ installed (ISCC.exe). Install it once with:
        winget install JRSoftware.InnoSetup
    or from https://jrsoftware.org/isinfo.php

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Setup\build-installer.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Setup\build-installer.ps1 -FrameworkDependent
#>
param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    # Smaller output, but the user must install the .NET Desktop Runtime.
    [switch]$FrameworkDependent,
    # Optional explicit path to ISCC.exe.
    [string]$InnoCompiler
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $repoRoot "artifacts\publish"
$installerDir = Join-Path $repoRoot "artifacts\installer"

# --- Version from Helpers\VersionInfo.cs ---
$versionFile = Join-Path $repoRoot "Helpers\VersionInfo.cs"
$versionText = Get-Content $versionFile -Raw
$major = [regex]::Match($versionText, 'Major\s*=\s*"([^"]+)"').Groups[1].Value
$minor = [regex]::Match($versionText, 'Minor\s*=\s*"([^"]+)"').Groups[1].Value
$patch = [regex]::Match($versionText, 'Patch\s*=\s*"([^"]+)"').Groups[1].Value
if (-not ($major -and $minor -and $patch)) {
    throw "Cannot read Major/Minor/Patch from $versionFile"
}
$appVersion = "$major.$minor.$patch"
Write-Host "Version: $appVersion"

# --- Publish ---
if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}
$selfContained = "true"
if ($FrameworkDependent) {
    $selfContained = "false"
}

Write-Host "Publishing (self-contained=$selfContained, runtime=$Runtime)..."
& dotnet publish (Join-Path $repoRoot "agp.csproj") `
    -c $Configuration `
    -r $Runtime `
    --self-contained $selfContained `
    -p:Version=$appVersion `
    -o $publishDir `
    --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

# --- Locate ISCC.exe ---
if (-not $InnoCompiler) {
    $pathCommand = Get-Command iscc.exe -ErrorAction SilentlyContinue
    if ($pathCommand) {
        $InnoCompiler = $pathCommand.Source
    }
    else {
        $candidates = @(
            (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"),
            (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
            (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe")
        )
        foreach ($candidate in $candidates) {
            if ($candidate -and (Test-Path $candidate)) {
                $InnoCompiler = $candidate
                break
            }
        }
    }
}
if (-not $InnoCompiler -or -not (Test-Path $InnoCompiler)) {
    throw "ISCC.exe not found. Install Inno Setup 6.3+ ('winget install JRSoftware.InnoSetup') or pass -InnoCompiler <path>."
}

# --- Compile installer ---
Write-Host "Compiling installer with $InnoCompiler ..."
& $InnoCompiler (Join-Path $PSScriptRoot "installer.iss") `
    "/DMyAppVersion=$appVersion" `
    "/DAppPublishDir=$publishDir"
if ($LASTEXITCODE -ne 0) {
    throw "ISCC failed with exit code $LASTEXITCODE"
}

Write-Host ""
Write-Host "Done. Installer written to:"
Get-ChildItem (Join-Path $installerDir "agp-setup-*.exe") |
    Sort-Object LastWriteTime |
    Select-Object -Last 1 |
    ForEach-Object { Write-Host "  $($_.FullName)" }
