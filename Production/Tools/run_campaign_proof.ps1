param(
 [Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_.-]+$')][string]$EvidenceName,
 [ValidateSet(720,1080)][int]$Height=720,
 [ValidateSet(2,3,4,5,6,7)][int]$Act=3,
 [ValidateSet('New','Prior','Legacy','Checkpoint')][string]$Start='New',
 [string]$CheckpointRoot='',
 [switch]$FailHanky,
 [switch]$QuixoteMismatch,
 [switch]$FailFrench,
 [switch]$HamletMismatch,
 [switch]$FaustMismatch,
 [switch]$FailLastWord,
 [switch]$SimCheongMismatch,
 [switch]$EarlyLastWord,
 [switch]$OdysseusMismatch,
 [switch]$Media,
 [switch]$FinalCandidate,
 [switch]$VisualRenewal,
 [ValidatePattern('^DirectQ1-[A-Za-z0-9-]+$')][string]$DirectBuild,
 [switch]$DetailedMedia,
 [switch]$SeekChoice,
 [switch]$Performance,
 [switch]$LiveTiming,
 [ValidateRange(60,7200)][int]$TimeoutSeconds=1800
)
$ErrorActionPreference='Stop'
if($DirectBuild){$VisualRenewal=$true}
if($VisualRenewal){$FinalCandidate=$true}
if($LiveTiming -and (-not $VisualRenewal -or -not $Performance -or $Start -ne 'Checkpoint' -or $SeekChoice -or
    $FailHanky -or $FailFrench -or $FailLastWord -or $EarlyLastWord -or $QuixoteMismatch -or $HamletMismatch -or
    $FaustMismatch -or $SimCheongMismatch -or $OdysseusMismatch)){
 throw 'Live timing requires an isolated Visual Renewal performance checkpoint without a proof scenario.'
}
if(($FinalCandidate -or $DetailedMedia -or $SeekChoice) -and $Act -ne 7){throw 'Final presentation evidence uses the complete ACT 7 campaign.'}
if($Performance -and ($Media -or $DetailedMedia -or -not $FinalCandidate)){throw 'Performance requires the final candidate without motion/audio capture.'}
if($Act -eq 2 -and ($Start -eq 'Prior' -or $QuixoteMismatch)){throw 'ACT 2 uses Legacy or Checkpoint; Quixote is ACT 3 only.'}
if($FailHanky -and $QuixoteMismatch){throw 'Use separate runs for required discovery retry and Quixote mismatch.'}
if(($FailFrench -or $HamletMismatch) -and $Act -ne 4){throw 'French discovery and Hamlet mismatch require ACT 4.'}
if(($FailFrench -or $HamletMismatch) -and ($FailHanky -or $QuixoteMismatch)){throw 'Keep ACT 4 fixtures separate from earlier ACT fixtures.'}
if($FaustMismatch -and ($Act -ne 5 -or $FailFrench -or $HamletMismatch -or $FailHanky -or $QuixoteMismatch)){throw 'Faust mismatch is a separate ACT 5 fixture.'}
if(($FailLastWord -or $SimCheongMismatch) -and ($Act -ne 6 -or $FailFrench -or $HamletMismatch -or $FailHanky -or $QuixoteMismatch -or $FaustMismatch)){throw 'Last Word retry and SimCheong mismatch require their ACT 6 fixture.'}
if($EarlyLastWord -and ($Act -ne 6 -or $FailLastWord -or $SimCheongMismatch -or $FailFrench -or $HamletMismatch -or $FailHanky -or $QuixoteMismatch -or $FaustMismatch)){throw 'Early Last Word is an exclusive ACT 6 fixture.'}
if($OdysseusMismatch -and ($Act -ne 7 -or $FailLastWord -or $SimCheongMismatch -or $EarlyLastWord -or $FailFrench -or $HamletMismatch -or $FailHanky -or $QuixoteMismatch -or $FaustMismatch)){throw 'Odysseus mismatch is an exclusive ACT 7 fixture.'}
$productionPath=Split-Path $PSScriptRoot -Parent
$outputPath=Join-Path $productionPath "Validation/Evidence/$EvidenceName"
$executablePath=Join-Path $productionPath "Validation/Builds/Act${Act}Production/SurlhwaAct${Act}.exe"
if($FinalCandidate){$executablePath=Join-Path $productionPath 'Validation/Builds/FinalProduction/SurlhwaFinal.exe'}
$candidateArgs=@();if($FinalCandidate){$candidateArgs=@('--final-candidate')}
if($VisualRenewal){
 $executablePath=Join-Path $productionPath 'Validation/Builds/VisualRenewal/SurlhwaVisualRenewal.exe'
 $candidateArgs+='--visual-renewal'
}
if($DirectBuild){
 $executablePath=Join-Path $productionPath "Validation/Builds/$DirectBuild/Surlhwa.exe"
 $candidateArgs+=@('--direct-build',$DirectBuild)
}
$validator=Join-Path $PSScriptRoot 'verify_campaign_proof.py'
if(-not(Test-Path -LiteralPath $executablePath)){throw 'Build the selected campaign Player before running the proof.'}
if(Test-Path -LiteralPath $outputPath){throw "Preserve existing evidence: $outputPath"}
if($Start -eq 'New' -and $CheckpointRoot){throw 'New runs cannot take a checkpoint.'}
if($Start -ne 'New'){
 if(-not $CheckpointRoot){throw 'Continue requires an actually earned checkpoint root containing slot1/current.json.'}
 $checkpointPath=(Resolve-Path -LiteralPath $CheckpointRoot).Path
 if(-not(Test-Path -LiteralPath (Join-Path $checkpointPath 'slot1/current.json'))){throw 'No actual published current checkpoint.'}
}
New-Item -ItemType Directory -Path $outputPath | Out-Null
$savePath=Join-Path $outputPath 'save'
New-Item -ItemType Directory -Path $savePath | Out-Null
$historyPath=Join-Path $outputPath 'history'
$legacyPath=Join-Path $historyPath 'campaign-act1'
$priorNamespace='campaign-through-act-{0:D2}' -f ($Act-1)
$priorPath=Join-Path $historyPath $priorNamespace
New-Item -ItemType Directory -Path $legacyPath | Out-Null
foreach($historyAct in 2..([Math]::Max(2,$Act-1))){
 New-Item -ItemType Directory -Path (Join-Path $historyPath ('campaign-through-act-{0:D2}' -f $historyAct)) | Out-Null
}
if($Start -ne 'New'){
 $originPath=Join-Path $outputPath 'origin'
 $originSlot=Join-Path $originPath 'slot1'
 New-Item -ItemType Directory -Path $originSlot | Out-Null
 $hashes=[ordered]@{}
 foreach($generation in @('current.json','previous.json')){
  $source=Join-Path $checkpointPath "slot1/$generation"
  if(Test-Path -LiteralPath $source){
   $hashes[$generation]=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant()
   Copy-Item -LiteralPath $source -Destination (Join-Path $originSlot $generation)
  }
 }
 [ordered]@{source=$checkpointPath;files=$hashes;kind=$Start;note='Byte-identical copies of actual published generations; no constructed campaign state.'}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $outputPath 'checkpoint-origin.json') -Encoding utf8
 if($Start -eq 'Checkpoint'){
  $saveSlot=Join-Path $savePath 'slot1'
  New-Item -ItemType Directory -Path $saveSlot | Out-Null
  foreach($generation in $hashes.Keys){Copy-Item -LiteralPath (Join-Path $originSlot $generation) -Destination (Join-Path $saveSlot $generation)}
 }
}
if($Start -eq 'Prior' -or $Start -eq 'Legacy'){
 $historySlot=Join-Path $(if($Start -eq 'Prior'){$priorPath}else{$legacyPath}) 'slot1'
 New-Item -ItemType Directory -Path $historySlot | Out-Null
 foreach($generation in $hashes.Keys){Copy-Item -LiteralPath (Join-Path $originSlot $generation) -Destination (Join-Path $historySlot $generation)}
}
$fixture=if($Start -eq 'New'){'open'}else{'continue'}
if($FailHanky){$fixture=if($Start -eq 'New'){'hanky-retry'}else{'continue-hanky-retry'}}
if($QuixoteMismatch){$fixture=if($Start -eq 'New'){'quixote-mismatch'}else{'continue-quixote-mismatch'}}
if($FailFrench){$fixture+='-french-retry'}
if($HamletMismatch){$fixture+='-hamlet-mismatch'}
if($FaustMismatch){$fixture+='-faust-mismatch'}
if($FailLastWord){$fixture+='-last-word-retry'}
if($SimCheongMismatch){$fixture+='-simcheong-mismatch'}
if($EarlyLastWord){$fixture+='-early-last-word'}
if($OdysseusMismatch){$fixture+='-odysseus-mismatch'}
$width=[int]($Height*16/9)
$arguments=@('-force-d3d11','-screen-fullscreen','0','-screen-width',[string]$width,'-screen-height',[string]$Height,
 '-campaignEvidenceRoot',$outputPath,'-campaignSaveRoot',$savePath)
if($LiveTiming){
 $fixture='live-timing'
 $tier='External controls, normal camera. Supplemental timing only.'
}else{
 $arguments+=@('-campaignProof',$fixture)
 $tier='Simulated production InputSystem; actual Player camera/UI rendering; NOT native OS input'
}
$arguments+=@('-logFile',(Join-Path $outputPath 'Player.log'))
if(-not $Performance){$arguments=@('-batchmode')+$arguments}
$buffered=$DirectBuild -and -not ($Performance -or $Media -or $DetailedMedia)
if($buffered){
 # Keep periodic observation.json writes out of timed gestures. The probe adds sustained room samples.
 $arguments+=@('-campaignPerformanceRoot',$outputPath)
 $tier='Simulated production InputSystem in batchmode, camera readback at checkpoints. No OS input or foreground measurement.'
 if(-not $PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=3600}
}
$arguments+=@('-campaignHistoryRoot',$historyPath,'-campaignLegacySaveRoot',$legacyPath)
if($Media){$arguments+=@('-campaignMedia','1')}
if($DetailedMedia){$arguments+=@('-campaignDetailedMedia','1')}
if($FinalCandidate){$arguments+=@('-campaignFinalCandidate','1')}
if($SeekChoice){$arguments+=@('-campaignPrinceChoice','seek')}
if($Performance){
 $arguments+=@('-campaignPerformance','1','-campaignPerformanceRoot',$outputPath)
 $hostInfo=[ordered]@{observedUtc=[DateTime]::UtcNow.ToString('o');errors=@();note='Read-only host inventory; no power, driver or quality setting changes.'}
 foreach($query in @(
  @{key='cpu';class='Win32_Processor';fields=@('Name','NumberOfCores','NumberOfLogicalProcessors','MaxClockSpeed')},
  @{key='os';class='Win32_OperatingSystem';fields=@('Caption','Version','BuildNumber','TotalVisibleMemorySize','FreePhysicalMemory')},
  @{key='gpu';class='Win32_VideoController';fields=@('Name','DriverVersion','DriverDate','AdapterRAM')},
  @{key='storage';class='Win32_DiskDrive';fields=@('Model','MediaType','InterfaceType','Size')}
 )){
  try {$hostInfo[$query.key]=@(Get-CimInstance -ClassName $query.class | Select-Object -Property $query.fields)}
  catch {$hostInfo.errors+=($query.key+': '+$_.Exception.Message)}
 }
 try {$hostInfo['powerScheme']=(& powercfg /getactivescheme | Out-String).Trim();if($LASTEXITCODE -ne 0){throw 'Power scheme query failed.'}}
 catch {$hostInfo.errors+=('powerScheme: '+$_.Exception.Message)}
 $hostInfo | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $outputPath 'performance-host.json') -Encoding utf8
 # Observe both final Players identically. Unity can report focus before Windows gives it.
 if(-not ('SurlhwaReview.Foreground' -as [type])){
  Add-Type -Namespace SurlhwaReview -Name Foreground -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("user32.dll")] static extern System.IntPtr GetForegroundWindow();
[System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(System.IntPtr window, out uint pid);
public static bool Matches(int player) {
    uint pid;
    return GetWindowThreadProcessId(GetForegroundWindow(), out pid) != 0 && pid == player;
}
'@
 }
 $ownership=Join-Path $outputPath 'foreground.csv'
}
& python $validator inventory (Join-Path $outputPath 'inventory.json') --act $Act @candidateArgs
if($LASTEXITCODE -ne 0){throw "ACT $Act source/Player inventory failed"}
# Performance is an explicitly interactive foreground benchmark. Other proof runs remain hidden.
$launchWindowStyle=if($Performance){'Normal'}else{'Hidden'}
[ordered]@{startedUtc=[DateTime]::UtcNow.ToString('o');width=$width;height=$Height;act=$Act;start=$Start;fixture=$fixture;finalCandidate=[bool]$FinalCandidate;visualRenewal=[bool]$VisualRenewal;directBuild=$DirectBuild;windowStyle=$launchWindowStyle;executableSha256=(Get-FileHash -LiteralPath $executablePath).Hash;arguments=$arguments;tier=$tier}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $outputPath 'expected-run.json') -Encoding utf8
$quotedArguments=$arguments|ForEach-Object {'"'+($_ -replace '(\\*)"','$1$1\"' -replace '(\\+)$','$1$1')+'"'}
$foregroundLog=$null
try {
 if($Performance){
  # Keep one stream open. Avoid opening and closing a disk file on every working-set poll.
  $foregroundLog=[IO.StreamWriter]::new($ownership,$false,[Text.Encoding]::ASCII)
  $foregroundLog.WriteLine('utc,playerOwnsForeground')
  $lastOwner=$null
 }
 $playerProcess=Start-Process -FilePath $executablePath -ArgumentList $quotedArguments -WindowStyle $launchWindowStyle -PassThru
 Write-Output "ACT $Act $fixture ${Height}p PID $($playerProcess.Id)"
 $clock=[Diagnostics.Stopwatch]::StartNew();$samples=@();$timedOut=$false
 while(-not $playerProcess.HasExited){
  $playerProcess.Refresh();if(-not $playerProcess.HasExited){$samples+=$playerProcess.WorkingSet64}
  if($foregroundLog){
   $owns=[SurlhwaReview.Foreground]::Matches($playerProcess.Id)
   $foregroundLog.WriteLine([DateTime]::UtcNow.ToString('o')+','+$owns)
   if($lastOwner -ne $owns){$foregroundLog.Flush();$lastOwner=$owns}
  }
  if($clock.Elapsed.TotalSeconds -gt $TimeoutSeconds){
   $timedOut=$true
   if(-not $playerProcess.CloseMainWindow() -or -not $playerProcess.WaitForExit(15000)){
    throw "Timed out. No forced termination. Review PID $($playerProcess.Id) and evidence in $outputPath."
   }
   break
  }
  Start-Sleep -Milliseconds 500
 }
 $playerProcess.WaitForExit()
} finally {
 if($foregroundLog){$foregroundLog.Dispose()}
}
[ordered]@{exitCode=$playerProcess.ExitCode;timedOut=$timedOut;seconds=$clock.Elapsed.TotalSeconds;maxWorkingSetBytes=($samples|Measure-Object -Maximum).Maximum}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $outputPath 'process.json') -Encoding utf8
& python $validator verify-inventory (Join-Path $outputPath 'inventory.json') --act $Act @candidateArgs
if($LASTEXITCODE -ne 0){throw 'Source/Player changed during proof; preserve this attempt as incomplete evidence.'}
if($playerProcess.ExitCode -ne 0 -or $timedOut){throw "ACT $Act proof incomplete: exit $($playerProcess.ExitCode), timeout $timedOut. Evidence: $outputPath"}
if($buffered){
 $meta=Get-Content -LiteralPath (Join-Path $outputPath 'performance-metadata.json') -Encoding utf8 -Raw | ConvertFrom-Json
 if(-not ($meta.batchMode -and $meta.finalized -and $meta.samples -gt 0 -and $meta.droppedSamples -eq 0 -and $meta.evidenceProbeEnabledAtStart -eq $false)){
  throw 'Batch sampling incomplete or periodic observation still enabled.'
 }
}
if($LiveTiming){
 if($arguments -contains '-campaignProof' -or (Test-Path (Join-Path $outputPath 'simulated-input.jsonl'))){throw 'Unexpected simulated input'}
 & python -B (Join-Path $PSScriptRoot 'summarize_campaign_performance.py') $outputPath --output (Join-Path $outputPath 'performance-summary.json')
 if($LASTEXITCODE -ne 0){throw 'Interactive timing data incomplete'}
 Write-Output "External timing collected for separate review: $outputPath"
 return
}
& python $validator verify $outputPath --act $Act @candidateArgs
if($LASTEXITCODE -ne 0){throw "ACT $Act evidence completeness failed: $outputPath"}
Write-Output "ACT $Act simulated-input proof verified: $outputPath"
