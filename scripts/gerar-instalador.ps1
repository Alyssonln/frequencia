<#
.SYNOPSIS
    Gera o Setup.exe da Ata de frequência em artifacts\.

.DESCRIPTION
    1. Publica o programa self-contained (win-x64), sem exigir .NET instalado, em artifacts\publish.
    2. Baixa o instalador do runtime do WebView2 da Microsoft, se ainda não estiver em artifacts\,
       e confere a assinatura digital.
    3. Compila installer\AtaDeFrequencia.iss com o Inno Setup 6.

    Precisa do Inno Setup 6 (winget install JRSoftware.InnoSetup) e do src\Frequencia.App\supabase.json
    preenchido (ver docs\configurar-supabase.md), que vai dentro do Setup.


.EXAMPLE
    .\scripts\gerar-instalador.ps1
#>

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$artefatos = Join-Path $raiz 'artifacts'
$publicacao = Join-Path $artefatos 'publish'
$projeto = Join-Path $raiz 'src\Frequencia.App\Frequencia.App.csproj'
$configuracao = Join-Path $raiz 'src\Frequencia.App\supabase.json'
$webView2 = Join-Path $artefatos 'MicrosoftEdgeWebview2Setup.exe'
# Link permanente da Microsoft para o "Evergreen Bootstrapper" do WebView2.
$urlDoWebView2 = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703'

function Get-Iscc {
    $candidatos = @(
        (Get-Command iscc.exe -ErrorAction SilentlyContinue).Source,
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
    ) | Where-Object { $_ -and (Test-Path $_) }
    if (-not $candidatos) {
        throw 'Inno Setup 6 não encontrado. Instale com: winget install JRSoftware.InnoSetup'
    }
    @($candidatos)[0]
}

if (-not (Test-Path $configuracao)) {
    # Sem ele o Setup apagaria o supabase.json de uma instalação existente, e o backup pararia.
    throw "Falta $configuracao (ver docs\configurar-supabase.md). Ele vai dentro do Setup."
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Falta o SDK do .NET 10 (https://dotnet.microsoft.com/download).'
}
$iscc = Get-Iscc

Write-Host '1/3 Publicando o programa (self-contained, win-x64)...'
if (Test-Path $publicacao) { Remove-Item $publicacao -Recurse -Force }
dotnet publish $projeto -c Release -r win-x64 --self-contained true -o $publicacao
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falhou.' }

Write-Host '2/3 Conferindo o instalador do WebView2...'
if (-not (Test-Path $webView2)) {
    Invoke-WebRequest -Uri $urlDoWebView2 -OutFile $webView2 -UseBasicParsing
}
$assinatura = Get-AuthenticodeSignature $webView2
if ($assinatura.Status -ne 'Valid' -or $assinatura.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') {
    Remove-Item $webView2 -Force
    throw "O instalador do WebView2 baixado não tem uma assinatura válida da Microsoft ($($assinatura.Status))."
}

Write-Host '3/3 Gerando o Setup...'
& $iscc /Q (Join-Path $raiz 'installer\AtaDeFrequencia.iss')
if ($LASTEXITCODE -ne 0) { throw 'O Inno Setup falhou.' }

$setup = Get-ChildItem $artefatos -Filter 'Setup-AtaDeFrequencia-*.exe' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
Write-Host "Pronto: $($setup.FullName) ($([math]::Round($setup.Length / 1MB, 1)) MB)"
