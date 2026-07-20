param(
    [string]$BundlePath,
    [string]$Publisher = "CN=AB248E19-5FDB-4371-81C5-A797E27FDFF5",
    [string]$FriendlyName = "Apple Picture Tools Local MSIX Test Certificate",
    [switch]$TrustMachine,
    [switch]$Install
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

if ([string]::IsNullOrWhiteSpace($BundlePath)) {
    $appPackages = Join-Path $repoRoot "src\ApplePictureTools.Package\AppPackages"
    $latestBundle = Get-ChildItem $appPackages -Filter *.msixbundle -Recurse -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1

    if ($null -eq $latestBundle) {
        throw "No .msixbundle was found under: $appPackages"
    }

    $BundlePath = $latestBundle.FullName
}

$BundlePath = (Resolve-Path $BundlePath).Path

$signTool = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -like "*\x64\signtool.exe" } |
    Sort-Object FullName -Descending |
    Select-Object -First 1

if ($null -eq $signTool) {
    throw "SignTool was not found. Install the Windows 10/11 SDK, then rerun this script."
}

$certificate = Get-ChildItem Cert:\CurrentUser\My |
    Where-Object { $_.Subject -eq $Publisher -and $_.HasPrivateKey } |
    Sort-Object NotAfter -Descending |
    Select-Object -First 1

if ($null -eq $certificate) {
    $certificate = New-SelfSignedCertificate `
        -Type Custom `
        -Subject $Publisher `
        -FriendlyName $FriendlyName `
        -KeyUsage DigitalSignature `
        -CertStoreLocation Cert:\CurrentUser\My `
        -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3")
}

$certPath = Join-Path $repoRoot "artifacts\ApplePictureTools-local-test.cer"
New-Item -ItemType Directory -Force (Split-Path -Parent $certPath) | Out-Null
Export-Certificate -Cert $certificate -FilePath $certPath | Out-Null
Import-Certificate -FilePath $certPath -CertStoreLocation Cert:\CurrentUser\TrustedPeople | Out-Null
Import-Certificate -FilePath $certPath -CertStoreLocation Cert:\CurrentUser\Root | Out-Null

if ($TrustMachine) {
    if (-not (Test-IsAdministrator)) {
        throw "Machine-level certificate trust requires an elevated PowerShell session. Reopen PowerShell as Administrator, then rerun this script with -TrustMachine."
    }

    Import-Certificate -FilePath $certPath -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
    Import-Certificate -FilePath $certPath -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
}

& $signTool.FullName sign /fd SHA256 /sha1 $certificate.Thumbprint $BundlePath
if ($LASTEXITCODE -ne 0) {
    throw "SignTool failed with exit code $LASTEXITCODE."
}

$signature = Get-AuthenticodeSignature $BundlePath
if ($signature.Status -ne "Valid") {
    throw "Signed bundle verification failed. Status: $($signature.Status). $($signature.StatusMessage)"
}

Write-Host "MSIX bundle signed for local sideload testing: $BundlePath"
Write-Host "Certificate exported and trusted for current user: $certPath"

if ($TrustMachine) {
    Write-Host "Certificate trusted for local machine AppX deployment."
}
elseif ($Install) {
    Write-Warning "If Add-AppxPackage fails with 0x800B0109, rerun this script from an elevated PowerShell session with -TrustMachine -Install."
}

if ($Install) {
    Add-AppxPackage -Path $BundlePath
    Write-Host "MSIX bundle installed: $BundlePath"
}