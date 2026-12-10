# Optional live tests for the measured 3840x2160 / 150% fullscreen fixture.
# Uses only the helper's registered chords. Crash tests terminate only the helper they started.
param([ValidateSet('keys','toggle','crash','rgn-crash')][string[]]$Case=@('keys','toggle','crash','rgn-crash'))
$ErrorActionPreference='Stop'
$pkg=Split-Path -Parent $PSScriptRoot
$src=Join-Path $pkg 'source'
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$session=Join-Path ([IO.Path]::GetTempPath()) ('ChatGPTZen-test-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $session | Out-Null
$exe=Join-Path $session 'Acceptance.exe'
if (Get-Process -Name ChatGPTZen -ErrorAction SilentlyContinue) { throw 'Exit the resident Zen helper before using this optional exclusive hotkey test.' }
& "$fw\csc.exe" /nologo /codepage:65001 /target:exe /platform:x64 /optimize+ "/out:$exe" /r:System.Drawing.dll /r:System.Xml.dll "/r:$fw\WPF\WindowsBase.dll" "/r:$fw\WPF\UIAutomationClient.dll" "/r:$fw\WPF\UIAutomationTypes.dll" (Join-Path $PSScriptRoot 'LiveAcceptance.cs') (Join-Path $src 'Native.cs') (Join-Path $src 'Layout.cs') (Join-Path $src 'Recovery.cs')
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
Write-Host "Results will be written to $session"
Write-Host 'Switch to the fullscreen ChatGPT conversation now. Tests begin in five seconds.'
Start-Sleep -Seconds 5
foreach($c in $Case){& $exe (Join-Path $pkg 'ChatGPTZen.exe') $session $c;if($LASTEXITCODE -ne 0){throw "Live test did not pass: $c"};Start-Sleep -Milliseconds 750}
