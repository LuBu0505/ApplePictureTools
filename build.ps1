param(
    [string]$Configuration = "Debug",
    [string]$Platform = "x64"
)

$ErrorActionPreference = "Stop"

$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe"
if (-not (Test-Path $msbuild)) {
    throw "Visual Studio MSBuild was not found at '$msbuild'. Install Visual Studio 2022 with Windows App SDK workloads or update build.ps1."
}

Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force

& dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
& $msbuild src\ApplePictureTools.App\ApplePictureTools.App.csproj /restore /p:Configuration=$Configuration /p:Platform=$Platform /m /v:minimal