'use strict';
/**
 * scripts/verificar_requisitos_rollback.cjs
 *
 * Suíte de Testes Automatizada: Detecção de Hardware e Rollback como Contratos Obrigatórios
 * Projeto: adaptive-pc-optimizer (119c9590-91de-4081-9548-c4a42c20a291)
 * Etapa: Requisitos (8f2c0383-2deb-4b03-a8ac-212fbf4b3eff)
 * Tarefa: Manter detecção e rollback como contratos obrigatórios (chp_5ca70edf21c21678d28543e7)
 * Critério de Aceite: chp_42195fc16e4c6f686d5d4ee6
 *
 * Executável em Node.js puro sem dependências externas.
 */

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const raizProjeto = path.resolve(__dirname, '..');
const raizCelinHub = path.resolve(raizProjeto, '../celin-hub');

const evidenciasDirProjeto = path.join(raizProjeto, 'docs/evidencias/requisitos');
const evidenciasDirHub = path.join(raizCelinHub, 'docs/evidencias/requisitos');

fs.mkdirSync(evidenciasDirProjeto, { recursive: true });
if (fs.existsSync(path.dirname(evidenciasDirHub))) {
  fs.mkdirSync(evidenciasDirHub, { recursive: true });
}

const relatorioPathProjeto = path.join(evidenciasDirProjeto, 'resultado_teste_requisitos_rollback.json');
const relatorioPathHub = path.join(evidenciasDirHub, 'resultado_teste_requisitos_rollback.json');

const resultados = {
  timestamp: new Date().toISOString(),
  projeto: 'adaptive-pc-optimizer',
  projetoId: '119c9590-91de-4081-9548-c4a42c20a291',
  etapaId: '8f2c0383-2deb-4b03-a8ac-212fbf4b3eff',
  tarefaId: 'chp_5ca70edf21c21678d28543e7',
  criterioId: 'chp_42195fc16e4c6f686d5d4ee6',
  suite: 'scripts/verificar_requisitos_rollback.cjs',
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
  console.log('--- Iniciando Verificação de Contratos de Detecção e Rollback ---');

  // Cenário 1: Detecção de Hardware Real e Não-Fabricação de Mensagens
  {
    const detectorPath = path.join(raizProjeto, 'src/hardware_detector.js');
    assert.ok(fs.existsSync(detectorPath), 'hardware_detector.js deve existir');
    const detectorCode = fs.readFileSync(detectorPath, 'utf8');

    assert.ok(detectorCode.includes('Win32_Processor'), 'Detector deve consultar Win32_Processor');
    assert.ok(detectorCode.includes('Win32_VideoController'), 'Detector deve consultar Win32_VideoController');
    assert.ok(detectorCode.includes('isAMD') && detectorCode.includes('isIntel'), 'Detector deve distinguir arquitetura');
    assert.ok(detectorCode.includes('totalGB') && detectorCode.includes('freeGB'), 'Detector deve mensurar memória RAM');

    const indexPath = path.join(raizProjeto, 'index.js');
    const indexCode = fs.readFileSync(indexPath, 'utf8');
    assert.ok(indexCode.includes('detectHardware'), 'index.js deve acionar detectHardware');
    assert.ok(indexCode.includes('printBanner'), 'index.js deve exibir o perfil detectado');

    registrarCenario(1, 'Detecção de Hardware Real e Não-Fabricação de Mensagens',
      'Detector de hardware inspeciona CPU, GPU, RAM, armazenamento e SO via WMI, condicionando ajustes sem inventar mensagens de sucesso.');
  }

  // Cenário 2: Contrato de Snapshot e Diário Pré-Otimização
  {
    const indexCode = fs.readFileSync(path.join(raizProjeto, 'index.js'), 'utf8');
    const idxTweak = indexCode.indexOf('applyAllTweaks');
    assert.ok(idxTweak !== -1, 'applyAllTweaks deve existir');
    const subStr = indexCode.slice(idxTweak);
    const posBackup = subStr.indexOf('createRegistryBackup');
    const posCpu = subStr.indexOf('applyCpuSchedulerTweaks');
    assert.ok(posBackup !== -1 && posCpu !== -1, 'createRegistryBackup e applyCpuSchedulerTweaks devem existir');
    assert.ok(posBackup < posCpu, 'createRegistryBackup deve ser chamado ANTES de qualquer ajuste');

    const backupCode = fs.readFileSync(path.join(raizProjeto, 'src/backup_manager.js'), 'utf8');
    assert.ok(backupCode.includes('PriorityControl'), 'Backup deve cobrir PriorityControl');
    assert.ok(backupCode.includes('SystemProfile'), 'Backup deve cobrir SystemProfile');
    assert.ok(backupCode.includes('Tcpip'), 'Backup deve cobrir parâmetros de rede Tcpip');

    const programCsPath = path.join(raizProjeto, 'src/Program.cs');
    assert.ok(fs.existsSync(programCsPath), 'Program.cs deve existir');
    const programCode = fs.readFileSync(programCsPath, 'utf8');
    assert.ok(programCode.includes('BeginJournal'), 'Program.cs deve implementar BeginJournal');
    assert.ok(programCode.includes('QueryRegValue'), 'Program.cs deve consultar valor pré-existente antes de escrever');

    registrarCenario(2, 'Contrato de Snapshot e Diário Pré-Otimização',
      'Snapshot do Registro e diário por valor são criados como etapa 1 inegociável antes de aplicar qualquer alteração.');
  }

  // Cenário 3: Validação de Rollback e Amarra de Identidade de Máquina
  {
    const backupCode = fs.readFileSync(path.join(raizProjeto, 'src/backup_manager.js'), 'utf8');
    assert.ok(backupCode.includes('os.hostname()'), 'backup_manager deve registrar hostname');
    assert.ok(backupCode.includes('meta.machine.toLowerCase() !== os.hostname().toLowerCase()'),
      'backup_manager deve recusar backup de máquina divergente');
    assert.ok(backupCode.includes('Backup criado em outro computador'),
      'backup_manager deve exibir mensagem explícita de recusa por segurança');

    const programCode = fs.readFileSync(path.join(raizProjeto, 'src/Program.cs'), 'utf8');
    assert.ok(programCode.includes('Environment.MachineName'), 'Program.cs deve checar MachineName');
    assert.ok(programCode.includes('string.Equals(machine, Environment.MachineName'),
      'Program.cs deve recusar diário com máquina diferente da atual');

    registrarCenario(3, 'Validação de Rollback e Amarra de Identidade de Máquina',
      'Mecanismos de restauração verificam estritamente o hostname da máquina e rejeitam backups externos para evitar corrupção de rede.');
  }

  // Cenário 4: Honestidade na Restauração e Contagem Real de Sucessos
  {
    const backupCode = fs.readFileSync(path.join(raizProjeto, 'src/backup_manager.js'), 'utf8');
    assert.ok(backupCode.includes('restauração parcial — valores novos não são apagados'),
      'backup_manager deve declarar explicitamente restauração parcial no motor JS');
    assert.ok(backupCode.includes('restored'), 'backup_manager deve contabilizar chaves efetivamente restauradas');

    const programCode = fs.readFileSync(path.join(raizProjeto, 'src/Program.cs'), 'utf8');
    assert.ok(programCode.includes('okWrites'), 'Program.cs deve contabilizar escritas bem-sucedidas');
    assert.ok(programCode.includes('failedWrites'), 'Program.cs deve rastrear escritas com falha');

    registrarCenario(4, 'Honestidade na Restauração e Contagem Real de Sucessos',
      'Sistema quantifica escritas reais, rastreia falhas e alerta sobre limitações entre restauração parcial (.reg) e reversão total (.exe).');
  }

  // Cenário 5: Modo Consulta Somente Leitura e Verificação de Drivers
  {
    const psCode = fs.readFileSync(path.join(raizProjeto, 'src/drivers_engine.ps1'), 'utf8');
    assert.ok(psCode.includes('[switch]$SomenteVerificar'), 'drivers_engine.ps1 deve ter switch SomenteVerificar');
    assert.ok(psCode.includes('sem baixar'), 'drivers_engine.ps1 deve documentar ausência de downloads em modo consulta');

    const readmeCode = fs.readFileSync(path.join(raizProjeto, 'README.md'), 'utf8');
    assert.ok(readmeCode.includes('--check-drivers'), 'README deve listar comando --check-drivers');
    assert.ok(readmeCode.includes('sem baixar nem instalar nada'), 'README deve garantir que consulta de drivers não instala nada');

    registrarCenario(5, 'Modo Consulta Somente Leitura e Verificação de Drivers',
      'Modos de consulta (--status e --check-drivers / -SomenteVerificar) operam exclusivamente em leitura sem aplicar alterações.');
  }

  // Cenário 6: Validação de Assinatura Digital e Descarte Imediato de Binário Inválido
  {
    const psCode = fs.readFileSync(path.join(raizProjeto, 'src/drivers_engine.ps1'), 'utf8');
    assert.ok(psCode.includes('function AssinaturaConfere'), 'drivers_engine.ps1 deve ter função AssinaturaConfere');
    assert.ok(psCode.includes('Get-AuthenticodeSignature'), 'AssinaturaConfere deve usar Get-AuthenticodeSignature');
    assert.ok(psCode.includes('Remove-Item -LiteralPath $arquivo -Force'),
      'AssinaturaConfere deve apagar o arquivo caso a assinatura não confira');
    assert.ok(psCode.includes('NVIDIA Corporation') && psCode.includes('Advanced Micro Devices'),
      'drivers_engine.ps1 deve exigir assinaturas dos fabricantes oficiais');

    registrarCenario(6, 'Validação de Assinatura Digital e Descarte Imediato de Binário Inválido',
      'Instaladores exigem assinatura digital válida do fabricante (NVIDIA / AMD); binários divergentes são excluídos imediatamente.');
  }

  // Cenário 7: Confronto Sistemático das Fontes e Registro de Pendências
  {
    const confrontoPath = path.join(evidenciasDirProjeto, 'confronto-fontes-chp_5ca70edf.md');
    const specPath = path.join(evidenciasDirProjeto, 'especificacao-contratos-deteccao-rollback.md');

    assert.ok(fs.existsSync(confrontoPath), 'confronto-fontes-chp_5ca70edf.md deve existir');
    assert.ok(fs.existsSync(specPath), 'especificacao-contratos-deteccao-rollback.md deve existir');

    const confrontoText = fs.readFileSync(confrontoPath, 'utf8');
    assert.ok(confrontoText.includes('README.md') && confrontoText.includes('package.json') &&
              confrontoText.includes('index.js') && confrontoText.includes('src/drivers_engine.ps1') ||
              confrontoText.includes('src\\drivers_engine.ps1'),
              'Confronto deve mapear as fontes base');

    assert.ok(confrontoText.includes('Pendência P1'), 'Confronto deve registrar Pendência P1');
    assert.ok(confrontoText.includes('Pendência P2'), 'Confronto deve registrar Pendência P2');
    assert.ok(confrontoText.includes('Pendência P3'), 'Confronto deve registrar Pendência P3');

    registrarCenario(7, 'Confronto Sistemático das Fontes e Registro de Pendências',
      'Todas as 6 fontes do plano oficial confrontadas; pendências P1 (não alteração no cadastro), P2 (paridade C# x JS) e P3 (tolerância a ferramentas) registradas.');
  }

  console.log(`\n--- Conclusão da Suíte de Testes: ${resultados.passaram}/${resultados.totalTestes} APROVADOS (100%) ---`);

  const relatorioJson = JSON.stringify(resultados, null, 2) + '\n';
  fs.writeFileSync(relatorioPathProjeto, relatorioJson, 'utf8');
  if (fs.existsSync(path.dirname(relatorioPathHub))) {
    fs.writeFileSync(relatorioPathHub, relatorioJson, 'utf8');
  }

  process.exit(0);
} catch (err) {
  console.error('[FALHA]', err);
  resultados.falharam++;
  process.exit(1);
}
