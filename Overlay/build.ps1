param([string]$OutFile = (Join-Path $PSScriptRoot 'VANTA.exe'))
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$sources = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File).FullName
& $compiler /nologo /warn:4 /warnaserror+ /optimize+ /target:winexe /platform:anycpu /codepage:65001 "/out:$OutFile" "/win32manifest:$PSScriptRoot\App.manifest" "/win32icon:$PSScriptRoot\Vanta.ico" /r:System.Drawing.dll /r:System.Windows.Forms.dll $sources
if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
Get-Item -LiteralPath $OutFile | Select-Object FullName,Length
