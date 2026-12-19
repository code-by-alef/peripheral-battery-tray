$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$test=Join-Path $PWD build\install-test
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$shortcut="$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Peripheral Battery Tray.lnk"
function ReadStartup { if(Test-Path $key){ (Get-ItemProperty $key).PeripheralBatteryTray } }
if((Test-Path $test) -or (Test-Path $shortcut) -or (ReadStartup) -or (Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PeripheralBatteryTray_is1')){throw 'Existing setup'}
foreach($iteration in 1,2){
 $p=Start-Process dist\PeripheralBatteryTray-Setup-x64.exe -ArgumentList "/VERYSILENT /NORESTART /TASKS=auto /DIR=""$test""" -Wait -PassThru -WindowStyle Hidden
 if($p.ExitCode -or !(Test-Path $shortcut) -or (ReadStartup) -ne """$test\PeripheralBatteryTray.exe"""){throw "Installation failed $iteration"}
 $link=(New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
 if($link.TargetPath -ne "$test\PeripheralBatteryTray.exe" -or $link.IconLocation.Split(',')[0] -ne "$test\PeripheralBatteryTray.ico"){throw 'Wrong Start menu icon'}
 if((Get-FileHash "$test\PeripheralBatteryTray.ico").Hash -ne (Get-FileHash assets\PeripheralBatteryTray.ico).Hash){throw 'Icon mismatch'}
 if($iteration -eq 1){'keep'|Set-Content "$test\sentinel.txt"}
 if((Get-Content "$test\sentinel.txt") -ne 'keep'){throw 'Update changed test file'}
 Write-Output "Install $iteration OK"
}
Remove-Item -LiteralPath "$test\sentinel.txt"
$p=Start-Process "$test\unins000.exe" -ArgumentList '/VERYSILENT /NORESTART' -Wait -PassThru -WindowStyle Hidden
if($p.ExitCode -or (Test-Path $shortcut) -or (ReadStartup) -or (Test-Path "$test\PeripheralBatteryTray.exe")){throw 'Uninstall failed'}
'Uninstall OK'
