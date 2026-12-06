<#
.SYNOPSIS
  Installs or updates the PhaseK4docfx DocFX template.

.EXAMPLE
  .\scripts\install-template.ps1 -Repo KryKomDev/PhaseK4docfx
  .\scripts\install-template.ps1 -Repo KryKomDev/PhaseK4docfx -Version v1.0.0 -Destination docs\templates\phasek4docfx
  .\scripts\install-template.ps1 -Local -Destination C:\my-docs\templates\phasek4docfx
#>
[CmdletBinding()]
param(
    [string]$Destination = "templates/phasek4docfx",
    [string]$Repo = "KryKomDev/PhaseK4docfx",
    [string]$Version = "latest",
    [switch]$Local
)

$ErrorActionPreference = "Stop"

function Resolve-GitHubRepo {
    param([string]$ExplicitRepo)
    if (-not [string]::IsNullOrWhiteSpace($ExplicitRepo)) {
        return $ExplicitRepo.Trim()
    }
    try {
        $origin = (git remote get-url origin 2>$null)
        if ($origin -match 'github\.com[:/]([^/]+/[^/.]+?)(?:\.git)?$') {
            return $Matches[1]
        }
    } catch {}
    throw "Could not auto-detect GitHub repository. Pass -Repo <owner/repo> or use -Local."
}

function Read-InstalledVersion {
    param([string]$DestPath)
    $marker = Join-Path $DestPath ".phasek4docfx-version"
    if (Test-Path $marker) {
        return (Get-Content -Path $marker -Raw).Trim()
    }
    return $null
}

$destFull = if ([System.IO.Path]::IsPathRooted($Destination)) {
    [System.IO.Path]::GetFullPath($Destination)
} else {
    [System.IO.Path]::GetFullPath((Join-Path (Get-Location) $Destination))
}
$previousVersion = Read-InstalledVersion -DestPath $destFull

$tempStage = Join-Path ([System.IO.Path]::GetTempPath()) ("phasek4docfx-" + [System.Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $tempStage | Out-Null

try {
    $installedTag = "local"

    if ($Local) {
        $repoRoot = Split-Path -Parent $PSScriptRoot
        $localTemplate = Join-Path $repoRoot "template"
        if (-not (Test-Path $localTemplate)) {
            throw "Local template directory not found at '$localTemplate'."
        }
        Copy-Item -Path (Join-Path $localTemplate "*") -Destination $tempStage -Recurse -Force
    } else {
        $resolvedRepo = Resolve-GitHubRepo -ExplicitRepo $Repo
        $apiUrl = if ($Version -eq "latest") {
            "https://api.github.com/repos/$resolvedRepo/releases/latest"
        } else {
            "https://api.github.com/repos/$resolvedRepo/releases/tags/$Version"
        }

        $headers = @{ "User-Agent" = "PhaseK4docfx-Installer" }
        Write-Host "Fetching release metadata from $apiUrl..."
        $release = Invoke-RestMethod -Uri $apiUrl -Headers $headers
        $installedTag = $release.tag_name

        if ($previousVersion -and $previousVersion -eq $installedTag) {
            Write-Host "PhaseK4docfx $installedTag is already installed at '$destFull'."
            return
        }

        $asset = $release.assets | Where-Object { $_.name -eq "phasek4docfx-template.zip" } | Select-Object -First 1
        if (-not $asset) {
            throw "Release '$installedTag' does not contain 'phasek4docfx-template.zip'."
        }

        $zipPath = Join-Path $tempStage "phasek4docfx-template.zip"
        $extractDir = Join-Path $tempStage "extracted"
        Write-Host "Downloading $($asset.browser_download_url)..."
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -Headers $headers
        Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force
        Remove-Item -Path $zipPath -Force
        $tempStage = $extractDir
    }

    # Replace destination cleanly so stale files from older versions do not remain
    if (Test-Path $destFull) {
        Remove-Item -Path $destFull -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $destFull | Out-Null
    Copy-Item -Path (Join-Path $tempStage "*") -Destination $destFull -Recurse -Force
    Set-Content -Path (Join-Path $destFull ".phasek4docfx-version") -Value $installedTag -NoNewline

    if ($previousVersion) {
        Write-Host "Updated PhaseK4docfx ($previousVersion -> $installedTag) in '$destFull'."
    } else {
        Write-Host "Installed PhaseK4docfx ($installedTag) in '$destFull'."
    }

    Write-Host ""
    Write-Host "Add to your docfx.json:"
    Write-Host "  `"template`": [`"default`", `"modern`", `"$Destination`"]"
} finally {
    $cleanupRoot = Split-Path -Parent $tempStage
    if ((Split-Path -Leaf $tempStage) -eq "extracted" -and (Test-Path $cleanupRoot)) {
        Remove-Item -Path $cleanupRoot -Recurse -Force -ErrorAction SilentlyContinue
    } elseif (Test-Path $tempStage) {
        Remove-Item -Path $tempStage -Recurse -Force -ErrorAction SilentlyContinue
    }
}
