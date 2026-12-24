# Relatório de Auditoria Técnica e Validação: Seleção de Drivers, Assinatura Digital e Runtimes

- **Tarefa Celin Hub:** `chp_04926dd27aea073b715724ae` — *Conferir seleção de drivers, assinatura e runtimes*
- **Etapa:** `ed7a1294-8aad-4b67-87bf-a7d1d81c2091` (Implementação)
- **Critério de Aceite Vinculado:** `chp_fc9144da5421ab309ecb1134` (Tarefas demonstradas no fluxo real do projeto e requisitos ligados a arquivos/evidências; presença de código isolado não basta)
- **Data da Validação:** 17/11/2026
- **Ambiente:** Windows 10/11 x64, Node.js v26.7.0, PowerShell 5.1/Core
- **Resultado Geral:** 8/8 cenários aprovados (100% de sucesso)

---

## 1. Visão Geral e Escopo Auditado

A presente auditoria avaliou a implementação dos subsistemas de drivers (`src/drivers_engine.ps1`) e instalador de runtimes (`src/driver_installer.js`), focando nos requisitos de segurança operacional, integridade criptográfica e resiliência em cenários hostis (ausência de rede ou ferramentas):

1. **Suporte por Modelo:** Resolução correta da placa de vídeo e chipset da placa-mãe.
2. **Versão Instalada vs Disponível:** Comparação fidedigna sem falsos positivos ou substituição de drivers mais recentes por obsoletos.
3. **Catálogos e Fontes Oficiais:** Utilização estrita de URLs oficiais protegidas por HTTPS (NVIDIA, AMD e Microsoft Update).
4. **Assinatura Digital Obrigatória:** Validação criptográfica do certificado do fabricante (`NVIDIA Corporation` ou `Advanced Micro Devices`) antes de qualquer execução, com exclusão imediata e forçada de binários inválidos.
5. **Separação de Consulta Somente Leitura vs Instalação:** Isolamento claro entre verificação informativa e mutação do sistema.
6. **Resiliência a Falhas de Rede:** Tratamento de erros de conexão e indisponibilidade de catálogo sem travar o processo e sem forjar relatórios de sucesso.
7. **Verificação de winget e Idempotência de Runtimes:** Detecção prévia do gerenciador de pacotes e verificação de pacotes pré-instalados com código de saída nativo.
8. **Incolumidade do Host:** Salvaguarda contra descargas desnecessárias de pacotes pesados ou poluição do disco.

---

## 2. Matriz de Cenários e Evidências

| Cenário | Descrição | Componente Auditado | Resultado |
| :--- | :--- | :--- | :--- |
| **Cenário 1** | Suporte a drivers por modelo (NVIDIA Game Ready WHQL e AMD Chipset AM4/AM5) | `src/drivers_engine.ps1` (WMI + Lookup API + Matriz `$SOQUETE`) | **APROVADO (100%)** |
| **Cenário 2** | Detecção e conversão fidedigna de versão instalada | `src/drivers_engine.ps1` (`VersaoNvidia` e `Uninstall` no Registro) | **APROVADO (100%)** |
| **Cenário 3** | Catálogos e fontes oficiais seguras (URLs estritas) | `src/drivers_engine.ps1`, `src/driver_installer.js` (`GPU_VENDOR_PAGES`) | **APROVADO (100%)** |
| **Cenário 4** | Validação de assinatura digital e deleção imediata (`Remove-Item -Force`) | `src/drivers_engine.ps1` (`AssinaturaConfere`, `Get-AuthenticodeSignature`) | **APROVADO (100%)** |
| **Cenário 5** | Separação estrita de consulta somente leitura vs instalação | `src/drivers_engine.ps1` (`$SomenteVerificar` / `--check-drivers`) | **APROVADO (100%)** |
| **Cenário 6** | Tolerância a ausência de internet e falhas de rede com registro honesto | `src/drivers_engine.ps1` (blocos `try/catch` e array `$resumo`) | **APROVADO (100%)** |
| **Cenário 7** | Detecção prévia de winget, links de contingência e idempotência | `src/driver_installer.js` (`isWingetAvailable`, `isPackageInstalled`) | **APROVADO (100%)** |
| **Cenário 8** | Salvaguarda de isolamento e incolumidade operacional | Diretório temporário `$env:TEMP\AdaptivePCOptimizer_drivers` limpo | **APROVADO (100%)** |

---

## 3. Análise dos Contratos de Implementação

### 3.1. Validação Criptográfica de Assinatura Digital
A função `AssinaturaConfere` em `src/drivers_engine.ps1` implementa a salvaguarda crítica:
```powershell
function AssinaturaConfere($arquivo, $fabricante) {
  $s = Get-AuthenticodeSignature -LiteralPath $arquivo
  $sujeito = if ($s.SignerCertificate) { $s.SignerCertificate.Subject } else { '(sem assinatura)' }
  if ($s.Status -eq 'Valid' -and $sujeito -match [regex]::Escape($fabricante)) {
    Bom "assinatura digital valida: $fabricante"
    return $true
  }
  Alerta "assinatura NAO confere (status $($s.Status), $sujeito) - arquivo descartado, nada foi executado"
  Remove-Item -LiteralPath $arquivo -Force -ErrorAction SilentlyContinue
  return $false
}
```
Isso assegura que se houver corrupção no download, ataque man-in-the-middle ou arquivo fraudulento, o arquivo é deletado sumariamente sem qualquer possibilidade de execução pelo processo.

### 3.2. Idempotência e Tratamento de Ausência de winget
No módulo `src/driver_installer.js`:
- A função `isWingetAvailable()` checa se o utilitário nativo está presente. Se ausente, não forja "sucesso" nem tenta executar comandos quebrados; emite alerta e disponibiliza os links oficiais da Microsoft para Visual C++ Redistributable e DirectX.
- A função `isPackageInstalled(pkgId)` consulta `winget list --id ${pkgId} --exact`. Se o pacote já existir no sistema, ele é ignorado sem disparar instaladores concorrentes por cima.

---

## 4. Arquivos e Comandos de Validação

- **Script Automatizado:** [`scripts/verificar_selecao_drivers_assinatura.cjs`](file:///C:/Users/Usuario/Documents/adaptive-pc-optimizer/scripts/verificar_selecao_drivers_assinatura.cjs)
- **JSON de Evidência:** [`docs/evidencias/implementacao/resultado_teste_selecao_drivers.json`](file:///C:/Users/Usuario/Documents/adaptive-pc-optimizer/docs/evidencias/implementacao/resultado_teste_selecao_drivers.json)
- **Execução via NPM:**
  ```powershell
  npm run verificar:drivers
  npm run verificar:tudo
  ```
