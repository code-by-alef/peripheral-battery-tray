<img src="assets/icon.png" alt="" width="80">

# Peripheral Battery Tray

A small, offline Windows 10/11 x64 tray app for wireless battery levels. Built for the Smailwolf RS7 on its 2.4 GHz receiver. [Português do Brasil](README.pt-BR.md)

[Download the v0.3.0 preview](https://github.com/code-by-alef/peripheral-battery-tray/releases/tag/v0.3.0) · [Hardware results](docs/measurements.md) · [Compatibility](docs/compatibility.md)

![RS7 panel with a local nickname on Windows 11](docs/panel.png)

## Changes in 0.3.0

The executable, Start menu shortcut and installer use the new violet mouse icon. The tray still shows a dynamic number. The floating panel has four keyboard-accessible controls for refresh, pause, preferences and hide.

USB-C now uses the current hardware reply only. A wired 100 can appear seconds after connecting a partly discharged mouse. The panel labels that firmware value as unconfirmed, shows ? and preserves the independent charging flag. No old USB level, receiver percentage or time estimate fills the gap. [Wired investigation](docs/rs7-0.3.0.md).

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
