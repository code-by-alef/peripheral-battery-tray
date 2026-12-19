# Compatibility • v0.3.0 preview

| Device | Connection and protocol | Firmware / host | Evidence and status |
|---|---|---|---|
| Smailwolf RS7 | A8A5:2255 • 2.4 GHz • YJX v1 | 2.2.1 reported / Windows 11 26300 | **Validado fisicamente** • 2026-12-19 UTC • 11 consecutive RF responses with the panel closed |
| Smailwolf RS7 | A8A4:2255 • USB-C data cable | same | **Validado fisicamente** for enumeration and handoff in two cycles. **Experimental** for level while charging. Abrupt 100% is unconfirmed |
| EWEADN G5 | A8A5:2255 • YJX | untested | **Documentado (não validado neste ambiente)** • shared receiver, no model detection |
| MCHOSE G7 | A8A5:2255 • YJX | untested | **Documentado (não validado neste ambiente)** • alternate frame 3C is intentionally unsupported |
| Paired BLE devices | Windows GATT 180F / 2A19 | untested | **Experimental** • opt in, one level per service |
| Classic Bluetooth, HID++, CompX, Nordic and unknown HID | various | untested | **Não suportado** |

Both RS7 endpoints used MI_02, FF01:10 and 65-byte input/output reports. The main device is selected by local interface identity. The names in the test panel were assigned by the test harness. Shared IDs do not establish commercial model.

See [wired study](rs7-0.3.0.md), [measurements](measurements.md), [protocol reference](https://github.com/ryan-mant/AreYouLowBattery/blob/48bafc2af065665c07f32f306548e0a49d9566aa/docs/protocol-yjx-a8a5.md) and [limitations](architecture.md).
