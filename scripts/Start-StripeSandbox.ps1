# Dot-source before launching SportBook from this PowerShell session.
$stripeCli = (Resolve-Path "$PSScriptRoot/../artifacts/stripe-cli/stripe.exe" -ErrorAction Stop).Path
if ($env:STRIPE_API_KEY) { throw 'Use a shell without STRIPE_API_KEY for the sandbox profile.' }
$stripeBalance = & $stripeCli balance retrieve -p sportbook | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or $stripeBalance.livemode -ne $false) {
    throw 'Sign in to a Stripe sandbox with stripe login -p sportbook.'
}
$stripeSigningKey = & $stripeCli listen -p sportbook --print-secret |
    Where-Object { $_ -match '^whsec_[a-zA-Z0-9]+$' } | Select-Object -First 1
if (!$stripeSigningKey) { throw 'Cannot obtain the sandbox webhook signing secret.' }
$env:Stripe__SandboxCli = $stripeCli
$env:Stripe__WebhookSecret = $stripeSigningKey
$env:FrontendOrigin = 'http://127.0.0.1:5284'
$stripeListener = Start-Process -FilePath $stripeCli -WindowStyle Hidden -PassThru -ArgumentList @(
    'listen', '-p', 'sportbook', '--events',
    'checkout.session.completed,checkout.session.expired,checkout.session.async_payment_succeeded,checkout.session.async_payment_failed',
    '--forward-to', "$env:FrontendOrigin/api/payments/webhook"
)
Write-Host 'Sandbox listener started. After testing, run $stripeListener.Kill() in this shell.'
