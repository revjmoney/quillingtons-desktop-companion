# Turns a character folder into a .companion file, or a folder of clips with voice.txt into a .voice file.
param([Parameter(Mandatory=$true)][string]$Folder, [string]$Out)
$ErrorActionPreference = 'Stop'
$Folder = (Resolve-Path $Folder).Path
if (-not $Out) {
    $ext = if (Test-Path "$Folder\voice.txt") { '.voice' } else { '.companion' }
    $Out = Join-Path (Get-Location).Path ((Split-Path $Folder -Leaf) + $ext)
}
Add-Type -AssemblyName System.IO.Compression
$fs = [IO.File]::Create($Out)
$zip = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($f in Get-ChildItem $Folder -File | Where-Object { '.txt', '.png', '.wav', '.mp3' -contains $_.Extension }) {
        $s = $zip.CreateEntry($f.Name).Open(); $b = [IO.File]::ReadAllBytes($f.FullName); $s.Write($b, 0, $b.Length); $s.Dispose()
    }
} finally { $zip.Dispose(); $fs.Dispose() }
"Packed $Out"
