# Downloads the Firebase packages that Packages/manifest.json points to (56 MB, too big for the repository).
# Run it once after cloning, before opening the project in Unity.
$dir = Join-Path (Split-Path $PSScriptRoot) "GooglePackages"
$files = @{
    app         = "d11b25998fcaeab112868d6105aaa3adcc370742823b9c9cc6bd3bd50d21cddc"
    analytics   = "a0190c6395f5f9d748c3502f47f0ccf36bb8a49bbed273cc5f095656ca1a6dae"
    crashlytics = "820582028118666946ffc8bb537b0e393923740a4bf0de4249a32afe0d7cc285"
}
New-Item -ItemType Directory -Force $dir | Out-Null
$ProgressPreference = "SilentlyContinue"
foreach ($p in $files.Keys) {
    $name = "com.google.firebase.$p"; $file = Join-Path $dir "$name-14.3.0.tgz"
    if (-not (Test-Path $file)) { Invoke-WebRequest "https://dl.google.com/games/registry/unity/$name/$name-14.3.0.tgz" -OutFile $file -UseBasicParsing }
    if ((Get-FileHash $file -Algorithm SHA256).Hash -ne $files[$p]) { Write-Error "$file is damaged. Delete it and run this again."; exit 1 }
    "$name OK"
}
