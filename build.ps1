$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory build,dist -Force | Out-Null
function Compile([string]$name,[string[]]$sources,[string]$kind='exe'){
 & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /unsafe /optimize+ /platform:x64 /target:$kind /out:build\$name.exe /r:System.Web.Extensions.dll /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Collections.dll /r:"$env:windir\System32\WinMetadata\Windows.Foundation.winmd" /r:"$env:windir\System32\WinMetadata\Windows.Devices.winmd" /r:"$env:windir\System32\WinMetadata\Windows.Storage.winmd" @sources
 if($LASTEXITCODE){throw "Build failed: $name"}
}
Compile Probe @('src\Hid.cs','tests\Probe.cs')
Compile PeripheralBatteryTray @('src\*.cs','/win32icon:assets\PeripheralBatteryTray.ico') winexe
Compile Tests @('src\Hid.cs','src\Core.cs','tests\Tests.cs')
& .\build\Tests.exe
if($LASTEXITCODE){throw 'Tests failed'}
if($env:PBT_HARDWARE_BUILD -eq 'yes'){
 Compile ChargeStudy @('src\Hid.cs','tests\ChargeStudy.cs')
 Compile HardwareSmoke @('src\*.cs','tests\PanelSmoke.cs','/main:HardwareSmoke') winexe
}
Compile Presentation @('src\*.cs','tests\Presentation.cs','/main:Presentation')
& .\build\Presentation.exe
if($LASTEXITCODE){throw 'Presentation tests failed'}
