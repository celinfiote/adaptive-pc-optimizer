# Especificação Técnica: Contratos Obrigatórios de Detecção de Hardware e Rollback

**Projeto:** `adaptive-pc-optimizer` (`119c9590-91de-4081-9548-c4a42c20a291`)  
**Etapa:** Requisitos (`8f2c0383-2deb-4b03-a8ac-212fbf4b3eff`)  
**Tarefa:** Manter detecção e rollback como contratos obrigatórios (`chp_5ca70edf21c21678d28543e7`)  
**Identificador Normativo:** `SPEC-ADAPTIVE-REQ-001`  
**Equipe:** `gemini1` (implementação), `gemini2` (apoio testes), `gemini3` (apoio análise)  
**Execução:** `f24aa2e7-7385-483c-a1f2-451e299f8ae6` | **Envio:** `0437da50-a4aa-404f-8b39-4caf5f9871b8`  
**Data:** 17 de Novembro de 2026  

---

## 1. Escopo e Propósito

Esta especificação formaliza as regras arquiteturais e contratuais inegociáveis para o desenvolvimento e operação do **Adaptive PC Optimizer**, garantindo que qualquer otimização aplicada ao sistema operacional Windows seja precedida por detecção de hardware fidedigna e salvaguardada por mecanismos auditáveis e comprováveis de reversão total (*rollback*).

O princípio basilar do projeto dita:
> *"Toda ação do programa reporta o resultado real, verificado no próprio sistema — nunca uma mensagem de sucesso genérica independente do que aconteceu de fato."*

---

## 2. Contratos Normativos Obrigatórios

### Contrato 1: Detecção Prévia e Condicionamento ao Hardware Real
1.1. Nenhuma decisão de otimização pode ser tomada com base em pressupostos genéricos. O programa deve interrogar o sistema operacional e coletar os parâmetros reais do ambiente:
- **Processador (CPU):** Fabricante (Intel/AMD), modelo, contagem de núcleos físicos e threads lógicas.
- **Placa de Vídeo (GPU):** Fabricante primário (NVIDIA, AMD, Intel), modelo e suporte à aceleração de agendamento por hardware (*HAGS - Hardware Accelerated GPU Scheduling*).
- **Memória RAM:** Capacidade total instalada e memória livre em gigabytes. Ajustes intensivos de kernel em memória física (ex.: `DisablePagingExecutive`) só podem ser aplicados caso a máquina possua 16GB ou mais de RAM.
- **Armazenamento:** Identificação do tipo de mídia primária (NVMe, SATA SSD ou HDD).
- **Sistema Operacional:** Versão do Windows e número de compilação (*build*).
1.2. A opção de verificação de status (`--status`) deve ler o valor presente nas chaves do Registro no momento da execução, sendo expressamente vedado retornar uma lista estática de valores assumidos como "ativados".

### Contrato 2: Rollback Mandatório e Segurança em Duas Camadas
2.1. Antes de realizar qualquer modificação no Registro do Windows, nas políticas de rede ou no agendamento de processos, o sistema deve executar a rotina de segurança obrigatória.  
2.2. A segurança opera em duas camadas complementares:
- **Camada 1 — Ponto de Restauração do Windows:** Criação de um ponto oficial nomeado `"Adaptive PC Optimizer"`, cobrindo alterações globais do sistema e parâmetros de rede (`netsh`). Se a criação for impedida pelo sistema (ex.: proteção desativada ou falta de espaço), o usuário deve ser notificado e questionado explicitamente se deseja prosseguir, sendo vedada a continuidade silenciosa.
- **Camada 2 — Diário por Valor (Journal):** Gravação em arquivo de texto estruturado (`backups/journal_*.txt`) do estado pré-existente de **cada valor individual** a ser modificado, registrando a chave, nome do valor, tipo de dado, conteúdo anterior e a indicação explícita caso o valor não existisse anteriormente.
2.3. O diário deve ser atualizado em disco a cada entrada nova. Se o processo for interrompido abruptamente, os dados já modificados permanecem documentados para reversão posterior.

### Contrato 3: Isolamento e Amarração de Identidade de Máquina (Anti-Machine Leak)
3.1. Toda rotina de criação de backup de Registro ou diário de valores deve gravar no cabeçalho do arquivo e no metadado `latest_backup.json` o nome do computador de origem (`machine: os.hostname()` / `Environment.MachineName`).  
3.2. A rotina de restauração (`restoreLatestBackup` / opção [4]) deve obrigatoriamente verificar se o campo `machine` do backup coincide com o nome da máquina atual.  
3.3. Caso o backup provenha de outro computador ou a identificação de máquina esteja ausente/inválida, a restauração deve ser **imediatamente recusada**, sem aplicar qualquer alteração. Esta regra protege o sistema contra contaminações de rede e sobrescrita indevida do hostname da máquina.

### Contrato 4: Honestidade no Relato de Resultados e Restauração
4.1. Toda operação de escrita no Registro deve contabilizar o status individual retornado pelo comando (`RunReg` / `execSync`). O relatório final deve exibir a contagem exata de escritas bem-sucedidas e a listagem precisa das chaves que falharam.  
4.2. Durante o processo de reversão, o sistema deve informar claramente se a restauração foi completa ou parcial. No motor JavaScript (que utiliza arquivos `.reg`), o sistema deve explicitar que se trata de uma restauração parcial (pois a importação de `.reg` sobrescreve valores existentes, mas não remove valores recém-criados), orientando o uso do motor nativo `.exe` para reversão total com limpeza de valores adicionados.

### Contrato 5: Modo Consulta e Segurança na Gestão de Drivers
5.1. O modo de verificação de drivers (`--check-drivers` ou parâmetro `[switch]$SomenteVerificar` em `src/drivers_engine.ps1`) deve operar em modo estritamente passivo (somente leitura), exibindo o comparativo entre versão instalada e versão recomendada no catálogo oficial, sem iniciar downloads ou instalações.  
5.2. Em modo de instalação, nenhum executável ou instalador de driver pode ser acionado sem a verificação prévia de sua assinatura digital via `Get-AuthenticodeSignature`. O certificado deve ter status `Valid` e o sujeito do assinante deve conferir com o fabricante oficial esperado (`NVIDIA Corporation` ou `Advanced Micro Devices`). Arquivos com assinatura divergente ou inválida devem ser imediatamente excluídos do disco.  
5.3. Runtimes de sistema (Visual C++, DirectX, .NET) devem ser verificados individualmente através de consulta exata (`winget list --exact`) antes de qualquer tentativa de instalação, evitando reinstalações redundantes e conflitos de biblioteca.

---

## 3. Matriz de Tratamento das Pendências

| Pendência | Descrição e Diagnóstico | Ação Mitigatória Formalizada |
| :--- | :--- | :--- |
| **P1** | Nenhuma alteração do Windows ou instalação de driver executada durante o cadastro. | A suíte de testes de requisitos valida os contratos via inspeção estática, análise de código e simulação de dados em memória, sem aplicar modificações reais no Registro da máquina do usuário. |
| **P2** | Paridade entre motor nativo C# e motor de desenvolvimento JS. | O executável C# (`AdaptivePCOptimizer.exe`) é formalizado como motor de referência com Ponto de Restauração nativo e diário por valor; a versão JS é mantida como ambiente de desenvolvimento com advertência transparente sobre restauração parcial. |
| **P3** | Dependência de ferramentas de sistema (`winget`, `reg`, `netsh`). | Ausência de executáveis nativos do Windows gera diagnóstico transparente e explicativo, proibindo mensagens fictícias de sucesso. |

---

## 4. Aprovação e Critério de Aceite

Esta especificação atende categoricamente ao critério `chp_42195fc16e4c6f686d5d4ee6`, consolidando os limites, comportamentos esperados e salvaguardas da etapa de Requisitos do `adaptive-pc-optimizer`.
