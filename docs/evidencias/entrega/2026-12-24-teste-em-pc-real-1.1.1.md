# Teste num PC real (24/12/2026)

Windows 11 Pro (compilação 26300), RTX 3060, chipset AMD B550, 32 GB. Registro e rede fotografados com `reg.exe` e
`netsh`, por fora do programa, antes e depois de cada passo.

| Teste | Versão | Resultado |
|---|---|---|
| Ponto de Restauração | 1.1.0 | criado e confirmado na lista do Windows |
| `--apply` | 1.1.0 | 5 valores alterados (os outros 33 já estavam ativos); 24 de 24 ajustes ativos |
| `--restore` | 1.1.0 | Registro e rede idênticos ao início |
| HAGS: valor posto em desligado, otimizar, desfazer | 1.1.0 | ligou e voltou ao valor de antes (só o Registro; sem reiniciar) |
| `--drivers`: .NET Desktop Runtime 10 | 1.1.0 | instalado e conferido |
| `--drivers`: chipset AMD 8.8.12.551 → 8.11.26.148 | 1.1.0 | **instalou, mas o programa anunciou falha** |
| `--drivers` de novo, com tudo em dia | 1.1.1 | código 0; nada reinstalado; nenhuma página aberta |

## Defeito encontrado

O instalador da AMD terminou com o código 2, que ela não documenta, embora o log dele registre sucesso em todos os
componentes e a versão nova esteja instalada. O programa confiava só no código: anunciou falha e abriu a página da NVIDIA.
Corrigido na 1.1.1, com testes que falhavam antes: vale a versão instalada, e só abre a página do que faltou.

## O que NÃO foi testado

- A instalação do chipset do começo ao fim com a 1.1.1: ele já ficou em dia no teste da 1.1.0. A leitura da versão
  instalada, da qual a correção depende, foi conferida neste PC.
- Instalação real do driver da NVIDIA e de drivers do Windows Update: não havia nenhum pendente.
- A janela do UAC.
- Ganho de FPS, latência ou ping: não foi medido.
