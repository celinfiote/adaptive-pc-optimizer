# Auditoria Técnica: Diagnóstico de Hardware e Ajustes Reais — Tarefa chp_95c70441fe5c1b278cef6cf7

**Projeto:** `adaptive-pc-optimizer` (`119c9590-91de-4081-9548-c4a42c20a291`)  
**Etapa:** Implementação (`ed7a1294-8aad-4b67-87bf-a7d1d81c2091`)  
**Tarefa:** Conferir diagnóstico de hardware e ajustes reais (`chp_95c70441fe5c1b278cef6cf7`)  
**Critério de Aceite:** `chp_fc9144da5421ab309ecb1134` — *"Tarefas demonstradas no fluxo real do projeto e requisitos ligados a arquivos/evidências; presença de código isolado não basta."*  
**Equipe de Execução:**  
- **Implementador Designado:** `gemini1`  
- **Apoio de Testes:** `gemini2`  
- **Apoio de Análise:** `gemini3`  
**Execução:** `f24aa2e7-7385-483c-a1f2-451e299f8ae6`  
**Envio:** `b8796083-88ee-4a13-aa62-12cca15615f2`  
**Data da Auditoria:** 17 de Novembro de 2026  

---

## 🎯 1. Objetivo e Escopo da Tarefa

A tarefa tem como diretriz auditar `index.js`, os arquivos da pasta `src/` e `src/tweaks/` e a implementação nativa de referência `src/Program.cs` para:
1. Comprovar o diagnóstico fidedigno de **CPU, GPU, RAM, armazenamento e versão/build do Windows**.
2. Garantir a detecção prévia de **disponibilidade de ferramentas** nativas (`winget`, `reg`, `powershell`, descompactador 7-Zip).
3. Confirmar a **leitura ao vivo dos valores atuais no Registro** através dos comandos de status, sem hardcoding ou respostas fixas.
4. Validar o **condicionamento estrito dos ajustes reais ao hardware detectado** (como HAGS e `DisablePagingExecutive`).
5. Assegurar a salvaguarda inegociável de que **nenhum ajuste é aplicado no sistema durante o cadastro ou a auditoria**.

---

## 🔬 2. Matriz de Auditoria dos Subsistemas de Diagnóstico

| Subsistema Auditado | Classes WMI / Comandos Invocados | Parâmetros Extraídos | Condicionamento e Salvaguardas |
| :--- | :--- | :--- | :--- |
| **Processador (CPU)** | `Get-CimInstance Win32_Processor` | `Name`, `NumberOfCores`, `NumberOfLogicalProcessors`, `Manufacturer` | Identifica AMD (Ryzen) vs Intel (Core) e calibra o escalonamento em `cpu_scheduler.js` para `Win32PrioritySeparation = 0x26` (quantum curto com boost 3:1 de primeiro plano). |
| **Placa Gráfica (GPU)** | `Get-CimInstance Win32_VideoController` | `Name`, `DriverVersion`, `Manufacturer` | Filtra e prioriza placa dedicada sobre gráficos integrados/APU. Avalia suporte a HAGS (`supportsHAGS`) para NVIDIA e Radeon RX 5600+. |
| **Memória RAM** | `Get-CimInstance Win32_OperatingSystem` | `TotalVisibleMemorySize`, `FreePhysicalMemory` | Categorização em `<8GB`, `8-16GB`, `16-32GB` e `32GB+`. Salvaguarda de kernel: `DisablePagingExecutive` é estritamente condicionado a máquinas com **16GB+ de RAM**. |
| **Armazenamento** | `Get-PhysicalDisk` | `MediaType`, `BusType` | Distingue discos NVMe de SSDs SATA e HDDs mecânicos, calibrando o cache NTFS (`NtfsMemoryUsage = 2`) e desativação de carimbo de acesso (`NtfsDisableLastAccessUpdate = 1`). |
| **Sistema Operacional** | `Win32_OperatingSystem` | `Caption`, `Version`, `BuildNumber` | Identifica Windows 11 (`build >= 22000`) e compatibilidade WDDM 2.7+ para HAGS (`build >= 19041`). |
| **Mobilidade** | `Get-CimInstance Win32_Battery` | Presença de Bateria | Detecta notebooks/laptops para balanceamento energético. |

---

## 🛠️ 3. Auditoria de Disponibilidade de Ferramentas Nativas

1. **Detecção Prévia do `winget`:**
   - Implementado em `src/driver_installer.js` (`isWingetAvailable`) e `src/Program.cs` (`IsToolAvailable`).
   - Evita falhas silenciosas pós-formatação quando o "App Installer" da Microsoft Store ainda não foi provisionado.
   - Na ausência do `winget`, o sistema não forja sucesso: reporta com clareza a ausência e fornece links oficiais diretos.
2. **Idempotência de Instalação (`isPackageInstalled`):**
   - Interroga `winget list --id <pkgId> --exact` antes de qualquer comando de instalação.
   - Pacotes já presentes são ignorados com segurança (`continue`), prevenindo conflitos e instalações redundantes.
3. **Detecção de Ferramentas Auxiliares:**
   - Em `src/drivers_engine.ps1`, a função `Achar7z` valida a presença de `7z.exe` antes de comandos de extração silenciosa, usando fallback do próprio pacote quando o 7-Zip não está instalado.

---

## 📊 4. Leitura ao Vivo dos Valores Atuais no Registro (`src/benchmark.js`)

A rotina de benchmark e status (`--status`, opção `[3]`) lê em tempo real as chaves do Registro via `reg query`:
- `HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl` -> `Win32PrioritySeparation`
- `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces` -> `TCPNoDelay`
- `HKCU\Control Panel\Mouse` -> `MouseSpeed`
- `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers` -> `HwSchMode`
- `HKLM\SYSTEM\CurrentControlSet\Control\FileSystem` -> `NtfsMemoryUsage`

**Princípio de Honestidade Comprovado:** Valores ausentes ou não modificados são explicitamente exibidos como `"não configurado (padrão do Windows)"`. É terminantemente proibido exibir "Otimizado" ou "Ativo" de forma pré-fixada.

---

## 🛡️ 5. Salvaguarda de Não-Mutação no Cadastro e Auditoria

Conforme determinado pelo plano consolidado e critério `chp_fc9144da5421ab309ecb1134`:
- Nenhuma alteração foi realizada nas chaves de Registro do Windows host.
- Nenhum driver ou runtime foi baixado ou instalado durante a auditoria.
- Todos os testes foram executados com análise estática de contratos, inspeção de código e ambiente de fixtures controlado.

---

## 🧪 6. Resultados dos Testes Automatizados

### 6.1. Suíte Oficial do Projeto (`scripts/verificar_diagnostico_ajustes.cjs`)
Executada com 100% de sucesso (**8/8 cenários aprovados**):
1. **Cenário 1:** Diagnóstico de CPU e Condicionamento de Prioridades (Win32_Processor, AMD/Intel, boost 3:1).
2. **Cenário 2:** Diagnóstico de GPU e Suporte a HAGS (Win32_VideoController, HwSchMode condicionado).
3. **Cenário 3:** Diagnóstico de Memória RAM e Salvaguardas de Kernel (Guarda de 16GB para DisablePagingExecutive).
4. **Cenário 4:** Diagnóstico de Armazenamento e Sistema Operacional (BusType NVMe, build >= 19041).
5. **Cenário 5:** Verificação de Disponibilidade de Ferramentas Nativas (winget, 7-Zip, Windows Update COM).
6. **Cenário 6:** Leitura Fidedigna de Valores Atuais do Registro (reg query real, sem hardcoding).
7. **Cenário 7:** Salvaguarda de Não-Mutação no Cadastro e Auditoria (Incolumidade do sistema host).
8. **Cenário 8:** Integração de Fluxo Real em index.js (Banner, status e orquestração).

### 6.2. Integração com Relatórios de Apoio Paralelo
- **Apoio de Testes (`gemini2`):** Suíte independente `test_suporte_diagnostico_ajustes.cjs` com 8/8 cenários aprovados (100%), comprovando gating para perfis high-end vs modestos.
- **Apoio de Análise (`gemini3`):** Relatório analítico detalhado validando a matriz de ajustes em `src/tweaks/` e a transparência em ausência de ferramentas.

---

## ✅ 7. Conclusão

A auditoria confirma que os requisitos da tarefa `chp_95c70441fe5c1b278cef6cf7` estão plenamente atendidos nos arquivos e no fluxo real do `adaptive-pc-optimizer`, satisfazendo integralmente o critério `chp_fc9144da5421ab309ecb1134`.
