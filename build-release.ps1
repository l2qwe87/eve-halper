[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [ValidateSet("win-x64", "win-x86", "win-arm64")]
    [string]$Runtime = "win-x64",
    [switch]$FrameworkDependent,
    [switch]$MultiFile,
    [switch]$NoTrim,
    [switch]$NoCompression,
    [string]$Version,
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$project = Join-Path $root "EveHalper.Host\EveHalper.Host.csproj"
if (-not (Test-Path -LiteralPath $project)) {
    throw "Project not found: $project"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "dotnet CLI was not found in PATH."
}

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $root "artifacts\release-$Runtime"
}

if (Test-Path -LiteralPath $OutputPath) {
    Remove-Item -LiteralPath $OutputPath -Recurse -Force
}

$selfContained = -not $FrameworkDependent
$singleFile = -not $MultiFile
$trimmed = $selfContained -and (-not $NoTrim)

$publishArgs = @(
    "publish",
    $project,
    "--nologo",
    "-c", $Configuration,
    "-r", $Runtime,
    "--self-contained", $selfContained.ToString().ToLowerInvariant(),
    "-o", $OutputPath,
    "-p:PublishReadyToRun=false",
    "-p:DebugType=None",
    "-p:DebugSymbols=false"
)

if ($singleFile) {
    $publishArgs += "-p:PublishSingleFile=true"
    $publishArgs += "-p:IncludeNativeLibrariesForSelfExtract=true"

    if (-not $NoCompression) {
        $publishArgs += "-p:EnableCompressionInSingleFile=true"
    }
}

if ($trimmed) {
    $publishArgs += "-p:PublishTrimmed=true"
    $publishArgs += "-p:TrimMode=partial"
    $publishArgs += "-p:InvariantGlobalization=true"
    $publishArgs += "-p:SatelliteResourceLanguages=en"
    $publishArgs += "-p:UseSystemResourceKeys=true"
}

if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $publishArgs += "-p:Version=$Version"
}

Write-Host "Publishing $project" -ForegroundColor Cyan
Write-Host "Configuration: $Configuration"
Write-Host "Runtime:       $Runtime"
Write-Host "Self-contained: $selfContained"
Write-Host "Single file:   $singleFile"
Write-Host "Trimmed:       $trimmed"
if (-not [string]::IsNullOrWhiteSpace($Version)) {
    Write-Host "Version:       $Version"
}
Write-Host "Output:        $OutputPath"

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "Release publish failed with exit code $LASTEXITCODE."
}

Write-Host "Release build completed: $OutputPath" -ForegroundColor Green
