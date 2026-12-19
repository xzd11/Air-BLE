$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
New-Item -ItemType Directory -Force dist | Out-Null
$f="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$refs="Foundation","Devices","Security","Storage" | ForEach-Object {"/r:C:\Windows\System32\WinMetadata\Windows.$_.winmd"}
& "$f\csc.exe" /nologo /r:C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.InteropServices.WindowsRuntime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.InteropServices.WindowsRuntime.dll /r:$f\System.Runtime.WindowsRuntime.dll /r:C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll $refs /target:winexe /r:System.Windows.Forms.DataVisualization.dll /r:System.Security.dll /out:dist/Air-BLE.exe src\Air.cs src\Archive.cs src\Dashboard.cs src\Hour.cs src\Sensor.cs src\Trend.cs src\Ultra.cs src\Vault.cs src\View.cs /r:System.Web.Extensions.dll
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed" }
Get-FileHash dist/Air-BLE.exe
} finally { Pop-Location }

