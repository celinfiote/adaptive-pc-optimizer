# Compila os testes junto com o codigo de producao e executa tudo.
# Nada aqui altera configuracoes reais do Windows (ver tests\Testes.cs).
# (arquivo em ASCII de proposito: o PowerShell 5.1 le .ps1 sem BOM como ANSI)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
. (Join-Path $raiz 'scripts\compilacao.ps1')

$saida = Join-Path ([IO.Path]::GetTempPath()) ("apo_testes_" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $saida | Out-Null
$falhou = $false
try {
  $exe = Join-Path $saida 'Testes.exe'
  Compilar $raiz $exe @((Join-Path $PSScriptRoot 'Testes.cs')) 'AdaptivePCOptimizer.Testes'
  Write-Host "`n=== Codigo C# (aplicar, desfazer, hardware, linha de comando) ==="
  & $exe
  if ($LASTEXITCODE -ne 0) { $falhou = $true }
} finally { Remove-Item $saida -Recurse -Force -ErrorAction SilentlyContinue }

Write-Host "`n=== Motor de drivers ==="
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'motor_drivers.ps1')
if ($LASTEXITCODE -ne 0) { $falhou = $true }

Write-Host "`n=== Executavel publicado x codigo-fonte ==="
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'conferir_exe.ps1')
if ($LASTEXITCODE -ne 0) { $falhou = $true }

if ($falhou) { Write-Host "`nHA FALHAS" -ForegroundColor Red; exit 1 }
Write-Host "`nTUDO PASSOU" -ForegroundColor Green
exit 0
