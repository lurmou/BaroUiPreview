param(
    [string]$Lang = "all",
    [int]$Width = 1920,
    [int]$Height = 1080,
    [double]$HudScale = 1.0,
    [string]$BarotraumaDir = "",
    [string[]]$ModDir = @(),
    [string]$SceneDll = "",
    [string]$Scene = "",
    [string]$OutDir = "",
    [switch]$SkipItems
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$csproj = Join-Path $repoRoot "src\BaroUiPreview\BaroUiPreview.csproj"

$buildArgs = @("build", $csproj, "-c", "Release", "--nologo")
if (-not [string]::IsNullOrWhiteSpace($BarotraumaDir)) {
    $buildArgs += "-p:BarotraumaDir=$BarotraumaDir"
}

Write-Host "=== Building BaroUiPreview ===" -ForegroundColor Cyan
& dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$exe = Join-Path $repoRoot "src\BaroUiPreview\bin\Release\net8.0\BaroUiPreview.dll"
if (-not (Test-Path $exe)) { throw "Missing build output: $exe" }

$baseOut = if ([string]::IsNullOrWhiteSpace($OutDir)) { Join-Path $repoRoot "out" } else { $OutDir }
$langs = if ($Lang -eq "all") { @("en", "zh") } else { @($Lang) }

foreach ($l in $langs) {
    $langOut = Join-Path $baseOut $l
    Write-Host "=== Rendering UI Previews ($l, ${Width}x${Height}, scale=$HudScale) ===" -ForegroundColor Cyan
    $cmdArgs = @(
        $exe,
        "--lang", $l,
        "--out", $langOut,
        "--width", $Width.ToString(),
        "--height", $Height.ToString(),
        "--hud-scale", $HudScale.ToString([System.Globalization.CultureInfo]::InvariantCulture)
    )
    if (-not [string]::IsNullOrWhiteSpace($BarotraumaDir)) { $cmdArgs += @("--baro", $BarotraumaDir) }
    foreach ($m in $ModDir) {
        if (-not [string]::IsNullOrWhiteSpace($m)) { $cmdArgs += @("--mod", $m) }
    }
    if (-not [string]::IsNullOrWhiteSpace($SceneDll)) { $cmdArgs += @("--scene-dll", $SceneDll) }
    if (-not [string]::IsNullOrWhiteSpace($Scene)) { $cmdArgs += @("--scene", $Scene) }
    if ($SkipItems) { $cmdArgs += "--skip-items" }

    & dotnet @cmdArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host "=== Preview Images Ready ===" -ForegroundColor Green
Get-ChildItem $baseOut -Recurse -Filter "*.png" | Select-Object FullName, Length | Format-Table -AutoSize
