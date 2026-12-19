param([int]$ProcessId,[string]$File='open')
$p=Get-Process -Id $ProcessId
$t=[Diagnostics.Stopwatch]::StartNew()
$last=$p.CPU
$prev=0
while($t.Elapsed.TotalSeconds -lt 305 -and !$p.HasExited){
 Start-Sleep -Seconds 5
 $p.Refresh()
 if($p.HasExited){break}
 $now=$t.Elapsed.TotalSeconds
 $cpu=($p.CPU-$last)*100/($now-$prev)/[Environment]::ProcessorCount
 $last=$p.CPU
 $prev=$now
 [pscustomobject]@{s=$now;cpu=$cpu;ws=$p.WorkingSet64/1MB;private=$p.PrivateMemorySize64/1MB;handles=$p.HandleCount} | Export-Csv "build/$File.csv" -Append -NoTypeInformation
}
