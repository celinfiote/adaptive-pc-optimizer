# Revisão da tarefa de drivers — versão 1.1.3 (25/12/2026)

Tarefa `chp_04926dd27aea073b715724ae` · critério `chp_fc9144da5421ab309ecb1134`.
Windows 11 Pro (compilação 26300), RTX 3060, B550. Nenhum driver ou runtime foi instalado nesta rodada.

Releitura de `src/drivers_engine.ps1` e `src/Drivers.cs` na versão 1.1.2, feita por uma sessão do Claude que não
escreveu a 1.1.2, mas escreveu a 1.1.0 e a 1.1.1. **Não é revisão independente e não substitui o aceite da
Orquestra**, que continua pendente.

## Defeito achado e corrigido

O programa mostrava a versão do driver NVIDIA sem o zero: `566.03` aparecia como `566.3`, e `582.05` como `582.5`.
Esse número não existe no site da NVIDIA. A comparação entre versões já estava certa, então nenhuma instalação errada
saía daí. O teste novo falhava antes da correção (`582.5` e `621.7` na tela) e passa depois.

## Conferido de novo, no fluxo real

| Requisito | Prova | Resultado |
|---|---|---|
| Testes | `npm test` | 33 de 33 (C#), 19 de 19 (motor) e `.exe` 1.1.3 igual ao fonte (`024c32fb4916`) |
| Suporte por modelo | `2026-12-24-fontes-ao-vivo.ps1`, catálogos reais | 19 de 19 placas NVIDIA com instalador oficial (HTTP 200); 17 de 17 chipsets AMD; 15 de 16 nomes de placa (o X399 fica para o Windows Update, de propósito) |
| Versão instalada | `AdaptivePCOptimizer.exe --check-drivers` | NVIDIA 621.47 e AMD 8.11.26.148, em dia; Windows Update sem pendência; código 0 |
| Consulta sem alteração | `pnputil /enum-drivers` antes e depois | listas idênticas |

Assinatura, falta de internet e falta do `winget` estão cobertas pelos testes automáticos acima e pela evidência da
1.1.2 (`2026-12-24-drivers-assinatura-runtimes-1.1.2.md`).

## Limites

- O instalador NVIDIA real continua sem ser executado: o driver deste PC já está em dia.
- As falhas do Windows Update e do `winget` sem internet continuam só simuladas.
