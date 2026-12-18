# Android Release APK & Google Play Store App Bundle (.aab) Builder for Game Machine
# Builds signed universal APK (arm64-v8a + armeabi-v7a + x86_64, 16 KB page aligned)
# and signed Google Play AAB with automatic verification via apksigner, zipalign -P 16, and jarsigner.
# Created by Ariana Mischa Fadhila — Syubadubin Studios

param(
    [string]$Version = "2.2.0",
    [int]$VersionCode = 220,
    [string]$Configuration = "Release",
    [string]$SdkRoot = "$env:LOCALAPPDATA\Android\Sdk",
    [string]$JavaHome = "C:\Program Files\Microsoft\jdk-21.0.12.101-hotspot",
    [string]$OutDir = "release-artifacts",
    [string]$KeystorePath = "",
    [string]$KeyAlias = "gamemachine-upload",
    # Keystore passwords come from the environment (never commit them): GM_KEYSTORE_PASS / GM_KEY_PASS
    [string]$StorePass = $env:GM_KEYSTORE_PASS,
    [string]$KeyPass = $env:GM_KEY_PASS
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($StorePass)) { throw "Set GM_KEYSTORE_PASS (upload keystore password) or pass -StorePass." }
if ([string]::IsNullOrWhiteSpace($KeyPass)) { $KeyPass = $StorePass }
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$csproj = Join-Path $repoRoot "src\GameMachine.Android\GameMachine.Android.csproj"
$outFull = Join-Path $repoRoot $OutDir
$env:ANDROID_HOME = $SdkRoot
$env:JAVA_HOME = $JavaHome

New-Item -ItemType Directory -Force -Path $outFull | Out-Null

$buildTools = (Get-ChildItem (Join-Path $SdkRoot "build-tools") | Sort-Object Name -Descending | Select-Object -First 1).FullName
$apksigner = Join-Path $buildTools "apksigner.bat"
$zipalign = Join-Path $buildTools "zipalign.exe"
$keytool = Join-Path $JavaHome "bin\keytool.exe"
$jarsigner = Join-Path $JavaHome "bin\jarsigner.exe"

# 1. Ensure 4096-bit RSA Play App Signing Upload Keystore exists (kept outside git)
if ([string]::IsNullOrWhiteSpace($KeystorePath)) {
    $ksDir = Join-Path $repoRoot "installer\android-keystore"
    New-Item -ItemType Directory -Force -Path $ksDir | Out-Null
    $KeystorePath = Join-Path $ksDir "gamemachine-upload.keystore"
}

if (!(Test-Path $KeystorePath)) {
    Write-Host ">>> Generating 4096-bit RSA upload keystore: $KeystorePath ..." -ForegroundColor Cyan
    & $keytool -genkeypair -v `
        -keystore $KeystorePath `
        -storetype PKCS12 `
        -alias $KeyAlias `
        -keyalg RSA -keysize 4096 -validity 10000 `
        -storepass $StorePass -keypass $KeyPass `
        -dname "CN=Ariana Mischa Fadhila, OU=Syubadubin Studios, O=Syubadubin Studios, L=Jakarta, ST=DKI Jakarta, C=ID"
    if ($LASTEXITCODE -ne 0) { throw "keytool failed to generate keystore" }

    $certInfo = & $keytool -list -v -keystore $KeystorePath -storepass $StorePass -alias $KeyAlias
    Set-Content (Join-Path (Split-Path $KeystorePath -Parent) "KEYSTORE-INFO.txt") $certInfo -Encoding UTF8
}

$commonProps = @(
    "-c", $Configuration,
    "-p:AndroidSdkDirectory=$SdkRoot",
    "-p:JavaSdkDirectory=$JavaHome",
    "-p:ApplicationVersion=$VersionCode",
    "-p:ApplicationDisplayVersion=$Version",
    "-p:AndroidKeyStore=true",
    "-p:AndroidSigningKeyStore=$KeystorePath",
    "-p:AndroidSigningKeyAlias=$KeyAlias",
    "-p:AndroidSigningStorePass=$StorePass",
    "-p:AndroidSigningKeyPass=$KeyPass",
    "--nologo"
)

# 2. Build Signed Universal Release APK
Write-Host "`n>>> Building Signed Universal Android APK (v$Version / code $VersionCode)..." -ForegroundColor Cyan
$apkPublishDir = Join-Path $repoRoot "dist\android-apk"
if (Test-Path $apkPublishDir) { Remove-Item $apkPublishDir -Recurse -Force }
dotnet publish $csproj @commonProps "-p:AndroidPackageFormat=apk" -o $apkPublishDir
if ($LASTEXITCODE -ne 0) { throw "Android APK publish failed" }

$builtApk = Get-ChildItem $apkPublishDir -Filter "*-Signed.apk" | Select-Object -First 1
if (-not $builtApk) { $builtApk = Get-ChildItem $apkPublishDir -Filter "*.apk" | Select-Object -First 1 }
if (-not $builtApk) { throw "No APK found in $apkPublishDir" }

# Ensure strict 16 KB page alignment (zipalign -P 16) and re-sign with apksigner v2/v3
$alignedApk = Join-Path $apkPublishDir "aligned-16k.apk"
& $zipalign -f -P 16 4 $builtApk.FullName $alignedApk
if ($LASTEXITCODE -ne 0) { throw "zipalign -P 16 failed" }

$finalApk = Join-Path $outFull "GameMachine-v$Version-android-universal.apk"
& $apksigner sign --ks $KeystorePath --ks-key-alias $KeyAlias --ks-pass "pass:$StorePass" --key-pass "pass:$KeyPass" --v1-signing-enabled true --v2-signing-enabled true --v3-signing-enabled true --out $finalApk $alignedApk
if ($LASTEXITCODE -ne 0) { throw "apksigner sign failed" }

Write-Host ">>> Verifying APK signature & 16 KB alignment..." -ForegroundColor Green
& $zipalign -c -P 16 4 $finalApk
if ($LASTEXITCODE -ne 0) { throw "APK failed 16 KB alignment check!" }
& $apksigner verify --verbose --print-certs $finalApk
if ($LASTEXITCODE -ne 0) { throw "APK signature verification failed!" }

# 3. Build Signed Google Play Store App Bundle (.aab)
Write-Host "`n>>> Building Signed Google Play App Bundle (.aab)..." -ForegroundColor Cyan
$aabPublishDir = Join-Path $repoRoot "dist\android-aab"
if (Test-Path $aabPublishDir) { Remove-Item $aabPublishDir -Recurse -Force }
dotnet publish $csproj @commonProps "-p:AndroidPackageFormat=aab" -o $aabPublishDir
if ($LASTEXITCODE -ne 0) { throw "Android AAB publish failed" }

$builtAab = Get-ChildItem $aabPublishDir -Filter "*-Signed.aab" | Select-Object -First 1
if (-not $builtAab) { $builtAab = Get-ChildItem $aabPublishDir -Filter "*.aab" | Select-Object -First 1 }
if (-not $builtAab) { throw "No AAB found in $aabPublishDir" }

$finalAab = Join-Path $outFull "GameMachine-v$Version-android-playstore.aab"
Copy-Item $builtAab.FullName $finalAab -Force

Write-Host ">>> Verifying AAB signature via jarsigner..." -ForegroundColor Green
& $jarsigner -verify $finalAab
if ($LASTEXITCODE -ne 0) { throw "AAB signature verification failed!" }

# 4. SHA-256 Checksums
$hashes = @($finalApk, $finalAab) | ForEach-Object {
    $item = Get-Item $_
    $h = (Get-FileHash $item.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$h  $($item.Name)"
}
Set-Content (Join-Path $outFull "SHA256SUMS-android.txt") $hashes -Encoding ASCII

Write-Host "`nANDROID INSTALLER & PLAY STORE BUNDLE READY:" -ForegroundColor Green
Get-Item $finalApk, $finalAab | Select-Object Name, @{N='SizeMB';E={[math]::Round($_.Length/1MB,2)}} | Format-Table -AutoSize
