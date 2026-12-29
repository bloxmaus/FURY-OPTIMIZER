param(
    [string]$OutFile = "",
    [int]$VersionCode = 2,
    [string]$VersionName = "1.1.0"
)
# FURY OPTIMIZATOR - Android APK build without Gradle (aapt2 -> javac -> d8 -> zipalign -> apksigner)
# Requirements: JDK 17+ and Android SDK (platform android-34 + build-tools 34.0.0).
# Lookup order: .\_tools\jdk + .\_tools\android-sdk  ->  %JAVA_HOME% + %ANDROID_HOME% / %ANDROID_SDK_ROOT%.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$android = Join-Path $root "android"

# --- locate JDK ---
$jdk = $null
$localJdk = Join-Path $root "_tools\jdk"
if (Test-Path $localJdk) {
    $cand = Get-ChildItem $localJdk -Directory | Where-Object { Test-Path (Join-Path $_.FullName "bin\javac.exe") } | Select-Object -First 1
    if ($cand) { $jdk = $cand.FullName }
}
if (-not $jdk -and $env:JAVA_HOME -and (Test-Path (Join-Path $env:JAVA_HOME "bin\javac.exe"))) { $jdk = $env:JAVA_HOME }
if (-not $jdk) { throw "JDK not found. Install JDK 17 and set JAVA_HOME, or unpack it into _tools\jdk." }

# --- locate Android SDK ---
$sdk = $null
$localSdk = Join-Path $root "_tools\android-sdk"
if (Test-Path $localSdk) { $sdk = $localSdk }
elseif ($env:ANDROID_HOME -and (Test-Path $env:ANDROID_HOME)) { $sdk = $env:ANDROID_HOME }
elseif ($env:ANDROID_SDK_ROOT -and (Test-Path $env:ANDROID_SDK_ROOT)) { $sdk = $env:ANDROID_SDK_ROOT }
if (-not $sdk) { throw "Android SDK not found. Set ANDROID_HOME or unpack cmdline-tools into _tools\android-sdk." }

$bt = Get-ChildItem (Join-Path $sdk "build-tools") -Directory | Where-Object { Test-Path (Join-Path $_.FullName "aapt2.exe") } |
    Sort-Object Name -Descending | Select-Object -First 1
if (-not $bt) { throw "Android build-tools not found (need aapt2, d8, zipalign, apksigner)." }
$bt = $bt.FullName
$platformJar = Join-Path $sdk "platforms\android-34\android.jar"
if (-not (Test-Path $platformJar)) {
    $p = Get-ChildItem (Join-Path $sdk "platforms") -Directory | Sort-Object Name -Descending | Select-Object -First 1
    if (-not $p) { throw "Android platform (android.jar) not found. Install platforms;android-34." }
    $platformJar = Join-Path $p.FullName "android.jar"
}

$env:JAVA_HOME = $jdk
$env:PATH = "$jdk\bin;$bt;$env:PATH"

if (-not $OutFile) { $OutFile = Join-Path $root "dist\FURY_OPTIMIZATOR.apk" }
$work = Join-Path $android "build"
$gen = Join-Path $work "gen"
$classes = Join-Path $work "classes"
$dex = Join-Path $work "dex"
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force $work, $gen, $classes, $dex | Out-Null

function Step($name) { Write-Host "== $name" }

# 1) resources
Step "aapt2 compile"
& "$bt\aapt2.exe" compile --dir (Join-Path $android "res") -o "$work\res.zip"
if ($LASTEXITCODE -ne 0) { throw "aapt2 compile failed" }

# 2) link -> base apk + R.java
Step "aapt2 link"
& "$bt\aapt2.exe" link -o "$work\base.apk" -I $platformJar --manifest (Join-Path $android "AndroidManifest.xml") `
    -R "$work\res.zip" --java $gen --min-sdk-version 26 --target-sdk-version 34 --version-code $VersionCode --version-name $VersionName --auto-add-overlay
if ($LASTEXITCODE -ne 0) { throw "aapt2 link failed" }

# 3) compile java (no lambdas: android.jar has no LambdaMetafactory on the bootclasspath)
Step "javac"
$sources = Get-ChildItem -Recurse -Filter *.java (Join-Path $android "java"), $gen | ForEach-Object { $_.FullName }
$argFile = "$work\sources.txt"
Set-Content -Path $argFile -Value ($sources | ForEach-Object { '"' + ($_ -replace '\\', '/') + '"' }) -Encoding ASCII
& "$jdk\bin\javac.exe" -source 8 -target 8 -encoding UTF-8 -nowarn -bootclasspath $platformJar -d $classes "@$argFile"
if ($LASTEXITCODE -ne 0) { throw "javac failed" }

# 4) dex
Step "d8"
$classFiles = Get-ChildItem -Recurse -Filter *.class $classes | ForEach-Object { $_.FullName }
& "$bt\d8.bat" --lib $platformJar --min-api 26 --release --output $dex @classFiles
if ($LASTEXITCODE -ne 0) { throw "d8 failed" }

# 5) add classes.dex to apk
Step "package"
Copy-Item "$work\base.apk" "$work\unaligned.apk" -Force
& "$jdk\bin\jar.exe" --update --file "$work\unaligned.apk" -C $dex classes.dex
if ($LASTEXITCODE -ne 0) { throw "jar update failed" }

# 6) zipalign
Step "zipalign"
& "$bt\zipalign.exe" -f -p 4 "$work\unaligned.apk" "$work\aligned.apk"
if ($LASTEXITCODE -ne 0) { throw "zipalign failed" }

# 7) sign (self-signed release key; kept out of git, generated on first build)
$ks = Join-Path $android "fury-release.keystore"
$ksPass = "FuryOptim2026!"
$alias = "fury"
if (-not (Test-Path $ks)) {
    Step "keytool genkey"
    # native tools write progress to stderr; with ErrorActionPreference=Stop PS 5 would treat that as an error
    $eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"
    & "$jdk\bin\keytool.exe" -genkeypair -v -keystore $ks -storepass $ksPass -keypass $ksPass -alias $alias `
        -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=FURY OPTIMIZATOR, OU=Fury, O=Fury Optimizator, C=RU" 2>&1 | Out-Null
    $code = $LASTEXITCODE; $ErrorActionPreference = $eap
    if ($code -ne 0) { throw "keytool failed" }
}
Step "apksigner"
New-Item -ItemType Directory -Force (Split-Path -Parent $OutFile) | Out-Null
$eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"
& "$bt\apksigner.bat" sign --v4-signing-enabled false --ks $ks --ks-pass "pass:$ksPass" --key-pass "pass:$ksPass" --ks-key-alias $alias `
    --out $OutFile "$work\aligned.apk" 2>&1 | Out-Host
$code = $LASTEXITCODE; $ErrorActionPreference = $eap
if ($code -ne 0) { throw "apksigner sign failed" }

# 8) verify
Step "verify"
$eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"
$vout = & "$bt\apksigner.bat" verify --verbose --print-certs $OutFile 2>&1
$code = $LASTEXITCODE
$vout | Select-Object -First 12 | Out-Host
if ($code -eq 0) {
    $bout = & "$bt\aapt.exe" dump badging $OutFile 2>$null
    $bout | Select-String -Pattern "^package:|^application-label:|^sdkVersion|^targetSdkVersion|uses-permission|launchable-activity" | Out-Host
}
$ErrorActionPreference = $eap
if ($code -ne 0) { throw "verify failed" }

$fi = Get-Item $OutFile
"{0}  {1:N2} MB  sha256={2}" -f $fi.FullName, ($fi.Length / 1MB), (Get-FileHash $OutFile -Algorithm SHA256).Hash
exit 0
