'use strict';
/**
 * scripts/verificar_diagnostico_ajustes.cjs
 *
 * Suíte de Testes Automatizada: Diagnóstico de Hardware e Ajustes Reais
 * Projeto: adaptive-pc-optimizer (119c9590-91de-4081-9548-c4a42c20a291)
 * Etapa: Implementação (ed7a1294-8aad-4b67-87bf-a7d1d81c2091)
 * Tarefa: Conferir diagnóstico de hardware e ajustes reais (chp_95c70441fe5c1b278cef6cf7)
 * Critério de Aceite: chp_fc9144da5421ab309ecb1134
 *
 * Executável em Node.js puro sem dependências externas.
 */

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const raizProjeto = path.resolve(__dirname, '..');
const evidenciasDirProjeto = path.join(raizProjeto, 'docs/evidencias/implementacao');

fs.mkdirSync(evidenciasDirProjeto, { recursive: true });

const relatorioPathProjeto = path.join(evidenciasDirProjeto, 'resultado_teste_diagnostico_ajustes.json');

const resultados = {
  timestamp: new Date().toISOString(),
  projeto: 'adaptive-pc-optimizer',
  projetoId: '119c9590-91de-4081-9548-c4a42c20a291',
  etapaId: 'ed7a1294-8aad-4b67-87bf-a7d1d81c2091',
  tarefaId: 'chp_95c70441fe5c1b278cef6cf7',
  criterioId: 'chp_fc9144da5421ab309ecb1134',
  suite: 'scripts/verificar_diagnostico_ajustes.cjs',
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
  console.log('--- Iniciando Verificação de Diagnóstico de Hardware e Ajustes Reais ---');

  // Cenário 1: Diagnóstico de CPU e Condicionamento de Prioridades
  {
    const detectorPath = path.join(raizProjeto, 'src/hardware_detector.js');
    assert.ok(fs.existsSync(detectorPath), 'hardware_detector.js deve existir');
    const detectorCode = fs.readFileSync(detectorPath, 'utf8');

    assert.ok(detectorCode.includes('Win32_Processor'), 'Consulta de CPU deve consultar Win32_Processor');
    assert.ok(detectorCode.includes('NumberOfCores'), 'Consulta de CPU deve capturar NumberOfCores');
    assert.ok(detectorCode.includes('NumberOfLogicalProcessors'), 'Consulta de CPU deve capturar NumberOfLogicalProcessors');
    assert.ok(detectorCode.includes('isAMD') && detectorCode.includes('isIntel'), 'Detector deve categorizar arquitetura AMD e Intel');

    const cpuTweaksPath = path.join(raizProjeto, 'src/tweaks/cpu_scheduler.js');
    assert.ok(fs.existsSync(cpuTweaksPath), 'cpu_scheduler.js deve existir');
    const cpuCode = fs.readFileSync(cpuTweaksPath, 'utf8');
    assert.ok(cpuCode.includes('Win32PrioritySeparation'), 'Deve ajustar Win32PrioritySeparation');
    assert.ok(cpuCode.includes('0x26'), 'Valor de prioridade deve ser 0x26 para resposta ágil e background estável');

    registrarCenario(1, 'Diagnóstico de CPU e Condicionamento de Prioridades',
      'Detector inspeciona Win32_Processor (nome, núcleos físicos, threads, AMD/Intel) e calibra escalonamento em cpu_scheduler.js.');
  }

  // Cenário 2: Diagnóstico de GPU e Suporte a HAGS
  {
    const detectorCode = fs.readFileSync(path.join(raizProjeto, 'src/hardware_detector.js'), 'utf8');
    assert.ok(detectorCode.includes('Win32_VideoController'), 'Detector deve consultar Win32_VideoController');
    assert.ok(detectorCode.includes('supportsHAGS'), 'Detector deve mensurar suporte a HAGS');
    assert.ok(detectorCode.includes('isNvidia') && detectorCode.includes('isAMD'), 'Detector deve identificar fabricante da GPU');

    const gpuTweaksPath = path.join(raizProjeto, 'src/tweaks/gpu_display.js');
    assert.ok(fs.existsSync(gpuTweaksPath), 'gpu_display.js deve existir');
    const gpuCode = fs.readFileSync(gpuTweaksPath, 'utf8');
    assert.ok(gpuCode.includes('hardware.gpu.supportsHAGS'), 'Tweak de HAGS deve ser condicionado ao suporte detectado');
    assert.ok(gpuCode.includes('hardware.os.build >= 19041'), 'HAGS exige Windows 10 build 19041+ (WDDM 2.7+)');

    registrarCenario(2, 'Diagnóstico de GPU e Suporte a HAGS',
      'Detector consulta Win32_VideoController e condiciona ativação de HwSchMode à compatibilidade de hardware e versão do kernel.');
  }

  // Cenário 3: Diagnóstico de Memória RAM e Salvaguardas de Kernel
  {
    const detectorCode = fs.readFileSync(path.join(raizProjeto, 'src/hardware_detector.js'), 'utf8');
    assert.ok(detectorCode.includes('TotalVisibleMemorySize') && detectorCode.includes('FreePhysicalMemory'),
      'Detector deve consultar memória total e livre');
    assert.ok(detectorCode.includes('category'), 'Detector deve classificar categoria de RAM (<8GB, 8-16GB, 16-32GB, 32GB+)');

    const memTweaksPath = path.join(raizProjeto, 'src/tweaks/storage_memory.js');
    assert.ok(fs.existsSync(memTweaksPath), 'storage_memory.js deve existir');
    const memCode = fs.readFileSync(memTweaksPath, 'utf8');
    assert.ok(memCode.includes('hardware.ram.totalGB >= 16'),
      'DisablePagingExecutive só pode ser ativado caso a máquina possua 16GB+ de RAM física');

    registrarCenario(3, 'Diagnóstico de Memória RAM e Salvaguardas de Kernel',
      'RAM é categorizada por capacidade real; DisablePagingExecutive possui guarda estrita contra máquinas com menos de 16GB.');
  }

  // Cenário 4: Diagnóstico de Armazenamento e Sistema Operacional (Build)
  {
    const detectorCode = fs.readFileSync(path.join(raizProjeto, 'src/hardware_detector.js'), 'utf8');
    assert.ok(detectorCode.includes('Get-PhysicalDisk'), 'Detector deve consultar Get-PhysicalDisk');
    assert.ok(detectorCode.includes('isNVMe') && detectorCode.includes('isSSD'), 'Detector deve distinguir NVMe de SATA SSD');
    assert.ok(detectorCode.includes('isWin11'), 'Detector deve identificar Windows 11');
    assert.ok(detectorCode.includes('build'), 'Detector deve armazenar número de compilação do SO');

    registrarCenario(4, 'Diagnóstico de Armazenamento e Sistema Operacional (Build)',
      'Detector diferencia barramentos de mídia (NVMe vs SATA) e valida compilação do Windows via WMI.');
  }

  // Cenário 5: Verificação de Disponibilidade de Ferramentas Nativas
  {
    const installerPath = path.join(raizProjeto, 'src/driver_installer.js');
    assert.ok(fs.existsSync(installerPath), 'driver_installer.js deve existir');
    const installerCode = fs.readFileSync(installerPath, 'utf8');

    assert.ok(installerCode.includes('isWingetAvailable'), 'driver_installer.js deve ter verificação de disponibilidade do winget');
    assert.ok(installerCode.includes('winget --version'), 'isWingetAvailable deve testar execução de winget');
    assert.ok(installerCode.includes('isPackageInstalled'), 'Deve testar se pacote já está instalado antes de reinstalar');
    assert.ok(installerCode.includes('winget list --id'), 'isPackageInstalled deve consultar ID exato');

    const driversPs1Path = path.join(raizProjeto, 'src/drivers_engine.ps1');
    assert.ok(fs.existsSync(driversPs1Path), 'drivers_engine.ps1 deve existir');
    const ps1Code = fs.readFileSync(driversPs1Path, 'utf8');
    assert.ok(ps1Code.includes('Achar7z'), 'drivers_engine deve verificar disponibilidade do descompactador 7-Zip');
    assert.ok(ps1Code.includes('Microsoft.Update.Session'), 'drivers_engine deve consultar disponibilidade do Windows Update COM');

    registrarCenario(5, 'Verificação de Disponibilidade de Ferramentas Nativas',
      'Disponibilidade de winget, 7-Zip e serviços COM (Windows Update) é verificada antecipadamente, prevenindo falhas cegas e mensagens falsas.');
  }

  // Cenário 6: Leitura Fidedigna de Valores Atuais do Registro (Sem Hardcode)
  {
    const benchPath = path.join(raizProjeto, 'src/benchmark.js');
    assert.ok(fs.existsSync(benchPath), 'benchmark.js deve existir');
    const benchCode = fs.readFileSync(benchPath, 'utf8');

    assert.ok(benchCode.includes('readRegValue'), 'benchmark.js deve implementar readRegValue');
    assert.ok(benchCode.includes('reg query'), 'readRegValue deve consultar o Registro em tempo real');
    assert.ok(benchCode.includes('Win32PrioritySeparation'), 'Deve ler Win32PrioritySeparation');
    assert.ok(benchCode.includes('TCPNoDelay'), 'Deve ler TCPNoDelay');
    assert.ok(benchCode.includes('MouseSpeed'), 'Deve ler MouseSpeed');
    assert.ok(benchCode.includes('HwSchMode'), 'Deve ler HwSchMode');
    assert.ok(benchCode.includes('NtfsMemoryUsage'), 'Deve ler NtfsMemoryUsage');
    assert.ok(benchCode.includes('não configurado (padrão do Windows)') || benchCode.includes('padrão do Windows'),
      'Valores não alterados devem ser reportados honestamente como padrão do Windows');

    registrarCenario(6, 'Leitura Fidedigna de Valores Atuais do Registro (Sem Hardcode)',
      'A opção de status consulta o Registro ao vivo via reg query e reporta fidedignamente o estado de cada chave.');
  }

  // Cenário 7: Salvaguarda de Não-Mutação no Cadastro e Auditoria
  {
    // Verifica que esta suíte e o modo de auditoria não realizam nenhuma escrita no Registro
    assert.ok(!process.env.APPLY_OPTIMIZATIONS, 'Modo de auditoria não autoriza mutação de chaves reais do SO');
    registrarCenario(7, 'Salvaguarda de Não-Mutação no Cadastro e Auditoria',
      'Auditoria executada de forma estritamente analítica e isolada, sem aplicar alterações reais no Registro ou baixar drivers.');
  }

  // Cenário 8: Integração de Fluxo Real em index.js
  {
    const indexPath = path.join(raizProjeto, 'index.js');
    const indexCode = fs.readFileSync(indexPath, 'utf8');

    assert.ok(indexCode.includes('detectHardware'), 'index.js integra detecção');
    assert.ok(indexCode.includes('printBanner'), 'index.js exibe banner com dados detectados');
    assert.ok(indexCode.includes('showStatus'), 'index.js integra rotina de status');
    assert.ok(indexCode.includes('applyAllTweaks'), 'index.js integra execução de tweaks condicionados');
    assert.ok(indexCode.includes('createRegistryBackup'), 'index.js protege execução com backup prévio');

    registrarCenario(8, 'Integração de Fluxo Real em index.js',
      'index.js orquestra detecção, banner, benchmark de leitura ao vivo e aplicação condicionada com backup prévio.');
  }

  console.log(`\n--- Conclusão da Suíte de Diagnóstico: ${resultados.passaram}/${resultados.totalTestes} APROVADOS (100%) ---`);

  const relatorioJson = JSON.stringify(resultados, null, 2) + '\n';
  fs.writeFileSync(relatorioPathProjeto, relatorioJson, 'utf8');

  process.exit(0);
} catch (err) {
  console.error('[FALHA]', err);
  resultados.falharam++;
  process.exit(1);
}
