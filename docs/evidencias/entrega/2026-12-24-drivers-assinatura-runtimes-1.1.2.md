# Seleção de drivers, assinatura e runtimes — versão 1.1.2 (24/12/2026)

Tarefa `chp_04926dd27aea073b715724ae` · critério `chp_fc9144da5421ab309ecb1134` · Orquestra `t1798129944790q6qc`.
Windows 11 Pro (compilação 26300), RTX 3060, B550. Nenhum driver ou runtime foi instalado nesta rodada.

| Requisito | Onde está | Como foi demonstrado | Resultado |
|---|---|---|---|
| Suporte por modelo | `src/drivers_engine.ps1`: `EscolherProduto`, `ChipsetAmd` | Fontes reais ao vivo (`2026-12-24-fontes-ao-vivo.ps1`) | 19 de 19 casos NVIDIA (GTX 970 a RTX 5090, desktop e notebook) e 17 de 17 chipsets AMD levam a um instalador oficial; 15 de 16 nomes de placa reconhecidos (o X399 fica para o Windows Update, de propósito) |
| Versão instalada | `VersaoNvidia`, `VersaoChipset`, `Drivers.cs: Instalado` | `AdaptivePCOptimizer.exe --check-drivers` real | NVIDIA 621.47 e AMD 8.11.26.148 lidas e reconhecidas em dia; código 0 |
| Fonte oficial | endereços fixos `*.nvidia.com`, `amd.com`, Windows Update, `--source winget` | HEAD nos arquivos da NVIDIA; `winget show` dos 5 runtimes | HTTP 200 nos 19; os 5 pacotes são da Microsoft Corporation, baixados de `*.microsoft.com` |
| Assinatura esperada | `AssinaturaConfere` | testes com arquivo íntegro, de outro fabricante, adulterado, sem assinatura e com certificado falso em nome da NVIDIA; pacote NVIDIA 621.47 real baixado (1.035.605.192 bytes) e conferido, **sem executar** | só o íntegro do fabricante esperado passa; os outros são apagados. O pacote real passa, e o 7-Zip extrai dele o `setup.exe`, também assinado pela NVIDIA |
| Sem internet | `Pendencia`; `InstalarRuntimes` | testes com a rede e o `winget` simulados; consulta real com as conexões do motor à NVIDIA e à AMD desviadas para um proxy morto | código 3 / falha declarada; nada é instalado |
| `winget` indisponível | `InstalarRuntimes` | teste novo: código de produção sem `winget` no PATH | avisa, mostra o endereço oficial e não conta como sucesso |
| Consulta separada da instalação | `-SomenteVerificar`, `Drivers.Verificar` | consulta real com `pnputil /enum-drivers` antes e depois | lista de drivers idêntica; sem baixar arquivo nem abrir página |

## Corrigido nesta rodada

Placas Gigabyte antigas (`AB350M-Gaming 3`, `AX370-Gaming K5`) não tinham o chipset reconhecido. O teste novo falhava
antes da correção e passa depois.

O teste de assinatura não protegia a conferência do **status**: uma cópia adulterada do `powershell.exe` perde o
assinante (a assinatura dele fica num catálogo do Windows) e era recusada só pelo nome. O programa estava certo, mas
um defeito ali passaria despercebido. Agora o teste usa o `csc.exe`, que adulterado mantém o assinante, e um
certificado falso com o nome da NVIDIA.

## Testes

`npm test`: 33 de 33 (C#), 18 de 18 (motor de drivers) e `.exe` 1.1.2 igual ao fonte (`9daef8e6dc82`).

Nove defeitos postos de propósito em cópias, um por vez, todos acusados: confiar no código de saída do `winget`; não
fixar a fonte `winget`; tratar "sem winget" como sucesso; instalar o chipset ou o driver NVIDIA no modo de verificação;
aceitar qualquer fabricante; ignorar o status da assinatura; voltar à leitura antiga do nome da placa; ignorar se é
notebook.

Revisão final, pelo `.exe`: o motor embutido é idêntico a `src/drivers_engine.ps1`; `--check-drivers` termina com
código 0 com rede e, numa cópia compilada com as conexões do motor desviadas para um proxy morto, com código 1 e aviso
de verificação incompleta.

## Limites

- A rede do PC não foi desligada. A falha de conexão real cobriu a NVIDIA e a AMD; a do Windows Update e a do `winget`
  são simuladas.
- A execução do instalador NVIDIA real não foi exercitada: o driver deste PC já está em dia.
- Runtimes já instalados não são atualizados, só os ausentes são instalados (como diz o README). Neste PC, o
  .NET Desktop 8 está em 8.0.31 e existe a 8.0.34.
- A 1.1.2 foi enviada ao GitHub com autorização do usuário (branch `fix/placas-gigabyte-antigas`).
