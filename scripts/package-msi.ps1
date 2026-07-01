param(
    [string]$Configuration = "Release",
    [string]$Platform = "x64",
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe"
$toolPath = Join-Path $repoRoot ".tools\wix"
$wixExe = Join-Path $toolPath "wix.exe"
$wixVersion = "6.0.2"
$artifacts = Join-Path $repoRoot "artifacts"
$wixWork = Join-Path $artifacts "wix"
$sourceDir = Join-Path $repoRoot "src\ApplePictureTools.App\bin\$Platform\$Configuration\net8.0-windows10.0.19041.0"
$wxsPath = Join-Path $wixWork "ApplePictureTools.Generated.wxs"
$msiPath = Join-Path $artifacts "ApplePictureTools-$Version-$Configuration-$Platform.msi"

if (-not (Test-Path $msbuild)) {
    throw "Visual Studio MSBuild was not found at '$msbuild'. Install Visual Studio 2022 with Windows App SDK workloads or update this script."
}

function Convert-ToWixId([string]$value) {
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($value)
    $sha = [System.Security.Cryptography.SHA256]::HashData($bytes)
    $hash = -join ($sha[0..7] | ForEach-Object { $_.ToString("x2") })
    return "id_$hash"
}

function Convert-ToXmlText([string]$value) {
    return [System.Security.SecurityElement]::Escape($value)
}

function Get-RelativeParent([string]$relativePath) {
    $parent = [System.IO.Path]::GetDirectoryName($relativePath)
    if ($null -eq $parent) { return "" }
    return $parent.Replace('\', '/')
}

Push-Location $repoRoot
try {
    Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force

    & dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE." }

    & $msbuild src\ApplePictureTools.App\ApplePictureTools.App.csproj /restore /p:Configuration=$Configuration /p:Platform=$Platform /m /v:minimal
    if ($LASTEXITCODE -ne 0) { throw "MSBuild failed with exit code $LASTEXITCODE." }

    if (-not (Test-Path $sourceDir)) {
        throw "Build output folder was not found: $sourceDir"
    }

    if (Test-Path $wixExe) {
        $installedWixVersion = (& $wixExe --version) | Select-Object -First 1
        if ($installedWixVersion -notlike "$wixVersion*") {
            Remove-Item $toolPath -Recurse -Force
        }
    }

    if (-not (Test-Path $wixExe)) {
        New-Item -ItemType Directory -Force $toolPath | Out-Null
        & dotnet tool install wix --tool-path $toolPath --version $wixVersion
        if ($LASTEXITCODE -ne 0) { throw "WiX tool installation failed with exit code $LASTEXITCODE." }
    }

    New-Item -ItemType Directory -Force $wixWork | Out-Null

    $upgradeCode = "{9E807C82-B048-4F52-9F5C-492E9B68EB97}"
    $menuComponentGuid = "{871A2B18-F066-45A6-894B-C9B6DA6B1745}"
    $desktopComponentGuid = "{9C73C3D8-E620-47BD-8C5D-2E39AC051F2E}"
    $registryKey = "Software\ApplePictureTools"

    $components = New-Object System.Collections.Generic.List[string]
    $directoryIds = @{"" = "INSTALLFOLDER"}

    $allDirectories = Get-ChildItem $sourceDir -Directory -Recurse | Sort-Object FullName
    foreach ($directory in $allDirectories) {
        $relative = [System.IO.Path]::GetRelativePath($sourceDir, $directory.FullName).Replace('\', '/')
        $directoryId = Convert-ToWixId "dir:$relative"
        $directoryIds[$relative] = $directoryId
    }

    function Get-DirectoryXml([string]$parentRelative, [int]$indentLevel) {
        $indent = " " * $indentLevel
        $childDirectories = $allDirectories | Where-Object {
            $relative = [System.IO.Path]::GetRelativePath($sourceDir, $_.FullName).Replace('\', '/')
            (Get-RelativeParent $relative) -eq $parentRelative
        }

        $lines = New-Object System.Collections.Generic.List[string]
        foreach ($child in $childDirectories) {
            $relative = [System.IO.Path]::GetRelativePath($sourceDir, $child.FullName).Replace('\', '/')
            $directoryId = $directoryIds[$relative]
            $name = Convert-ToXmlText $child.Name
            $children = Get-DirectoryXml $relative ($indentLevel + 2)
            if ([string]::IsNullOrWhiteSpace($children)) {
                $lines.Add("$indent<Directory Id=`"$directoryId`" Name=`"$name`" />")
            }
            else {
                $lines.Add("$indent<Directory Id=`"$directoryId`" Name=`"$name`">")
                $lines.Add($children)
                $lines.Add("$indent</Directory>")
            }
        }

        return ($lines -join "`r`n")
    }

    $installSubdirectories = Get-DirectoryXml "" 8

    $files = Get-ChildItem $sourceDir -File -Recurse | Sort-Object FullName
    foreach ($file in $files) {
        $relative = [System.IO.Path]::GetRelativePath($sourceDir, $file.FullName).Replace('\', '/')
        $relativeDir = [System.IO.Path]::GetDirectoryName($relative)
        if ($null -eq $relativeDir) { $relativeDir = "" }
        $relativeDir = $relativeDir.Replace('\', '/')
        $directoryId = $directoryIds[$relativeDir]
        $componentId = Convert-ToWixId "cmp:$relative"
        $fileId = Convert-ToWixId "file:$relative"
        $source = Convert-ToXmlText $file.FullName
        $components.Add("    <Component Id=`"$componentId`" Directory=`"$directoryId`" Guid=`"*`"><File Id=`"$fileId`" Source=`"$source`" KeyPath=`"yes`" /></Component>")
    }

    $wxs = @"
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
  <Package Name="Apple Picture Tools" Manufacturer="编码者卢布" Version="$Version.0" UpgradeCode="$upgradeCode" Scope="perMachine">
    <SummaryInformation Description="Apple Picture Tools Installer" Manufacturer="编码者卢布" />
    <MajorUpgrade DowngradeErrorMessage="A newer version of Apple Picture Tools is already installed." />
    <MediaTemplate EmbedCab="yes" />

    <StandardDirectory Id="ProgramFiles64Folder">
            <Directory Id="INSTALLFOLDER" Name="Apple Picture Tools">
$installSubdirectories
            </Directory>
    </StandardDirectory>
    <StandardDirectory Id="ProgramMenuFolder">
      <Directory Id="ApplicationProgramsFolder" Name="Apple Picture Tools" />
    </StandardDirectory>
    <StandardDirectory Id="DesktopFolder" />

    <Component Id="StartMenuShortcutComponent" Directory="ApplicationProgramsFolder" Guid="$menuComponentGuid">
      <Shortcut Id="ApplicationStartMenuShortcut" Name="Apple Picture Tools" Description="Convert iPhone HEIC, HEIF, and LIVP files" Target="[INSTALLFOLDER]ApplePictureTools.App.exe" WorkingDirectory="INSTALLFOLDER" />
      <RemoveFolder Id="ApplicationProgramsFolder" On="uninstall" />
      <RegistryValue Root="HKCU" Key="$registryKey" Name="StartMenuShortcut" Type="integer" Value="1" KeyPath="yes" />
    </Component>

    <Component Id="DesktopShortcutComponent" Directory="DesktopFolder" Guid="$desktopComponentGuid">
      <Shortcut Id="ApplicationDesktopShortcut" Name="Apple Picture Tools" Description="Convert iPhone HEIC, HEIF, and LIVP files" Target="[INSTALLFOLDER]ApplePictureTools.App.exe" WorkingDirectory="INSTALLFOLDER" />
      <RegistryValue Root="HKCU" Key="$registryKey" Name="DesktopShortcut" Type="integer" Value="1" KeyPath="yes" />
    </Component>

$($components -join "`r`n")

    <Feature Id="MainFeature" Title="Apple Picture Tools" Level="1">
      <ComponentRef Id="StartMenuShortcutComponent" />
      <ComponentRef Id="DesktopShortcutComponent" />
$($components | ForEach-Object { if ($_ -match 'Component Id="([^"]+)"') { "      <ComponentRef Id=`"$($Matches[1])`" />" } } | Out-String)
    </Feature>
  </Package>
</Wix>
"@

    Set-Content -Path $wxsPath -Value $wxs -Encoding UTF8

    if (Test-Path $msiPath) {
        Remove-Item $msiPath -Force
    }

    & $wixExe build $wxsPath -arch x64 -o $msiPath
    if ($LASTEXITCODE -ne 0) { throw "WiX MSI build failed with exit code $LASTEXITCODE." }

    if (-not (Test-Path $msiPath)) {
        throw "WiX completed but MSI was not found: $msiPath"
    }

    Write-Host "MSI package created: $msiPath"
    Write-Host "Windows App Runtime 2.2 is still required on the target machine. FFmpeg is optional for MOV to MP4."
}
finally {
    Pop-Location
}