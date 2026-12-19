# Security and privacy
Run as the current user. No network service, account, analytics, input capture, driver installation, pairing or device configuration. BLE is opt-in. A Windows interface path is hashed locally to distinguish devices. Moving ports can change that key. Never attach raw paths, serial numbers or personal preferences to public issues.

Only HID paths matching A8A5 or A8A4, PID 2255 and MI_02 are considered. The only permitted output is report zero with payload 55 30 A5 0B 2E 01 01 01 followed by 56 zeros. Collection FF01:10 and both 65-byte lengths are checked again on the open handle. No fallback to keyboard or movement interfaces. A matching USB identity alone cannot prove the commercial model.

Unsigned preview. Use the repository release page and compare Get-FileHash with SHA256SUMS.txt. A checksum verifies integrity against that manifest, not publisher identity. Keep Windows protections enabled.

Log rotation retains one previous 256 KiB file. Diagnostics export only the current log. Review it locally before sharing. Preferences and logs are under %LOCALAPPDATA%\PeripheralBatteryTray. The optional Run value is HKCU\Software\Microsoft\Windows\CurrentVersion\Run\PeripheralBatteryTray.
