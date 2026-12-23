param(
    [switch]$ElevatedStep,
    [string]$CertPath,
    [string]$AppxPath,
    [string]$DepDir
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

# Elevated step: trusts signing certificate, enables sideloading, installs package, and adds LoopbackExempt in one prompt
if ($ElevatedStep) {
    Write-Host "Configuring Windows AppX Sideloading & Certificate Trust..." -ForegroundColor Cyan
    $unlockKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock"
    if (-not (Test-Path $unlockKey)) {
        New-Item -Path $unlockKey -Force | Out-Null
    }
    Set-ItemProperty -Path $unlockKey -Name "AllowAllTrustedApps" -Value 1 -Type DWord

    if ($CertPath -and (Test-Path $CertPath)) {
        Import-Certificate -FilePath $CertPath -CertStoreLocation "Cert:\LocalMachine\TrustedPeople" | Out-Null
        Write-Host "Trusted extension certificate in LocalMachine\TrustedPeople." -ForegroundColor Green
    }

    if ($AppxPath -and (Test-Path $AppxPath)) {
        $deps = @()
        if ($DepDir -and (Test-Path $DepDir)) {
            $deps = Get-ChildItem -Path $DepDir -Recurse -Filter "*.appx" | ForEach-Object { $_.FullName }
        }
        if ($deps.Count -gt 0) {
            Add-AppxPackage -Path $AppxPath -DependencyPath $deps -ForceApplicationShutdown -ErrorAction SilentlyContinue
        } else {
            Add-AppxPackage -Path $AppxPath -ForceApplicationShutdown -ErrorAction SilentlyContinue
        }
    }

    $pkg = Get-AppxPackage -Name "CrosshairStudio.GameBarExtension" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($pkg) {
        & "$env:SystemRoot\System32\CheckNetIsolation.exe" LoopbackExempt -a "-n=$($pkg.PackageFamilyName)" | Out-Null
        Write-Host "Enabled localhost live-sync exemption for $($pkg.PackageFamilyName)." -ForegroundColor Green
    }
    exit 0
}

Write-Host "=== Crosshair Studio: Exclusive Fullscreen (Xbox Game Bar) Installer ===" -ForegroundColor Cyan

$pkgDir = Join-Path $PSScriptRoot "dist\gamebar-extension"
if (-not (Test-Path $pkgDir)) {
    New-Item -ItemType Directory -Path $pkgDir -Force | Out-Null
}

$appxFile = Get-ChildItem -Path $pkgDir -Recurse -Filter "CrosshairGameBarWidget*.appx" -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch "Dependencies" } | Select-Object -First 1
if (-not $appxFile) {
    $appxFile = Get-ChildItem -Path $pkgDir -Recurse -Filter "CrosshairGameBarWidget*.msix" -ErrorAction SilentlyContinue | Select-Object -First 1
}

# Automatically download pre-built signed package from GitHub Releases if not present locally
if (-not $appxFile) {
    Write-Host "Downloading pre-built Xbox Game Bar Extension from GitHub Releases..." -ForegroundColor Cyan
    $zipUrl = "https://github.com/isaishaq/apex-crosshair-overlay/releases/latest/download/CrosshairStudio-GameBar-Extension-x64.zip"
    $zipDest = Join-Path $pkgDir "GameBarExtension.zip"
    Invoke-WebRequest -Uri $zipUrl -OutFile $zipDest -UseBasicParsing
    Expand-Archive -Path $zipDest -DestinationPath $pkgDir -Force
    Remove-Item $zipDest -Force
    $appxFile = Get-ChildItem -Path $pkgDir -Recurse -Include "CrosshairGameBarWidget*.appx","CrosshairGameBarWidget*.msix" | Where-Object { $_.FullName -notmatch "Dependencies" } | Select-Object -First 1
}

if (-not $appxFile) {
    throw "Could not locate CrosshairGameBarWidget package in $pkgDir"
}

$cerFile = Get-ChildItem -Path $pkgDir -Recurse -Filter "*.cer" | Select-Object -First 1
$depFolder = Get-ChildItem -Path $pkgDir -Recurse -Directory -Filter "Dependencies" | Select-Object -First 1
$depFiles = @()
if ($depFolder) {
    $depFiles = Get-ChildItem -Path $depFolder.FullName -Recurse -Filter "*.appx" | Where-Object { $_.FullName -match "x64" -or $_.FullName -notmatch "x86|arm" } | ForEach-Object { $_.FullName }
}

$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
$cerArg = if ($cerFile) { $cerFile.FullName } else { "" }
$depArg = if ($depFolder) { $depFolder.FullName } else { "" }

if (-not $isAdmin) {
    Write-Host "Requesting one-time Administrator approval to trust the Game Bar Widget certificate..." -ForegroundColor Yellow
    $elevCmd = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -ElevatedStep -CertPath `"$cerArg`" -AppxPath `"$($appxFile.FullName)`" -DepDir `"$depArg`""
    $p = Start-Process -FilePath "powershell.exe" -ArgumentList $elevCmd -Verb RunAs -Wait -PassThru
    if ($p.ExitCode -ne 0) {
        throw "Administrator setup step was cancelled or failed (exit code $($p.ExitCode))."
    }
} else {
    & $PSCommandPath -ElevatedStep -CertPath $cerArg -AppxPath $appxFile.FullName -DepDir $depArg
}

# Ensure registered for current user session as well
Write-Host "Ensuring Xbox Game Bar Widget is registered for current user..." -ForegroundColor Cyan
if ($depFiles.Count -gt 0) {
    Add-AppxPackage -Path $appxFile.FullName -DependencyPath $depFiles -ForceApplicationShutdown
} else {
    Add-AppxPackage -Path $appxFile.FullName -ForceApplicationShutdown
}

$installed = Get-AppxPackage -Name "CrosshairStudio.GameBarExtension" | Select-Object -First 1
if ($installed) {
    Write-Host ""
    Write-Host "[SUCCESS] Exclusive Fullscreen Xbox Game Bar Extension installed ($($installed.PackageFamilyName))!" -ForegroundColor Green
    Write-Host "How to activate inside Exclusive Fullscreen Apex Legends:" -ForegroundColor Cyan
    Write-Host "  1. Press Win + G to open Xbox Game Bar."
    Write-Host "  2. Open Widget Menu -> 'Crosshair Studio'."
    Write-Host "  3. Click 'Center Screen' and click the Pin icon at top-right of the widget."
    Write-Host "  4. Press Win + G to return to Exclusive Fullscreen!"
}
