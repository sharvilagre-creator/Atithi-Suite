param(
    [string]$Configuration = "Release",
    [string]$OutputDir = "",
    [switch]$SkipNpmCi,
    [switch]$SkipFrontendBuild,
    [switch]$SkipBackendRestore,
    [switch]$NoZip
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

function Resolve-FullPath([string]$Path) {
    $executionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
}

$repoRoot = Resolve-FullPath (Join-Path $PSScriptRoot "..")
$frontendDir = Join-Path $repoRoot "frontend"
$apiProject = Join-Path $repoRoot "src\AtithiSuite.API\AtithiSuite.API.csproj"

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $repoRoot ".publish\smarterasp"
}

$publishDir = Resolve-FullPath $OutputDir
$repoRootWithSlash = $repoRoot.TrimEnd('\') + '\'
if (-not $publishDir.StartsWith($repoRootWithSlash, [StringComparison]::OrdinalIgnoreCase)) {
    throw "OutputDir must be inside the repository: $repoRoot"
}

Write-Host "Publishing Atithi Suite for SmarterASP.NET..."
Write-Host "Repository: $repoRoot"
Write-Host "Output:     $publishDir"

if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}
New-Item -ItemType Directory -Path $publishDir | Out-Null

if (-not $SkipFrontendBuild) {
    Push-Location $frontendDir
    try {
        if (-not $SkipNpmCi) {
            Write-Host "Installing frontend packages..."
            npm ci
        }

        Write-Host "Building Angular frontend..."
        npm run build
    }
    finally {
        Pop-Location
    }
}

Write-Host "Publishing ASP.NET Core API..."
$publishArgs = @(
    "publish",
    $apiProject,
    "-c",
    $Configuration,
    "-o",
    $publishDir,
    "--self-contained",
    "false",
    "-p:AspNetCoreHostingModel=OutOfProcess"
)
if ($SkipBackendRestore) {
    $publishArgs += "--no-restore"
}

dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$developmentSettings = Join-Path $publishDir "appsettings.Development.json"
if (Test-Path -LiteralPath $developmentSettings) {
    Remove-Item -LiteralPath $developmentSettings -Force
}

$distDir = Join-Path $frontendDir "dist"
if (-not (Test-Path -LiteralPath $distDir)) {
    throw "Angular dist folder was not found: $distDir"
}

$indexFiles = @(Get-ChildItem -Path $distDir -Recurse -Filter "index.html" -File)
if ($indexFiles.Count -eq 0) {
    throw "No Angular index.html was found under: $distDir"
}

$browserIndex = $indexFiles | Where-Object { $_.DirectoryName -match "\\browser$" } | Select-Object -First 1
if ($null -eq $browserIndex) {
    $browserIndex = $indexFiles | Select-Object -First 1
}

$frontendOutput = $browserIndex.Directory.FullName
$wwwroot = Join-Path $publishDir "wwwroot"
New-Item -ItemType Directory -Path $wwwroot -Force | Out-Null

Write-Host "Copying Angular output..."
Write-Host "Frontend:   $frontendOutput"
Write-Host "Target:     $wwwroot"
Copy-Item -Path (Join-Path $frontendOutput "*") -Destination $wwwroot -Recurse -Force

$requiredFiles = @(
    (Join-Path $publishDir "web.config"),
    (Join-Path $publishDir "AtithiSuite.API.dll"),
    (Join-Path $wwwroot "index.html")
)

foreach ($file in $requiredFiles) {
    if (-not (Test-Path -LiteralPath $file)) {
        throw "Publish output is missing required file: $file"
    }
}

if (-not $NoZip) {
    $zipDir = Join-Path $repoRoot "artifacts\smarterasp"
    New-Item -ItemType Directory -Path $zipDir -Force | Out-Null
    $zipPath = Join-Path $zipDir "atithi-suite-smarterasp.zip"
    if (Test-Path -LiteralPath $zipPath) {
        Remove-Item -LiteralPath $zipPath -Force
    }

    Write-Host "Creating upload zip..."
    Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath -Force
    Write-Host "Zip:        $zipPath"
}

Write-Host ""
Write-Host "Done. Upload the contents of this folder to your SmarterASP site root:"
Write-Host $publishDir
