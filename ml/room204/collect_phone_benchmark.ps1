[CmdletBinding()]
param(
    [string]$LogPath,
    [string]$Adb,
    [string]$Serial,
    [string]$PackageId,
    [ValidateRange(0,100)][int]$Warmup = 5,
    [string]$Output,
    [string]$AttemptsCsv
)

$ErrorActionPreference = 'Stop'
$device = $null
$os = $null
if ($LogPath) {
    $lines = Get-Content -LiteralPath $LogPath
} else {
    if (-not $Adb) {
        $command = Get-Command adb.exe -ErrorAction SilentlyContinue
        if ($command) {
            $Adb = $command.Source
        } else {
            $Adb = 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
        }
    }

    if (-not $Serial) {
        $online = @(& $Adb devices | ForEach-Object {
            if ($_ -match '^(\S+)\s+device\s*$') { $Matches[1] }
        })
        if ($LASTEXITCODE -ne 0 -or $online.Count -ne 1) {
            throw 'ADB must have one authorized Android device, or specify -Serial.'
        }
        $Serial = $online[0]
    }
    $device = (& $Adb -s $Serial shell getprop ro.product.model | Out-String).Trim()
    $os = (& $Adb -s $Serial shell getprop ro.build.version.release | Out-String).Trim()
    $logArguments = @('-s', $Serial, 'logcat', '-d', '-v', 'time')
    if ($PackageId) {
        $appPid = (& $Adb -s $Serial shell pidof $PackageId | Out-String).Trim()
        if ($appPid -notmatch '^\d+$') { throw "Open $PackageId and keep it in the foreground while collecting its log." }
        $logArguments += "--pid=$appPid"
    }
    $lines = & $Adb @logArguments -s Unity:I
    if ($LASTEXITCODE -ne 0) { throw 'ADB logcat did not finish successfully.' }
}

$culture = [Globalization.CultureInfo]::InvariantCulture
$labels = @('battery_aa', 'battery_aaa', 'cable', 'key', 'plastic_card', 'flashlight', 'other')
$powerLabels = @('battery_aa', 'battery_aaa')

function Read-Number {
    param([hashtable]$Fields, [string]$Name)
    [double]$value = 0
    if ([double]::TryParse($Fields[$Name], [Globalization.NumberStyles]::Float, $culture, [ref]$value) -and
        -not [double]::IsNaN($value) -and -not [double]::IsInfinity($value) -and $value -ge 0) { return $value }
    return $null
}

$records = @(foreach ($line in $lines) {
    if ($line -notmatch '\b(?<Event>ROOM204_DL(?:_READY|_ABORT)?)\s+(?<Body>[^\r\n]+)') { continue }
    $kind = $Matches.Event
    $fields = @{}
    foreach ($entry in [regex]::Matches($Matches.Body, '(?<Key>[a-z_]+)=(?<Value>[^\s]+)')) {
        $fields[$entry.Groups['Key'].Value] = $entry.Groups['Value'].Value
    }
    if (-not $fields.model) { continue }
    if ($kind -eq 'ROOM204_DL' -and ($fields.class -notin $labels -or $fields.accepted -notmatch '^(true|false)$')) { continue }
    [pscustomobject]@{
        Kind = $kind
        Run = $fields.run
        Model = $fields.model
        Source = $fields.source
        Backend = $fields.backend
        Expected = $fields.expected
        Predicted = $fields.class
        Accepted = if ($kind -eq 'ROOM204_DL') { $fields.accepted -eq 'true' } else { $null }
        Reason = $fields.reason
        Score = Read-Number $fields 'score'
        ModelLoadMs = Read-Number $fields 'model_load_ms'
        CameraMs = Read-Number $fields 'camera_ms'
        PreprocessMs = Read-Number $fields 'preprocess_ms'
        InferenceMs = Read-Number $fields 'inference_ms'
        EndToEndMs = Read-Number $fields 'end_to_end_ms'
        Rotation = Read-Number $fields 'rotation'
    }
})
if ($records.Count -eq 0) { throw 'There are no ROOM204_DL records in the log.' }
$last = $records[-1]
$matching = @($records | Where-Object { $_.Model -eq $last.Model -and $_.Run -eq $last.Run })
$scans = @($matching | Where-Object Kind -eq 'ROOM204_DL')
$aborted = @($matching | Where-Object Kind -eq 'ROOM204_DL_ABORT')
$startup = $matching | Where-Object Kind -eq 'ROOM204_DL_READY' | Select-Object -Last 1
$warm = @($scans | Select-Object -Skip $Warmup)
$labelled = @($scans | Where-Object Expected -in $labels)
$passedByType = @(foreach ($label in $labels) {
    $attempts = @($labelled | Where-Object Expected -eq $label)
    if ($attempts.Count -eq 0) { continue }
    [ordered]@{
        label = $label
        completed = $attempts.Count
        correctClass = @($attempts | Where-Object Predicted -eq $label).Count
        accepted = @($attempts | Where-Object Accepted).Count
    }
})
$power = @($labelled | Where-Object Expected -in $powerLabels)
$other = @($labelled | Where-Object Expected -notin $powerLabels)

function Measure-Latency {
    param([double[]]$Values)
    if ($null -eq $Values -or $Values.Length -eq 0) { return $null }
    [Array]::Sort($Values)
    [ordered]@{
        samples = $Values.Length
        p50 = $Values[[int][Math]::Ceiling($Values.Length*.50)-1]
        p95 = $Values[[int][Math]::Ceiling($Values.Length*.95)-1]
    }
}

$json = [ordered]@{
    deviceModel = $device
    androidRelease = $os
    modelVersion = $last.Model
    run = $last.Run
    captureSource = $last.Source
    backend = $startup.Backend
    source = $(if ($LogPath) {'log file'} else {'ADB device'})
    coldModelLoadMs = $startup.ModelLoadMs
    completedScans = $scans.Count
    interruptedScans = $aborted.Count
    unlabelledScans = $scans.Count - $labelled.Count
    powerPassed = @($power | Where-Object Accepted).Count
    powerSamples = $power.Count
    wrongPassed = @($other | Where-Object Accepted).Count
    wrongSamples = $other.Count
    byExpectedLabel = $passedByType
    warmupDiscarded = [Math]::Min($Warmup, $scans.Count)
    measuredSamples = $warm.Count
    cameraMs = Measure-Latency -Values @($warm | ForEach-Object CameraMs | Where-Object { $null -ne $_ })
    preprocessMs = Measure-Latency -Values @($warm | ForEach-Object PreprocessMs | Where-Object { $null -ne $_ })
    inferenceMs = Measure-Latency -Values @($warm | ForEach-Object InferenceMs | Where-Object { $null -ne $_ })
    endToEndMs = Measure-Latency -Values @($warm | ForEach-Object EndToEndMs | Where-Object { $null -ne $_ })
} | ConvertTo-Json -Depth 6
if ($Output) { [IO.File]::WriteAllText([IO.Path]::GetFullPath($Output),$json,[Text.UTF8Encoding]::new($false)) }
if ($AttemptsCsv) {
    $matching | Where-Object Kind -ne 'ROOM204_DL_READY' | Export-Csv -LiteralPath $AttemptsCsv -NoTypeInformation -Encoding utf8
}
$json
