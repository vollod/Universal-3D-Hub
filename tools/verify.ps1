# Единая проверка проекта: сборка, тесты, скрипты, JSON.
# Используется локально и в CI (.github/workflows/verify.yml).
#
#   pwsh tools/verify.ps1                       # полная проверка + logs/build.txt
#   pwsh tools/verify.ps1 -NoTests              # только сборка
#   pwsh tools/verify.ps1 -LogPath logs/out.txt # свой путь лога

param(
    [switch]$NoTests,
    [string]$LogPath = "logs/build.txt"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$sln = Join-Path $root "Universal3DHub\Universal3DHub.sln"
$resolvedLog = if ([System.IO.Path]::IsPathRooted($LogPath)) { $LogPath } else { Join-Path $root $LogPath }
$logDir = Split-Path -Parent $resolvedLog
if ($logDir -and -not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($resolvedLog, "=== Verify started: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz') ===`n", $utf8NoBom)

function Write-LogLine {
    param([string]$Message)
    Write-Host $Message
    [System.IO.File]::AppendAllText($resolvedLog, "$Message`n", $utf8NoBom)
}

function Invoke-Logged {
    param(
        [string]$Label,
        [scriptblock]$Command
    )
    Write-LogLine $Label
    $prevPref = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = & $Command 2>&1 | Out-String
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prevPref
    }
    if ($output) {
        Write-Host $output.TrimEnd()
        [System.IO.File]::AppendAllText($resolvedLog, $output.TrimEnd() + "`n", $utf8NoBom)
    }
    if ($code -ne 0) {
        throw "$Label -> exit code $code"
    }
}

$statusLine = "STATUS: FAIL"
Push-Location $root
try {
    Invoke-Logged "== dotnet build ==" { dotnet build $sln -c Release --no-incremental -v m }

    if (-not $NoTests) {
        Invoke-Logged "== dotnet test ==" { dotnet test $sln -c Release --no-build -v q }
    }

    $python = Get-Command python -ErrorAction SilentlyContinue
    if ($null -eq $python) {
        Write-LogLine "== python не найден, проверки скриптов пропущены =="
        $statusLine = "STATUS: PASS (without python checks)"
        Write-LogLine $statusLine
        exit 0
    }

    $env:PYTHONIOENCODING = "utf-8"

    Write-LogLine "== py_compile: Scripts/*.py =="
    Get-ChildItem (Join-Path $root "Scripts\*.py") | ForEach-Object {
        $file = $_.FullName
        Invoke-Logged "  py_compile $($_.Name)" { python -m py_compile $file }
    }

    Write-LogLine "== py_compile: tools/*.py =="
    Get-ChildItem (Join-Path $root "tools\*.py") | ForEach-Object {
        $file = $_.FullName
        Invoke-Logged "  py_compile $($_.Name)" { python -m py_compile $file }
    }

    Invoke-Logged "== json ==" { python -c "import json; json.load(open('bone_mapping.json', encoding='utf-8')); print('bone_mapping.json ok')" }
    Invoke-Logged "== state ==" { python -c "import json; s=json.load(open('handoff/STATE.json', encoding='utf-8')); assert s['turn'] in ('agent','gemini'), s['turn']; print('STATE.json ok, turn=' + s['turn'])" }

    $statusLine = "STATUS: PASS"
    Write-LogLine "`nВСЁ ЗЕЛЁНОЕ"
    Write-LogLine $statusLine
}
catch {
    $statusLine = "STATUS: FAIL - $($_.Exception.Message)"
    Write-LogLine $statusLine
    throw
}
finally {
    Pop-Location
}

