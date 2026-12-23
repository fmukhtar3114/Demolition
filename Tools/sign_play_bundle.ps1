# Signs Build\Android\Demolition.aab with your own upload key, ready for the Play Console.
# The first run creates the key. Back up the key file and its password: every later update needs the same ones.
# The password is asked for here and is never saved. (DEMOLITION_KEY_PASS can supply it instead, for automated builds.)
param(
    [string]$Bundle = "$PSScriptRoot\..\Build\Android\Demolition.aab",
    [string]$Out = "$PSScriptRoot\..\Build\Android\Demolition-play.aab",
    [string]$Key = "$env:USERPROFILE\Keys\demolition-upload.keystore",
    [string]$Jdk = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK"
)
$ErrorActionPreference = "Stop"
$alias = "upload"
$keytool = "$Jdk\bin\keytool.exe"; $jarsigner = "$Jdk\bin\jarsigner.exe"

function Read-KeyPassword([string]$prompt) {
    $s = Read-Host $prompt -AsSecureString
    [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($s))
}
function Stop-Script([string]$message) { Write-Host $message -ForegroundColor Red; exit 1 }

if (-not (Test-Path $Bundle)) { Stop-Script "No bundle at $Bundle. Build it first: Demolition > Build > Android bundle (Google Play)." }
foreach ($t in $keytool, $jarsigner) { if (-not (Test-Path $t)) { Stop-Script "Missing $t" } }

$given = $env:DEMOLITION_KEY_PASS
$tmp = "$Out.tmp"
try {
    if (-not (Test-Path $Key)) {
        Write-Host "Creating your upload key: $Key"
        if (-not $given) {
            $a = Read-KeyPassword "Choose a password (6 characters or more)"
            if ($a.Length -lt 6) { Stop-Script "The password is too short. Nothing was created." }
            if ($a -cne (Read-KeyPassword "Type it again")) { Stop-Script "The passwords do not match. Nothing was created." }
            $env:DEMOLITION_KEY_PASS = $a
        }
        New-Item -ItemType Directory -Force (Split-Path $Key) | Out-Null
        & $keytool -genkeypair -keystore $Key -storetype PKCS12 -alias $alias -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=ZHStudio" -storepass:env DEMOLITION_KEY_PASS
        if ($LASTEXITCODE -ne 0) { Stop-Script "The key could not be created." }
    }
    elseif (-not $given) { $env:DEMOLITION_KEY_PASS = Read-KeyPassword "Password for $Key" }

    # Unity signs with a debug key when no other is set; take that signature off a copy first
    Copy-Item $Bundle $tmp -Force
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open((Resolve-Path $tmp).Path, "Update")
    try { @($zip.Entries | Where-Object { $_.FullName -match '^META-INF/([^/]+\.(SF|RSA|DSA|EC)|MANIFEST\.MF)$' }) | ForEach-Object { $_.Delete() } } finally { $zip.Dispose() }

    & $jarsigner -keystore $Key -storepass:env DEMOLITION_KEY_PASS -sigalg SHA256withRSA -digestalg SHA-256 $tmp $alias | Select-Object -Last 1
    if ($LASTEXITCODE -ne 0) { Stop-Script "Signing failed. Is the password right?" }
    $check = & $jarsigner -verify -verbose:summary -certs $tmp
    if ($LASTEXITCODE -ne 0 -or -not ($check -match "jar verified") -or ($check -match "Android Debug")) { Stop-Script "The signature check failed." }
    Move-Item $tmp $Out -Force
    Write-Host "`nReady to upload: $((Resolve-Path $Out).Path)" -ForegroundColor Green
    Write-Host "Back up this key and its password: $Key"
}
finally {
    if (-not $given) { Remove-Item Env:DEMOLITION_KEY_PASS -ErrorAction SilentlyContinue }
    if (Test-Path $tmp) { Remove-Item $tmp -Force }
}
