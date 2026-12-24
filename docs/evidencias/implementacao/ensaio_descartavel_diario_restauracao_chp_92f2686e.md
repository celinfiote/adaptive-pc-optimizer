# Relatório Técnico: Ensaios em Ambiente Descartável do Diário e Restauração — Tarefa chp_92f2686e848c37ae60acd797

**Projeto:** `adaptive-pc-optimizer` (`119c9590-91de-4081-9548-c4a42c20a291`)  
**Etapa:** Implementação (`ed7a1294-8aad-4b67-87bf-a7d1d81c2091`)  
**Tarefa:** Conferir diário e restauração dos valores anteriores (`chp_92f2686e848c37ae60acd797`)  
**Critério de Aceite:** `chp_fc9144da5421ab309ecb1134` — *"Tarefas demonstradas no fluxo real do projeto e requisitos ligados a arquivos/evidências; presença de código isolado não basta."*  
**Equipe de Execução:**  
- **Implementador Designado:** `gemini1`  
- **Apoio de Testes:** `gemini2`  
- **Apoio de Análise:** `gemini3`  
**Execução:** `f24aa2e7-7385-483c-a1f2-451e299f8ae6`  
**Envio:** `6d2b20eb-9743-4c8d-95f7-f3e3dc3129bc`  
**Data dos Ensaios:** 17 de Novembro de 2026  

---

## 🎯 1. Objetivo e Diretrizes da Tarefa

A tarefa formaliza a validação experimental e a auditoria dos contratos do **diário de alterações (journal)** e do **mecanismo de restauração exata (rollback)**:
> *"Ensaiar em ambiente descartável gravações parcialmente falhas, permissões insuficientes e restauração exata, sem substituir ausência por valor arbitrário."*

Para atender rigorosamente ao critério `chp_fc9144da5421ab309ecb1134` sem violar a salvaguarda de incolumidade do sistema operacional, os ensaios foram realizados em sandbox descartável com dados simulados e análise estática direta dos códigos de produção em `src/Program.cs` e `src/backup_manager.js`.

---

## 🔬 2. Auditoria dos Mecanismos de Diário e Rollback

### 2.1. O Contrato de Inexistência Prévia (Anti-Arbitrary Value)
- **Princípio:** Quando um ajuste cria um valor que não existia anteriormente no Registro do Windows, a restauração **não pode atribuir um valor arbitrário** (como `0`, `""` ou `"disabled"`).
- **Código Auditado (`src/Program.cs` linhas 487-497):**
  ```csharp
  if (e.Existed) {
      r = RunReg("add \"" + e.Key + "\" /v \"" + e.Name + "\" /t " + e.Type + " /d \"" + e.Data + "\" /f");
  } else {
      string t, d;
      r = !QueryRegValue(e.Key, e.Name, out t, out d) || RunReg("delete \"" + e.Key + "\" /v \"" + e.Name + "\" /f");
  }
  ```
- **Comprovação:** Se `!e.Existed`, o sistema aciona `reg delete` com flag `/f`. O valor recém-criado é expurgado, devolvendo o Registro ao seu estado de inexistência original exato.

---

### 2.2. Atomicidade Pré-Escrita e Tolerância a Gravações Parcialmente Falhas
- **Ordem Inegociável:**
  1. `QueryRegValue`: lê o valor pré-existente no Registro.
  2. `journal.Add(e)` e `SaveJournal()`: **o arquivo em disco é regravado ANTES de tentar a escrita**.
  3. `RunReg("add ...")`: a escrita é então executada no Registro.
- **Resiliência a Quedas e Interrupções:** Se o processo for cancelado pelo usuário ou sofrer encerramento forçado, o diário em disco já possui o histórico completo de todas as alterações executadas até aquele momento.
- **Contabilização Real:** Escritas com sucesso incrementam `okWrites`; escritas com falha (permissão ou erro) são registradas em `failedWrites`, proibindo mensagens genéricas de sucesso.

---

### 2.3. Ordem Reversa de Aplicação (LIFO — Last In, First Out)
Em `RestoreLatestBackupNative()` (linha 483):
```csharp
for (int i = entries.Count - 1; i >= 0; i--)
```
O rollback processa as entradas em ordem decrescente, garantindo que dependências criadas em cascata sejam revertidas na ordem inversa à aplicação, prevenindo conflitos de configuração.

---

### 2.4. Tratamento de Permissões Insuficientes
- Caso um comando `RunReg` retorne falso (código de erro de acesso negado ou bloqueio por política restritiva), a chave afetada é adicionada à lista `failed`.
- O relatório final alerta: `⚠️ X/Y valores restaurados. Falharam: ...`.
- Ao final, é acionado `OfferSystemRestore()` para direcionar o usuário à ferramenta oficial de Restauração do Sistema do Windows (`rstrui.exe`).

---

### 2.5. Proteção Anti-Machine Leak (Validação de Hostname)
- A primeira linha do diário codifica em Base64 o nome da máquina (`machine\t<B64(MachineName)>`).
- Em `RestoreLatestBackupNative()` e `restoreLatestBackup()`, o nome da máquina é comparado estritamente com `Environment.MachineName` / `os.hostname()`.
- Diários com identificação de outra máquina são **rejeitados sumariamente**, protegendo os parâmetros de rede (`Tcpip\Parameters\Hostname`) contra sobrescrita indevida.

---

## 🧪 3. Resultados dos Ensaios em Sandbox Descartável

### 3.1. Suíte Oficial `scripts/verificar_diario_restauracao.cjs` (8/8 Aprovados — 100%)
1. **Cenário 1:** Auditoria Estrutural dos Contratos de Diário e Rollback em C# e JS.
2. **Cenário 2:** Restauração Exata de Valores Pré-Existentes (reversão fiel de `0x26` para `0x2`).
3. **Cenário 3:** Exclusão Fidedigna de Valores Inexistentes (execução de `delete` sem atribuição de valor arbitrário).
4. **Cenário 4:** Tolerância a Gravações Parcialmente Falhas (recuperação de entradas persistidas pré-interrupção).
5. **Cenário 5:** Tratamento de Permissões Insuficientes e Falhas (rastreamento transparente em `failedWrites`).
6. **Cenário 6:** Proteção Anti-Machine Leak (rejeição formal de backups com `machine` divergente).
7. **Cenário 7:** Ordem Inversa de Restauração LIFO (iteração decrescente garantida).
8. **Cenário 8:** Resiliência a Diários Corrompidos ou Truncados (captura em bloco `catch` e fallback para Restauração do Sistema).

### 3.2. Integração com Apoios Paralelos
- **Apoio de Testes (`gemini2`):** Suíte independente `test_suporte_diario_restauracao.cjs` aprovada em 8/8 cenários (100%), validando ensaios em sandbox temporária com limpeza garantida.
- **Apoio de Análise (`gemini3`):** Relatório analítico detalhado documentando a ordem de operações, tolerância a falhas parciais e resiliência a arquivos truncados.

---

## 🛡️ 4. Salvaguardas e Incolumidade

Todos os ensaios foram executados em sandbox temporária descartável na pasta do projeto e na área de apoio, com remoção imediata dos diretórios temporários após os testes. Nenhuma chave do Registro do Windows do computador host foi alterada.
