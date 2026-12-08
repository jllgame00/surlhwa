param([ValidateSet(720,1080)][int]$Height=720)
$ErrorActionPreference='Stop'
$productionPath=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$directory=Join-Path $productionPath ('Validation/PixelCoreV0/Workbench/'+$Height)
$temporary=Join-Path $productionPath 'Temp/VisualRenewalV0/Workbench'
$executable=Join-Path $temporary 'SurlhwaV0.exe'
$log=Join-Path $temporary ('player-'+$Height+'.log')
New-Item -ItemType Directory -Path $directory -Force | Out-Null
$width=[int]($Height*16/9)
$arguments=@('-force-d3d11','-popupwindow','-screen-fullscreen','0','-screen-width',$width,'-screen-height',$Height,
    '-logFile',('"'+$log+'"'),'-v0-study-capture',('"'+$directory+'"'))
$timer=[Diagnostics.Stopwatch]::StartNew()
# The interactive study must present a real swapchain; a hidden client produced zero RGBA on D3D11.
$player=Start-Process -FilePath $executable -ArgumentList $arguments -WindowStyle Normal -PassThru
$peak=[long]0
while(-not $player.WaitForExit(200)){
    $player.Refresh()
    $peak=[Math]::Max($peak,$player.PeakWorkingSet64)
    $fault=(Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern 'Exception:|PlayerLoop.*Error' -Quiet)
    if($fault -or $timer.Elapsed.TotalSeconds -gt 90){
        if(!$player.HasExited){$player.Kill();$player.WaitForExit()}
        throw "Study failed; inspect $log"
    }
}
$timer.Stop()
$receipt=Join-Path $directory 'checks.json'
if($player.ExitCode -ne 0 -or !(Test-Path $receipt)){throw "Missing check receipt or player exit $($player.ExitCode)."}
if((Get-Item -LiteralPath $receipt).LastWriteTimeUtc -lt [DateTime]::UtcNow.AddSeconds(-$timer.Elapsed.TotalSeconds-1)){throw 'Receipt predates this run.'}
$checks=Get-Content $receipt -Raw | ConvertFrom-Json
if($checks.width -ne $width -or $checks.height -ne $Height){throw "Requested and actual backbuffer dimensions differ."}
[ordered]@{width=$width;height=$Height;peakWorkingSetBytes=$peak;elapsedSeconds=[Math]::Round($timer.Elapsed.TotalSeconds,2);
    exitCode=$player.ExitCode; executableSha256=(Get-FileHash $executable -Algorithm SHA256).Hash;
    studyAssemblySha256=(Get-FileHash (Join-Path $temporary 'SurlhwaV0_Data/Managed/Assembly-CSharp.dll') -Algorithm SHA256).Hash
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $directory 'run.json') -Encoding UTF8
