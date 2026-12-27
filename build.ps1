# Compila com o csc.exe que já vem no Windows 10 e 11. Não precisa de Visual Studio nem de SDK.
param([switch]$Testar, [switch]$Previa)
$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$saida = Join-Path $raiz 'dist'
New-Item -ItemType Directory -Force $saida | Out-Null

$projeto = Join-Path $raiz 'src\VanguardPerformanceFix'
$fontes = (Get-ChildItem $projeto -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }).FullName
$comuns = '/nologo', '/codepage:65001', '/platform:x64', '/optimize+', '/warnaserror+',
    "/lib:$(Split-Path $csc)\WPF", "/r:System.Drawing.dll", "/r:System.Xaml.dll", "/r:WindowsBase.dll", "/r:PresentationCore.dll",
    "/r:PresentationFramework.dll", "/resource:$projeto\Interface\JanelaPrincipal.xaml,JanelaPrincipal.xaml"

& $csc $comuns /target:winexe "/out:$saida\VanguardPerformanceFix.exe" "/win32manifest:$projeto\app.manifest" "/win32icon:$raiz\assets\icone.ico" $fontes
if ($LASTEXITCODE) { throw 'Falha ao compilar o aplicativo.' }

if ($Testar) {
    & $csc $comuns /target:exe /main:Testes "/out:$saida\Testes.exe" /r:System.Xml.dll $fontes "$raiz\tests\Testes.cs"
    if ($LASTEXITCODE) { throw 'Falha ao compilar os testes.' }
    & "$saida\Testes.exe"
    if ($LASTEXITCODE) { throw 'Há testes falhando.' }
}
if ($Previa) {
    & $csc $comuns /target:exe /main:Previa "/out:$saida\Previa.exe" $fontes "$raiz\tests\Previa.cs"
    if ($LASTEXITCODE) { throw "Falha ao compilar a prévia." }
    & "$saida\Previa.exe" "$raiz\docs"
    if ($LASTEXITCODE) { throw "Falha ao gerar as imagens." }
}
Get-Item "$saida\VanguardPerformanceFix.exe" | Select-Object Name, Length
