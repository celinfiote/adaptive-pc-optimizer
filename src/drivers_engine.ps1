# ============================================================================
#  Motor de drivers do Adaptive PC Optimizer (embutido no .exe, opcoes [2] e [5]).
#
#  Detecta o hardware e instala a MELHOR versao de driver pra ele, sempre de
#  fonte oficial, com a assinatura digital do fabricante conferida ANTES de
#  executar qualquer coisa:
#   1. GPU NVIDIA  -> catalogo oficial da NVIDIA: driver Game Ready WHQL mais
#                     recente QUE SUPORTA aquele modelo (ex.: RTX 3060 = 621.x;
#                     GTX 1050 Ti = 582.x, o ultimo ramo com suporte a ela).
#   2. Chipset AMD -> pagina oficial da AMD do chipset da placa-mae (B550, X570,
#                     B650...), instalador AMD Chipset Software.
#   3. Todo o resto (rede, Wi-Fi, Bluetooth, audio, GPU AMD/Intel, chipset Intel)
#                  -> catalogo de drivers do Windows Update (assinados pela
#                     Microsoft), sem deixar o Windows Update trocar o driver da
#                     NVIDIA por um mais antigo.
#
#  -SomenteVerificar: mostra o que esta instalado x o que existe, sem baixar
#  nem instalar nada.
#
#  Codigo de saida: 0 = tudo resolvido; 3 = alguma fonte nao respondeu ou algum
#  driver nao foi instalado (abre a pagina oficial so' do que faltou).
#
#  Arquivo em ASCII de proposito: o PowerShell 5.1 le .ps1 sem BOM como ANSI.
# ============================================================================
param(
  [switch]$SomenteVerificar,
  [string]$Pasta = (Join-Path $env:TEMP ('AdaptivePCOptimizer_drivers_' + [guid]::NewGuid().ToString('N')))
)
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Safari/537.36'
$resumo = New-Object System.Collections.ArrayList
$script:precisaReiniciar = $false
$script:codigo = 0
$script:paginas = @()
$PAGINA_NVIDIA = 'https://www.nvidia.com/Download/index.aspx'
$PAGINA_WU = 'ms-settings:windowsupdate-optionalupdates'

function Titulo($t) { Write-Host "`n  == $t ==" -ForegroundColor Cyan }
function Info($t) { Write-Host "     $t" }
function Bom($t) { Write-Host "     [ok] $t" -ForegroundColor Green }
function Alerta($t) { Write-Host "     [!] $t" -ForegroundColor Yellow }
function Registrar($item, $estado) { [void]$resumo.Add([pscustomobject]@{ Item = $item; Resultado = $estado }) }
# Algo ficou por resolver: avisa, entra no resumo, muda o codigo de saida e guarda a pagina
# oficial em que da' pra resolver a mao.
function Pendencia($item, $estado, $aviso, $pagina) {
  Alerta $aviso; Registrar $item $estado; $script:codigo = 3
  if ($script:paginas -notcontains $pagina) { $script:paginas += $pagina }
}
function AbrirPagina($endereco) { try { Start-Process $endereco -ErrorAction Stop } catch { Alerta 'nao consegui abrir sozinho; copie o endereco acima' } }

function Baixar($url, $destino, $referer) {
  New-Item -ItemType Directory -Force (Split-Path $destino) | Out-Null
  $h = @{}; if ($referer) { $h['Referer'] = $referer }
  Invoke-WebRequest $url -UseBasicParsing -UserAgent $UA -Headers $h -OutFile $destino -TimeoutSec 3600 -ErrorAction Stop
}

function Instalador($arquivo, $argumentos) { return (Start-Process $arquivo -ArgumentList $argumentos -Wait -PassThru).ExitCode }

# So' executa arquivo com assinatura digital valida DO FABRICANTE esperado.
function AssinaturaConfere($arquivo, $fabricante) {
  $s = Get-AuthenticodeSignature -LiteralPath $arquivo
  $sujeito = if ($s.SignerCertificate) { $s.SignerCertificate.Subject } else { '(sem assinatura)' }
  if ($s.Status -eq 'Valid' -and $sujeito -match [regex]::Escape($fabricante)) { Bom "assinatura digital valida: $fabricante"; return $true }
  Alerta "assinatura NAO confere (status $($s.Status), $sujeito) - arquivo descartado, nada foi executado"
  Remove-Item -LiteralPath $arquivo -Force -ErrorAction SilentlyContinue
  return $false
}

function Achar7z {
  foreach ($c in "$env:ProgramFiles\7-Zip\7z.exe", "${env:ProgramFiles(x86)}\7-Zip\7z.exe") { if (Test-Path $c) { return $c } }
  return $null
}

# ---------------------------------------------------------------------------
# 1. NVIDIA
# ---------------------------------------------------------------------------
# DriverVersion do Windows ("32.0.16.1664") -> versao NVIDIA ("616.64"): os 5
# ultimos digitos das duas ultimas partes.
function VersaoNvidia($driverVersion) {
  $p = "$driverVersion" -split '\.'
  if ($p.Count -lt 4) { return $null }
  $d = ($p[2] + $p[3].PadLeft(4, '0'))
  $d = $d.Substring($d.Length - 5)
  return [version]("{0}.{1}" -f [int]$d.Substring(0, 3), [int]$d.Substring(3))
}

# Como a NVIDIA escreve: 566.03. O [version] serve pra comparar, mas mostraria 566.3.
function TextoNvidia($v) { if ($v) { return ('{0}.{1:00}' -f $v.Major, $v.Minor) }; return 'nenhum / generico' }

# Pelo barramento PCI (10DE = NVIDIA): logo depois de formatar, a placa ainda se
# chama "Microsoft Basic Display Adapter".
function PlacaNvidia { return Get-CimInstance Win32_VideoController | Where-Object { $_.PNPDeviceID -match 'VEN_10DE' } | Select-Object -First 1 }

function ENotebook {
  $tipos = @(Get-CimInstance Win32_SystemEnclosure | ForEach-Object { $_.ChassisTypes })
  return [bool]($tipos | Where-Object { $_ -in 8, 9, 10, 14, 30, 31, 32 })
}

# TypeID 2 = series ("GeForce 16 Series"), 3 = modelos ("GeForce GTX 1650").
function ListaNvidia($tipo) {
  $r = Invoke-WebRequest "https://www.nvidia.com/Download/API/lookupValueSearch.aspx?TypeID=$tipo" -UseBasicParsing -UserAgent $UA -TimeoutSec 60 -ErrorAction Stop
  return ([xml]$r.Content).LookupValueSearch.LookupValues.LookupValue
}

# O catalogo escreve "GeForce RTX 3060" mas "NVIDIA GeForce RTX 4070", entao os dois
# lados sao comparados sem o prefixo. E alguns modelos (GTX 1650, 1050 Ti...) aparecem
# duas vezes, em series de desktop e de notebook, que tem instaladores diferentes.
function EscolherProduto($catalogo, $series, $nomeGpu, $notebook) {
  $modelo = ($nomeGpu -replace '^NVIDIA\s+', '').Trim()
  $achados = @($catalogo | Where-Object { ($_.Name -replace '^NVIDIA\s+', '').Trim() -eq $modelo })
  if ($achados.Count -gt 1) {
    $deNotebook = @($series | Where-Object { $_.Name -match '\(Notebook' } | ForEach-Object { $_.Value })
    $certos = @($achados | Where-Object { ($deNotebook -contains $_.ParentID) -eq $notebook })
    if ($certos) { $achados = $certos }
  }
  return $achados | Select-Object -First 1
}

function DriverNvidia($g) {
  Titulo "Placa de video: $($g.Name)"
  $atual = VersaoNvidia $g.DriverVersion
  Info "driver instalado: $(TextoNvidia $atual)"

  try { $prod = EscolherProduto (ListaNvidia 3) (ListaNvidia 2) $g.Name (ENotebook) }
  catch { Pendencia 'Driver NVIDIA' 'catalogo indisponivel' "catalogo da NVIDIA fora do ar: $($_.Exception.Message)" $PAGINA_NVIDIA; return }
  if (-not $prod) { Pendencia 'Driver NVIDIA' 'modelo nao encontrado no catalogo' "modelo '$($g.Name)' nao encontrado no catalogo da NVIDIA" $PAGINA_NVIDIA; return }

  $os = if ([Environment]::OSVersion.Version.Build -ge 22000) { 135 } else { 57 }
  $u = "https://gfwsl.geforce.com/services_toolkit/services/com/nvidia/services/AjaxDriverService.php?func=DriverManualLookup&psid=$($prod.ParentID)&pfid=$($prod.Value)&osID=$os&languageCode=1046&isWHQL=1&dch=1&upCRD=0&sort1=0&numberOfResults=1"
  try { $r = Invoke-RestMethod $u -UserAgent $UA -TimeoutSec 60 -ErrorAction Stop }
  catch { Pendencia 'Driver NVIDIA' 'consulta falhou' "consulta de driver falhou: $($_.Exception.Message)" $PAGINA_NVIDIA; return }
  $info = @($r.IDS)[0].downloadInfo
  if (-not $info.Version -or $info.DownloadURL -notmatch '^https://[a-z0-9.-]+\.nvidia\.com/') { Pendencia 'Driver NVIDIA' 'sem driver no catalogo' 'a NVIDIA nao devolveu um driver valido pra este modelo' $PAGINA_NVIDIA; return }
  $melhor = [version]$info.Version
  $melhorTexto = TextoNvidia $melhor
  $item = "Driver NVIDIA $melhorTexto"
  Info ("melhor driver pra este modelo: {0} Game Ready WHQL ({1})" -f $melhorTexto, $info.ReleaseDateTime)

  if ($atual -and $atual -ge $melhor) { Bom 'ja esta na melhor versao - nada a fazer'; Registrar $item 'ja atualizado'; return }
  if ($SomenteVerificar) { Info "-> seria instalado: $melhorTexto (atual: $(TextoNvidia $atual))"; Registrar $item "disponivel (atual $(TextoNvidia $atual))"; return }

  $arq = Join-Path $Pasta ([IO.Path]::GetFileName($info.DownloadURL))
  Info ("baixando {0} ({1}) - pode demorar alguns minutos..." -f [IO.Path]::GetFileName($arq), $info.DownloadURLFileSize)
  try { Baixar $info.DownloadURL $arq } catch { Pendencia $item 'download falhou' "download falhou: $($_.Exception.Message)" $PAGINA_NVIDIA; return }
  if (-not (AssinaturaConfere $arq 'NVIDIA Corporation')) { Pendencia $item 'assinatura invalida - nao instalado' 'o driver da NVIDIA nao foi instalado' $PAGINA_NVIDIA; return }

  # Instalacao silenciosa: extrai com 7-Zip e roda o setup.exe com -s (sem janelas).
  # Sem 7-Zip, o proprio pacote repassa -s pro setup.
  Info 'instalando (a tela pode piscar algumas vezes)...'
  $z = Achar7z
  if ($z) {
    $ext = Join-Path $Pasta "nvidia_$melhor"
    & $z x $arq "-o$ext" -y | Out-Null
    $arq = Join-Path $ext 'setup.exe'
  }
  $saida = Instalador $arq @('-s', '-noreboot', '-noeula')
  $script:precisaReiniciar = $true
  $depois = VersaoNvidia (PlacaNvidia).DriverVersion
  if ($depois -ge $melhor) { Bom "driver NVIDIA $melhorTexto instalado"; Registrar $item 'INSTALADO' }
  else { Pendencia $item "incerto (codigo $saida)" "o instalador terminou (codigo $saida), mas o driver ativo ainda e' $(TextoNvidia $depois) - reinicie e confira" $PAGINA_NVIDIA }
}

# ---------------------------------------------------------------------------
# 2. Chipset AMD
# ---------------------------------------------------------------------------
$SOQUETE = @{
  'A320' = 'am4'; 'B350' = 'am4'; 'X370' = 'am4'; 'B450' = 'am4'; 'X470' = 'am4'; 'A520' = 'am4'; 'B550' = 'am4'; 'X570' = 'am4'
  'A620' = 'am5'; 'B650' = 'am5'; 'B650E' = 'am5'; 'X670' = 'am5'; 'X670E' = 'am5'; 'B840' = 'am5'; 'B850' = 'am5'; 'X870' = 'am5'; 'X870E' = 'am5'
}

function VersaoChipset {
  $inst = Get-ItemProperty 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
    Where-Object { $_.DisplayName -match '^AMD Chipset Software' } | Select-Object -First 1
  return ($inst.DisplayVersion -as [version])
}

function ChipsetAmd {
  $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
  if ($cpu.Manufacturer -notmatch 'AMD') { return }
  $placa = Get-CimInstance Win32_BaseBoard
  Titulo "Chipset AMD: $($placa.Manufacturer) $($placa.Product)"
  # O "A?" cobre as placas antigas da Gigabyte, que colam uma letra no chipset ("AB350M-Gaming 3").
  $m = [regex]::Match("$($placa.Product)", '\bA?([ABX]\d{3}E?)')
  $chip = if ($m.Success) { $m.Groups[1].Value.ToUpper() } else { $null }
  if (-not $chip -or -not $SOQUETE.ContainsKey($chip)) {
    Alerta "nao identifiquei o chipset pelo nome da placa - fica pro Windows Update"
    Registrar 'Chipset AMD' 'chipset nao identificado (Windows Update cobre o basico)'; return
  }
  $atual = VersaoChipset
  Info ("chipset $chip | instalado: " + $(if ($atual) { $atual } else { 'nenhum' }))

  $pagina = "https://www.amd.com/en/support/downloads/drivers.html/chipsets/$($SOQUETE[$chip])/$($chip.ToLower()).html"
  try { $html = (Invoke-WebRequest $pagina -UseBasicParsing -UserAgent $UA -TimeoutSec 60 -ErrorAction Stop).Content }
  catch { Pendencia 'Chipset AMD' 'pagina indisponivel' "pagina da AMD indisponivel: $($_.Exception.Message)" $pagina; return }
  $link = [regex]::Matches($html, 'https://drivers\.amd\.com/drivers/AMD_Chipset_Software_([\d.]+)\.exe', 'IgnoreCase') |
    Sort-Object { [version]$_.Groups[1].Value } -Descending | Select-Object -First 1
  if (-not $link) { Pendencia 'Chipset AMD' 'link nao encontrado' 'nao achei o instalador na pagina oficial da AMD' $pagina; return }
  $melhorTexto = $link.Groups[1].Value   # como a AMD escreve (8.08.12.551), so' pra exibir
  Info "versao oficial mais recente: $melhorTexto"
  $item = "Chipset AMD $melhorTexto"
  if ($atual -and $atual -ge [version]$melhorTexto) { Bom 'ja esta na versao mais recente'; Registrar $item 'ja atualizado'; return }
  if ($SomenteVerificar) { Info "-> seria instalado: $melhorTexto"; Registrar $item 'disponivel'; return }

  $arq = Join-Path $Pasta ([IO.Path]::GetFileName($link.Value))
  Info 'baixando da AMD...'
  try { Baixar $link.Value $arq 'https://www.amd.com/' } catch { Pendencia $item 'download falhou' "download falhou: $($_.Exception.Message)" $pagina; return }
  if (-not (AssinaturaConfere $arq 'Advanced Micro Devices')) { Pendencia $item 'assinatura invalida - nao instalado' 'o chipset da AMD nao foi instalado' $pagina; return }
  Info 'instalando (silencioso)...'
  $saida = Instalador $arq @('/S')
  # Vale a versao que ficou instalada, nao o codigo: o 8.11.26.148 instala tudo e devolve 2,
  # que a AMD nao documenta. 3010 e 1641 = instalado, falta reiniciar.
  if ((VersaoChipset) -ge [version]$melhorTexto -or $saida -in 3010, 1641) { Bom "AMD Chipset Software $melhorTexto instalado"; Registrar $item 'INSTALADO'; $script:precisaReiniciar = $true }
  else { Pendencia $item "nao instalou (codigo $saida)" "o instalador da AMD terminou (codigo $saida), mas a versao nao mudou" $pagina }
}

# ---------------------------------------------------------------------------
# 3. Windows Update (drivers de todo o resto)
# ---------------------------------------------------------------------------
function SessaoWindowsUpdate { $s = New-Object -ComObject Microsoft.Update.Session; $s.ClientApplicationID = 'Adaptive PC Optimizer'; return $s }

function BuscarNoWindowsUpdate {
  $res = (SessaoWindowsUpdate).CreateUpdateSearcher().Search("IsInstalled=0 and Type='Driver' and IsHidden=0")
  return @($res.Updates | ForEach-Object { $_ })
}

function InstalarDoWindowsUpdate($lista) {
  $sessao = SessaoWindowsUpdate
  $col = New-Object -ComObject Microsoft.Update.UpdateColl
  foreach ($u in $lista) { if (-not $u.EulaAccepted) { $u.AcceptEula() }; [void]$col.Add($u) }
  $dl = $sessao.CreateUpdateDownloader(); $dl.Updates = $col; [void]$dl.Download()
  $inst = $sessao.CreateUpdateInstaller(); $inst.Updates = $col
  Info 'instalando...'
  $r = $inst.Install()
  if ($r.RebootRequired) { $script:precisaReiniciar = $true }
  for ($i = 0; $i -lt $col.Count; $i++) {
    # 2 = sucesso, 3 = sucesso com avisos
    [pscustomobject]@{ Titulo = $col.Item($i).Title; Ok = ($r.GetUpdateResult($i).ResultCode -in 2, 3) }
  }
}

function DriversWindowsUpdate($nvidiaCuidada) {
  Titulo 'Demais dispositivos (rede, Wi-Fi, Bluetooth, audio, video integrado...) - Windows Update'
  Info 'procurando drivers no catalogo da Microsoft (pode levar 1-2 minutos)...'
  try { $achados = @(BuscarNoWindowsUpdate) }
  catch { Pendencia 'Windows Update' 'indisponivel' "Windows Update indisponivel: $($_.Exception.Message)" $PAGINA_WU; return }

  $lista = @()
  foreach ($u in $achados) {
    # O driver de video NVIDIA vem direto da NVIDIA (mais novo); o do Windows Update
    # costuma ser mais antigo e poderia substitui-lo.
    if ($nvidiaCuidada -and $u.Title -match 'NVIDIA' -and ($u.DriverClass -eq 'Display' -or $u.Title -match 'Display|Video')) { Info "ignorado (NVIDIA ja cuidada): $($u.Title)"; continue }
    # BIOS/firmware: uma queda de energia no meio pode inutilizar o PC. Fica pra pessoa decidir.
    if ($u.DriverClass -eq 'Firmware') { Info "ignorado (firmware - instale pelo Windows Update, se quiser): $($u.Title)"; continue }
    Info "encontrado: $($u.Title)"
    $lista += $u
  }
  if ($lista.Count -eq 0) { Bom 'nenhum driver pendente'; Registrar 'Windows Update (drivers)' 'nada pendente'; return }
  if ($SomenteVerificar) { Registrar 'Windows Update (drivers)' "$($lista.Count) disponivel(is)"; return }

  Info "baixando $($lista.Count) driver(s)..."
  try { $feitos = @(InstalarDoWindowsUpdate $lista) }
  catch { Pendencia 'Windows Update (drivers)' 'instalacao falhou' "o Windows Update falhou: $($_.Exception.Message)" $PAGINA_WU; return }
  $ruins = @($feitos | Where-Object { -not $_.Ok })
  $feitos | Where-Object { $_.Ok } | ForEach-Object { Bom $_.Titulo }
  $texto = "$($feitos.Count - $ruins.Count) de $($lista.Count) instalado(s)"
  if ($ruins) { Pendencia 'Windows Update (drivers)' $texto ("falhou: " + ($ruins.Titulo -join '; ')) $PAGINA_WU } else { Registrar 'Windows Update (drivers)' $texto }
}

# ---------------------------------------------------------------------------
function Principal {
  Write-Host ''
  if ($SomenteVerificar) { Write-Host '  (modo verificacao: nada sera baixado nem instalado)' -ForegroundColor DarkGray }

  $placa = PlacaNvidia
  $comNome = $placa -and $placa.Name -match 'NVIDIA'
  if ($comNome) { DriverNvidia $placa }
  elseif ($placa) { Titulo 'Placa de video NVIDIA ainda sem driver'; Info 'o Windows Update instala o driver basico, que revela o modelo; em seguida vem o oficial' }
  ChipsetAmd
  DriversWindowsUpdate $comNome
  if ($placa -and -not $comNome) {
    $placa = PlacaNvidia
    if ($placa.Name -match 'NVIDIA') { DriverNvidia $placa }
    else { Pendencia 'Driver NVIDIA' 'modelo ainda nao identificado' 'placa NVIDIA ainda sem nome: reinicie o PC e rode esta opcao de novo' $PAGINA_NVIDIA }
  }

  Write-Host "`n  ---------------- RESUMO DOS DRIVERS ----------------" -ForegroundColor Cyan
  $resumo | ForEach-Object { Write-Host ("   {0,-34} {1}" -f $_.Item, $_.Resultado) }
  if ($precisaReiniciar) { Write-Host "`n   REINICIE o PC para concluir a instalacao dos drivers." -ForegroundColor Yellow }
  if ($paginas -and -not $SomenteVerificar) {
    Write-Host "`n   Abrindo a pagina oficial do que faltou, para completar a mao:" -ForegroundColor Yellow
    foreach ($p in $paginas) { Write-Host "     $p"; AbrirPagina $p }
  }
  Remove-Item -LiteralPath $Pasta -Recurse -Force -ErrorAction SilentlyContinue
}

# Carregado com ". drivers_engine.ps1" (testes), so' define as funcoes.
if ($MyInvocation.InvocationName -ne '.') { Principal; exit $codigo }
