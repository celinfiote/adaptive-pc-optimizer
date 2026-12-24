# Adaptive PC Optimizer

> Otimizador **reversível** do Windows 10 e 11, com central de drivers e runtimes oficiais para
> depois de formatar. Um único `.exe`, sem instalação e sem dependências.

[![Testes](https://github.com/celinfiote/adaptive-pc-optimizer/actions/workflows/testes.yml/badge.svg)](https://github.com/celinfiote/adaptive-pc-optimizer/actions/workflows/testes.yml)
[![Licença: MIT](https://img.shields.io/badge/Licença-MIT-green.svg)](LICENSE)
[![Windows 10 e 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6.svg)](#)

## Como usar

1. Baixe o [`AdaptivePCOptimizer.exe`](AdaptivePCOptimizer.exe) e coloque numa pasta sua (ele cria
   ali a pasta `backups\`, que permite desfazer).
2. Dê dois cliques e aceite o pedido de Administrador.
3. Escolha uma opção:

```
┌──────────────────────────────────────────────────────────────┐
│                        MENU DE OPÇÕES                        │
├──────────────────────────────────────────────────────────────┤
│  [1] OTIMIZAR MEU PC                                         │
│  [2] FORMATEI MEU PC AGORA (instalar drivers e runtimes)     │
│  [3] VERIFICAR HARDWARE E AJUSTES ATIVOS                     │
│  [4] DESFAZER OTIMIZAÇÃO (restaurar valores originais)       │
│  [5] VERIFICAR SE HÁ DRIVERS NOVOS (sem instalar)            │
│  [0] SAIR                                                    │
└──────────────────────────────────────────────────────────────┘
```

> O `.exe` **não tem assinatura digital** (o certificado é pago). Em outro PC o SmartScreen avisa
> "O Windows protegeu seu PC": clique em **Mais informações → Executar assim mesmo**. Alguns
> antivírus também desconfiam de um programa pequeno, sem assinatura, que pede Administrador.

## O princípio: nunca mentir sobre o que foi feito

- Cada ajuste é gravado e **lido de volta**. Só conta como aplicado o que está mesmo lá; o que
  falhou aparece como falha.
- O status lê o Windows na hora e usa a **mesma lista** da otimização.
- Só entra na lista um valor que algum componente do Windows realmente lê, e um teste confere isso.
- O programa não promete ganho de FPS nem de ping: isso depende do PC e do jogo, e não foi medido.

## [1] Otimizar meu PC

Antes de mudar qualquer coisa, cria um **Ponto de Restauração** do Windows e um **diário** com o
valor original de tudo que vai alterar. Se o Windows não criar o ponto, o programa pergunta se deve
continuar. Se o diário não puder ser gravado, nada é alterado. (Para criar o ponto, a Proteção do Sistema
é ligada no disco do Windows, se estiver desligada, e continua ligada.)

| Área | O que muda |
|---|---|
| CPU | `Win32PrioritySeparation = 0x26`: fatias curtas de CPU e prioridade 3:1 para o programa em primeiro plano. MMCSS sem limite de pacotes de rede, com 10% de reserva para tarefas de fundo (o padrão é 20%) e perfil *Games* em categoria alta |
| Placa de vídeo | Liga o **HAGS** (agendamento de GPU por hardware), se o driver informar suporte |
| Mouse e teclado | Mouse sem aceleração, ponteiro na velocidade neutra (6/11), repetição do teclado no máximo |
| Disco e memória | Mais memória para o cache de metadados do NTFS, sem gravar data de último acesso. Com 16 GB ou mais, kernel e drivers ficam sempre na RAM |
| Rede | Confirmação imediata de pacotes TCP em cada interface; RSS ligado, *auto-tuning* normal, *timestamps* e ECN desligados |
| Jogos e desenvolvimento | Prioridade alta para os executáveis do **Godot** encontrados no PC. Gravação de jogos do Windows desligada |

Vale saber: a política que desliga a gravação de jogos também impede gravar com a Xbox Game Bar
(`Win+Alt+R`). Se você usa esse recurso, a opção [4] devolve.

Rodar de novo só altera o que mudou desde a última vez. Reinicie o PC para tudo valer.

## [4] Desfazer otimização

Devolve cada valor ao que era: restaura os antigos, **apaga** os que não existiam e remove as chaves
criadas, inclusive nos ajustes de rede. Se você otimizou várias vezes, volta ao estado de antes da
**primeira**. Se algo falhar, o diário continua disponível para tentar de novo.

- Os diários ficam em `backups\journal_*.txt` e, depois de desfeitos, viram `restaurado_*.txt`.
- Um diário de outro computador, incompleto ou adulterado é recusado inteiro.
- Diários da versão 1.0 continuam funcionando.

**Se o programa não abrir ou o Windows ficar instável:** tecla Windows → digite `rstrui` → Enter → escolha o
ponto "Adaptive PC Optimizer". Se o Windows não iniciar, a mesma opção está em *Solução de Problemas →
Opções avançadas → Restauração do Sistema*, na tela azul de recuperação.

## [2] Formatei meu PC agora

1. **NVIDIA**: consulta o catálogo oficial pelo modelo exato (e se é notebook) e instala o *Game Ready
   WHQL* mais recente **que suporta aquela placa**. Num PC recém-formatado, em que a placa ainda não
   tem nome, o Windows Update instala antes o driver básico que a identifica.
2. **Chipset AMD** (placas A320 a X870E): instalador oficial da página da AMD.
3. **Todo o resto**: catálogo do Windows Update, sem trocar o driver da NVIDIA por um mais antigo.
   Atualizações de **firmware/BIOS são ignoradas** de propósito; instale pelo Windows Update, se quiser.
4. **Runtimes**, pelo `winget`: Visual C++ (x64 e x86), DirectX, .NET Desktop 8 e 10. Só instala o que falta
   e confere depois.

Nada baixado é executado sem **assinatura digital válida do fabricante**; o arquivo recusado é apagado. Se
alguma fonte não responder ou algo não instalar, o programa avisa e abre a página oficial do que faltou.

A opção **[5]** faz a mesma consulta sem baixar nem instalar nada.

## Linha de comando

```
AdaptivePCOptimizer.exe --apply           otimiza            (ou optimize.bat)
AdaptivePCOptimizer.exe --restore         desfaz             (ou restore.bat)
AdaptivePCOptimizer.exe --status          estado de cada ajuste     (não pede Administrador)
AdaptivePCOptimizer.exe --check-drivers   há drivers novos?         (não pede Administrador)
AdaptivePCOptimizer.exe --drivers         instala drivers e runtimes
AdaptivePCOptimizer.exe --help            todas as opções
```

Códigos de saída: `0` feito, `1` falhou ou ficou incompleto, `2` uso incorreto, `3` cancelado.

## Desenvolvimento

Só é preciso o que já vem no Windows (compilador C# do .NET Framework 4 e PowerShell 5.1). O Node.js é
opcional e serve de atalho.

```
npm run build     ou   powershell -ExecutionPolicy Bypass -File scripts\compilar.ps1
npm test          ou   powershell -ExecutionPolicy Bypass -File tests\testar.ps1
```

| Arquivo | Responsabilidade |
|---|---|
| `src\Ajustes.cs` | A lista de ajustes: valor, alvo e quem o lê no Windows |
| `src\Otimizador.cs`, `src\Diario.cs` | Aplicar e desfazer; diário em disco |
| `src\Registro.cs`, `src\Rede.cs` | Acesso ao Registro e aos parâmetros TCP |
| `src\Hardware.cs` | CPU, GPU, HAGS, RAM instalada, busca do Godot |
| `src\Drivers.cs`, `src\drivers_engine.ps1` | Drivers e runtimes (o `.ps1` vai embutido no `.exe`) |
| `src\Program.cs`, `src\Opcoes.cs` | Menu, textos e linha de comando |

Os testes usam uma área descartável do Registro e **não alteram** o seu Windows. O ciclo completo no
Registro e na rede de verdade (`tests\e2e.ps1`) só roda na máquina descartável do GitHub Actions. O `.exe`
guarda a impressão digital do fonte (`--version`), e os testes acusam se ele estiver desatualizado:
depois de mexer em `src\`, rode `npm run build` antes de publicar.

O histórico de versões está em [CHANGELOG.md](CHANGELOG.md).

## Licença

[MIT](LICENSE): gratuito para uso pessoal e comercial.
