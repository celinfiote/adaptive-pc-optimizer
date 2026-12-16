# Confronto de Fontes, Escopo e Pendências — Tarefa chp_5ca70edf21c21678d28543e7

**Projeto:** `adaptive-pc-optimizer` (`119c9590-91de-4081-9548-c4a42c20a291`)  
**Etapa:** Requisitos (`8f2c0383-2deb-4b03-a8ac-212fbf4b3eff`)  
**Tarefa:** Manter detecção e rollback como contratos obrigatórios (`chp_5ca70edf21c21678d28543e7`)  
**Equipe de Execução:**  
- **Implementador Designado:** `gemini1`  
- **Apoio de Testes:** `gemini2`  
- **Apoio de Análise:** `gemini3`  
**Execução:** `f24aa2e7-7385-483c-a1f2-451e299f8ae6`  
**Envio:** `0437da50-a4aa-404f-8b39-4caf5f9871b8`  
**Data da Revisão Integrada:** 17 de Novembro de 2026  
**Critério de Aceite Cadastral:** `chp_42195fc16e4c6f686d5d4ee6` — *"Escopo, comportamento esperado e limites confrontados com as fontes listadas no plano; decisões ausentes registradas como pendências."*  

---

## 🎯 1. Objetivo da Tarefa e Síntese de Escopo

O escopo desta tarefa consiste em formalizar, confrontar documentalmente e auditar os requisitos fundamentais de **detecção de hardware real e reversibilidade mandatória (rollback)** do projeto `adaptive-pc-optimizer`.

A diretriz normativa central do projeto estabelece:
> *"Não afirmar otimização por mensagem genérica; antes de mudanças registrar valores originais e conferir mecanismo de restauração."*
> *"Filosofia: nunca mentir sobre o que foi feito. Toda ação do programa reporta o resultado real, verificado no próprio sistema — nunca uma mensagem de sucesso genérica independente do que aconteceu de fato."*

O sistema proíbe expressamente:
1. Mensagens de sucesso cegas ou contadores fixos sem verificação efetiva das escritas no Registro do Windows.
2. Aplicação de qualquer ajuste ou otimização sem a prévia criação de snapshot de segurança / diário de valores originais e verificação de viabilidade de Ponto de Restauração.
3. Importação ou restauração de backups e diários gerados em outras máquinas, para evitar sobrescrita indevida de configurações de rede (`Tcpip\Parameters\Hostname`).
4. Instalação cega de runtimes ou drivers sem conferência prévia da versão instalada e sem validação estrita de assinatura digital do fabricante.

---

## 📚 2. Matriz de Confronto Sistemático com as Fontes Oficiais

Confronto rigoroso entre os requisitos da tarefa e as fontes técnicas do projeto listadas no plano consolidado (`C:/Users/Usuario/Documents/celin-hub/docs/planejamentos-projetos/2026-10-28/adaptive-pc-optimizer.md`):

| Fonte Consultada | Seção / Tópico Relevante | Comportamento Esperado / Diretriz Extraída | Limites e Salvaguardas Confrontados |
| :--- | :--- | :--- | :--- |
| **`README.md`** | Visão Geral & Filosofia de Honestidade | Otimizador de desempenho e baixa latência sem instalação. Filosofia: nunca mentir sobre o que foi feito; status lê valores ao vivo no Registro; contagem real de escritas bem-sucedidas e falhas. | O programa não inventa status nem exibe sucesso fictício; se uma ferramenta (`winget`) não estiver disponível, avisa explicitamente com passos de mitigação. |
| **`README.md`** | [4] Desfazer Otimização & Redes de Segurança | Duas camadas obrigatórias pré-mudança: (1) Ponto de Restauração do Windows ("Adaptive PC Optimizer"); (2) Diário por valor (`journal_*.txt`) amarrado ao nome da máquina. | Se o Windows não permitir Ponto de Restauração (política de grupo ou falta de espaço), o programa pergunta antes de prosseguir; diários de outros PCs são recusados. |
| **`README.md`** | [2] e [5] Drivers & Runtimes | Motor `src/drivers_engine.ps1`: consulta drivers oficiais (NVIDIA Game Ready WHQL, AMD Chipset, Windows Update). Modo [5] (`-SomenteVerificar` / `--check-drivers`) é estritamente somente leitura. | Assinatura digital válida do fabricante (`AssinaturaConfere`) é obrigatória antes de executar instaladores; arquivos com assinatura inválida são deletados imediatamente. Runtimes checados com `winget list --exact`. |
| **`package.json`** | Metadados e Scripts | Definição de binário `adaptive-tweak`, scripts `optimize`, `restore`, `status` e licença MIT. | O ambiente Node.js destina-se a desenvolvimento e testes locais; scripts de automação devem declarar comandos de verificação reais. |
| **`index.js`** | Fluxo de Execução Principal | `printBanner`, `detectHardware`, chamada obrigatória a `createRegistryBackup()` antes de qualquer ajuste, coleta de logs reais por subsistema (`allLogs`). | A otimização em JavaScript chama `createRegistryBackup()` como passo 1 inegociável; restauração via `restoreLatestBackup()`. |
| **`src/backup_manager.js`** | Mecanismo de Backup e Restauração | `createRegistryBackup()` exporta chaves críticas e grava `latest_backup.json` com `machine: os.hostname()`. `restoreLatestBackup()` valida se o backup pertence à máquina atual antes de reimportar. | Recusa formal de backups de outras máquinas para proteger integridade de hostname e rede; relato honesto de restauração parcial caso valores novos não sejam deletados pelo `.reg`. |
| **`src/hardware_detector.js`** | Detecção de Hardware Real | Consulta de hardware via PowerShell / WMI (`Win32_Processor`, `Win32_VideoController`, RAM, Storage, OS build). | Valores de fallback são tipados e categorizados, sem simular sucesso de consultas que falharam. |
| **`src/drivers_engine.ps1`** | Motor de Drivers e Assinaturas | Parâmetro `[switch]$SomenteVerificar`, rotina `AssinaturaConfere` com `Get-AuthenticodeSignature`, validação contra sujeito esperado (`NVIDIA Corporation`, `Advanced Micro Devices`). | Nenhum instalador é executado quando `$SomenteVerificar` está ativo ou quando a assinatura digital não confere. |
| **`optimize.bat`** e **`restore.bat`** | Lançadores de Conveniência | Encaminham comandos diretamente para `AdaptivePCOptimizer.exe --apply` e `--restore`. | Preservam independência de ambiente (funcionam mesmo sem Node.js instalado). |
| **`src/Program.cs`** | Motor Standalone C# | Implementação em C# com diário por valor (`BeginJournal`, `SaveJournal`, `SetReg`), gravação de valores antigos (`QueryRegValue`), Ponto de Restauração nativo (`CreateRestorePoint`) e contadores reais (`okWrites`, `failedWrites`). | Implementação de referência para paridade de contratos de reversibilidade completa. |

---

## 🔍 3. Comportamento Esperado vs. Limites de Escopo

### 3.1. Detecção Real de Hardware e Leitura ao Vivo
- **Comportamento Esperado:**
  1. O sistema deve coletar a configuração do processador (cores, threads, fabricante), placa de vídeo (fabricante, suporte a HAGS), quantidade de RAM física e tipo de armazenamento (NVMe, SSD, HDD).
  2. Ajustes são condicionados aos limites do hardware detectado (ex.: retenção de drivers do kernel na RAM física restrita a máquinas com 16GB+ de RAM).
  3. A opção `--status` deve ler o valor efetivamente presente no Registro para cada ajuste, em vez de retornar um estado pré-fixado como "aplicado".
- **Limites de Escopo:**
  - Em ambientes sem privilégios de Administrador ou em contêineres/WSL onde APIs WMI do Windows não respondem diretamente, a detecção deve reportar fallbacks explícitos com identificador de incerteza, sem travar o processo.

### 3.2. Contrato Obrigatório de Rollback e Preservação de Valores Originais
- **Comportamento Esperado:**
  1. Nenhuma alteração no Registro ou na configuração do sistema pode ocorrer antes da conclusão bem-sucedida do snapshot de segurança (`createRegistryBackup` / `BeginJournal`).
  2. Para cada chave alterada, o valor pré-existente (ou a indicação explícita de inexistência) deve ser armazenado no diário.
  3. Toda escrita deve retornar status real: sucessos incrementam o contador de confirmação; falhas de permissão ou chave inexistente são agregadas na lista de falhas para exibição clara ao usuário.
- **Limites de Escopo:**
  - O rollback reverte estritamente os valores tocados pela otimização; ele não reverte modificações realizadas por softwares externos de terceiros.

### 3.3. Amarração de Identidade de Máquina (Prevenção de Machine Leak)
- **Comportamento Esperado:**
  1. O arquivo de metadados do backup (`latest_backup.json`) e o diário (`journal_*.txt`) registram obrigatoriamente o nome da máquina (`machine`).
  2. A rotina de restauração compara o nome gravado com o nome do computador atual (`os.hostname()` / `Environment.MachineName`).
  3. Caso o backup tenha sido copiado de outro PC ou falte a identificação de máquina, a restauração é terminantemente rejeitada, informando a causa exata para evitar contaminação do nome de rede e parâmetros de IP do host.
- **Limites de Escopo:**
  - Caso o usuário tenha renomeado o próprio PC após criar o backup, a recusa de segurança deve orientar o uso da Restauração do Sistema do Windows como alternativa.

### 3.4. Modo Consulta e Verificação de Assinaturas de Drivers
- **Comportamento Esperado:**
  1. O comando `--check-drivers` / `-SomenteVerificar` opera em modo passivo: compara versão instalada contra catálogo oficial sem efetuar download ou execução de binários.
  2. Quando em modo de instalação, todo binário baixado deve ser inspecionado com `Get-AuthenticodeSignature`. Se o status não for `Valid` ou o certificado não pertencer ao fabricante esperado, o arquivo é imediatamente removido do disco sem execução.
  3. Runtimes só são instalados após confirmação de ausência via `winget list --exact`.
- **Limites de Escopo:**
  - Não efetuar downloads de drivers durante tarefas de auditoria de requisitos ou testes automatizados locais.

---

## ⚠️ 4. Decisões Ausentes Registradas como Pendências

Em estrita conformidade com o critério de conclusão `chp_42195fc16e4c6f686d5d4ee6`, foram identificadas e registradas as seguintes pendências de governança e arquitetura:

1. **Pendência P1 (Nenhuma Otimização Executada durante Cadastro/Auditoria):**
   - *Situação Atual:* O plano consolidado registra que nenhuma alteração real de Registro, ajuste de latência ou instalação de driver deve ser executada nas tarefas de auditoria documental.
   - *Registro:* As suítes de teste de requisitos operam em ambiente controlado (usando mocks/fixtures isolados e verificação estática de código), sem modificar chaves do sistema host nem baixar drivers.
2. **Pendência P2 (Paridade entre o Motor Standalone C# e o Motor de Desenvolvimento JS):**
   - *Situação Atual:* O README documenta que o executável oficial C# (`AdaptivePCOptimizer.exe`) implementa o Ponto de Restauração e diário por valor completo, enquanto o motor JS (`src/backup_manager.js`) opera com exportação `.reg` de chaves inteiras (restauração parcial que não deleta valores novos).
   - *Registro:* A discrepância é pública e assumida no repositório; para a etapa de implementação e entrega, formaliza-se a pendência de manter a advertência clara ou convergir o motor JS para a mesma paridade de diário granular por valor do motor C#.
3. **Pendência P3 (Tolerância à Ausência de Ferramentas Nativas do Windows):**
   - *Situação Atual:* Operações de verificação e instalação dependem de executáveis do sistema operacional (`winget`, `reg`, `netsh`, `pnputil`).
   - *Registro:* Manter como contrato obrigatório que a ausência de qualquer dessas ferramentas resulte em aviso claro e transparente com ação recomendada (ex.: instalar App Installer pela Microsoft Store), proibindo mensagens genéricas de sucesso.

---

## ✅ 5. Conclusão do Confronto e Integração da Equipe

O confronto documental confirma total coerência entre o código existente (`index.js`, `src/backup_manager.js`, `src/Program.cs`, `src/drivers_engine.ps1`), a documentação do projeto (`README.md`, `package.json`, `.bat`) e o critério `chp_42195fc16e4c6f686d5d4ee6`. 

Os contratos de reversibilidade, honestidade na exibição de status e integridade de máquina estão formalizados e prontos para a especificação normativa e verificação automatizada por testes.

### Integração dos Relatórios de Apoio Paralelo (Envio 0437da50-a4aa-404f-8b39-4caf5f9871b8):
1. **Relatório de Apoio de Testes (`gemini2`):**
   - Arquivo: `C:\Users\Usuario\Documents\cerebro-ia\orquestra_projetos\equipes\f24aa2e7-7385-483c-a1f2-451e299f8ae6\0437da50-a4aa-404f-8b39-4caf5f9871b8\gemini2\relatorio.md`
   - Resultados: 8/8 cenários aprovados (100%), incluindo prova experimental reproduzível de rollback isolado em `resultado_suporte_testes.json`.
2. **Relatório de Apoio de Análise (`gemini3`):**
   - Arquivo: `C:\Users\Usuario\Documents\cerebro-ia\orquestra_projetos\equipes\f24aa2e7-7385-483c-a1f2-451e299f8ae6\0437da50-a4aa-404f-8b39-4caf5f9871b8\gemini3\relatorio.md`
   - Resultados: Análise detalhada de conformidade de contratos, rastreamento de riscos operacionais (P1, P2, P3) e recomendação de aprovação da etapa de Requisitos.

