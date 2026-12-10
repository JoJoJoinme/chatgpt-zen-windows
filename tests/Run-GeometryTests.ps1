$ErrorActionPreference = 'Stop'
$src = Join-Path (Split-Path -Parent $PSScriptRoot) 'source'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$exe = Join-Path ([IO.Path]::GetTempPath()) ("ChatGPTZen-geometry-" + [guid]::NewGuid().ToString("N") + ".exe")
try {
    & "$fw\csc.exe" /nologo /codepage:65001 /target:exe /platform:x64 "/out:$exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$fw\WPF\WindowsBase.dll" "/r:$fw\WPF\UIAutomationClient.dll" "/r:$fw\WPF\UIAutomationTypes.dll" (Join-Path $src 'Native.cs') (Join-Path $src 'Layout.cs') (Join-Path $PSScriptRoot 'GeometryTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Geometry checks failed' }
} finally { if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe } }
