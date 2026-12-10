$ErrorActionPreference = 'Stop'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$out = Join-Path (Split-Path -Parent $PSScriptRoot) 'ChatGPTZen.exe'
$src = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/win32manifest:$PSScriptRoot\zen.manifest" "/out:$out" /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "/r:$fw\WPF\UIAutomationClient.dll" "/r:$fw\WPF\UIAutomationTypes.dll" "/r:$fw\WPF\WindowsBase.dll" $src
if ($LASTEXITCODE -ne 0) { throw "Compiler exit $LASTEXITCODE" }
Get-FileHash -LiteralPath $out -Algorithm SHA256 | Select-Object Algorithm,Hash,Path
