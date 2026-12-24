# O .exe publicado foi compilado a partir do codigo que esta' em src\ ?
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
. (Join-Path $raiz 'scripts\compilacao.ps1')
$exe = Join-Path $raiz 'AdaptivePCOptimizer.exe'
$saida = (& $exe --version) -join "`n"
$hash = HashDoFonte $raiz
$versao = VersaoDoProjeto $raiz
$arquivo = (Get-Item $exe).VersionInfo
$ok = $saida.Contains($hash) -and $saida.Contains("Adaptive PC Optimizer $versao") -and $arquivo.FileVersion -eq "$versao.0" -and $arquivo.CompanyName
if ($ok) { Write-Host "[ok]     AdaptivePCOptimizer.exe $versao corresponde ao fonte ($($hash.Substring(0,12))...)"; exit 0 }
Write-Host "[FALHOU] o .exe nao corresponde ao fonte atual - rode: npm run build`n  fonte: $versao $hash`n  exe:   $saida" -ForegroundColor Red
exit 1
