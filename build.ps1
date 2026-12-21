$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$coreGz = "$PSScriptRoot\res\zteonu.exe.gz"
if (-not (Test-Path $coreGz)) {
    throw "Embedded core not found at $coreGz"
}

New-Item -ItemType Directory -Path "$PSScriptRoot\dist" -Force | Out-Null
$outExe = "$PSScriptRoot\dist\ZteOnu.Windows.exe"

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /utf8output `
    /win32manifest:"$PSScriptRoot\app.manifest" `
    /win32icon:"$PSScriptRoot\app.ico" `
    /resource:"$coreGz",ZteOnuWindows.zteonu.exe.gz `
    /out:$outExe `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    "$PSScriptRoot\src\I18n.cs" `
    "$PSScriptRoot\src\ZteRunner.cs" `
    "$PSScriptRoot\src\MainForm.cs" `
    "$PSScriptRoot\src\Program.cs"

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Get-Item $outExe | Select-Object FullName, Length
