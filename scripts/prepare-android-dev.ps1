param(
    [switch]$SkipAndroidForwarding
)

$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$liveUri = 'http://127.0.0.1:5045/health/live'
$readyUri = 'http://127.0.0.1:5045/health/ready'

function Test-ApiEndpoint([string]$Uri) {
    try {
        $status = (& curl.exe --silent --output NUL --write-out '%{http_code}' --max-time 3 $Uri)
        return $LASTEXITCODE -eq 0 -and $status -eq '200'
    } catch {
        return $false
    }
}

if (-not (Test-ApiEndpoint $readyUri)) {
    if (Test-ApiEndpoint $liveUri) {
        throw 'Mandai API is running, but its database readiness check failed at /health/ready.'
    }

    $dotnet = (Get-Command dotnet -ErrorAction Stop).Source
    $logDirectory = Join-Path $root '.dart_tool'
    New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
    $stdoutLog = Join-Path $logDirectory 'mandai-api.stdout.log'
    $stderrLog = Join-Path $logDirectory 'mandai-api.stderr.log'

    $randomBytes = New-Object byte[] 32
    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($randomBytes)
    } finally {
        $random.Dispose()
    }
    $env:Jwt__SigningKey = [Convert]::ToBase64String($randomBytes)
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:Auth__EnableDevelopmentOtp = 'true'
    $env:Sms__Mode = 'LogOnly'

    $arguments = @(
        'run',
        '--project', 'api\Mandai.Api\Mandai.Api.csproj',
        '--no-build',
        '--no-launch-profile',
        '--urls', 'http://127.0.0.1:5045'
    )
    $apiProcess = Start-Process -FilePath $dotnet `
        -ArgumentList $arguments `
        -WorkingDirectory $root `
        -RedirectStandardOutput $stdoutLog `
        -RedirectStandardError $stderrLog `
        -PassThru

    $deadline = (Get-Date).AddSeconds(90)
    while ((Get-Date) -lt $deadline -and -not (Test-ApiEndpoint $readyUri)) {
        $apiProcess.Refresh()
        if ($apiProcess.HasExited) {
            break
        }
        Start-Sleep -Seconds 2
    }

    if (-not (Test-ApiEndpoint $readyUri)) {
        $details = @()
        if (Test-Path $stderrLog) {
            $details += Get-Content $stderrLog -Tail 20
        }
        if (Test-Path $stdoutLog) {
            $details += Get-Content $stdoutLog -Tail 20
        }
        throw "Mandai API failed to become ready on port 5045. Logs: $($details -join [Environment]::NewLine)"
    }
}

if (-not $SkipAndroidForwarding) {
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
    & $adb -s $serial reverse tcp:5045 tcp:5045
    if ($LASTEXITCODE -ne 0) {
        throw "Could not configure ADB reverse forwarding for device $serial."
    }

    $rules = @(& $adb -s $serial reverse --list)
    if (-not ($rules | Where-Object { $_ -match 'tcp:5045\s+tcp:5045$' })) {
        throw "ADB reverse forwarding was not confirmed for device $serial."
    }

    Write-Output "Mandai API is healthy and forwarded to Android device $serial."
} else {
    Write-Output 'Mandai API is healthy on http://127.0.0.1:5045.'
}
