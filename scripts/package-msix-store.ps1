param(
    [string]$Configuration = "Release",
    [string]$Platform = "x64",
    [string]$Version = "1.0.0.0",
    [string]$PackageIdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName,
    [string]$DisplayName
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe"
$packageProject = Join-Path $repoRoot "src\ApplePictureTools.Package\ApplePictureTools.Package.wapproj"
$manifestPath = Join-Path $repoRoot "src\ApplePictureTools.Package\Package.appxmanifest"
$appPackages = Join-Path $repoRoot "src\ApplePictureTools.Package\AppPackages"
$packageBin = Join-Path $repoRoot "src\ApplePictureTools.Package\bin"
$packageObj = Join-Path $repoRoot "src\ApplePictureTools.Package\obj"
$packageBundleArtifacts = Join-Path $repoRoot "src\ApplePictureTools.Package\BundleArtifacts"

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

    if ([int]$parts[3] -ne 0) {
        throw "Microsoft Store MSIX packages must use revision 0. Use a version like 1.0.1.0 instead of $value."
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
    $namespaceManager.AddNamespace("uap", "http://schemas.microsoft.com/appx/manifest/uap/windows10")
    $node = $Manifest.SelectSingleNode($XPath, $namespaceManager)
    if ($null -eq $node) {
        throw "Manifest node was not found for XPath: $XPath"
    }

    $node.SetAttribute($AttributeName, $Value)
}

function Set-PackageManifestText {
    param(
        [xml]$Manifest,
        [string]$XPath,
        [string]$Value
    )

    if ([string]::IsNullOrWhiteSpace($Value)) { return }

    $namespaceManager = New-Object System.Xml.XmlNamespaceManager($Manifest.NameTable)
    $namespaceManager.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
    $namespaceManager.AddNamespace("uap", "http://schemas.microsoft.com/appx/manifest/uap/windows10")
    $node = $Manifest.SelectSingleNode($XPath, $namespaceManager)
    if ($null -eq $node) {
        throw "Manifest node was not found for XPath: $XPath"
    }

    $node.InnerText = $Value
}

function Assert-PackageManifestValue {
    param(
        [string]$Name,
        [string]$Actual,
        [string]$Expected
    )

    if ([string]::IsNullOrWhiteSpace($Expected)) { return }

    if ($Actual -ne $Expected) {
        throw "Packaged manifest validation failed for $Name. Actual: '$Actual'. Expected: '$Expected'."
    }
}

function Test-UploadPackageManifest {
    param(
        [System.IO.FileInfo]$UploadPackage,
        [string]$ExpectedName,
        [string]$ExpectedPublisher,
        [string]$ExpectedDisplayName,
        [string]$ExpectedPublisherDisplayName
    )

    $tempPath = Join-Path ([System.IO.Path]::GetTempPath()) ("apt_msix_verify_" + [guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Force $tempPath | Out-Null

    try {
        $uploadZip = Join-Path $tempPath "upload.zip"
        Copy-Item $UploadPackage.FullName $uploadZip
        Expand-Archive -Path $uploadZip -DestinationPath (Join-Path $tempPath "upload") -Force

        $bundle = Get-ChildItem (Join-Path $tempPath "upload") -Filter *.msixbundle -Recurse | Select-Object -First 1
        if ($null -eq $bundle) { throw "The upload package does not contain an .msixbundle file." }

        $bundleZip = Join-Path $tempPath "bundle.zip"
        Copy-Item $bundle.FullName $bundleZip
        Expand-Archive -Path $bundleZip -DestinationPath (Join-Path $tempPath "bundle") -Force

        $packagedManifest = $null
        foreach ($msix in Get-ChildItem (Join-Path $tempPath "bundle") -Filter *.msix -Recurse) {
            $appPath = Join-Path $tempPath ("app_" + [System.IO.Path]::GetFileNameWithoutExtension($msix.Name))
            $msixZip = Join-Path $tempPath ($msix.BaseName + ".zip")
            Copy-Item $msix.FullName $msixZip
            Expand-Archive -Path $msixZip -DestinationPath $appPath -Force

            $manifestFile = Get-ChildItem $appPath -Filter AppxManifest.xml -Recurse | Select-Object -First 1
            if ($null -eq $manifestFile) { continue }

            [xml]$candidateManifest = Get-Content $manifestFile.FullName
            $candidateNamespaceManager = New-Object System.Xml.XmlNamespaceManager($candidateManifest.NameTable)
            $candidateNamespaceManager.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
            if ($candidateManifest.SelectSingleNode("/m:Package/m:Applications/m:Application", $candidateNamespaceManager) -ne $null) {
                $packagedManifest = $candidateManifest
                break
            }
        }

        if ($null -eq $packagedManifest) { throw "The bundle does not contain an app .msix package with an Application manifest." }

        $namespaceManager = New-Object System.Xml.XmlNamespaceManager($packagedManifest.NameTable)
        $namespaceManager.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
        $namespaceManager.AddNamespace("uap", "http://schemas.microsoft.com/appx/manifest/uap/windows10")

        $identity = $packagedManifest.SelectSingleNode("/m:Package/m:Identity", $namespaceManager)
        $displayNameNode = $packagedManifest.SelectSingleNode("/m:Package/m:Properties/m:DisplayName", $namespaceManager)
        $publisherDisplayNameNode = $packagedManifest.SelectSingleNode("/m:Package/m:Properties/m:PublisherDisplayName", $namespaceManager)
        $visualElements = $packagedManifest.SelectSingleNode("/m:Package/m:Applications/m:Application/uap:VisualElements", $namespaceManager)
        $defaultTile = $packagedManifest.SelectSingleNode("/m:Package/m:Applications/m:Application/uap:VisualElements/uap:DefaultTile", $namespaceManager)

        Assert-PackageManifestValue "Identity Name" $identity.Name $ExpectedName
        Assert-PackageManifestValue "Identity Publisher" $identity.Publisher $ExpectedPublisher
        Assert-PackageManifestValue "Properties DisplayName" $displayNameNode.InnerText $ExpectedDisplayName
        Assert-PackageManifestValue "PublisherDisplayName" $publisherDisplayNameNode.InnerText $ExpectedPublisherDisplayName
        Assert-PackageManifestValue "VisualElements DisplayName" $visualElements.DisplayName $ExpectedDisplayName
        Assert-PackageManifestValue "DefaultTile ShortName" $defaultTile.ShortName $ExpectedDisplayName

        Write-Host "Packaged manifest verified: $($identity.Name), $($identity.Publisher), $($displayNameNode.InnerText)"
    }
    finally {
        if (Test-Path $tempPath) {
            Remove-Item $tempPath -Recurse -Force
        }
    }
}

Push-Location $repoRoot
try {
    Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force

    $packageVersion = Convert-ToPackageVersion $Version

    [xml]$manifest = Get-Content $manifestPath
    Set-PackageManifestValue $manifest "/m:Package/m:Identity" "Version" $packageVersion
    Set-PackageManifestValue $manifest "/m:Package/m:Identity" "Name" $PackageIdentityName
    Set-PackageManifestValue $manifest "/m:Package/m:Identity" "Publisher" $Publisher
    Set-PackageManifestText $manifest "/m:Package/m:Properties/m:DisplayName" $DisplayName
    Set-PackageManifestValue $manifest "/m:Package/m:Applications/m:Application/uap:VisualElements" "DisplayName" $DisplayName
    Set-PackageManifestValue $manifest "/m:Package/m:Applications/m:Application/uap:VisualElements/uap:DefaultTile" "ShortName" $DisplayName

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

    foreach ($path in @($appPackages, $packageBin, $packageObj, $packageBundleArtifacts)) {
        if (Test-Path $path) {
            Remove-Item $path -Recurse -Force
        }
    }

    & $msbuild $packageProject `
        /restore `
        /p:Configuration=$Configuration `
        /p:Platform=$Platform `
        /p:GenerateAppxPackageOnBuild=true `
        /p:UapAppxPackageBuildMode=StoreUpload `
        /p:AppxBundle=Always `
        /p:AppxBundlePlatforms=$Platform `
        /p:AppxBundleAutoResourcePackageQualifiers="Scale|DXFeatureLevel" `
        /p:WindowsAppSDKSelfContained=true `
        /p:AppxPackageSigningEnabled=false `
        /m `
        /v:minimal
    if ($LASTEXITCODE -ne 0) { throw "MSIX Store package build failed with exit code $LASTEXITCODE." }

    $uploadPackage = Get-ChildItem $appPackages -Filter *.msixupload -Recurse -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($null -eq $uploadPackage) {
        throw "MSIX upload package was not found under: $appPackages"
    }

    Test-UploadPackageManifest $uploadPackage $PackageIdentityName $Publisher $DisplayName $PublisherDisplayName

    Write-Host "MSIX upload package created: $($uploadPackage.FullName)"
    Write-Host "Submit the .msixupload file to Partner Center. The Store will sign the package during certification."
}
finally {
    Pop-Location
}