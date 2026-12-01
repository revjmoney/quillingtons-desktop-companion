param([string]$Shots)
$exe = Join-Path $env:TEMP "quill_tests_$PID.exe"
& "$PSScriptRoot\Build.ps1" -Test -OutExe $exe
& "$PSScriptRoot\Pack.ps1" -Folder "$PSScriptRoot\characters\doorstop" -Out "$exe.doorstop"
if ($Shots) { & $exe "$exe.doorstop" $PSScriptRoot $Shots } else { & $exe "$exe.doorstop" $PSScriptRoot }
$code = $LASTEXITCODE
Remove-Item $exe, "$exe.doorstop"
exit $code
