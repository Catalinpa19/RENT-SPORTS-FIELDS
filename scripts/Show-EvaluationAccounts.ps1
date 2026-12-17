# Display only in the user's own terminal. No database or API access is required.
$ErrorActionPreference = 'Stop'
foreach ($role in 'admin','owner') {
    $password = Import-Clixml "$env:LOCALAPPDATA/SportBook/$role.xml"
    Write-Host "$role@sportbook.test   $([Net.NetworkCredential]::new('', $password).Password)"
}
