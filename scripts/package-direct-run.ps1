param(
    [string]$Configuration = "Release",
    [string]$Platform = "x64",
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe"

if (-not (Test-Path $msbuild)) {
    throw "Visual Studio MSBuild was not found at '$msbuild'. Install Visual Studio 2022 with Windows App SDK workloads or update this script."
}

Push-Location $repoRoot
try {
    Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force

    & dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
    & $msbuild src\ApplePictureTools.App\ApplePictureTools.App.csproj /restore /p:Configuration=$Configuration /p:Platform=$Platform /m /v:minimal

    $source = Join-Path $repoRoot "src\ApplePictureTools.App\bin\$Platform\$Configuration\net8.0-windows10.0.19041.0"
    if (-not (Test-Path $source)) {
        throw "Build output folder was not found: $source"
    }

    $artifacts = Join-Path $repoRoot "artifacts"
    $packageName = "ApplePictureTools-$Version-$Configuration-$Platform"
    $packageFolder = Join-Path $artifacts $packageName
    $zipPath = Join-Path $artifacts "$packageName.zip"

    if (Test-Path $packageFolder) {
        Remove-Item $packageFolder -Recurse -Force
    }

    New-Item -ItemType Directory -Force $packageFolder | Out-Null
    Copy-Item "$source\*" $packageFolder -Recurse -Force

    if (Test-Path $zipPath) {
        Remove-Item $zipPath -Force
    }

    Compress-Archive -Path "$packageFolder\*" -DestinationPath $zipPath -Force

    Write-Host "Direct-run package created: $zipPath"
    Write-Host "Users should extract the zip and run ApplePictureTools.App.exe. Windows App Runtime 2.2 is required."
}
finally {
    Pop-Location
}