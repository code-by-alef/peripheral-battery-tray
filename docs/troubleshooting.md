# Troubleshooting / Diagnóstico

**Sem leitura / No reading**

Check the tray overflow and pause status. Close competing battery monitors, use a data-capable cable, and confirm MI_02 FF01:10, 65/65 in Diagnostics. An access error may indicate Windows permissions. Do not reinstall drivers or elevate the app. The app cannot distinguish receiver replay from every sleep state.

**USB 100% não confirmado**

A wired RS7 can jump from 71 to 100 in one poll. Keep charging normally. The firmware value appears as unconfirmed. The panel does not substitute an old reading. A fresh RF reply is requested when you unplug. External charging that creates no Windows USB device depends on the charging flag. A stale value shows its age, then disappears after ten minutes.

**Avisos / Notifications**

Check Settings → System → Notifications and Do not disturb. Windows may group or mute tray notifications. Test notifications are labeled SIMULAÇÃO / SIMULATION. Start the app with --test-critical after exiting it to test only 5%. This does not change telemetry or alert state.

**Diagnóstico local**

Right-click → Diagnostics to review attempts, next times, errors and report sizes. Logs use UTC and the panel uses local time. Only export data you have reviewed. If preferences are corrupt, defaults apply. Both installed and portable versions share %LOCALAPPDATA%\PeripheralBatteryTray.

**Hardware developer test**

Close other monitors. build\Probe.exe lists matching capabilities. The --read option sends the allowlisted query and --usb limits it to wired devices. Set PBT_HARDWARE_BUILD=yes before build.ps1 to compile tests/PanelSmoke.cs. Run the resulting HardwareSmoke.exe from the repository root with the test RS7 attached. It takes local snapshots using your saved nicknames, simulates a resume callback and waits up to five minutes for an attachment and removal cycle. It then exercises pause, resume and refresh. Review each image before sharing. Never run this hardware harness in CI. The optional ChargeStudy.exe --study runs only with one matching receiver and no other monitor. It listens during a USB attachment and uses the same battery request at 15 s intervals for at most four minutes. It prints only telemetry and counts. The diagnostic is excluded from the installer and ZIP.
