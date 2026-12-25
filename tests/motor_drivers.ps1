# Testes do motor de drivers (src\drivers_engine.ps1). As funcoes sao as de producao; so'
# a borda e' simulada: internet, hardware (WMI), instaladores e Windows Update.
# Nada e' baixado nem instalado. (ASCII de proposito: PowerShell 5.1)
$ErrorActionPreference = 'Stop'
$motor = Join-Path (Split-Path $PSScriptRoot) 'src\drivers_engine.ps1'
$passaram = 0; $falhas = @()
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("apo_motor_" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $tmp | Out-Null

function Teste($nome, [scriptblock]$corpo) {
  # Escopo novo por teste: simulacoes e estado de um nao vazam para o outro.
  try { & $corpo 6>$null; $script:passaram++; Write-Host "[ok]     $nome" }
  catch { $script:falhas += $nome; Write-Host "[FALHOU] $nome`n         $($_.Exception.Message)" -ForegroundColor Red }
}
function Igual($esperado, $obtido, $oque) { if ("$esperado" -ne "$obtido") { throw "${oque}: esperado <$esperado>, obtido <$obtido>" } }
function Confere($c, $m) { if (-not $c) { throw $m } }

# Recortes do catalogo real da NVIDIA (dez/2026): as series 40 e 50 de desktop trazem
# "NVIDIA" no nome, as demais nao; e ha' modelos repetidos em desktop e notebook.
$CATALOGO = ([xml]@'
<L><LookupValue ParentID="101"><Name>GeForce GTX 1050 Ti</Name><Value>825</Value></LookupValue>
<LookupValue ParentID="102"><Name>GeForce GTX 1050 Ti</Name><Value>836</Value></LookupValue>
<LookupValue ParentID="112"><Name>GeForce GTX 1650</Name><Value>897</Value></LookupValue>
<LookupValue ParentID="115"><Name>GeForce GTX 1650</Name><Value>898</Value></LookupValue>
<LookupValue ParentID="120"><Name>GeForce RTX 3060</Name><Value>942</Value></LookupValue>
<LookupValue ParentID="120"><Name>GeForce RTX 3060 Ti</Name><Value>934</Value></LookupValue>
<LookupValue ParentID="123"><Name>GeForce RTX 3060 Laptop GPU</Name><Value>940</Value></LookupValue>
<LookupValue ParentID="127"><Name>NVIDIA GeForce RTX 4070</Name><Value>1015</Value></LookupValue>
<LookupValue ParentID="133"><Name>NVIDIA GeForce RTX 5070 Laptop GPU</Name><Value>1077</Value></LookupValue></L>
'@).L.LookupValue
$SERIES = ([xml]@'
<L><LookupValue><Name>GeForce 10 Series</Name><Value>101</Value></LookupValue>
<LookupValue><Name>GeForce 10 Series (Notebooks)</Name><Value>102</Value></LookupValue>
<LookupValue><Name>GeForce 16 Series</Name><Value>112</Value></LookupValue>
<LookupValue><Name>GeForce GTX 16 Series (Notebooks)</Name><Value>115</Value></LookupValue></L>
'@).L.LookupValue

# Um PC com RTX 3060 e B550, com tudo desatualizado e a internet funcionando.
function PrepararPc {
  $script:baixados = @(); $script:instalados = @(); $script:ordem = @()
  $script:gpuNome = 'NVIDIA GeForce RTX 3060'; $script:gpuVersao = '32.0.15.8205'; $script:codigoInstalador = 0
  $script:assinaturaOk = $true; $script:updates = @(); $script:paginasAbertas = @()
  $script:placaMae = 'B550M PRO-VDH WIFI (MS-7C95)'
  $script:chipset = '8.8.12.551'; $script:chipsetDepois = '8.11.26.148'
}
$SIMULACAO = {
  function Get-CimInstance($Classe) {
    switch ($Classe) {
      'Win32_VideoController' { [pscustomobject]@{ Name = $script:gpuNome; DriverVersion = $script:gpuVersao; PNPDeviceID = 'PCI\VEN_10DE&DEV_2504' } }
      'Win32_Processor' { [pscustomobject]@{ Manufacturer = 'AuthenticAMD' } }
      'Win32_BaseBoard' { [pscustomobject]@{ Manufacturer = 'MSI'; Product = $script:placaMae } }
      'Win32_SystemEnclosure' { [pscustomobject]@{ ChassisTypes = @(3) } }
    }
  }
  function Get-ItemProperty { [pscustomobject]@{ DisplayName = 'AMD Chipset Software'; DisplayVersion = $script:chipset } }
  function AbrirPagina($endereco) { $script:paginasAbertas += $endereco }
  function ListaNvidia($tipo) { if ($tipo -eq 2) { $SERIES } else { $CATALOGO } }
  function Invoke-RestMethod { $script:ordem += 'nvidia'; [pscustomobject]@{ IDS = @([pscustomobject]@{ downloadInfo = [pscustomobject]@{ Version = '621.47'; ReleaseDateTime = 'dez'; DownloadURL = 'https://us.download.nvidia.com/Windows/621.47/x.exe'; DownloadURLFileSize = '900 MB' } }) } }
  function Invoke-WebRequest { [pscustomobject]@{ Content = 'https://drivers.amd.com/drivers/AMD_Chipset_Software_8.08.12.551.exe https://drivers.amd.com/drivers/amd_chipset_software_8.11.26.148.exe' } }
  function Baixar($url, $destino) { $script:baixados += $url; New-Item -ItemType Directory -Force (Split-Path $destino) | Out-Null; Set-Content $destino 'x' }
  function AssinaturaConfere { $script:assinaturaOk }
  function Achar7z { }
  function Instalador($arquivo, $argumentos) { $script:instalados += [IO.Path]::GetFileName($arquivo); if ($arquivo -match 'x\.exe$' -and $script:codigoInstalador -eq 0) { $script:gpuVersao = '32.0.16.2147' }; if ($arquivo -match 'chipset') { $script:chipset = $script:chipsetDepois }; $script:codigoInstalador }
  function BuscarNoWindowsUpdate { $script:ordem += 'wu'; $script:updates }
  function InstalarDoWindowsUpdate($lista) { $script:instalados += @($lista | ForEach-Object Title); foreach ($u in $lista) { [pscustomobject]@{ Titulo = $u.Title; Ok = $true } } }
}
function Resultado($item) { ($resumo | Where-Object Item -like $item | Select-Object -First 1).Resultado }

Teste 'versao do Windows vira versao da NVIDIA' {
  . $motor
  Igual '616.64' (VersaoNvidia '32.0.16.1664') 'versao'
  Igual '582.5' (VersaoNvidia '32.0.15.8205') 'versao'
}
Teste 'versao da NVIDIA aparece na tela como a NVIDIA escreve (582.05, nao 582.5)' {
  . $motor -SomenteVerificar -Pasta (Join-Path $tmp 'z'); . $SIMULACAO; PrepararPc
  function Invoke-RestMethod { [pscustomobject]@{ IDS = @([pscustomobject]@{ downloadInfo = [pscustomobject]@{ Version = '621.07'; ReleaseDateTime = 'dez'; DownloadURL = 'https://us.download.nvidia.com/Windows/621.07/x.exe' } }) } }
  $tela = Principal 6>&1 | Out-String
  Confere ($tela -match 'driver instalado: 582\.05\b') "instalado: $tela"
  Confere ($tela -match 'melhor driver pra este modelo: 621\.07 ') "do catalogo: $tela"
  Igual 'disponivel (atual 582.05)' (Resultado 'Driver NVIDIA 621.07') 'resumo'
}
Teste 'modelo e'' achado com ou sem "NVIDIA" no nome do catalogo' {
  . $motor
  Igual 942 (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce RTX 3060' $false).Value 'RTX 3060'
  Igual 1015 (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce RTX 4070' $false).Value 'RTX 4070'
  Igual 1077 (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce RTX 5070 Laptop GPU' $true).Value 'RTX 5070 notebook'
  Confere ($null -eq (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce RTX 9999' $false)) 'modelo inexistente nao pode virar outro'
}
Teste 'modelo repetido: notebook recebe o pacote de notebook' {
  . $motor
  Igual 897 (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce GTX 1650' $false).Value 'desktop'
  Igual 898 (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce GTX 1650' $true).Value 'notebook'
  Igual 836 (EscolherProduto $CATALOGO $SERIES 'NVIDIA GeForce GTX 1050 Ti' $true).Value 'notebook'
}
Teste 'assinatura: so'' passa arquivo integro do fabricante esperado' {
  . $motor
  $assinado = Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe'
  $a = Join-Path $tmp 'bom.exe'; Copy-Item $assinado $a
  Confere (AssinaturaConfere $a 'Microsoft Corporation') 'arquivo assinado pela Microsoft deveria passar'
  Confere (Test-Path $a) 'arquivo aprovado deve continuar no disco'
  Confere (-not (AssinaturaConfere $a 'NVIDIA Corporation')) 'fabricante diferente deveria ser recusado'
  Confere (-not (Test-Path $a)) 'arquivo recusado deve ser apagado'
  # O csc.exe leva a assinatura dentro dele: adulterado, continua mostrando o assinante, e so' o
  # status denuncia. (O powershell.exe, assinado por catalogo, perderia o assinante.)
  $b = Join-Path $tmp 'adulterado.exe'; Copy-Item (Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe') $b
  $bytes = [IO.File]::ReadAllBytes($b); $bytes[2000] = $bytes[2000] -bxor 255; [IO.File]::WriteAllBytes($b, $bytes)
  Confere ((Get-AuthenticodeSignature $b).SignerCertificate.Subject -match 'Microsoft Corporation') 'o adulterado deveria manter o assinante'
  Confere (-not (AssinaturaConfere $b 'Microsoft Corporation')) 'arquivo adulterado deveria ser recusado'
  $c = Join-Path $tmp 'sem.exe'; Set-Content $c 'MZ'
  Confere (-not (AssinaturaConfere $c 'Microsoft Corporation')) 'arquivo sem assinatura deveria ser recusado'
}
Teste 'assinatura: certificado falso com o nome da NVIDIA e'' recusado' {
  . $motor
  # Certificado feito aqui, so' na memoria: nada entra no repositorio de certificados do Windows.
  $rsa = [Security.Cryptography.RSA]::Create(2048)
  $pedido = New-Object Security.Cryptography.X509Certificates.CertificateRequest('CN=NVIDIA Corporation, O=NVIDIA Corporation', $rsa,
    [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
  $uso = New-Object Security.Cryptography.OidCollection; [void]$uso.Add((New-Object Security.Cryptography.Oid '1.3.6.1.5.5.7.3.3'))
  $pedido.CertificateExtensions.Add((New-Object Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension($uso, $false)))
  $f = Join-Path $tmp 'falso.exe'; Copy-Item (Join-Path (Split-Path $PSScriptRoot) 'AdaptivePCOptimizer.exe') $f
  [void](Set-AuthenticodeSignature $f $pedido.CreateSelfSigned([DateTimeOffset]::Now.AddDays(-1), [DateTimeOffset]::Now.AddDays(1)) -HashAlgorithm SHA256)
  Confere ((Get-AuthenticodeSignature $f).SignerCertificate.Subject -match 'NVIDIA Corporation') 'a imitacao deveria ter o nome da NVIDIA'
  Confere (-not (AssinaturaConfere $f 'NVIDIA Corporation')) 'certificado sem cadeia confiavel deveria ser recusado'
  Confere (-not (Test-Path $f)) 'arquivo recusado deve ser apagado'
}
Teste 'modo verificar mostra o que existe e nao baixa nem instala nada' {
  . $motor -SomenteVerificar -Pasta (Join-Path $tmp 'v'); . $SIMULACAO; PrepararPc
  $script:updates = @([pscustomobject]@{ Title = 'Realtek - Net'; DriverClass = 'Net' })
  Principal
  Igual 0 $baixados.Count 'downloads'; Igual 0 $instalados.Count 'instalacoes'; Igual 0 $codigo 'codigo'
  Confere ((Resultado 'Driver NVIDIA*') -match 'disponivel') 'NVIDIA disponivel'
  Confere ((Resultado 'Chipset AMD*') -match 'disponivel') 'chipset disponivel'
  Confere ((Resultado 'Windows Update*') -match '1 disponivel') 'windows update disponivel'
  Confere (-not (Test-Path (Join-Path $tmp 'v'))) 'nem a pasta de downloads deveria ser criada'
}
Teste 'instala o que falta e confere a versao depois' {
  . $motor -Pasta (Join-Path $tmp 'i'); . $SIMULACAO; PrepararPc
  Principal
  Igual 'x.exe,amd_chipset_software_8.11.26.148.exe' ($instalados -join ',') 'instaladores'
  Igual 'INSTALADO' (Resultado 'Driver NVIDIA*') 'NVIDIA'; Igual 'INSTALADO' (Resultado 'Chipset AMD*') 'chipset'
  Igual 0 $codigo 'codigo'
}
Teste 'driver em dia nao e'' reinstalado' {
  . $motor -Pasta (Join-Path $tmp 'd'); . $SIMULACAO; PrepararPc; $script:gpuVersao = '32.0.16.2147'
  Principal
  Confere ($instalados -notcontains 'x.exe') 'NVIDIA ja estava na melhor versao'
}
Teste 'assinatura invalida: nada e'' executado e o resultado avisa' {
  . $motor -Pasta (Join-Path $tmp 'a'); . $SIMULACAO; PrepararPc; $script:assinaturaOk = $false
  Principal
  Igual 0 $instalados.Count 'instalacoes'
  Confere ((Resultado 'Driver NVIDIA*') -match 'assinatura invalida') 'motivo'
  Igual 3 $codigo 'codigo'
}
Teste 'sem internet: avisa, nao quebra e devolve codigo de incompleto' {
  . $motor -Pasta (Join-Path $tmp 's'); . $SIMULACAO; PrepararPc
  function ListaNvidia { throw 'sem rede' }; function Invoke-WebRequest { throw 'sem rede' }; function BuscarNoWindowsUpdate { throw 'sem rede' }
  Principal
  Igual 0 $instalados.Count 'instalacoes'; Igual 3 $resumo.Count 'itens no resumo'; Igual 3 $codigo 'codigo'
  Confere (($paginasAbertas -join ' ') -match 'nvidia\.com.*amd\.com.*ms-settings:windowsupdate') "paginas oficiais do que faltou: $paginasAbertas"
}
Teste 'modo verificar nao abre pagina nenhuma, nem quando a consulta falha' {
  . $motor -SomenteVerificar -Pasta (Join-Path $tmp 'vp'); . $SIMULACAO; PrepararPc
  function ListaNvidia { throw 'sem rede' }; function Invoke-WebRequest { throw 'sem rede' }; function BuscarNoWindowsUpdate { throw 'sem rede' }
  Principal
  Igual 3 $codigo 'codigo'; Igual 0 $paginasAbertas.Count 'paginas abertas'
}
Teste 'placa NVIDIA sem driver (PC formatado): Windows Update primeiro, NVIDIA depois' {
  . $motor -Pasta (Join-Path $tmp 'f'); . $SIMULACAO; PrepararPc; $script:gpuNome = 'Microsoft Basic Display Adapter'
  $script:updates = @([pscustomobject]@{ Title = 'NVIDIA - Display - 31.0.15'; DriverClass = 'Display' })
  function InstalarDoWindowsUpdate($lista) { $script:instalados += $lista[0].Title; $script:gpuNome = 'NVIDIA GeForce RTX 3060'; [pscustomobject]@{ Titulo = $lista[0].Title; Ok = $true } }
  Principal
  Igual 'wu,nvidia' ($ordem -join ',') 'ordem'
  Confere ($instalados -contains 'NVIDIA - Display - 31.0.15') 'driver basico pelo Windows Update'
  Confere ($instalados -contains 'x.exe') 'driver oficial em seguida'
}
Teste 'Windows Update nao troca o driver NVIDIA nem instala firmware' {
  . $motor -Pasta (Join-Path $tmp 'w'); . $SIMULACAO; PrepararPc
  $script:updates = @([pscustomobject]@{ Title = 'NVIDIA - Display - 31.0.15'; DriverClass = 'Display' },
    [pscustomobject]@{ Title = 'MSI - Firmware - 1.2'; DriverClass = 'Firmware' }, [pscustomobject]@{ Title = 'Realtek - Net'; DriverClass = 'Net' })
  Principal
  Confere ($instalados -contains 'Realtek - Net') 'rede deveria ser instalada'
  Confere (-not ($instalados -match 'NVIDIA - Display|Firmware')) 'NVIDIA antigo e firmware deveriam ficar de fora'
}
Teste 'instalador que pede reinicio (3010) conta como instalado' {
  . $motor -Pasta (Join-Path $tmp 'r'); . $SIMULACAO; PrepararPc; $script:gpuVersao = '32.0.16.2147'; $script:codigoInstalador = 3010
  Principal
  Igual 'INSTALADO' (Resultado 'Chipset AMD*') 'chipset'; Confere $precisaReiniciar 'reinicio'
}

Teste 'driver do Windows Update que falha aparece como falha e abre o Windows Update' {
  . $motor -Pasta (Join-Path $tmp 'wf'); . $SIMULACAO; PrepararPc
  $script:updates = @([pscustomobject]@{ Title = 'Realtek - Net'; DriverClass = 'Net' }, [pscustomobject]@{ Title = 'Intel - Bluetooth'; DriverClass = 'Bluetooth' })
  function InstalarDoWindowsUpdate($lista) { foreach ($u in $lista) { [pscustomobject]@{ Titulo = $u.Title; Ok = ($u.Title -match 'Realtek') } } }
  Principal
  Igual '1 de 2 instalado(s)' (Resultado 'Windows Update*') 'resultado'; Igual 3 $codigo 'codigo'
  Igual 'ms-settings:windowsupdate-optionalupdates' ($paginasAbertas -join ' ') 'paginas abertas'
}
# Visto num PC real (B550, 24/12/2026): o instalador 8.11.26.148 instala tudo e devolve 2,
# um codigo que a AMD nao documenta.
Teste 'chipset AMD instalado conta como instalado, seja qual for o codigo do instalador' {
  . $motor -Pasta (Join-Path $tmp 'c2'); . $SIMULACAO; PrepararPc; $script:gpuVersao = '32.0.16.2147'; $script:codigoInstalador = 2
  Principal
  Igual 'INSTALADO' (Resultado 'Chipset AMD*') 'chipset'; Igual 0 $codigo 'codigo'
  Confere $precisaReiniciar 'reinicio'; Igual 0 $paginasAbertas.Count 'paginas abertas'
}
Teste 'chipset AMD que nao mudou de versao e'' falha, e so'' a pagina da AMD e'' aberta' {
  . $motor -Pasta (Join-Path $tmp 'c0'); . $SIMULACAO; PrepararPc; $script:gpuVersao = '32.0.16.2147'; $script:chipsetDepois = '8.8.12.551'
  Principal
  Confere ((Resultado 'Chipset AMD*') -match 'nao instalou') "resultado: $(Resultado 'Chipset AMD*')"; Igual 3 $codigo 'codigo'
  Igual 1 $paginasAbertas.Count 'paginas abertas'; Confere ($paginasAbertas[0] -match 'amd\.com.*b550') "pagina: $paginasAbertas"
}

Teste 'chipset reconhecido pelo nome da placa; o que a AMD nao cobre fica pro Windows Update' {
  . $motor -SomenteVerificar -Pasta (Join-Path $tmp 'p'); . $SIMULACAO; PrepararPc
  function Invoke-WebRequest($Uri) { $script:pagina = $Uri; [pscustomobject]@{ Content = 'https://drivers.amd.com/drivers/amd_chipset_software_8.11.26.148.exe' } }
  $casos = [ordered]@{ 'ROG STRIX B550-F GAMING' = 'am4/b550'; 'B650E AORUS MASTER' = 'am5/b650e'; 'PRIME A520M-K' = 'am4/a520'
    'AB350M-Gaming 3-CF' = 'am4/b350'; 'AX370-Gaming K5' = 'am4/x370' }   # Gigabyte antiga: "A" colado no chipset
  foreach ($nome in $casos.Keys) { $script:placaMae = $nome; $script:pagina = ''; ChipsetAmd; Confere ($pagina -match "/$($casos[$nome])\.html$") "${nome}: <$pagina>" }
  foreach ($nome in 'PRIME X399-A', 'LNVNB161216') { $script:placaMae = $nome; $script:pagina = ''; ChipsetAmd; Igual '' $pagina $nome }
}

Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "`nRESULTADO: $passaram passaram, $($falhas.Count) falharam"
if ($falhas) { exit 1 }
exit 0
