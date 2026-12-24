# Ciclo completo com o .exe publicado, no Registro e na rede DE VERDADE:
# valores conhecidos -> otimizar -> conferir -> otimizar de novo -> desfazer -> comparar.
#
# ALTERA O WINDOWS em que roda. So' funciona numa maquina descartavel do GitHub Actions.
# (ASCII de proposito: PowerShell 5.1)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
  Write-Host 'Este teste altera o Windows e so roda numa maquina descartavel do GitHub Actions.' -ForegroundColor Red
  exit 2
}
$raiz = Split-Path $PSScriptRoot
$pasta = Join-Path $env:RUNNER_TEMP 'apo e2e'      # com espaco no caminho, de proposito
New-Item -ItemType Directory -Force $pasta | Out-Null
$exe = Join-Path $pasta 'AdaptivePCOptimizer.exe'
Copy-Item (Join-Path $raiz 'AdaptivePCOptimizer.exe') $exe
$falhas = 0
function Confere($nome, $ok, $detalhe) {
  if ($ok) { Write-Host "[ok]     $nome" } else { $script:falhas++; Write-Host "[FALHOU] $nome`n$detalhe" -ForegroundColor Red }
}
function Rodar { $s = (& $exe @args) -join "`n"; $script:codigo = $LASTEXITCODE; Write-Host "--- $args (codigo $codigo)`n$s`n---"; return $s }

$chaves = 'HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl', 'HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers',
  'HKLM\SYSTEM\CurrentControlSet\Control\FileSystem', 'HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management',
  'HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile', 'HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces',
  'HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options', 'HKLM\SOFTWARE\Policies\Microsoft\Windows',
  'HKCU\Control Panel\Mouse', 'HKCU\Control Panel\Keyboard', 'HKCU\System\GameConfigStore', 'HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR'
# Fotografia independente do programa: reg.exe e netsh. Renovacao de DHCP nao e' nossa.
function Foto {
  $l = foreach ($c in $chaves) { "## $c"; cmd /c "reg query `"$c`" /s 2>nul" | Where-Object { $_ -notmatch 'Lease|Dhcp|T1|T2|AddressType|IsServerNapAware' } }
  return (@($l) + (netsh int tcp show global)) -join "`n"
}
function Valor($c, $n) { return (Get-ItemProperty "Registry::$c" -Name $n -ErrorAction SilentlyContinue).$n }

# Ponto de partida conhecido e diferente do alvo, incluindo valores que nao existem.
reg add 'HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl' /v Win32PrioritySeparation /t REG_DWORD /d 2 /f | Out-Null
reg add 'HKCU\Control Panel\Mouse' /v MouseSpeed /t REG_SZ /d 1 /f | Out-Null
# (via cmd: no PowerShell 5.1, '2>$null' com 'Stop' transforma 'nao existe' em erro fatal)
cmd /c 'reg delete "HKLM\SYSTEM\CurrentControlSet\Control\FileSystem" /v NtfsMemoryUsage /f >nul 2>nul'
cmd /c 'reg delete "HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR" /f >nul 2>nul'
netsh int tcp set global timestamps=enabled | Out-Null
netsh int tcp set global ecncapability=enabled | Out-Null
$godot = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Godot_v9.9-teste_win64.exe'
New-Item -ItemType Directory -Force (Split-Path $godot) | Out-Null; Set-Content $godot ''
$drivers = (pnputil /enum-drivers) -join "`n"
$antes = Foto

$s = Rodar --status
Confere 'status roda' ($codigo -eq 0 -and $s -match 'inativo') $s
Confere 'status nao altera nada' ((Foto) -eq $antes) ''

$s = Rodar --apply --sem-perguntas
if ($codigo -eq 3) { Confere 'sem Ponto de Restauracao e sem autorizacao, cancela e nao altera nada' ((Foto) -eq $antes) '' }
else { Confere 'com Ponto de Restauracao criado, otimiza' ($codigo -eq 0 -and $s -match 'Ponto de Restaura') $s; Rodar --restore --sem-perguntas | Out-Null }

$s = Rodar --apply --sem-ponto-restauracao --sem-perguntas
Confere 'otimizar termina sem falhas' ($codigo -eq 0) $s
Confere 'prioridade gravada' ((Valor 'HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl' Win32PrioritySeparation) -eq 0x26) ''
Confere 'mouse gravado' ((Valor 'HKEY_CURRENT_USER\Control Panel\Mouse' MouseSpeed) -eq '0') ''
Confere 'Godot encontrado e configurado' ((Valor "HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\$(Split-Path $godot -Leaf)\PerfOptions" CpuPriorityClass) -eq 3) ''
Confere 'rede alterada' ((Get-NetTCPSetting -SettingName Internet).Timestamps -eq 'Disabled') ((netsh int tcp show global) -join "`n")
$s = Rodar --status
Confere 'status mostra tudo ativo depois de otimizar' ($s -notmatch '\[inativo\]') $s

$s = Rodar --apply --sem-ponto-restauracao --sem-perguntas
Confere 'segunda vez nao tem o que fazer' ($codigo -eq 0 -and $s -match 'Nada a fazer') $s
reg add 'HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl' /v Win32PrioritySeparation /t REG_DWORD /d 24 /f | Out-Null
Rodar --apply --sem-ponto-restauracao --sem-perguntas | Out-Null
Confere 'terceira vez corrige o que mudou' ((Valor 'HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl' Win32PrioritySeparation) -eq 0x26) ''

$s = Rodar --restore --sem-perguntas
Confere 'desfazer termina sem falhas' ($codigo -eq 0) $s
$depois = Foto
$dif = Compare-Object ($antes -split "`n") ($depois -split "`n") | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }
Confere 'Registro e rede voltaram identicos ao inicio' ($antes -eq $depois) ($dif -join "`n")
$s = Rodar --restore --sem-perguntas
Confere 'desfazer de novo nao faz nada' ((Foto) -eq $antes -and $s -match 'nada para desfazer') $s

$s = Rodar --check-drivers
Confere 'verificar drivers termina' ($codigo -in 0, 1 -and $s -match 'RESUMO') $s
Confere 'verificar drivers nao instala drivers' (((pnputil /enum-drivers) -join "`n") -eq $drivers) ''
Confere 'pastas de trabalho foram apagadas' (-not (Get-ChildItem $env:TEMP -Directory -Filter 'AdaptivePCOptimizer_*')) ''
Rodar --opcao-errada | Out-Null
Confere 'opcao desconhecida devolve codigo 2' ($codigo -eq 2) ''

Write-Host "`nRESULTADO E2E: $falhas falha(s)"
if ($falhas) { exit 1 }
exit 0
