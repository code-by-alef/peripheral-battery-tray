# Architecture

WinForms uses a hidden owner, session-local mutex and NotifyIcon. Closing the panel never stops polling. See [Framework requirements](https://learn.microsoft.com/dotnet/framework/get-started/system-requirements).

* src/Core.cs owns the injected UTC clock, discovery delegate, per-interface state, alert hysteresis and scheduler. A one-second UI timer schedules background work. Discovery runs every 12 s and after debounced topology events, power changes or session switches. Revision checks discard late replies. Busy flags coalesce refreshes. Failures delay attempts by 30/60/120 s or the longer configured interval. A failed RF handoff or reconnection gets one retry after four seconds.
* src/Hid.cs uses SetupAPI, HidP_GetCaps and overlapped transfers. Flush the queue before sending the sole battery request. Write deadline 400 ms, reply budget 1 s. [CancelIoEx](https://learn.microsoft.com/windows/win32/api/ioapiset/nf-ioapiset-cancelioex) is followed by completion before releasing the pinned buffer. A broken driver that never completes cancellation can retain a worker.
* src/Ble.cs separately enumerates [GATT](https://learn.microsoft.com/windows/uwp/devices-sensors/gatt-client) Battery Services once per minute when enabled. Read one uncached 2A19 byte per 180F service of a paired, connected device. Ambiguous characteristics return unavailable. No pairing or control writes.
* src/App.cs and src/Panel.cs render current data, settings, diagnostics and balloons.

## Evidence and uncertainty

Interface paths are separate local identities. USB detection conservatively suspends all matching RF collections while wired because a receiver may replay stale data. This limits simultaneous YJX mice. A missed attempt clears charging presentation immediately. Two failures or two expired intervals mark stale. Ten minutes hides the value. Cache reads never change success time.

Expect 64 bytes or a single zero report ID plus 64 bytes. Require AA 30 A5, a mode-specific fourth byte, then 0A 01 01 01, percent 0–100 and flag 0/1. RF uses 0B. Observed wired frames fit index 3 = 13 + percent + flag. This empirical filter may reject other revisions. Heartbeats are ignored. USB 100 is ambiguous even after a high RF reading. The panel reports the firmware value separately. No historical level is presented for a failed, paused or ambiguous wired read. A valid but suspect report refreshes only the charging flag. It cannot renew level age or rearm alerts. The first USB query is followed by one check after five seconds outside game mode. A genuine full charge can remain unconfirmed.

Only fresh data triggers alerts. Charging suppresses a warning. Two charging or healthy readings above low + 5 rearm it. Unknown BLE charging does not suppress a valid low level. Simulations call only the notification path. Windows can group or mute balloons. The extra sound setting controls only app sounds.
