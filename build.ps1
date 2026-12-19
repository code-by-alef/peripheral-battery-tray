$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory build,dist -Force | Out-Null
function Compile([string]$name,[string[]]$sources,[string]$kind='exe'){
 & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /unsafe /optimize+ /platform:x64 /target:$kind /out:build\$name.exe /r:System.Web.Extensions.dll @sources
 if($LASTEXITCODE){throw "Build failed: $name"}
}
Compile Probe @('src\Hid.cs','tests\Probe.cs')
Compile PeripheralBatteryTray @('src\*.cs') winexe
Compile Tests @('src\Hid.cs','src\Core.cs','tests\Tests.cs')
& .\build\Tests.exe
if($LASTEXITCODE){throw 'Tests failed'}
