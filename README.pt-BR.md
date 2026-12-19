<img src="assets/icon.png" alt="" width="80">

# Peripheral Battery Tray

Monitor de bateria para Windows 10/11 x64. Funciona offline e mostra a porcentagem na bandeja. O primeiro modelo testado foi o Smailwolf RS7 com receptor de 2,4 GHz.

[Baixar prévia v0.3.0](https://github.com/code-by-alef/peripheral-battery-tray/releases/tag/v0.3.0) · [Compatibilidade](docs/compatibility.md) · [Medições](docs/measurements.md)

![Painel do RS7 com apelido local no Windows 11](docs/panel.png)

## Novidades da versão 0.3.0

O painel flutuante tem quatro ícones. Da esquerda para a direita, eles atualizam a leitura, pausam ou retomam as consultas, abrem as preferências e ocultam o painel. Passe o mouse para ver os nomes. Use Tab e Espaço pelo teclado, Esc para fechar ou arraste pelo título.

O novo ícone violeta identifica o programa no Menu Iniciar, no executável e no instalador. O número da bandeja continua dinâmico.

No USB-C, a porcentagem vem da consulta atual. Quando o RS7 informa 100% durante uma carga parcial, o painel mostra ? e identifica o que o firmware enviou. O raio continua seguindo o sinal de carregamento. A porcentagem anterior não substitui a medição. [Investigação no RS7](docs/rs7-0.3.0.md).

## Instalação

1. Baixe o instalador EXE ou extraia o ZIP portátil. Compare o resultado de Get-FileHash com SHA256SUMS.txt. A prévia não tem assinatura digital. Mantenha as proteções do Windows ativas. O aplicativo usa .NET Framework 4.8 ou superior.
2. Feche outros monitores que consultem o mesmo receptor. Abra pelo Menu Iniciar ou pelo executável portátil.
3. Procure o número na seta ao lado do relógio. Para mantê-lo visível, use Configurações → Personalização → Barra de tarefas → Outros ícones da bandeja do sistema ou arraste o ícone quando o Windows permitir.
4. Clique no número para abrir o painel. O botão direito mostra atualização, pausa, diagnóstico, preferências, inicialização com o Windows e saída. Selecione o dispositivo principal para dar um apelido. A identificação YJX é compartilhada entre modelos.

## Leitura e alertas

A consulta ocorre a cada 30 segundos, mesmo com o painel fechado. Há opções de 15, 30, 60 e 120 segundos. O modo jogo manual usa 120 segundos e pode atrasar avisos. A primeira leitura de 4% gera apenas o alerta crítico. Os limites padrão são 10% e 5%. As simulações têm 18 segundos de intervalo.

Um ponto de interrogação indica leitura incerta. No RS7, a conexão USB pode produzir 100% em segundos. O aplicativo sinaliza esse salto e volta ao receptor ao retirar o cabo. O USB suspende temporariamente todos os receptores YJX compatíveis. Bluetooth LE é experimental e vem desligado.

Na versão 0.1.0, em 311 segundos de teste com o painel fechado, a versão de desenvolvimento usou em média 26,33 MiB privados e 0,0038% da CPU total. A leitura depende do firmware. Consulte as [limitações](docs/architecture.md).

## Atualizar ou remover

Saia pelo menu da bandeja e execute o novo instalador. Para remover, use Aplicativos instalados no Windows. Escolha se deseja apagar os logs e as preferências locais. Na versão portátil, desmarque o início automático antes de apagar a pasta extraída.

[Diagnóstico](docs/troubleshooting.md) · [Compilar e contribuir](README.md) · [Licença MIT](LICENSE) · [Créditos](THIRD_PARTY_NOTICES)
