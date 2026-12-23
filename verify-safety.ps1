$ErrorActionPreference = "Stop"

Write-Host "=== Anti-Cheat & EAC Safety Audit ===" -ForegroundColor Cyan

$exePath = Join-Path $PSScriptRoot "dist\CrosshairStudio.exe"
if (-not (Test-Path $exePath)) {
    throw "Compiled binary not found at $exePath. Run .\build.ps1 first."
}

# 1. Forbidden APIs & heuristic triggers (memory, process handles, hooks, synthetic input, game probing, timer loops)
$forbiddenPatterns = @(
    "OpenProcess",
    "ReadProcessMemory",
    "WriteProcessMemory",
    "VirtualAllocEx",
    "VirtualProtectEx",
    "CreateRemoteThread",
    "NtReadVirtualMemory",
    "NtWriteVirtualMemory",
    "NtOpenProcess",
    "CreateToolhelp32Snapshot",
    "EnumProcesses",
    "GetProcessesByName",
    "SetWindowsHookEx",
    "WH_KEYBOARD_LL",
    "WH_MOUSE_LL",
    "GetAsyncKeyState",
    "SendInput",
    "mouse_event",
    "keybd_event",
    "FindWindow",
    "GetForegroundWindow",
    "GetWindowThreadProcessId",
    "r5apex",
    "Respawn001",
    "EasyAntiCheat",
    "DispatcherTimer",
    "requireAdministrator"
)

# Check all C# source files
$csFiles = Get-ChildItem -Path (Join-Path $PSScriptRoot "src") -Recurse -Filter "*.cs"
foreach ($file in $csFiles) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($pat in $forbiddenPatterns) {
        if ($content -match "\b$([regex]::Escape($pat))\b") {
            throw "SAFETY AUDIT FAILED: Forbidden symbol '$pat' found in source file $($file.Name)"
        }
    }
}
Write-Host "[PASS] Source Audit: Zero memory, process, hook, synthetic input, game-probing, or polling-timer APIs." -ForegroundColor Green

# 2. Check compiled PE binary bytes (both ASCII and UTF-16LE strings)
$rawBytes = [System.IO.File]::ReadAllBytes($exePath)
$asciiText = [System.Text.Encoding]::ASCII.GetString($rawBytes)
$unicodeText = [System.Text.Encoding]::Unicode.GetString($rawBytes)

foreach ($pat in $forbiddenPatterns) {
    if ($asciiText.IndexOf($pat, [System.StringComparison]::OrdinalIgnoreCase) -ge 0 -or
        $unicodeText.IndexOf($pat, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
        throw "SAFETY AUDIT FAILED: Forbidden string/import '$pat' found inside compiled PE binary!"
    }
}

# Verify embedded asInvoker manifest inside PE binary
if ($asciiText.IndexOf('level="asInvoker" uiAccess="false"', [System.StringComparison]::Ordinal) -lt 0) {
    throw "SAFETY AUDIT FAILED: Standard-user 'asInvoker' manifest missing from PE binary!"
}
Write-Host "[PASS] Binary PE Import & Manifest Audit: Clean P/Invoke table and embedded asInvoker (non-admin) manifest verified." -ForegroundColor Green

# 3. Check PE VersionInfo metadata
$verInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($exePath)
if ([string]::IsNullOrWhiteSpace($verInfo.ProductName) -or [string]::IsNullOrWhiteSpace($verInfo.FileDescription) -or $verInfo.FileVersion -eq "0.0.0.0") {
    throw "SAFETY AUDIT FAILED: Missing PE FileVersionInfo metadata."
}
Write-Host "[PASS] PE Metadata Audit: $($verInfo.ProductName) v$($verInfo.FileVersion) ($($verInfo.FileDescription))" -ForegroundColor Green

# 4. Runtime Behavioral & Micro-Window Footprint Verification
$reportFile = Join-Path $PSScriptRoot "dist\.safety_report.tmp"
if (Test-Path $reportFile) { Remove-Item $reportFile -Force }

$proc = Start-Process -FilePath $exePath -ArgumentList @("--self-test", "--report", $reportFile) -Wait -PassThru
$settingsTmp = Join-Path $PSScriptRoot "dist\settings.json"
if (Test-Path $settingsTmp) { Remove-Item $settingsTmp -Force }

if ($proc.ExitCode -ne 0 -or -not (Test-Path $reportFile)) {
    throw "SAFETY AUDIT FAILED: Runtime self-test exited with code $($proc.ExitCode)"
}

$report = Get-Content $reportFile -Raw
Remove-Item $reportFile -Force
Write-Host "[PASS] Runtime Window & Footprint Audit:" -ForegroundColor Green
Write-Host $report.Trim() -ForegroundColor Gray
Write-Host "=== ALL ANTI-CHEAT SAFETY CHECKS PASSED ===" -ForegroundColor Cyan
