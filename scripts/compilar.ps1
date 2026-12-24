# Gera o AdaptivePCOptimizer.exe na raiz do projeto.  Uso: npm run build
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
. (Join-Path $PSScriptRoot 'compilacao.ps1')
$exe = Join-Path $raiz 'AdaptivePCOptimizer.exe'
Compilar $raiz $exe
& $exe --version
