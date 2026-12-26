$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$fx  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

# Stop running instance if locked
Get-Process -Name "TinhLaiSuatVay" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /utf8output `
    /codepage:65001 `
    /win32icon:"$dir\app.ico" `
    /out:"$dir\TinhLaiSuatVay.exe" `
    /reference:"$wpf\PresentationFramework.dll" `
    /reference:"$wpf\PresentationCore.dll" `
    /reference:"$wpf\WindowsBase.dll" `
    /reference:"$fx\System.Xaml.dll" `
    /reference:"$fx\System.dll" `
    /reference:"$fx\System.Core.dll" `
    /reference:"$fx\System.Xml.dll" `
    "$dir\AssemblyInfo.cs" `
    "$dir\LoanModels.cs" `
    "$dir\AccountStore.cs" `
    "$dir\CustomerStore.cs" `
    "$dir\LunarCalendarVi.cs" `
    "$dir\AdvisoryExporter.cs" `
    "$dir\ScheduleWindow.cs" `
    "$dir\BankingToolsWindow.cs" `
    "$dir\CustomerWindow.cs" `
    "$dir\PresentationWindow.cs" `
    "$dir\LunarAlarmWindow.cs" `
    "$dir\LoginWindow.cs" `
    "$dir\AccountManagementWindow.cs" `
    "$dir\ContactWindow.cs" `
    "$dir\MainWindow.cs" `
    "$dir\Program.cs"

if ($LASTEXITCODE -ne 0) {
    throw "Compile failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $dir\TinhLaiSuatVay.exe"
