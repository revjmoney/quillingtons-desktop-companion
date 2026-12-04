param([string]$OutExe = "$PSScriptRoot\Quillington.exe", [switch]$Test)
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$tmp = Join-Path $env:TEMP "quill_build_$PID"
New-Item -ItemType Directory -Force $tmp | Out-Null
try {
    & "$PSScriptRoot\Pack.ps1" -Folder "$PSScriptRoot\characters\quillington" -Out "$tmp\quillington.companion"
    $src = @(Get-ChildItem "$PSScriptRoot\src" -Filter *.cs | ForEach-Object { $_.FullName })
    $opt = @('/nologo', '/warn:4', '/optimize+', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.IO.Compression.dll', "/r:$fw\WPF\System.Speech.dll", "/res:$tmp\quillington.companion,quillington.companion", "/out:$OutExe")
    $opt += "/resource:$PSScriptRoot\assets\icon.ico,icon.ico"
    if ($Test) { $opt += '/target:exe', '/main:Tests'; $src += "$PSScriptRoot\tests\Tests.cs" }
    else { $opt += '/target:winexe', '/main:Program', "/win32icon:$PSScriptRoot\assets\icon.ico" }
    & "$fw\csc.exe" $opt $src
    if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }
} finally { Remove-Item -Recurse -Force $tmp }
"Built $OutExe"
