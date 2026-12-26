$ErrorActionPreference = 'Stop'
trap {
  Write-Host "::error::$($_.Exception.Message)"
  Write-Host $_.ScriptStackTrace
  exit 1
}
$publisher = 'CN=PDFKit Test'
$root = $env:GITHUB_WORKSPACE
$testDir = Join-Path $root 'artifacts\test-signed'
$manifestDir = Join-Path $root 'artifacts\test-manifest'
$packageDir = Join-Path $root 'artifacts\msix-test'
$pfxPath = Join-Path $env:RUNNER_TEMP 'PDFKit-Test.pfx'
New-Item -ItemType Directory -Force -Path $testDir, $manifestDir, $packageDir | Out-Null

# Test manifest: only the Identity Publisher changes.
$testManifest = Join-Path $manifestDir 'Package.appxmanifest'
[xml]$manifest = Get-Content -Raw -LiteralPath 'src\PdfKit.App\Package.appxmanifest'
$manifest.Package.Identity.Publisher = $publisher
$settings = New-Object System.Xml.XmlWriterSettings
$settings.Encoding = New-Object System.Text.UTF8Encoding($false)
$settings.Indent = $true
$writer = [System.Xml.XmlWriter]::Create($testManifest, $settings)
try { $manifest.Save($writer) } finally { $writer.Close() }

# Self-signed code-signing certificate for testing only.
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $publisher `
  -KeyExportPolicy Exportable -KeyLength 2048 -HashAlgorithm SHA256 `
  -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddYears(1)
$password = [Guid]::NewGuid().ToString('N')
$securePassword = ConvertTo-SecureString -String $password -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $securePassword | Out-Null
Export-Certificate -Cert $cert -FilePath (Join-Path $testDir 'PDFKit-Test.cer') | Out-Null

& (Join-Path $PSScriptRoot 'sign-test-msix.ps1') -Publisher $publisher `
  -TestDir $testDir -TestManifest $testManifest -PackageDir $packageDir `
  -PfxPath $pfxPath -Password $password
