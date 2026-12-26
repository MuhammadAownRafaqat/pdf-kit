param(
  [string]$Publisher,
  [string]$TestDir,
  [string]$TestManifest,
  [string]$PackageDir,
  [string]$PfxPath,
  [string]$Password
)
$ErrorActionPreference = 'Stop'
trap {
  Write-Host "::error::$($_.Exception.Message)"
  Write-Host $_.ScriptStackTrace
  throw
}

# Build the test package with the test publisher.
$arguments = @('src\PdfKit.App\PdfKit.App.csproj', '/p:Configuration=Release', '/p:Platform=x64',
  '/p:GenerateAppxPackageOnBuild=true', '/p:UapAppxPackageBuildMode=SideloadOnly', '/p:AppxBundle=Never',
  '/p:AppxPackageSigningEnabled=false', ('/p:AppxManifestPath=' + $TestManifest),
  ('/p:AppxPackageDir=' + $PackageDir + '\'))
& msbuild @arguments 2>&1 | Tee-Object -FilePath build-test-app.log | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) {
  Select-String -Path build-test-app.log -Pattern 'error [A-Z]+[0-9]+', ': error ' |
    Select-Object -First 30 | ForEach-Object { Write-Host "::error::$($_.Line.Trim())" }
  exit $LASTEXITCODE
}
$builtMsix = Get-ChildItem -Path $PackageDir -Recurse -Filter '*.msix' -File |
  Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $builtMsix) { throw 'The test build did not create an MSIX file.' }

# Sign with signtool (SHA256) and check the signature.
$sdkBin = [Environment]::GetFolderPath('ProgramFilesX86')
$signtool = Get-ChildItem -Path (Join-Path $sdkBin 'Windows Kits\10\bin') -Filter 'signtool.exe' -Recurse -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -match '\\x64\\signtool\.exe$' } |
  Sort-Object { $_.Directory.Parent.Name } -Descending | Select-Object -First 1
if (-not $signtool) { throw 'signtool.exe was not found in the Windows SDK.' }
$signedMsix = Join-Path $TestDir 'PDFKit-Test-Signed.msix'
Copy-Item -LiteralPath $builtMsix.FullName -Destination $signedMsix -Force
& $signtool.FullName sign /fd SHA256 /f $PfxPath /p $Password /d 'PDF Kit (test)' $signedMsix
if ($LASTEXITCODE -ne 0) { throw "signtool sign failed with exit code $LASTEXITCODE." }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($signedMsix)
try { $signature = $zip.Entries | Where-Object { $_.FullName -eq 'AppxSignature.p7x' } } finally { $zip.Dispose() }
if (-not $signature) { throw 'The signed MSIX does not contain AppxSignature.p7x.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'INSTALL-TESTING.txt') -Destination $TestDir -Force
Write-Host "Signed package: $signedMsix"
Write-Host "Certificate subject: $Publisher"
