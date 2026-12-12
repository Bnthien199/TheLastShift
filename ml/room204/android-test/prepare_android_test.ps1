param(
    [Parameter(Mandatory)] [string] $TestProject,
    [Parameter(Mandatory)] [string] $Apk,
    [string] $UnityEditor = 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Unity.exe'
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$probe = [IO.Path]::GetFullPath($TestProject)
$contracts = Join-Path $probe 'Assets/Contract'
$contractAssembly = Join-Path $contracts 'TheLastShift.Runtime.asmdef'
$projectVersionPath = Join-Path $probe 'ProjectSettings/ProjectVersion.txt'
if ($probe -eq $repo) {
    throw 'Use a separate directory for the Room 204 test app.'
}
if (-not (Test-Path -LiteralPath $contractAssembly)) {
    if ((Test-Path -LiteralPath $probe) -and (Get-ChildItem -LiteralPath $probe -Force | Select-Object -First 1)) {
        throw 'Choose an empty directory or an existing Room 204 test project.'
    }
    $packages = Join-Path $probe 'Packages'
    New-Item -ItemType Directory -Path $contracts, $packages, (Split-Path -Parent $projectVersionPath) -Force | Out-Null
    Set-Content -LiteralPath $contractAssembly -Value '{"name":"TheLastShift.Runtime"}' -Encoding utf8
    Copy-Item -LiteralPath (Join-Path $repo 'ProjectSettings/ProjectVersion.txt') -Destination $projectVersionPath
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'test-packages.json') -Destination (Join-Path $packages 'manifest.json')
}
$apkPath = [IO.Path]::GetFullPath($Apk)
$projectVersion = Get-Content -LiteralPath $projectVersionPath -Raw
if ($projectVersion -notmatch '(?m)^m_EditorVersion: 6000\.5\.6f1\s*$') {
    throw 'Use the Room 204 test project with Unity 6000.5.6f1.'
}

$module = 'Assets/_TheLastShift/DeepLearning/Room204/Android'
$source = Join-Path $repo $module
$models = Join-Path $source 'Models'
$meta = Get-Content -LiteralPath (Join-Path $models 'room204_model_manifest.json') -Raw | ConvertFrom-Json
$hash = (Get-FileHash -LiteralPath (Join-Path $models 'room204_scanner.bytes')).Hash
if ($hash -ne $meta.runtimeSha256) {
    throw 'The model and its manifest have different hashes.'
}

$moduleParent = Split-Path -Parent (Join-Path $probe $module)
New-Item -ItemType Directory -Path $moduleParent -Force | Out-Null
Copy-Item -LiteralPath $source -Destination $moduleParent -Recurse -Force
$gameScripts = Join-Path $repo 'Assets/_TheLastShift/Scripts/Progression'
foreach ($name in @('ScannerLabels.cs', 'RecognitionReadout.cs')) {
    Copy-Item -LiteralPath (Join-Path $gameScripts $name) -Destination (Join-Path $contracts $name) -Force
}

$runtime = Join-Path $probe 'Assets/Room204DeviceTest'
$builder = Join-Path $runtime 'Editor'
New-Item -ItemType Directory -Path $builder -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Room204PhoneTest.cs') -Destination $runtime -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'link.xml') -Destination $runtime -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Room204PhoneBuild.cs') -Destination $builder -Force

$apkFolder = Split-Path -Parent $apkPath
New-Item -ItemType Directory -Path $apkFolder -Force | Out-Null
$log = Join-Path $apkFolder 'Unity-Android-build.log'
$priorApk = $env:ROOM204_APK_PATH
try {
    $env:ROOM204_APK_PATH = $apkPath
    $arguments = @('-batchmode', '-nographics', '-quit', '-job-worker-count', '4', '-projectPath', ('"' + $probe + '"'),
        '-buildTarget', 'Android', '-executeMethod', 'Room204PhoneBuild.Build', '-logFile', ('"' + $log + '"'))
    $player = Start-Process -FilePath $UnityEditor -WindowStyle Hidden -PassThru -Wait -ArgumentList $arguments
    if ($player.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $apkPath) -or
        -not (Select-String -LiteralPath $log -SimpleMatch 'ROOM204_ANDROID_BUILD_OK' -Quiet)) {
        throw "Unity could not build the APK. Review $log"
    }
    Get-Item -LiteralPath $apkPath
    Write-Output "Model $($meta.modelVersion)"
}
finally {
    $env:ROOM204_APK_PATH = $priorApk
}
