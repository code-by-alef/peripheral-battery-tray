$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
Add-Type -AssemblyName System.Drawing
$ico=(Resolve-Path assets\PeripheralBatteryTray.ico).Path
$bytes=[IO.File]::ReadAllBytes($ico)
if([BitConverter]::ToUInt16($bytes,4) -ne 10){throw 'Unexpected ICO directory'}
$index=0
foreach($size in 16,20,24,32,40,48,64,96,128,256){
    $entry=6+16*$index
    $index++
    if($bytes[$entry] -ne $size%256 -or $bytes[$entry+1] -ne $size%256){throw "Wrong frame $size"}
    $offset=[BitConverter]::ToUInt32($bytes,$entry+12)
    $length=[BitConverter]::ToUInt32($bytes,$entry+8)
    if($length -eq 0 -or $offset+$length -gt $bytes.Length){throw "Broken icon frame $size"}
}
function Get-IconPixels([Drawing.Icon]$icon){
    $bmp=$icon.ToBitmap()
    try {
        $stream=[IO.MemoryStream]::new()
        try {
            $bmp.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
            [Convert]::ToBase64String($stream.ToArray())
        }finally{$stream.Dispose()}
    }finally{$bmp.Dispose()}
}
foreach($file in 'build\PeripheralBatteryTray.exe','dist\PeripheralBatteryTray-Setup-x64.exe'){
    $embedded=[Drawing.Icon]::ExtractAssociatedIcon((Resolve-Path $file).Path)
    $expected=[Drawing.Icon]::new($ico,$embedded.Width,$embedded.Height)
    try {
        if((Get-IconPixels $embedded) -ne (Get-IconPixels $expected)){throw "Unexpected embedded icon in $file"}
    }finally{$expected.Dispose();$embedded.Dispose()}
}
'PASS: ICO directory, application and setup icons'
