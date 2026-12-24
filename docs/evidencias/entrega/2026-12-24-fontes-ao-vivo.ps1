# Somente leitura: usa as funcoes de producao contra as fontes oficiais reais, para varios modelos.
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '..\..\..\src\drivers_engine.ps1') -SomenteVerificar
$cat = ListaNvidia 3; $ser = ListaNvidia 2
Write-Output "catalogo NVIDIA: $(@($cat).Count) modelos, $(@($ser).Count) series"
$casos = @(
  @('NVIDIA GeForce GTX 1050 Ti', $false), @('NVIDIA GeForce GTX 1650', $false), @('NVIDIA GeForce GTX 1650', $true),
  @('NVIDIA GeForce GTX 1660 SUPER', $false), @('NVIDIA GeForce RTX 2060', $false), @('NVIDIA GeForce RTX 2060', $true),
  @('NVIDIA GeForce RTX 3060', $false), @('NVIDIA GeForce RTX 3050', $false), @('NVIDIA GeForce RTX 3050 Laptop GPU', $true),
  @('NVIDIA GeForce RTX 4060', $false), @('NVIDIA GeForce RTX 4060 Ti', $false), @('NVIDIA GeForce RTX 4070 SUPER', $false),
  @('NVIDIA GeForce RTX 4060 Laptop GPU', $true), @('NVIDIA GeForce RTX 5060', $false), @('NVIDIA GeForce RTX 5070 Laptop GPU', $true),
  @('NVIDIA GeForce RTX 5090', $false), @('NVIDIA GeForce MX450', $true), @('NVIDIA GeForce GT 1030', $false), @('NVIDIA GeForce GTX 970', $false))
foreach ($c in $casos) {
  $p = EscolherProduto $cat $ser $c[0] $c[1]
  if (-not $p) { Write-Output ("{0,-40} nb={1,-5} NAO ENCONTRADO" -f $c[0], $c[1]); continue }
  $serie = ($ser | Where-Object { $_.Value -eq $p.ParentID } | Select-Object -First 1).Name
  $os = 135
  $u = "https://gfwsl.geforce.com/services_toolkit/services/com/nvidia/services/AjaxDriverService.php?func=DriverManualLookup&psid=$($p.ParentID)&pfid=$($p.Value)&osID=$os&languageCode=1046&isWHQL=1&dch=1&upCRD=0&sort1=0&numberOfResults=1"
  try { $r = Invoke-RestMethod $u -UserAgent $UA -TimeoutSec 60 -ErrorAction Stop; $i = @($r.IDS)[0].downloadInfo } catch { $i = $null }
  $h = ''
  if ($i.DownloadURL) { try { $h = (Invoke-WebRequest $i.DownloadURL -Method Head -UseBasicParsing -UserAgent $UA -TimeoutSec 60 -ErrorAction Stop).StatusCode } catch { $h = $_.Exception.Message } }
  $valida = $i.DownloadURL -match '^https://[a-z0-9.-]+\.nvidia\.com/'
  Write-Output ("{0,-40} nb={1,-5} {2,-34} {3,-8} url_ok={4} http={5} {6}" -f $c[0], $c[1], $serie, $i.Version, $valida, $h, [IO.Path]::GetFileName($i.DownloadURL))
}
Write-Output '--- AMD'
foreach ($chip in ($SOQUETE.Keys | Sort-Object)) {
  $pagina = "https://www.amd.com/en/support/downloads/drivers.html/chipsets/$($SOQUETE[$chip])/$($chip.ToLower()).html"
  try {
    $html = (Invoke-WebRequest $pagina -UseBasicParsing -UserAgent $UA -TimeoutSec 60 -ErrorAction Stop).Content
    $link = [regex]::Matches($html, 'https://drivers\.amd\.com/drivers/AMD_Chipset_Software_([\d.]+)\.exe', 'IgnoreCase') | Sort-Object { [version]$_.Groups[1].Value } -Descending | Select-Object -First 1
    Write-Output ("{0,-6} {1}" -f $chip, $(if ($link) { $link.Groups[1].Value } else { 'SEM LINK' }))
  } catch { Write-Output ("{0,-6} ERRO {1}" -f $chip, $_.Exception.Message) }
}
Write-Output '--- nomes de placa (ChipsetAmd de producao, pagina real da AMD; so o nome da placa simulado)'
function Get-CimInstance($Classe) { [pscustomobject]@{ Manufacturer = 'AMD'; Product = $script:nomePlaca } }
foreach ($n in 'B550M PRO-VDH WIFI (MS-7C95)','B650E AORUS MASTER','X870E AORUS PRO','ROG STRIX B550-F GAMING','PRIME A520M-K','TUF GAMING X570-PLUS','PRO B650M-A WIFI (MS-7D77)','B450M DS3H','A620I LIGHTNING WIFI','B850M STEEL LEGEND','X370 GAMING','PRIME X399-A','B550MH 3.2','AB350M-Gaming 3','AX370-Gaming K5','A320M-S2H') {
  $script:nomePlaca = $n; $resumo.Clear(); $tela = (ChipsetAmd 6>&1 | Out-String)
  $chip = [regex]::Match($tela, 'chipset (\w+) \|').Groups[1].Value
  Write-Output ("{0,-34} -> {1,-6} {2}: {3}" -f $n, $chip, $resumo[0].Item, $resumo[0].Resultado)
}
