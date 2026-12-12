# Runs the project in Unity batch mode without opening the editor window.
#   powershell -ExecutionPolicy Bypass -File tools\unity-batch.ps1 -Mode import     # import + compile, check the log for errors
#   powershell -ExecutionPolicy Bypass -File tools\unity-batch.ps1 -Mode editmode   # EditMode tests  -> Logs\editmode-results.xml
#   powershell -ExecutionPolicy Bypass -File tools\unity-batch.ps1 -Mode playmode   # PlayMode tests  -> Logs\playmode-results.xml
#   powershell -ExecutionPolicy Bypass -File tools\unity-batch.ps1 -Mode screens    # screenshots of both scenes -> Logs\screens\*.png
#   powershell -ExecutionPolicy Bypass -File tools\unity-batch.ps1 -Mode build      # Windows build   -> Builds\Windows\BrainAnatomyVR.exe
param(
    [ValidateSet('import', 'editmode', 'playmode', 'screens', 'build', 'tidy', 'hall')]
    [string]$Mode = 'import',
    [string]$UnityVersion = '6000.6.6f1'
)

$project = Split-Path -Parent $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"
if (-not (Test-Path $unity)) {
    Write-Error "Unity $UnityVersion not found at $unity. Install it with Unity Hub."
    exit 1
}

New-Item -ItemType Directory -Force (Join-Path $project 'Logs') | Out-Null
$log = Join-Path $project "Logs\batch-$Mode.log"
$arguments = @('-batchmode', '-projectPath', $project, '-logFile', $log)

switch ($Mode) {
    'import'   { $arguments += '-quit' }
    'editmode' { $arguments += @('-runTests', '-testPlatform', 'EditMode', '-testResults', (Join-Path $project 'Logs\editmode-results.xml')) }
    'playmode' { $arguments += @('-runTests', '-testPlatform', 'PlayMode', '-testResults', (Join-Path $project 'Logs\playmode-results.xml')) }
    'screens'  { $arguments += @('-runTests', '-testPlatform', 'PlayMode', '-testCategory', 'Screenshots', '-testResults', (Join-Path $project 'Logs\screens-results.xml')) }
    'build'    { $arguments += @('-quit', '-executeMethod', 'BrainLabBuild.BuildWindows') }
    'tidy'     { $arguments += @('-quit', '-executeMethod', 'BrainLabProjectTidy.Run') }
    'hall'     { $arguments += @('-quit', '-executeMethod', 'BrainLabHallLayout.Apply') }
}

Write-Host "Unity $Mode started, log: $log"
$process = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru -NoNewWindow
Write-Host "Unity $Mode finished with exit code $($process.ExitCode)"
Select-String -Path $log -Pattern 'error CS|Exception|Tests? (passed|failed)|Build (succeeded|failed)' | Select-Object -Last 40 | ForEach-Object { $_.Line }
exit $process.ExitCode
