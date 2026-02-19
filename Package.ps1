<#
.SYNOPSIS
    Build and package ModifyVitalPartsInRaid plugin for distribution

.DESCRIPTION
    Builds the C# plugin in Release configuration, packages it into
    a BepInEx-compatible folder structure, and creates a 7z archive.

.PREREQUISITES
    Before running this script, you MUST copy required reference DLLs:

    1. Run CopyReferences.ps1 with your SPTarkov path:
       .\CopyReferences.ps1 -SptPath "C:\Path\To\SPTarkov"

    2. This will copy all necessary DLLs to References\Client folder

    3. Ensure 7z (7-Zip) is installed and available in PATH
#>

param(
    [switch]$SkipBuild,
    [switch]$SkipClean
)

$ErrorActionPreference = "Stop"
$ScriptRoot  = $PSScriptRoot
$PluginName  = "ModifyVitalPartsInRaid"
$OutputName  = "s8_$PluginName"
$ModAuthor   = "s8"
$CsprojPath  = Join-Path $ScriptRoot "$PluginName.csproj"

# ── Logging helpers ───────────────────────────────────────────────────────────
function Write-Log    { param([string]$Message, [string]$ForegroundColor = "White") Write-Host "[$(Get-Date -Format 'HH:mm:ss')] $Message" -ForegroundColor $ForegroundColor }
function Write-Success { param([string]$Message) Write-Log $Message "Green"  }
function Write-Err    { param([string]$Message) Write-Log $Message "Red"    }
function Write-Warn   { param([string]$Message) Write-Log $Message "Yellow" }
function Write-Info   { param([string]$Message) Write-Log $Message "Cyan"   }

# ── Read version from .csproj ─────────────────────────────────────────────────
function Get-ProjectVersion {
    if (-not (Test-Path $CsprojPath)) {
        Write-Err "Project file not found: $CsprojPath"
        return "0.0.0"
    }
    [xml]$csproj = Get-Content $CsprojPath -Raw
    $version = $csproj.Project.PropertyGroup |
               ForEach-Object { $_.AssemblyVersion } |
               Where-Object   { $_ -and $_.Trim() -ne '' } |
               Select-Object  -First 1
    if (-not $version) { $version = "1.0.0" }
    return $version.Trim()
}

# ── Prerequisites ─────────────────────────────────────────────────────────────
function Test-Prerequisites {
    Write-Info "Checking prerequisites..."

    # References\Client must exist and contain DLLs
    $referencesDir = Join-Path $ScriptRoot "References\Client"
    if (-not (Test-Path $referencesDir)) {
        Write-Err "References\Client folder not found!"
        Write-Err "Please run: .\CopyReferences.ps1 -SptPath `"C:\Path\To\SPTarkov`""
        return $false
    }
    $dllFiles = Get-ChildItem -Path $referencesDir -Filter "*.dll"
    if ($dllFiles.Count -eq 0) {
        Write-Err "No DLLs found in References\Client!"
        Write-Err "Please run: .\CopyReferences.ps1 -SptPath `"C:\Path\To\SPTarkov`""
        return $false
    }
    Write-Success "Found $($dllFiles.Count) reference DLL(s) in References\Client"

    # dotnet CLI
    try {
        $dotnetVersion = dotnet --version 2>&1
        if ($LASTEXITCODE -eq 0) { Write-Success "dotnet found: $dotnetVersion" }
        else { Write-Err "dotnet not working"; return $false }
    } catch {
        Write-Err "dotnet not found. Please install .NET SDK"
        return $false
    }

    # 7-Zip
    try {
        $null = 7z 2>&1
        Write-Success "7z (7-Zip) found"
    } catch {
        Write-Err "7z not found. Please install 7-Zip and add to PATH"
        return $false
    }

    return $true
}

# ── Build ─────────────────────────────────────────────────────────────────────
function Build-Plugin {
    Write-Info "Building $PluginName (Release)..."

    if (-not (Test-Path $CsprojPath)) {
        Write-Err "Project file not found: $CsprojPath"
        return $false
    }

    $buildArgs = @(
        "build",
        $CsprojPath,
        "--configuration", "Release",
        "--no-restore"
    )

    Write-Info "Running: dotnet $($buildArgs -join ' ')"
    & dotnet @buildArgs 2>&1 | ForEach-Object { Write-Host $_ }

    if ($LASTEXITCODE -ne 0) {
        Write-Err "Build failed!"
        return $false
    }

    Write-Success "$PluginName built successfully"
    return $true
}

# ── Package ───────────────────────────────────────────────────────────────────
function New-Package {
    param([string]$Version)

    Write-Info "Creating package (v$Version)..."

    $packageRoot = Join-Path $ScriptRoot "Package"
    $pluginDir   = Join-Path $packageRoot "BepInEx\plugins\$OutputName"

    # Clean previous package
    if (-not $SkipClean) {
        if (Test-Path $packageRoot) {
            Write-Info "Cleaning previous package directory..."
            try {
                Remove-Item -Path $packageRoot -Recurse -Force -ErrorAction Stop
            } catch {
                Write-Err "Failed to remove previous package: $($_.Exception.Message)"
                return $false
            }
        }
    }

    # Create target directory
    New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null

    # Locate the built DLL (artifact/ is populated by MSBuild CopyArtifacts target)
    $artifactDir = Join-Path $ScriptRoot "artifact"
    $fallbackDir = Join-Path $ScriptRoot "bin\Release\netstandard2.1"

    $srcDll = $null
    foreach ($dir in @($artifactDir, $fallbackDir)) {
        $candidate = Join-Path $dir "$OutputName.dll"
        if (Test-Path $candidate) { $srcDll = $candidate; break }
    }

    if (-not $srcDll) {
        Write-Err "Plugin DLL not found in artifact\ or bin\Release\netstandard2.1\. Aborting."
        return $false
    }

    Write-Info "Copying DLL from: $srcDll"
    Copy-Item -Path $srcDll -Destination (Join-Path $pluginDir "$OutputName.dll") -Force
    Write-Success "Plugin DLL copied"

    # Show package contents
    Write-Info "Package contents:"
    Get-ChildItem -Path $pluginDir -Recurse | ForEach-Object {
        Write-Host "  $($_.FullName.Replace($pluginDir, '').TrimStart('\'))" -ForegroundColor Gray
    }

    # Create 7z archive
    $archiveName = "${OutputName}-v${Version}.7z"
    $archivePath = Join-Path $ScriptRoot $archiveName

    if (Test-Path $archivePath) { Remove-Item -Path $archivePath -Force }

    Write-Info "Creating archive: $archiveName"
    $sevenZArgs = @("a", "-t7z", "-mx9", "-m0=LZMA2", $archivePath, "BepInEx\*")

    Push-Location $packageRoot
    & 7z @sevenZArgs 2>&1 | ForEach-Object { Write-Host $_ }
    $exitCode = $LASTEXITCODE
    Pop-Location

    if ($exitCode -ne 0) {
        Write-Err "7z archive creation failed!"
        return $false
    }

    Write-Success "Archive created: $archivePath"
    return $true
}

# ── Main ──────────────────────────────────────────────────────────────────────
function Main {
    $Version = Get-ProjectVersion
    Write-Log "=== $PluginName Package Script ===" "Cyan"
    Write-Log "Version : $Version"
    Write-Log ""

    if (-not (Test-Prerequisites)) {
        Write-Err "Prerequisites check failed. Fix the issues above and retry."
        exit 1
    }

    Write-Log ""

    if (-not $SkipBuild) {
        if (-not (Build-Plugin)) {
            Write-Err "Build failed. Aborting."
            exit 1
        }
    } else {
        Write-Warn "Skipping build (-SkipBuild) — using existing artifacts"
    }

    Write-Log ""

    if (-not (New-Package -Version $Version)) {
        Write-Err "Packaging failed. Aborting."
        exit 1
    }

    Write-Log ""
    Write-Success "=== Build and package completed successfully! ==="
    Write-Log "Run  :  .\$PluginName-v${Version}.7z"
    Write-Log "Install: extract archive to your SPTarkov root directory"
}

Main
