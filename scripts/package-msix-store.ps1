param(
    [string]$Configuration = "Release",
    [string]$Platform = "x64",
    [string]$Version = "1.0.0.0",
    [string]$PackageIdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe"
$packageProject = Join-Path $repoRoot "src\ApplePictureTools.Package\ApplePictureTools.Package.wapproj"
$manifestPath = Join-Path $repoRoot "src\ApplePictureTools.Package\Package.appxmanifest"
$appPackages = Join-Path $repoRoot "src\ApplePictureTools.Package\AppPackages"

if (-not (Test-Path $msbuild)) {
    throw "Visual Studio MSBuild was not found at '$msbuild'. Install Visual Studio 2022 with Windows App SDK and UWP packaging workloads."
}

if (-not (Test-Path $packageProject)) {
    throw "MSIX packaging project was not found: $packageProject"
}

function Convert-ToPackageVersion([string]$value) {
    $parts = $value.Split('.', [System.StringSplitOptions]::RemoveEmptyEntries)
    if ($parts.Count -gt 4) {
        throw "MSIX package version must use Major.Minor.Build.Revision, for example 1.0.0.0."
    }

    while ($parts.Count -lt 4) {
        $parts += "0"
    }

    foreach ($part in $parts) {
        $number = 0
        if (-not [int]::TryParse($part, [ref]$number) -or $number -lt 0 -or $number -gt 65535) {
            throw "Invalid MSIX version part '$part'. Each version part must be an integer from 0 to 65535."
        }
    }

    return ($parts -join ".")
}

function Set-PackageManifestValue {
    param(
        [xml]$Manifest,
        [string]$XPath,
        [string]$AttributeName,
        [string]$Value
    )

    if ([string]::IsNullOrWhiteSpace($Value)) { return }

    $namespaceManager = New-Object System.Xml.XmlNamespaceManager($Manifest.NameTable)
    $namespaceManager.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
    $node = $Manifest.SelectSingleNode($XPath, $namespaceManager)
    if ($null -eq $node) {
        throw "Manifest node was not found for XPath: $XPath"
    }

    $node.SetAttribute($AttributeName, $Value)
}

Push-Location $repoRoot
try {
    Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force

    $packageVersion = Convert-ToPackageVersion $Version

    [xml]$manifest = Get-Content $manifestPath
    Set-PackageManifestValue $manifest "/m:Package/m:Identity" "Version" $packageVersion
    Set-PackageManifestValue $manifest "/m:Package/m:Identity" "Name" $PackageIdentityName
    Set-PackageManifestValue $manifest "/m:Package/m:Identity" "Publisher" $Publisher

    if (-not [string]::IsNullOrWhiteSpace($PublisherDisplayName)) {
        $namespaceManager = New-Object System.Xml.XmlNamespaceManager($manifest.NameTable)
        $namespaceManager.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
        $publisherDisplayNameNode = $manifest.SelectSingleNode("/m:Package/m:Properties/m:PublisherDisplayName", $namespaceManager)
        if ($null -eq $publisherDisplayNameNode) {
            throw "PublisherDisplayName node was not found in Package.appxmanifest."
        }

        $publisherDisplayNameNode.InnerText = $PublisherDisplayName
    }

    $manifest.Save($manifestPath)

    & dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE." }

    if (Test-Path $appPackages) {
        Remove-Item $appPackages -Recurse -Force
    }

    & $msbuild $packageProject `
        /restore `
        /p:Configuration=$Configuration `
        /p:Platform=$Platform `
        /p:GenerateAppxPackageOnBuild=true `
        /p:UapAppxPackageBuildMode=StoreUpload `
        /p:AppxBundle=Always `
        /p:AppxBundlePlatforms=$Platform `
        /p:AppxPackageSigningEnabled=false `
        /m `
        /v:minimal
    if ($LASTEXITCODE -ne 0) { throw "MSIX Store package build failed with exit code $LASTEXITCODE." }

    $uploadPackage = Get-ChildItem $appPackages -Filter *.msixupload -Recurse -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($null -eq $uploadPackage) {
        throw "MSIX upload package was not found under: $appPackages"
    }

    Write-Host "MSIX upload package created: $($uploadPackage.FullName)"
    Write-Host "Submit the .msixupload file to Partner Center. The Store will sign the package during certification."
}
finally {
    Pop-Location
}