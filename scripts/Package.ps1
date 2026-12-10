# Creates a portable Windows ZIP from an explicit list of files.
param(
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+(?:-[a-zA-Z0-9.-]+)?$')]
    [string]$Version = '0.1.0',
    [string]$OutputDirectory,
    [string]$BinaryPath
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repo 'dist' }
if (-not $BinaryPath) {
    & (Join-Path $repo 'source\Build.ps1') | Out-Host
    $BinaryPath = Join-Path $repo 'ChatGPTZen.exe'
}
$binary = (Resolve-Path -LiteralPath $BinaryPath).Path
[void][IO.Directory]::CreateDirectory($OutputDirectory)
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$name = "ChatGPT-Zen-v$Version-windows-x64.zip"
$zipPath = Join-Path $out $name
$sumPath = "$zipPath.sha256"
if ((Test-Path -LiteralPath $zipPath) -or (Test-Path -LiteralPath $sumPath)) { throw 'An output already exists. Choose a new output directory.' }
$files = [ordered]@{
    'ChatGPTZen.exe' = $binary
    'settings.ini' = (Join-Path $repo 'settings.ini')
    'Restore.cmd' = (Join-Path $repo 'Restore.cmd')
    'Quit.cmd' = (Join-Path $repo 'Quit.cmd')
    'LICENSE' = (Join-Path $repo 'LICENSE')
    'README.txt' = (Join-Path $repo 'docs\portable.txt')
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$utf8 = New-Object Text.UTF8Encoding($false)
$output = [IO.File]::Open($zipPath, 'CreateNew', 'ReadWrite', 'None')
try {
    $archive = New-Object IO.Compression.ZipArchive($output, [IO.Compression.ZipArchiveMode]::Create, $true)
    try {
        $hashes = foreach ($f in $files.GetEnumerator()) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $f.Value, "ChatGPT-Zen/$($f.Key)", [IO.Compression.CompressionLevel]::Optimal)
            "$((Get-FileHash -LiteralPath $f.Value -Algorithm SHA256).Hash.ToLowerInvariant())  $($f.Key)"
        }
        $entry = $archive.CreateEntry('ChatGPT-Zen/SHA256SUMS.txt')
        $stream = $entry.Open()
        try {
            $bytes = $utf8.GetBytes(($hashes -join "`n") + "`n")
            $stream.Write($bytes, 0, $bytes.Length)
        } finally { $stream.Dispose() }
    } finally { $archive.Dispose() }
} finally { $output.Dispose() }
$digest = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText($sumPath, "$digest  $name`n", $utf8)
Write-Output $zipPath, $sumPath
