# 0.1.0
Fase 0 • Windows x64, Framework 4.8.1, Git 2.51.2, gh autenticado. Sem SDK moderno. PnP A8A5:2255 MI_02. Próximo passo: confirmar caps e leitura com o monitor anterior fechado.
Fase 1 • build.ps1 + build/Probe.exe --read. RF FF01:10 65/65, 62% flag 0, 2026-12-19 00:37:28 UTC. Base fddcc2f. Próximo: polling.
Fase 2 • Base 3383778. build.ps1 PASS 58. Tray + Core + Panel. RF 65/67/67/67 às 00:39:38, 00:40:09, 00:40:39, 00:41:10 UTC sem interação. Próximo: BLE experimental e validação de cabo.
Fase 3 • Base 32a72ac. BLE GATT opcional em src/Ble.cs. build.ps1 PASS 58. Sem hardware BLE validado. Próximo: distribuição.
Fase 4 • Base 904c63c. package.ps1 gerou EXE e ZIP x64. tests/installer.ps1 passou instalação, atualização, preservação de arquivo sentinela, registro de inicialização, atalho e remoção. Próximo: medir painel e verificar Release.
