param([string]$OutFile = (Join-Path $PSScriptRoot 'VANTA-Replay.exe'))
$ErrorActionPreference = 'Stop'
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $net 'csc.exe'
$sources = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File).FullName
$refs = @('/r:System.Web.Extensions.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xaml.dll',"/r:$net\WPF\WindowsBase.dll","/r:$net\WPF\PresentationFramework.dll","/r:$net\WPF\PresentationCore.dll","/r:$net\WPF\WindowsFormsIntegration.dll")
$assets = @("/resource:$PSScriptRoot\Practice.mp4,Practice.mp4","/resource:$PSScriptRoot\Practice.png,Practice.png","/resource:$PSScriptRoot\clip.py,clip.py")
& $compiler /nologo /warn:4 /optimize+ /target:winexe /platform:x64 /codepage:65001 "/out:$OutFile" "/win32manifest:$PSScriptRoot\App.manifest" "/win32icon:$PSScriptRoot\Vanta.ico" @refs @assets $sources
if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
Get-Item -LiteralPath $OutFile | Select-Object FullName,Length
