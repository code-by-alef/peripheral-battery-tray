# 0.1.0
Fase 0 • Windows x64, Framework 4.8.1, Git 2.51.2, gh autenticado. Sem SDK moderno. PnP A8A5:2255 MI_02. Próximo passo: confirmar caps e leitura com o monitor anterior fechado.
Fase 1 • build.ps1 + build/Probe.exe --read. RF FF01:10 65/65, 62% flag 0, 2026-12-19 00:37:28 UTC. Base fddcc2f. Próximo: polling.
Fase 2 • Base 3383778. build.ps1 PASS 58. Tray + Core + Panel. RF 65/67/67/67 às 00:39:38, 00:40:09, 00:40:39, 00:41:10 UTC sem interação. Próximo: BLE experimental e validação de cabo.
Fase 3 • Base 32a72ac. BLE GATT opcional em src/Ble.cs. build.ps1 PASS 58. Sem hardware BLE validado. Próximo: distribuição.
Fase 4 • Base 904c63c. package.ps1 gerou EXE e ZIP x64. tests/installer.ps1 passou instalação, atualização, preservação de arquivo sentinela, registro de inicialização, atalho e remoção. Próximo: medir painel e verificar Release.
Fase 5 • Base 9ddda4c. Dois ciclos USB, primeiro com correção do parser e reinício controlado. Segundo automático. Receptor removido e recolocado. Evidências em measurements.md. Testes locais PASS 76, instalação e remoção de teste OK. CI inicial Windows verde. Pendências de aceitação antes da versão estável: suspensão, sono, alerta natural, validação BLE e avaliação prolongada. Novas correções saem em branches separadas e tags incrementais. Conferir a tag v0.1.0 e o workflow Windows x64 para o commit exato de distribuição.
Painel 306 s, pausa, retomada, atualização manual e saída OK. Simulações 10 e 5 confirmadas pelo usuário. Captura local do painel revisada. Sem alerta real por descarga.

# 0.2.0
Branch codex/v0.2.0-rs7. Base 48a7176. build.ps1 e package.ps1 passaram localmente. 96 verificações e testes visuais. Evidências e limites em rs7-0.2.0.md. Receptor recuperado em 2,21 s. Retomada simulada. Acompanhar tag v0.2.0 no workflow Windows x64. Antes da versão estável, validar sono real, carga completa legítima, bateria naturalmente baixa e BLE em equipamento compatível.

# 0.3.0
Branch codex/v0.3.0-rs7-icon, base 2c9b630. Ícone original em assets, gerador tools/Icon.cs, validação tests/icons.ps1. Estudo USB independente em tests/ChargeStudy.cs. Detalhes em rs7-0.3.0.md. build.ps1 e package.ps1 passaram, incluindo 101 verificações, interface e recursos de ícone. Não exibir o valor anterior em USB. Verificar a tag v0.3.0 e a execução Windows x64 para distribuição. Permanece pendente uma fonte independente de carga real.
