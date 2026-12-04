@echo off
rem One-command packaging: publish + build the Inno Setup installer.
rem Output: artifacts\installer\agp-setup-<version>.exe
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Setup\build-installer.ps1" %*
