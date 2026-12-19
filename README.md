# Peripheral Battery Tray

A small, offline Windows 10/11 x64 tray app for wireless battery levels. Built for the Smailwolf RS7 on its 2.4 GHz receiver. [Português do Brasil](README.pt-BR.md)

[Download the v0.2.0 preview](https://github.com/code-by-alef/peripheral-battery-tray/releases/tag/v0.2.0) · [Hardware results](docs/measurements.md) · [Compatibility](docs/compatibility.md)

![RS7 panel with a local nickname on Windows 11](docs/panel.png)

## Changes in 0.2.0

The floating panel now uses a violet palette and four icon buttons. From left to right they refresh, pause or resume, open preferences and hide the panel. Hover for labels, use Tab and Space for keyboard access or Esc to hide. Drag the title to move the panel.

A USB report can confirm charging without confirming the percentage. If the firmware jumps to 100%, the panel shows a dimmed last known value with its age for up to ten minutes, then a question mark. The tray uses a question mark as soon as the level is uncertain. [Physical test](docs/rs7-0.2.0.md).

## Install and use

1. Download PeripheralBatteryTray-Setup-x64.exe or extract the portable ZIP. Compare the SHA-256 digest with SHA256SUMS.txt using Get-FileHash. The preview is unsigned. Requires .NET Framework 4.8+, included in recent Windows versions.
2. Exit other battery monitors polling the same HID interface. Launch from Start or run PeripheralBatteryTray.exe. The portable app also saves settings under LocalAppData.
3. Find the percentage in the tray overflow. To keep it visible, use Settings → Personalization → Taskbar → Other system tray icons, or drag it out of overflow where supported. Windows controls placement.
4. Left-click to open or hide the panel. Right-click for settings, manual refresh, pause, diagnostics or exit. Select English in Preferências → Idioma. Choose a primary endpoint to assign a nickname. Start with Windows is optional.

Polling continues every 30 seconds with the panel closed. Choose 15, 30, 60 or 120 seconds. Manual game mode uses 120 seconds and can delay warnings. The tray shows a question mark if the reading is uncertain. Default alerts are 10% and 5%. A first reading of 4% emits only the critical warning. Test notifications are simulated and spaced 18 seconds apart.

## Limits

In 0.1.0 testing, the RS7 returned 11 successful reports over five minutes with the panel closed. The development build averaged 26.33 MiB private memory and 0.0038% of total CPU in this sample. See [test conditions](docs/measurements.md). The receiver may repeat older information. A sudden wired 100% can be unreliable and is marked unconfirmed. Connecting a matching USB mouse suspends all matching YJX receivers. BLE Battery Service is experimental and disabled by default. Unknown HID devices are ignored.

## Build and contribute

Run `./build.ps1` in PowerShell on Windows x64. Framework csc, WinForms and Windows metadata are supplied by the OS. No application NuGet dependencies. The script builds the executable, read-only discovery probe and hardware-free tests. Use `./package.ps1 -Compiler 'path\to\ISCC.exe'` with Inno Setup 6.7.4 to produce the installer, ZIP and SHA-256 manifest.

[Architecture](docs/architecture.md) · [Troubleshooting](docs/troubleshooting.md) · [Security](docs/security.md) · [Contributing](CONTRIBUTING.md) · [MIT](LICENSE) · [Protocol credits](THIRD_PARTY_NOTICES)
