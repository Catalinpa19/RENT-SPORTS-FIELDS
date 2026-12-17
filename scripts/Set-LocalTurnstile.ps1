# Windows DPAPI binds the secret to the current Windows user.
$ErrorActionPreference = 'Stop'
$directory = New-Item -ItemType Directory -Force "$env:LOCALAPPDATA/SportBook"
$site = (Read-Host 'Turnstile site key').Trim()
$secret = Read-Host 'Turnstile secret key (hidden)' -AsSecureString
if ($site -notmatch '^[A-Za-z0-9_-]{10,100}$' -or $secret.Length -lt 16) {
    throw 'Check both values in the Turnstile dashboard.'
}
[PSCustomObject]@{ SiteKey = $site; Secret = $secret } |
    Export-Clixml -LiteralPath "$directory/turnstile.xml"
Write-Host 'Saved for the current Windows user. Restart the evaluation app to apply.'
