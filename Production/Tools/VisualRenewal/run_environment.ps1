param([string]$Unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.7f1/Editor/Unity.exe')
$ErrorActionPreference = 'Stop'
$production = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$source = Join-Path $production 'Validation/Evidence/rc-performance-1080-20261121-01/checkpoints/prince-intro-First/slot1'
if (!(Test-Path (Join-Path $source 'current.json'))) { throw 'The earned Prince intro checkpoint is required.' }
$run = Join-Path $production ('Temp/pixelcore-env-' + [guid]::NewGuid().ToString('N'))
$slot = New-Item -ItemType Directory -Path (Join-Path $run 'save/slot1') -Force
Copy-Item -LiteralPath (Join-Path $source 'current.json'),(Join-Path $source 'previous.json') -Destination $slot
$arguments = @('-batchmode','-force-d3d11','-projectPath',(Join-Path $production 'Unity'),
    '-executeMethod','Surlhwa.VisualRenewalV0.Editor.EnvironmentCapture.Run',
    '-campaignSaveRoot',(Join-Path $run 'save'),'-campaignHistoryRoot',(Join-Path $run 'history'),
    '-logFile',(Join-Path $run 'unity.log'))
$process = Start-Process -FilePath $Unity -WindowStyle Hidden -PassThru -ArgumentList ($arguments | ForEach-Object { '"' + $_ + '"' })
Write-Output "Unity PID $($process.Id), log $run/unity.log"
if (!$process.WaitForExit(300000)) { $process.Kill(); throw "Timed out capturing the representative environment. Inspect $run/unity.log" }
exit $process.ExitCode
