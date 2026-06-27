<#
.SYNOPSIS
Publishes and hosts the Atithi Suite PMS backend and frontend in local IIS.

.DESCRIPTION
This script creates a single local IIS site for the PMS. The ASP.NET Core API is
published to IIS and the Angular build output is copied into the API wwwroot, so
the frontend and backend run from the same origin.

Run PowerShell as Administrator when IIS setup is enabled.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\Host-PMS-LocalIIS.ps1

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\Host-PMS-LocalIIS.ps1 -Port 8090 -OpenBrowser

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\Host-PMS-LocalIIS.ps1 -SkipIisSetup
#>

param(
    [string]$SiteName = "AtithiSuite.PMS",
    [string]$AppPoolName = "",
    [int]$Port = 8085,
    [string]$HostName = "localhost",
    [string]$Configuration = "Release",
    [string]$FrontendConfiguration = "development",
    [string]$AspNetCoreEnvironment = "Development",
    [string]$PublishDir = "",
    [switch]$InstallIisFeatures,
    [switch]$SkipNpmCi,
    [switch]$SkipFrontendBuild,
    [switch]$SkipBackendRestore,
    [switch]$SkipIisSetup,
    [switch]$SkipHostingBundleCheck,
    [switch]$NoAcl,
    [switch]$NoHealthCheck,
    [switch]$OpenBrowser,
    [switch]$AllowPublishDirOutsideRepo
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

function Resolve-FullPath {
    param([Parameter(Mandatory = $true)][string]$Path)
    [System.IO.Path]::GetFullPath($Path)
}

function Resolve-RepoPath {
    param(
        [Parameter(Mandatory = $true)][string]$RepoRoot,
        [Parameter(Mandatory = $true)][string]$Path
    )

    if ([System.IO.Path]::IsPathRooted($Path)) {
        return (Resolve-FullPath $Path)
    }

    Resolve-FullPath (Join-Path $RepoRoot $Path)
}

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Assert-Command {
    param([Parameter(Mandatory = $true)][string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command was not found on PATH: $Name"
    }
}

function Invoke-NativeCommand {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$FailureMessage
    )

    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$FailureMessage Exit code: $LASTEXITCODE"
    }
}

function Assert-SafePublishDirectory {
    param(
        [Parameter(Mandatory = $true)][string]$RepoRoot,
        [Parameter(Mandatory = $true)][string]$PublishDirectory,
        [Parameter(Mandatory = $true)][bool]$AllowOutsideRepo
    )

    $repoRootWithSlash = $RepoRoot.TrimEnd('\') + '\'
    $publishWithSlash = $PublishDirectory.TrimEnd('\') + '\'

    if ($publishWithSlash.Equals($repoRootWithSlash, [StringComparison]::OrdinalIgnoreCase)) {
        throw "PublishDir cannot be the repository root."
    }

    if (-not $publishWithSlash.StartsWith($repoRootWithSlash, [StringComparison]::OrdinalIgnoreCase) -and -not $AllowOutsideRepo) {
        throw "PublishDir must be inside the repository unless -AllowPublishDirOutsideRepo is supplied. PublishDir: $PublishDirectory"
    }
}

function Enable-LocalIisFeatures {
    $features = @(
        "IIS-WebServerRole",
        "IIS-WebServer",
        "IIS-CommonHttpFeatures",
        "IIS-DefaultDocument",
        "IIS-StaticContent",
        "IIS-HttpErrors",
        "IIS-HealthAndDiagnostics",
        "IIS-HttpLogging",
        "IIS-Security",
        "IIS-RequestFiltering",
        "IIS-WebSockets",
        "IIS-WebServerManagementTools",
        "IIS-ManagementConsole",
        "IIS-ManagementScriptingTools"
    )

    foreach ($feature in $features) {
        $state = Get-WindowsOptionalFeature -Online -FeatureName $feature -ErrorAction SilentlyContinue
        if ($null -eq $state) {
            Write-Warning "IIS optional feature was not found on this Windows edition: $feature"
            continue
        }

        if ($state.State -ne "Enabled") {
            Write-Host "Enabling Windows feature: $feature"
            Enable-WindowsOptionalFeature -Online -FeatureName $feature -All -NoRestart | Out-Null
        }
    }
}

function Assert-AspNetCoreHostingBundle {
    $ancmPath = Join-Path ${env:ProgramFiles} "IIS\Asp.Net Core Module\V2\aspnetcorev2.dll"
    if (-not (Test-Path -LiteralPath $ancmPath)) {
        throw "ASP.NET Core Hosting Bundle/IIS module was not found. Install the .NET Hosting Bundle for this app's target framework, then run this script again."
    }
}

function Get-TargetFramework {
    param([Parameter(Mandatory = $true)][string]$ProjectPath)

    [xml]$project = Get-Content -LiteralPath $ProjectPath
    $target = @($project.Project.PropertyGroup | ForEach-Object { $_.TargetFramework } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }) | Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($target)) {
        return "unknown"
    }

    $target
}

function Warn-IfRuntimeMissing {
    param([Parameter(Mandatory = $true)][string]$TargetFramework)

    if ($TargetFramework -notmatch '^net(?<major>\d+)\.') {
        return
    }

    $major = $Matches.major
    $runtimes = & dotnet --list-runtimes
    $hasAspNetRuntime = $runtimes | Where-Object { $_ -match "^Microsoft\.AspNetCore\.App $major\." } | Select-Object -First 1
    if ($null -eq $hasAspNetRuntime) {
        Write-Warning "Microsoft.AspNetCore.App runtime for $TargetFramework was not found in 'dotnet --list-runtimes'. IIS may fail to start the app until the matching Hosting Bundle is installed."
    }
}

function Set-WebConfigEnvironmentVariables {
    param(
        [Parameter(Mandatory = $true)][string]$WebConfigPath,
        [Parameter(Mandatory = $true)][hashtable]$Variables
    )

    [xml]$config = Get-Content -LiteralPath $WebConfigPath
    $systemWebServer = $config.SelectSingleNode("/configuration/location[@path='.']/system.webServer")
    if ($null -eq $systemWebServer) {
        $systemWebServer = $config.SelectSingleNode("/configuration/system.webServer")
    }
    if ($null -eq $systemWebServer) {
        $systemWebServer = $config.CreateElement("system.webServer")
        $location = $config.SelectSingleNode("/configuration/location[@path='.']")
        if ($null -ne $location) {
            $location.AppendChild($systemWebServer) | Out-Null
        }
        else {
            $config.DocumentElement.AppendChild($systemWebServer) | Out-Null
        }
    }

    $aspNetCore = $systemWebServer.SelectSingleNode("aspNetCore")
    if ($null -eq $aspNetCore) {
        throw "The published web.config does not contain a system.webServer/aspNetCore element: $WebConfigPath"
    }

    $environmentVariables = $aspNetCore.SelectSingleNode("environmentVariables")
    if ($null -eq $environmentVariables) {
        $environmentVariables = $config.CreateElement("environmentVariables")
        $aspNetCore.AppendChild($environmentVariables) | Out-Null
    }

    foreach ($key in $Variables.Keys) {
        $existing = $null
        foreach ($node in $environmentVariables.SelectNodes("environmentVariable")) {
            if ($node.GetAttribute("name") -eq $key) {
                $existing = $node
                break
            }
        }

        if ($null -eq $existing) {
            $existing = $config.CreateElement("environmentVariable")
            $environmentVariables.AppendChild($existing) | Out-Null
        }

        $existing.SetAttribute("name", $key)
        $existing.SetAttribute("value", [string]$Variables[$key])
    }

    $config.Save($WebConfigPath)
}

function Get-AngularBrowserOutput {
    param([Parameter(Mandatory = $true)][string]$DistDir)

    if (-not (Test-Path -LiteralPath $DistDir)) {
        throw "Angular dist folder was not found: $DistDir"
    }

    $indexFiles = @(Get-ChildItem -Path $DistDir -Recurse -Filter "index.html" -File)
    if ($indexFiles.Count -eq 0) {
        throw "No Angular index.html was found under: $DistDir"
    }

    $browserIndex = $indexFiles | Where-Object { $_.DirectoryName -match "\\browser$" } | Select-Object -First 1
    if ($null -eq $browserIndex) {
        $browserIndex = $indexFiles | Select-Object -First 1
    }

    $browserIndex.Directory.FullName
}

function Get-BindingSiteName {
    param([Parameter(Mandatory = $true)]$Binding)

    if ($Binding.ItemXPath -match "site\[@name='([^']+)'") {
        return $Matches[1]
    }

    ""
}

function Test-BindingMatches {
    param(
        [Parameter(Mandatory = $true)]$Binding,
        [Parameter(Mandatory = $true)][int]$Port,
        [Parameter(Mandatory = $true)][AllowEmptyString()][string]$HostName
    )

    $parts = [string]$Binding.bindingInformation -split ':', 3
    if ($parts.Count -lt 3) {
        return $false
    }

    ([int]$parts[1] -eq $Port) -and ([string]::Equals($parts[2], $HostName, [StringComparison]::OrdinalIgnoreCase))
}

function Assert-BindingAvailable {
    param(
        [Parameter(Mandatory = $true)][string]$SiteName,
        [Parameter(Mandatory = $true)][int]$Port,
        [Parameter(Mandatory = $true)][AllowEmptyString()][string]$HostName
    )

    $conflict = Get-WebBinding -Protocol "http" |
        Where-Object { (Test-BindingMatches -Binding $_ -Port $Port -HostName $HostName) -and ((Get-BindingSiteName $_) -ne $SiteName) } |
        Select-Object -First 1

    if ($null -ne $conflict) {
        $otherSite = Get-BindingSiteName $conflict
        $hostText = if ([string]::IsNullOrWhiteSpace($HostName)) { "<empty host header>" } else { $HostName }
        throw "IIS binding http://$hostText`:$Port is already used by site '$otherSite'. Choose a different -Port or -HostName."
    }
}

function Ensure-IisAppPool {
    param([Parameter(Mandatory = $true)][string]$Name)

    $poolPath = "IIS:\AppPools\$Name"
    if (-not (Test-Path $poolPath)) {
        Write-Host "Creating IIS app pool: $Name"
        New-WebAppPool -Name $Name | Out-Null
    }

    Set-ItemProperty -Path $poolPath -Name managedRuntimeVersion -Value ""
    Set-ItemProperty -Path $poolPath -Name managedPipelineMode -Value "Integrated"
    Set-ItemProperty -Path $poolPath -Name processModel.identityType -Value "ApplicationPoolIdentity"

    $state = Get-WebAppPoolState -Name $Name
    if ($state.Value -ne "Started") {
        Start-WebAppPool -Name $Name
    }
}

function Grant-AppPoolAcl {
    param(
        [Parameter(Mandatory = $true)][string]$AppPoolName,
        [Parameter(Mandatory = $true)][string]$PublishDirectory
    )

    $identity = "IIS AppPool\$AppPoolName"
    $readGrant = "$($identity):(OI)(CI)RX"
    Invoke-NativeCommand -FilePath "icacls.exe" -Arguments @($PublishDirectory, "/grant", $readGrant, "/T") -FailureMessage "Failed to grant read access to the IIS app pool."

    $writeFolders = @(
        (Join-Path $PublishDirectory "logs"),
        (Join-Path $PublishDirectory "App_Data"),
        (Join-Path $PublishDirectory "wwwroot\theme-assets"),
        (Join-Path $PublishDirectory "wwwroot\room-photos")
    )

    foreach ($folder in $writeFolders) {
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        $modifyGrant = "$($identity):(OI)(CI)M"
        Invoke-NativeCommand -FilePath "icacls.exe" -Arguments @($folder, "/grant", $modifyGrant, "/T") -FailureMessage "Failed to grant modify access to '$folder'."
    }
}

function Ensure-IisSite {
    param(
        [Parameter(Mandatory = $true)][string]$SiteName,
        [Parameter(Mandatory = $true)][string]$AppPoolName,
        [Parameter(Mandatory = $true)][string]$PhysicalPath,
        [Parameter(Mandatory = $true)][int]$Port,
        [Parameter(Mandatory = $true)][AllowEmptyString()][string]$HostName
    )

    Assert-BindingAvailable -SiteName $SiteName -Port $Port -HostName $HostName

    $sitePath = "IIS:\Sites\$SiteName"
    if (-not (Test-Path $sitePath)) {
        Write-Host "Creating IIS site: $SiteName"
        $newWebsiteArgs = @{
            Name            = $SiteName
            PhysicalPath    = $PhysicalPath
            Port            = $Port
            IPAddress       = "*"
            ApplicationPool = $AppPoolName
        }

        if (-not [string]::IsNullOrWhiteSpace($HostName)) {
            $newWebsiteArgs.HostHeader = $HostName
        }

        New-Website @newWebsiteArgs | Out-Null
    }
    else {
        Write-Host "Updating IIS site: $SiteName"
        Set-ItemProperty -Path $sitePath -Name physicalPath -Value $PhysicalPath
        Set-ItemProperty -Path $sitePath -Name applicationPool -Value $AppPoolName

        $binding = Get-WebBinding -Name $SiteName -Protocol "http" |
            Where-Object { Test-BindingMatches -Binding $_ -Port $Port -HostName $HostName } |
            Select-Object -First 1

        if ($null -eq $binding) {
            $bindingArgs = @{
                Name      = $SiteName
                Protocol  = "http"
                IPAddress = "*"
                Port      = $Port
            }

            if (-not [string]::IsNullOrWhiteSpace($HostName)) {
                $bindingArgs.HostHeader = $HostName
            }

            New-WebBinding @bindingArgs | Out-Null
        }
    }

    $siteState = Get-WebsiteState -Name $SiteName
    if ($siteState.Value -ne "Started") {
        Start-Website -Name $SiteName
    }
}

function Test-EndpointWithRetry {
    param(
        [Parameter(Mandatory = $true)][string]$Uri,
        [int]$Retries = 12,
        [int]$DelaySeconds = 3
    )

    $lastErrorMessage = ""
    for ($attempt = 1; $attempt -le $Retries; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri $Uri -UseBasicParsing -TimeoutSec 10
            if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 500) {
                return $true
            }

            $lastErrorMessage = "HTTP $($response.StatusCode)"
        }
        catch {
            $lastErrorMessage = $_.Exception.Message
        }

        Start-Sleep -Seconds $DelaySeconds
    }

    Write-Warning "Health check did not pass for $Uri. Last error: $lastErrorMessage"
    $false
}

$repoRoot = Resolve-FullPath (Join-Path $PSScriptRoot "..")
$frontendDir = Join-Path $repoRoot "frontend"
$apiProject = Join-Path $repoRoot "src\AtithiSuite.API\AtithiSuite.API.csproj"
$targetFramework = Get-TargetFramework -ProjectPath $apiProject

if ([string]::IsNullOrWhiteSpace($AppPoolName)) {
    $AppPoolName = $SiteName
}

if ([string]::IsNullOrWhiteSpace($PublishDir)) {
    $safeSiteFolder = $SiteName -replace '[\\/:*?"<>|]', '_'
    $PublishDir = Join-Path $repoRoot ".publish\local-iis\$safeSiteFolder"
}

$publishDirFull = Resolve-RepoPath -RepoRoot $repoRoot -Path $PublishDir
$distDir = Join-Path $frontendDir "dist"
$webConfigPath = Join-Path $publishDirFull "web.config"
$siteHost = if ([string]::IsNullOrWhiteSpace($HostName)) { "localhost" } else { $HostName }
$siteUrl = "http://$siteHost`:$Port/"
$healthUrl = $siteUrl + "api/health/live"

Assert-SafePublishDirectory -RepoRoot $repoRoot -PublishDirectory $publishDirFull -AllowOutsideRepo ([bool]$AllowPublishDirOutsideRepo)

if (-not $SkipIisSetup -and -not (Test-IsAdministrator)) {
    throw "Run PowerShell as Administrator to create/update the IIS site, or use -SkipIisSetup to publish only."
}

Assert-Command -Name "dotnet"
if (-not $SkipFrontendBuild) {
    Assert-Command -Name "npm"
}

Write-Host "Hosting Atithi Suite PMS in local IIS"
Write-Host "Repository:   $repoRoot"
Write-Host "Target:       $targetFramework"
Write-Host "PublishDir:   $publishDirFull"
Write-Host "Site:         $SiteName"
Write-Host "AppPool:      $AppPoolName"
Write-Host "URL:          $siteUrl"
Write-Host "Environment:  $AspNetCoreEnvironment"
Write-Host ""

Warn-IfRuntimeMissing -TargetFramework $targetFramework

if ($InstallIisFeatures) {
    Enable-LocalIisFeatures
}

if (-not $SkipIisSetup -and -not $SkipHostingBundleCheck) {
    Assert-AspNetCoreHostingBundle
}

if (Test-Path -LiteralPath $publishDirFull) {
    Write-Host "Cleaning publish directory..."
    Remove-Item -LiteralPath $publishDirFull -Recurse -Force
}
New-Item -ItemType Directory -Path $publishDirFull -Force | Out-Null

if (-not $SkipFrontendBuild) {
    if (Test-Path -LiteralPath $distDir) {
        Write-Host "Cleaning Angular dist directory..."
        Remove-Item -LiteralPath $distDir -Recurse -Force
    }

    Push-Location $frontendDir
    try {
        if (-not $SkipNpmCi) {
            Write-Host "Installing frontend packages..."
            Invoke-NativeCommand -FilePath "npm" -Arguments @("ci") -FailureMessage "npm ci failed."
        }

        Write-Host "Building Angular frontend..."
        $npmBuildArgs = @("run", "build")
        if (-not [string]::IsNullOrWhiteSpace($FrontendConfiguration)) {
            $npmBuildArgs += "--"
            $npmBuildArgs += "--configuration"
            $npmBuildArgs += $FrontendConfiguration
        }

        Invoke-NativeCommand -FilePath "npm" -Arguments $npmBuildArgs -FailureMessage "Angular build failed."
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
    $publishDirFull,
    "--self-contained",
    "false",
    "-p:AspNetCoreHostingModel=OutOfProcess"
)

if ($SkipBackendRestore) {
    $publishArgs += "--no-restore"
}

Invoke-NativeCommand -FilePath "dotnet" -Arguments $publishArgs -FailureMessage "dotnet publish failed."

$frontendOutput = Get-AngularBrowserOutput -DistDir $distDir
$wwwroot = Join-Path $publishDirFull "wwwroot"
New-Item -ItemType Directory -Path $wwwroot -Force | Out-Null

Write-Host "Copying Angular output..."
Write-Host "Frontend:     $frontendOutput"
Write-Host "Target:       $wwwroot"
Copy-Item -Path (Join-Path $frontendOutput "*") -Destination $wwwroot -Recurse -Force

$requiredFiles = @(
    $webConfigPath,
    (Join-Path $publishDirFull "AtithiSuite.API.dll"),
    (Join-Path $wwwroot "index.html")
)

foreach ($file in $requiredFiles) {
    if (-not (Test-Path -LiteralPath $file)) {
        throw "Publish output is missing required file: $file"
    }
}

Write-Host "Writing local IIS environment variables to web.config..."
Set-WebConfigEnvironmentVariables -WebConfigPath $webConfigPath -Variables @{
    "ASPNETCORE_ENVIRONMENT" = $AspNetCoreEnvironment
    "DOTNET_ENVIRONMENT" = $AspNetCoreEnvironment
}

if (-not $SkipIisSetup) {
    Import-Module WebAdministration -ErrorAction Stop

    Ensure-IisAppPool -Name $AppPoolName

    if (-not $NoAcl) {
        Write-Host "Granting IIS app pool file permissions..."
        Grant-AppPoolAcl -AppPoolName $AppPoolName -PublishDirectory $publishDirFull
    }

    Ensure-IisSite -SiteName $SiteName -AppPoolName $AppPoolName -PhysicalPath $publishDirFull -Port $Port -HostName $HostName

    if (-not $NoHealthCheck) {
        Write-Host "Checking local IIS endpoint..."
        [void](Test-EndpointWithRetry -Uri $healthUrl)
    }

    if ($OpenBrowser) {
        Start-Process $siteUrl
    }
}

Write-Host ""
Write-Host "Done."
Write-Host "Site URL:     $siteUrl"
Write-Host "Health URL:   $healthUrl"
Write-Host "PublishDir:   $publishDirFull"
