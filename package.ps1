param([string]$Compiler="$PSScriptRoot\build\iscc\ISCC.exe")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& .\build.ps1
$app=Get-Item build\PeripheralBatteryTray.exe
if($app.VersionInfo.FileVersion -ne '0.3.0.0'){throw 'Version mismatch'}
$b=[IO.File]::ReadAllBytes($app.FullName)
if([BitConverter]::ToUInt16($b,([BitConverter]::ToInt32($b,60)+4)) -ne 0x8664){throw 'Not AMD64'}
& $Compiler /Qp installer\tray.iss
if($LASTEXITCODE){throw 'Inno Setup failed'}
Compress-Archive -Path $app.FullName,LICENSE,THIRD_PARTY_NOTICES -DestinationPath dist\PeripheralBatteryTray-portable-x64.zip -Force
Get-ChildItem dist\PeripheralBatteryTray-Setup-x64.exe,dist\PeripheralBatteryTray-portable-x64.zip | ForEach-Object {
  (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$_.Name
} | Set-Content dist\SHA256SUMS.txt -Encoding ascii
Get-Content dist\SHA256SUMS.txt
& .\tests\icons.ps1
