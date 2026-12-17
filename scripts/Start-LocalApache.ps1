param([string]$ApacheRoot = "$PSScriptRoot/../artifacts/inspection/httpd/Apache24")
$ErrorActionPreference = 'Stop'
$apache = (Resolve-Path $ApacheRoot).Path.Replace('\','/')
$web = (Resolve-Path "$PSScriptRoot/../frontend/dist").Path.Replace('\','/')
if (!(Test-Path "$web/.htaccess")) { throw 'Build frontend/dist before starting Apache.' }
$dir = (New-Item -ItemType Directory -Force "$PSScriptRoot/../artifacts/inspection/local").FullName.Replace('\','/')
if (!(Test-Path "$dir/localhost.pem")) {
    $rsa = [Security.Cryptography.RSA]::Create(3072)
    $req = [Security.Cryptography.X509Certificates.CertificateRequest]::new(
        'CN=localhost', $rsa, 'SHA256', [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $san = [Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
    $san.AddDnsName('localhost')
    $san.AddIpAddress([ipaddress]::Loopback)
    $req.CertificateExtensions.Add($san.Build())
    $cert = $req.CreateSelfSigned([DateTimeOffset]::Now.AddMinutes(-5), [DateTimeOffset]::Now.AddDays(90))
    Set-Content "$dir/localhost.key" $rsa.ExportPkcs8PrivateKeyPem() -Encoding ascii
    Set-Content "$dir/localhost.pem" $cert.ExportCertificatePem() -Encoding ascii
    $cert.Dispose()
    $rsa.Dispose()
}
$modules = 'authz_core','dir','mime','rewrite','headers','ssl','socache_shmcb','proxy','proxy_http','log_config'
$loads = $modules | ForEach-Object { "LoadModule ${_}_module modules/mod_$_.so" }
@"
ServerRoot "$apache"
$($loads -join [Environment]::NewLine)
ServerName localhost
Listen 127.0.0.1:8443
ServerTokens Prod
ServerSignature Off
PidFile "$dir/httpd.pid"
ErrorLog "$dir/error.log"
CustomLog "$dir/access.log" "%h %t %m %U %>s"
TypesConfig conf/mime.types
SSLEngine on
SSLProtocol -all +TLSv1.2 +TLSv1.3
SSLCertificateFile "$dir/localhost.pem"
SSLCertificateKeyFile "$dir/localhost.key"
SSLSessionCache "shmcb:$dir/session(512000)"
DocumentRoot "$web"
<Directory />
    Require all denied
</Directory>
<Directory "$web">
    Options FollowSymLinks
    AllowOverride All
    Require all granted
</Directory>
ProxyRequests Off
ProxyPass /api/ http://127.0.0.1:5284/api/
ProxyPassReverse /api/ http://127.0.0.1:5284/api/
"@ | Set-Content "$dir/httpd.conf" -Encoding utf8NoBOM
& "$apache/bin/httpd.exe" -t -f "$dir/httpd.conf"
if ($LASTEXITCODE) { throw 'Apache configuration check failed.' }
Write-Host 'Serving https://localhost:8443 on loopback. Stop with Ctrl+C.'
& "$apache/bin/httpd.exe" -X -f "$dir/httpd.conf"
