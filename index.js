#!/usr/bin/env node
'use strict';
// Lançador: repassa os argumentos ao AdaptivePCOptimizer.exe, o único motor do projeto.
const path = require('node:path');
const { spawnSync } = require('node:child_process');

if (process.platform !== 'win32') {
  console.error('O Adaptive PC Optimizer só funciona no Windows 10 e 11.');
  process.exit(1);
}
const r = spawnSync(path.join(__dirname, 'AdaptivePCOptimizer.exe'), process.argv.slice(2), { stdio: 'inherit' });
if (r.error) console.error('Não foi possível abrir o AdaptivePCOptimizer.exe: ' + r.error.message);
process.exit(r.status === null ? 1 : r.status);
