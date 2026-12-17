$ErrorActionPreference = 'Stop'

$adb = (Get-Command adb -ErrorAction Stop).Source
$deviceLines = @(
    & $adb devices |
        Select-Object -Skip 1 |
        Where-Object { $_ -match '^\S+\s+device(\s|$)' }
)

if ($deviceLines.Count -ne 1) {
    throw "Connect exactly one authorized Android device. Found $($deviceLines.Count)."
}

$serial = ($deviceLines[0] -split '\s+')[0]

try {
    $health = Invoke-WebRequest -UseBasicParsing `
        -Uri 'http://127.0.0.1:5045/health/ready' `
        -TimeoutSec 5
} catch {
    throw 'The local Mandai API is not ready on port 5045. Start it with: dotnet run --project api\Mandai.Api --launch-profile http'
}

if ($health.StatusCode -ne 200) {
    throw "The local Mandai API returned HTTP $($health.StatusCode)."
}

& $adb -s $serial reverse tcp:5045 tcp:5045
if ($LASTEXITCODE -ne 0) {
    throw "Could not configure ADB reverse forwarding for device $serial."
}

$rules = @(& $adb -s $serial reverse --list)
if (-not ($rules | Where-Object { $_ -match 'tcp:5045\s+tcp:5045$' })) {
    throw "ADB reverse forwarding was not confirmed for device $serial."
}

Write-Output "Mandai API is healthy and forwarded to Android device $serial."
Write-Output 'Run the app from Android Studio now. Re-run this script after reconnecting the device.'
