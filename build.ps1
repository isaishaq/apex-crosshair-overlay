param(
    [switch]$RunTest
)

$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"

$outDir = Join-Path $PSScriptRoot "dist"
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
}

$outExe = Join-Path $outDir "ApexCrosshair.exe"
$sources = Get-ChildItem -Path (Join-Path $PSScriptRoot "src") -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName }

Write-Host "Compiling ApexCrosshair.exe..." -ForegroundColor Cyan

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    "/out:$outExe" `
    "/r:$wpf\PresentationCore.dll" `
    "/r:$wpf\PresentationFramework.dll" `
    "/r:$wpf\WindowsBase.dll" `
    "/r:$fw\System.Xaml.dll" `
    "/r:$fw\System.Drawing.dll" `
    "/r:$fw\System.Windows.Forms.dll" `
    "/r:$fw\System.Web.Extensions.dll" `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $outExe" -ForegroundColor Green

if ($RunTest) {
    Write-Host "Running automated self-test..." -ForegroundColor Cyan
    $proc = Start-Process -FilePath $outExe -ArgumentList "--self-test" -Wait -PassThru
    if ($proc.ExitCode -ne 0) {
        throw "Self-test failed with exit code $($proc.ExitCode)"
    }
    Write-Host "Self-test passed (exit code 0)!" -ForegroundColor Green
}
