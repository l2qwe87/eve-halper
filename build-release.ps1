[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [ValidateSet("win-x64", "win-x86", "win-arm64")]
    [string]$Runtime = "win-x64",
    [switch]$FrameworkDependent,
    [switch]$SingleFile,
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

$selfContained = (-not $FrameworkDependent).ToString().ToLowerInvariant()
$publishArgs = @(
    "publish",
    $project,
    "--nologo",
    "-c", $Configuration,
    "-r", $Runtime,
    "--self-contained", $selfContained,
    "-o", $OutputPath
)

if ($SingleFile) {
    $publishArgs += "-p:PublishSingleFile=true"
    $publishArgs += "-p:IncludeNativeLibrariesForSelfExtract=true"
    $publishArgs += "-p:EnableCompressionInSingleFile=true"
}

if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $publishArgs += "-p:Version=$Version"
}

Write-Host "Publishing $project" -ForegroundColor Cyan
Write-Host "Configuration: $Configuration"
Write-Host "Runtime:       $Runtime"
Write-Host "Self-contained: $(-not $FrameworkDependent)"
Write-Host "Single file:   $($SingleFile.IsPresent)"
if (-not [string]::IsNullOrWhiteSpace($Version)) {
    Write-Host "Version:       $Version"
}
Write-Host "Output:        $OutputPath"

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "Release publish failed with exit code $LASTEXITCODE."
}

Write-Host "Release build completed: $OutputPath" -ForegroundColor Green
