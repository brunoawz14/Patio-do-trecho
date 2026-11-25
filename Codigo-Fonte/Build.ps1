param(
    [string]$Output = (Join-Path $PSScriptRoot 'dist'),
    [string]$PixKeyFile
)

$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw 'Compilador C# do .NET Framework 4 não encontrado.'
}
New-Item -ItemType Directory -Path $Output -Force | Out-Null
$Output = (Resolve-Path -LiteralPath $Output).Path
$portable = Join-Path $Output 'Patio-do-Trecho.exe'
$setup = Join-Path $Output 'Patio-do-Trecho-Setup.exe'
$brand = Join-Path $PSScriptRoot 'Brand.cs'
$sources = @('Editor.cs', 'SaveDocument.cs', 'SaveFormat.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
$icon = Join-Path $PSScriptRoot 'RotaSave.ico'
$manifest = Join-Path $PSScriptRoot 'App.manifest'
$qr = Join-Path $PSScriptRoot 'PixQr.png'
$qrKey = Join-Path $PSScriptRoot 'PixQrKey.txt'
$resources = @("/resource:$qr,RotaSave.PixQr", "/resource:$qrKey,RotaSave.PixQrKey")
if ($PixKeyFile) {
    $keyPath = (Resolve-Path -LiteralPath $PixKeyFile).Path
    $key = [IO.File]::ReadAllText($keyPath).Trim()
    if ($key -notmatch '^\S{1,77}$') {
        throw 'Informe uma unica chave Pix sem espacos no arquivo.'
    }
    $resources += "/resource:$keyPath,RotaSave.PixKey"
}
& $csc /nologo /codepage:65001 /optimize+ /target:winexe /r:Accessibility.dll "/win32icon:$icon" "/win32manifest:$manifest" "/out:$portable" @resources $sources $brand
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o editor.' }
& $csc /nologo /codepage:65001 /optimize+ /target:winexe /r:Microsoft.CSharp.dll "/win32icon:$icon" "/win32manifest:$manifest" "/out:$setup" "/resource:$portable,RotaSave.Payload" (Join-Path $PSScriptRoot 'Setup.cs') $brand
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o instalador.' }
