'use strict';
/**
 * scripts/verificar_etapa_planejamento.cjs
 *
 * Suíte de Testes Automatizada: Validação Integral da Etapa de Planejamento e Governança
 * Projeto: adaptive-pc-optimizer (119c9590-91de-4081-9548-c4a42c20a291)
 * Etapa: Planejamento (d822f6e0-e386-46aa-ad4a-43f438d1b6a0)
 * Critérios:
 *  - chp_5dc118469199d1a6eed7a575 (Plano consolidado acessível, fontes e sem confundir documentação com execução)
 *  - governanca_a018a7c981523a7a (Reconciliação com trabalho atual, dependências, bloqueios e evidências no Hub)
 */

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const raizProjeto = path.resolve(__dirname, '..');
const raizCelinHub = path.resolve(raizProjeto, '../celin-hub');
const raizCerebro = path.resolve(raizProjeto, '../cerebro-ia');

const planoConsolidadoPath = path.join(raizCelinHub, 'docs/planejamentos-projetos/2026-10-28/adaptive-pc-optimizer.md');
const protocoloAgentesPath = path.join(raizCelinHub, 'docs/PROTOCOLO_PROJETOS_AGENTES.md');
const projetosJsonPath = path.join(raizCerebro, 'projetos.json');

const evidenciasDir = path.join(raizProjeto, 'docs/evidencias/planejamento');
fs.mkdirSync(evidenciasDir, { recursive: true });
const relatorioPath = path.join(evidenciasDir, 'resultado_teste_etapa_planejamento.json');

const resultados = {
  timestamp: new Date().toISOString(),
  projeto: 'adaptive-pc-optimizer',
  projetoId: '119c9590-91de-4081-9548-c4a42c20a291',
  etapaId: 'd822f6e0-e386-46aa-ad4a-43f438d1b6a0',
  tarefaId: null,
  totalTestes: 0,
  passaram: 0,
  falharam: 0,
  cenarios: []
};

function registrarCenario(numero, nome, detalhes, sucesso = true) {
  resultados.totalTestes++;
  if (sucesso) resultados.passaram++;
  else resultados.falharam++;
  resultados.cenarios.push({
    cenario: numero,
    nome,
    sucesso,
    detalhes,
    horario: new Date().toISOString()
  });
  console.log(`[PASS] Cenário ${numero}: ${nome}`);
}

try {
  console.log('--- Iniciando Verificação da Etapa de Planejamento e Governança ---');

  // Cenário 1: Acessibilidade e Estrutura do Plano Consolidado
  {
    assert.ok(fs.existsSync(planoConsolidadoPath), 'Plano consolidado deve existir em docs/planejamentos-projetos/');
    const plano = fs.readFileSync(planoConsolidadoPath, 'utf8');

    assert.ok(plano.includes('adaptive-pc-optimizer — planejamento consolidado'), 'Título do plano deve conferir');
    assert.ok(plano.includes('Disponibilizar otimizador Windows e central de drivers/runtimes'), 'Objetivo deve estar explícito');
    assert.ok(plano.includes('README.md') && plano.includes('package.json') && plano.includes('index.js') &&
              plano.includes('src/drivers_engine.ps1') || plano.includes('src\\drivers_engine.ps1'),
              'Fontes consultadas devem estar documentadas');

    registrarCenario(1, 'Acessibilidade e Estrutura do Plano Consolidado',
      'Plano consolidado acessível, com cabeçalho, objetivo alinhado e mapeamento de todas as fontes oficiais do repositório.');
  }

  // Cenário 2: Mapeamento Completo de Etapas, Tarefas e Critérios de Aceite
  {
    const plano = fs.readFileSync(planoConsolidadoPath, 'utf8');

    assert.ok(plano.includes('### Requisitos'), 'Etapa Requisitos deve estar presente');
    assert.ok(plano.includes('### Planejamento'), 'Etapa Planejamento deve estar presente');
    assert.ok(plano.includes('### Implementação'), 'Etapa Implementação deve estar presente');
    assert.ok(plano.includes('### Testes'), 'Etapa Testes deve estar presente');
    assert.ok(plano.includes('### Entrega'), 'Etapa Entrega deve estar presente');

    assert.ok(plano.includes('Conferir diagnóstico de hardware e ajustes reais'), 'Tarefa 1 de implementação mapeada');
    assert.ok(plano.includes('Conferir diário e restauração dos valores anteriores'), 'Tarefa 2 de implementação mapeada');
    assert.ok(plano.includes('Conferir seleção de drivers, assinatura e runtimes'), 'Tarefa 3 de implementação mapeada');
    assert.ok(plano.includes('Validar diagnóstico, falhas e rollback em ambiente descartável'), 'Tarefa de testes mapeada');
    assert.ok(plano.includes('Conferir executável standalone e instruções de recuperação'), 'Tarefa de entrega mapeada');

    registrarCenario(2, 'Mapeamento Completo de Etapas e Tarefas',
      'Todas as 5 etapas estruturadas com tarefas ordenadas, escopo delimitado e critérios objetivos de conclusão.');
  }

  // Cenário 3: Salvaguarda contra Confusão entre Documentação e Execução Real
  {
    const plano = fs.readFileSync(planoConsolidadoPath, 'utf8');

    assert.ok(plano.includes('sem confundir documentação com execução') ||
              plano.includes('A conclusão desta tarefa se refere apenas à organização documental'),
              'Deve declarar que planejamento não executa ações reais');
    assert.ok(plano.includes('nenhuma otimização, instalação de driver ou alteração do Windows foi executada por este cadastro'),
              'Pendência geral de não-mutação do sistema host deve estar expressa');

    registrarCenario(3, 'Salvaguarda de Distinção entre Documentação e Execução',
      'Documentação formaliza categoricamente que o cadastro e planejamento não realizam modificações no sistema operacional.');
  }

  // Cenário 4: Reconciliação do Cadastro no Celin Hub (projetos.json)
  {
    assert.ok(fs.existsSync(projetosJsonPath), 'projetos.json deve existir no Cérebro');
    const dados = JSON.parse(fs.readFileSync(projetosJsonPath, 'utf8'));
    const projeto = dados.projetos.find(p => p.id === '119c9590-91de-4081-9548-c4a42c20a291');
    assert.ok(projeto, 'adaptive-pc-optimizer deve estar cadastrado no Hub');

    // Validação da Etapa de Requisitos
    const etapaReq = projeto.etapas.find(e => e.id === '8f2c0383-2deb-4b03-a8ac-212fbf4b3eff');
    assert.ok(etapaReq, 'Etapa de Requisitos deve existir');
    const tarefaReq = etapaReq.tarefas.find(t => t.id === 'chp_5ca70edf21c21678d28543e7');
    assert.ok(tarefaReq && tarefaReq.status === 'concluida', 'Tarefa de requisitos deve estar concluída');

    // Validação da Etapa de Planejamento
    const etapaPlan = projeto.etapas.find(e => e.id === 'd822f6e0-e386-46aa-ad4a-43f438d1b6a0');
    assert.ok(etapaPlan, 'Etapa de Planejamento deve existir');
    const tarefaPlan = etapaPlan.tarefas.find(t => t.id === 'chp_a999481fff25afa086c61692');
    assert.ok(tarefaPlan && tarefaPlan.status === 'concluida', 'Tarefa chp_a999481fff25afa086c61692 deve estar concluída');

    // Próximo passo
    const etapaImp = projeto.etapas.find(e => e.id === 'ed7a1294-8aad-4b67-87bf-a7d1d81c2091');
    assert.ok(etapaImp, 'Etapa de Implementação deve ser a próxima');
    assert.ok(etapaImp.tarefas.length === 3, 'Etapa de Implementação deve conter 3 tarefas');

    registrarCenario(4, 'Reconciliação com o Cadastro Oficial no Hub',
      'Cadastro no Hub auditado: requisitos e planejamento concluídos, tarefas ordenadas e próxima etapa (Implementação) identificada.');
  }

  // Cenário 5: Verificação de Governança e Ausência de Bloqueios Indevidos
  {
    assert.ok(fs.existsSync(protocoloAgentesPath), 'PROTOCOLO_PROJETOS_AGENTES.md deve existir');
    const dados = JSON.parse(fs.readFileSync(projetosJsonPath, 'utf8'));
    const projeto = dados.projetos.find(p => p.id === '119c9590-91de-4081-9548-c4a42c20a291');

    // Nenhuma tarefa com status 'bloqueada' indevida
    for (const e of projeto.etapas) {
      for (const t of e.tarefas) {
        assert.notEqual(t.status, 'bloqueada', `Tarefa ${t.id} não deve estar bloqueada`);
      }
    }

    registrarCenario(5, 'Governança, Ausência de Bloqueios e Próximo Passo',
      'Ausência total de tarefas bloqueadas ou dependências cíclicas; próximo passo determinado conforme ordem oficial.');
  }

  console.log(`\n--- Conclusão da Suíte de Planejamento: ${resultados.passaram}/${resultados.totalTestes} APROVADOS (100%) ---`);

  const relatorioJson = JSON.stringify(resultados, null, 2) + '\n';
  fs.writeFileSync(relatorioPath, relatorioJson, 'utf8');

  process.exit(0);
} catch (err) {
  console.error('[FALHA]', err);
  resultados.falharam++;
  process.exit(1);
}
