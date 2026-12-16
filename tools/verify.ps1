# Единая проверка проекта: сборка, тесты, скрипты, JSON.
# Используется локально и в CI (.github/workflows/verify.yml).
#
#   pwsh tools/verify.ps1            # полная проверка
#   pwsh tools/verify.ps1 -NoTests   # только сборка

param(
    [switch]$NoTests
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$sln = Join-Path $root "Universal3DHub\Universal3DHub.sln"

Push-Location $root
try {
    Write-Host "== dotnet build =="
    dotnet build $sln -c Release -v m
    if ($LASTEXITCODE -ne 0) { throw "сборка провалена" }

    if (-not $NoTests) {
        Write-Host "== dotnet test =="
        dotnet test $sln -c Release --no-build -v q
        if ($LASTEXITCODE -ne 0) { throw "тесты провалены (см. handoff/KNOWN-ISSUES.md)" }
    }

    $python = Get-Command python -ErrorAction SilentlyContinue
    if ($null -eq $python) {
        Write-Host "== python не найден, проверки скриптов пропущены =="
        exit 0
    }

    $env:PYTHONIOENCODING = "utf-8"

    Write-Host "== py_compile: Scripts/*.py =="
    Get-ChildItem (Join-Path $root "Scripts\*.py") | ForEach-Object {
        python -m py_compile $_.FullName
        if ($LASTEXITCODE -ne 0) { throw "синтаксис сломан: $($_.Name)" }
    }

    Write-Host "== py_compile: tools/*.py =="
    Get-ChildItem (Join-Path $root "tools\*.py") | ForEach-Object {
        python -m py_compile $_.FullName
        if ($LASTEXITCODE -ne 0) { throw "синтаксис сломан: $($_.Name)" }
    }

    Write-Host "== json =="
    python -c "import json; json.load(open('bone_mapping.json', encoding='utf-8')); print('bone_mapping.json ok')"
    if ($LASTEXITCODE -ne 0) { throw "bone_mapping.json невалиден" }

    Write-Host "== state =="
    python -c "import json; s=json.load(open('handoff/STATE.json', encoding='utf-8')); assert s['turn'] in ('agent','gemini'), s['turn']; print('STATE.json ok, turn=' + s['turn'])"
    if ($LASTEXITCODE -ne 0) { throw "handoff/STATE.json невалиден" }

    Write-Host "`nВСЁ ЗЕЛЁНОЕ"
}
finally {
    Pop-Location
}
