# Funcoes de compilacao usadas por scripts\compilar.ps1 e tests\*.ps1.
# Usa o compilador C# que ja vem com o Windows (.NET Framework 4), sem instalar nada.

function VersaoDoProjeto($raiz) {
  return (Get-Content (Join-Path $raiz 'package.json') -Raw | ConvertFrom-Json).version
}

# Impressao digital do codigo-fonte. Vai gravada dentro do .exe, e e' o que permite
# conferir se o executavel publicado corresponde ao fonte. Fim de linha normalizado:
# o git troca LF/CRLF e isso nao pode mudar o resultado.
function HashDoFonte($raiz) {
  $texto = New-Object Text.StringBuilder
  $arquivos = Get-ChildItem (Join-Path $raiz 'src') -File | Where-Object { $_.Extension -in '.cs', '.ps1' }
  foreach ($nome in ($arquivos.Name | Sort-Object { $_.ToLowerInvariant() })) {
    $conteudo = [IO.File]::ReadAllText((Join-Path $raiz "src\$nome")).Replace("`r`n", "`n")
    [void]$texto.Append($nome.ToLowerInvariant()).Append("`n").Append($conteudo).Append("`0")
  }
  $sha = [Security.Cryptography.SHA256]::Create()
  $bytes = $sha.ComputeHash((New-Object Text.UTF8Encoding $false).GetBytes($texto.ToString()))
  return (-join ($bytes | ForEach-Object { $_.ToString('x2') }))
}

function Compilar($raiz, $destino, $extras = @(), $principal = 'AdaptivePCOptimizer.Program') {
  $csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
  if (-not (Test-Path $csc)) { throw "Compilador nao encontrado: $csc (.NET Framework 4 de 64 bits)" }

  $versao = VersaoDoProjeto $raiz
  $gerado = Join-Path ([IO.Path]::GetTempPath()) ("apo_versao_" + [guid]::NewGuid().ToString('N') + '.cs')
  $codigo = @"
[assembly: System.Reflection.AssemblyVersion("$versao.0")]
[assembly: System.Reflection.AssemblyFileVersion("$versao.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("$versao")]
namespace AdaptivePCOptimizer { static class Compilacao { public const string Versao = "$versao"; public const string HashFonte = "$(HashDoFonte $raiz)"; } }
"@
  try {
    [IO.File]::WriteAllText($gerado, $codigo)
    $fontes = @(Get-ChildItem (Join-Path $raiz 'src') -Filter *.cs | ForEach-Object FullName) + $extras + $gerado
    # /codepage:65001: os fontes sao UTF-8 sem BOM.
    & $csc /nologo /codepage:65001 /optimize+ /warnaserror+ /target:exe /platform:x64 "/main:$principal" `
      /r:System.Management.dll "/resource:$(Join-Path $raiz 'src\drivers_engine.ps1'),drivers_engine.ps1" "/out:$destino" $fontes | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Compilacao falhou (codigo $LASTEXITCODE)" }
  } finally { Remove-Item $gerado -Force -ErrorAction SilentlyContinue }
}
