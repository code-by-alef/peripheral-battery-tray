# Windows hardware notes • 2026-12-19 UTC

Windows 11 Pro 10.0.26300, Ryzen 5 5600G, 12 logical processors. RS7 identified by owner. Firmware 2.2.1 as reported by owner, not queried. Framework x64 Release. Percentages are replies, not calibrated measurements.

## Panel closed

Instrumented development build using the same engine and tray timer, before finishing settings and adding BLE. No UI or refresh action. Responses in order, UTC.

| Time | RF % | Round trip ms |
|---|---:|---:|
|00:39:38|65|110|
|00:40:09|67|54|
|00:40:39|67|170|
|00:41:10|67|35|
|00:41:40|63|248|
|00:42:11|63|121|
|00:42:42|69|155|
|00:43:14|69|81|
|00:43:44|67|25|
|00:44:14|67|186|
|00:44:45|67|51|

Eleven successful reports over 307 s. All charging flags clear. The 1 s timer and transport duration add to the 30 s delay. A successful receiver response cannot prove a newly sampled radio packet.

## Resource sampling

Process CPU time delta divided by elapsed wall time and logical processor count, sampled every 5 s. Peaks are interval averages. Memory in MiB. These short samples cannot establish long-term leak freedom or input latency.

| Panel | Duration s | Mean CPU | Peak CPU | Mean working set | Mean private | Handles |
|---|---:|---:|---:|---:|---:|---:|
|Closed|311|0.0038%|0.104%|37.95|26.33|333–340|
|Open|306|0.0115%|0.052%|46.57|29.08|355–363|

Open panel test used the development hardware harness with USB and receiver changes. Private memory rose from 25.63 to about 30.7 MiB and leveled off near the end. The panel closed, polling paused and resumed, a manual refresh succeeded, and the harness exited.

## Cable and notifications

During the first attached session the strict RF parser timed out. Two diagnostic replies on USB included AA 30 A5 4C 0A 01 01 01 3E 01 and later AA 30 A5 72 0A 01 01 01 64 01. Same allowed request. Revised parsing identified a 62 to 100 jump. The test monitor was restarted for this fix while the cable remained attached.

* 00:46:34 USB 100 unconfirmed. Removal detected at 00:46:53. First attempt timed out, then 71% RF with charging clear at 00:47:24. Recovery took 31 s. The release adds an earlier four-second retry tested in simulation.
* 00:47:47 USB 71%, charging flag set. At 00:48:17 the monitor rejected 100% as unconfirmed. At 00:48:37.484 it recorded USB absence and at 00:48:37.504 a fresh RF 80% with charging clear. Subsequent readings were 70%. These times start at OS detection, not at physical movement of the cable.

The owner reported normal mouse operation. No automated pointer input, driver comparison, DPI measurement, forced discharge, system suspend or latency benchmark. Simulated 10% observed by owner. The owner confirmed the separate simulated 5% retest. No natural threshold crossing. A second instance exited with code zero while the first remained alive.

## Receiver removal

Removal detected at 00:49:56.822. Return at 00:50:22.925. First RF request timed out. A 69% response arrived at 00:50:54.088 without manual refresh. The release extends the four-second handoff retry to previously seen receivers. That timing change is covered in software, not timed again on hardware.
