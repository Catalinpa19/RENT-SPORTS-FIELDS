# Pin the generated localhost certificate in a separate Edge profile.
$ErrorActionPreference = 'Stop'
$directory = (Resolve-Path "$PSScriptRoot/../artifacts/inspection/local").Path
$certificate = [Security.Cryptography.X509Certificates.X509Certificate2]::CreateFromPem(
    (Get-Content "$directory/localhost.pem" -Raw))
$hash = [Security.Cryptography.SHA256]::HashData($certificate.PublicKey.ExportSubjectPublicKeyInfo())
$pin = [Convert]::ToBase64String($hash)
$edge = "${env:ProgramFiles(x86)}/Microsoft/Edge/Application/msedge.exe"
Start-Process -FilePath $edge -ArgumentList @(
    "--user-data-dir=`"$env:LOCALAPPDATA/SportBook/EdgeProfile`"",
    "--ignore-certificate-errors-spki-list=$pin",
    '--no-first-run',
    'https://localhost:8443/register'
)
