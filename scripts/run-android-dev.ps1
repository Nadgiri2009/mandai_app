param(
    [string]$DeviceId
)

$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$prepareScript = Join-Path $PSScriptRoot 'prepare-android-dev.ps1'

& $prepareScript -SkipAndroidForwarding

$adb = (Get-Command adb -ErrorAction Stop).Source
$deviceLines = @(
    & $adb devices |
        Select-Object -Skip 1 |
        Where-Object { $_ -match '^\S+\s+device(\s|$)' }
)

if ($DeviceId) {
    $serial = $DeviceId
    if (-not ($deviceLines | Where-Object { $_ -match "^$([regex]::Escape($serial))\s+device(\s|$)" })) {
        throw "Android device '$serial' is not connected or authorized."
    }
} else {
    if ($deviceLines.Count -ne 1) {
        throw "Connect exactly one authorized Android device/emulator, or pass -DeviceId. Found $($deviceLines.Count)."
    }
    $serial = ($deviceLines[0] -split '\s+')[0]
}

$isEmulator = $serial -match '^emulator-\d+$'
if ($isEmulator) {
    $apiUrl = 'http://10.0.2.2:5045'
    Write-Output "Using Android emulator host URL $apiUrl for $serial."
} else {
    & $adb -s $serial reverse tcp:5045 tcp:5045
    if ($LASTEXITCODE -ne 0) {
        throw "Could not configure ADB reverse forwarding for device $serial."
    }
    $rules = @(& $adb -s $serial reverse --list)
    if (-not ($rules | Where-Object { $_ -match 'tcp:5045\s+tcp:5045$' })) {
        throw "ADB reverse forwarding was not confirmed for device $serial."
    }
    $apiUrl = 'http://127.0.0.1:5045'
    Write-Output "Using USB reverse URL $apiUrl for $serial."
}

$flutter = (Get-Command flutter -ErrorAction Stop).Source
& $flutter run -d $serial --dart-define="API_BASE_URL=$apiUrl"
if ($LASTEXITCODE -ne 0) {
    throw "Flutter run failed for Android device $serial."
}
