# Compiles Raylib 5.5 + NativeActivity managed entry bridge as 16 KB page-aligned Android shared libraries
# Produces libraylib.so for arm64-v8a, armeabi-v7a, and x86_64 matching Raylib-cs 7.0.2
# Created by Ariana Mischa Fadhila — Syubadubin Studios

param(
    [string]$RaylibSourceDir = "C:\Users\mifma\.gemini\antigravity-cli\brain\e709c2c4-aeab-45eb-be50-d5ff57a2d30a\scratch\raylib-5.5",
    [string]$SdkRoot = "$env:LOCALAPPDATA\Android\Sdk",
    [string[]]$Abis = @("arm64-v8a", "armeabi-v7a", "x86_64"),
    [int]$MinApi = 24
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$bridgeSrc = Join-Path $repoRoot "src\GameMachine.Android\Native\gamemachine_android_bridge.c"
$outBase = Join-Path $repoRoot "src\GameMachine.Android\NativeLibs"

if (!(Test-Path $RaylibSourceDir)) {
    Write-Host "Cloning Raylib 5.5 to $RaylibSourceDir ..." -ForegroundColor Cyan
    git clone --depth 1 --branch 5.5 https://github.com/raysan5/raylib.git $RaylibSourceDir
}

$ndkDir = (Get-ChildItem (Join-Path $SdkRoot "ndk") | Sort-Object Name -Descending | Select-Object -First 1).FullName
$cmakeDir = (Get-ChildItem (Join-Path $SdkRoot "cmake") | Sort-Object Name -Descending | Select-Object -First 1).FullName
$cmakeExe = Join-Path $cmakeDir "bin\cmake.exe"
$ninjaExe = Join-Path $cmakeDir "bin\ninja.exe"
$toolchain = Join-Path $ndkDir "build\cmake\android.toolchain.cmake"
$llvmBin = Join-Path $ndkDir "toolchains\llvm\prebuilt\windows-x86_64\bin"
$readelf = Join-Path $llvmBin "llvm-readelf.exe"
$nm = Join-Path $llvmBin "llvm-nm.exe"

Write-Host "Using NDK:   $ndkDir" -ForegroundColor DarkGray
Write-Host "Using CMake: $cmakeExe" -ForegroundColor DarkGray

# Copy managed entry bridge into Raylib src/
Copy-Item $bridgeSrc (Join-Path $RaylibSourceDir "src\gamemachine_android_bridge.c") -Force

# Patch Raylib 5.5 for clean Android GLES 3.0 + unversioned SONAME + 16KB page alignment + MSAA fallback
$rcoreAndroid = Join-Path $RaylibSourceDir "src\platforms\rcore_android.c"
$rcText = Get-Content $rcoreAndroid -Raw
if ($rcText -match "EGL_CONTEXT_CLIENT_VERSION, 2,") {
    $rcText = $rcText.Replace(
        "EGL_CONTEXT_CLIENT_VERSION, 2,",
        "EGL_CONTEXT_CLIENT_VERSION, (rlGetVersion() == RL_OPENGL_ES_30)? 3 : 2,"
    )
}
if ($rcText -notmatch "MSAA fallback") {
    $rcText = $rcText.Replace(
        "eglChooseConfig(platform.device, framebufferAttribs, &platform.config, 1, &numConfigs);",
        @"
eglChooseConfig(platform.device, framebufferAttribs, &platform.config, 1, &numConfigs);
    if (numConfigs == 0 && sampleBuffer != 0)
    {
        // MSAA fallback when GPU does not support 4x MSAA config
        const EGLint fallbackAttribs[] = {
            EGL_RENDERABLE_TYPE, (rlGetVersion() == RL_OPENGL_ES_30)? EGL_OPENGL_ES3_BIT : EGL_OPENGL_ES2_BIT,
            EGL_RED_SIZE, 8, EGL_GREEN_SIZE, 8, EGL_BLUE_SIZE, 8, EGL_DEPTH_SIZE, 16, EGL_NONE
        };
        eglChooseConfig(platform.device, fallbackAttribs, &platform.config, 1, &numConfigs);
    }
"@
    )
}
if ($rcText -match "if \(CORE\.Window\.screen\.width <= CORE\.Window\.screen\.height\)") {
    $rcText = $rcText.Replace(
        "if (CORE.Window.screen.width <= CORE.Window.screen.height)",
        "if (CORE.Window.screen.width > 0 && CORE.Window.screen.height > 0 && CORE.Window.screen.width <= CORE.Window.screen.height)"
    )
}
[System.IO.File]::WriteAllText($rcoreAndroid, $rcText)

$libCfg = Join-Path $RaylibSourceDir "cmake\LibraryConfigurations.cmake"
$lcText = Get-Content $libCfg -Raw
$lcText = $lcText.Replace(
    'set(CMAKE_SHARED_LINKER_FLAGS "${CMAKE_SHARED_LINKER_FLAGS} -Wl,--exclude-libs,libatomic.a -Wl,--build-id -Wl,-z,noexecstack -Wl,-z,relro -Wl,-z,now -Wl,--warn-shared-textrel -Wl,--fatal-warnings -u ANativeActivity_onCreate -Wl,-undefined,dynamic_lookup")',
    'set(CMAKE_SHARED_LINKER_FLAGS "${CMAKE_SHARED_LINKER_FLAGS} -Wl,--exclude-libs,libatomic.a -Wl,--build-id -Wl,-z,noexecstack -Wl,-z,relro -Wl,-z,now -Wl,-z,max-page-size=16384 -Wl,-z,common-page-size=16384 -u ANativeActivity_onCreate")'
)
$lcText = $lcText.Replace(
    'set(LIBS_PRIVATE m log android EGL GLESv2 OpenSLES atomic c)',
    'set(LIBS_PRIVATE m log android EGL GLESv3 GLESv2 OpenSLES atomic c)'
)
if ($lcText -notmatch "gamemachine_android_bridge\.c") {
    $lcText = $lcText.Replace(
        'list(APPEND raylib_sources ${ANDROID_NDK}/sources/android/native_app_glue/android_native_app_glue.c)',
        "list(APPEND raylib_sources `${ANDROID_NDK}/sources/android/native_app_glue/android_native_app_glue.c gamemachine_android_bridge.c)"
    )
}
[System.IO.File]::WriteAllText($libCfg, $lcText)

$srcCmake = Join-Path $RaylibSourceDir "src\CMakeLists.txt"
$scText = Get-Content $srcCmake -Raw
if ($scText -notmatch "NOT ANDROID") {
    $scText = $scText.Replace(
        "set_target_properties(raylib PROPERTIES`r`n                      PUBLIC_HEADER `"`${raylib_public_headers}`"`r`n                      VERSION `${PROJECT_VERSION}`r`n                      SOVERSION `${API_VERSION}`r`n                      )",
        "if (ANDROID)`r`n    set_target_properties(raylib PROPERTIES PUBLIC_HEADER `"`${raylib_public_headers}`")`r`nelse()`r`n    set_target_properties(raylib PROPERTIES PUBLIC_HEADER `"`${raylib_public_headers}`" VERSION `${PROJECT_VERSION} SOVERSION `${API_VERSION})`r`nendif()"
    )
    $scText = $scText.Replace(
        "set_target_properties(raylib PROPERTIES`n                      PUBLIC_HEADER `"`${raylib_public_headers}`"`n                      VERSION `${PROJECT_VERSION}`n                      SOVERSION `${API_VERSION}`n                      )",
        "if (ANDROID)`n    set_target_properties(raylib PROPERTIES PUBLIC_HEADER `"`${raylib_public_headers}`")`nelse()`n    set_target_properties(raylib PROPERTIES PUBLIC_HEADER `"`${raylib_public_headers}`" VERSION `${PROJECT_VERSION} SOVERSION `${API_VERSION})`nendif()"
    )
}
[System.IO.File]::WriteAllText($srcCmake, $scText)

# Fix Raylib 5.5 rlgl.h ES3 core glDrawBuffers call (Android libGLESv3 exports glDrawBuffers, not glDrawBuffersEXT)
$rlglPath = Join-Path $RaylibSourceDir "src\rlgl.h"
$rlglText = Get-Content $rlglPath -Raw
if ($rlglText -match "glDrawBuffersEXT\(count, buffers\);") {
    $rlglText = $rlglText.Replace("glDrawBuffersEXT(count, buffers);", "glDrawBuffers(count, buffers);")
    [System.IO.File]::WriteAllText($rlglPath, $rlglText)
}

foreach ($abi in $Abis) {
    Write-Host "`n>>> Building libraylib.so for Android ABI: $abi (API $MinApi, GLES 3.0, 16KB aligned)..." -ForegroundColor Cyan
    $buildDir = Join-Path (Split-Path $RaylibSourceDir -Parent) "raylib-build-$abi"
    if (Test-Path $buildDir) { Remove-Item $buildDir -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $buildDir | Out-Null

    & $cmakeExe -S $RaylibSourceDir -B $buildDir -G Ninja `
        "-DCMAKE_MAKE_PROGRAM=$ninjaExe" `
        "-DCMAKE_TOOLCHAIN_FILE=$toolchain" `
        "-DANDROID_ABI=$abi" `
        "-DANDROID_PLATFORM=android-$MinApi" `
        "-DANDROID_NDK=$ndkDir" `
        "-DCMAKE_BUILD_TYPE=Release" `
        "-DPLATFORM=Android" `
        "-DOPENGL_VERSION=ES 3.0" `
        "-DBUILD_SHARED_LIBS=ON" `
        "-DBUILD_EXAMPLES=OFF" `
        "-DBUILD_GAMES=OFF" `
        "-DSUPPORT_FILEFORMAT_GLTF=ON" `
        "-DSUPPORT_FILEFORMAT_PNG=ON" `
        "-DSUPPORT_FILEFORMAT_TTF=ON" `
        "-DSUPPORT_MODULE_RAUDIO=ON"
    if ($LASTEXITCODE -ne 0) { throw "CMake configure failed for $abi" }

    & $cmakeExe --build $buildDir --target raylib -j
    if ($LASTEXITCODE -ne 0) { throw "CMake build failed for $abi" }

    $soFile = Join-Path $buildDir "raylib\libraylib.so"
    if (!(Test-Path $soFile)) { throw "Expected output not found: $soFile" }

    $abiOut = Join-Path $outBase $abi
    New-Item -ItemType Directory -Force -Path $abiOut | Out-Null
    $dstSo = Join-Path $abiOut "libraylib.so"
    Copy-Item $soFile $dstSo -Force

    # Verify SONAME, 16KB LOAD alignment, and required symbols
    Write-Host "  Verifying ELF headers & exports for $abi :" -ForegroundColor Green
    & $readelf -d $dstSo | Select-String "SONAME" | ForEach-Object { Write-Host "    $_" }
    & $readelf -l $dstSo | Select-String "LOAD" | ForEach-Object { Write-Host "    $_" }
    $syms = & $nm -D --defined-only $dstSo | Select-String -Pattern " (ANativeActivity_onCreate|GameMachine_RegisterMain|InitWindow|BeginDrawing)$"
    $syms | ForEach-Object { Write-Host "    SYM: $_" }
    if (($syms | Measure-Object).Count -lt 4) {
        throw "Missing required exported symbols in $dstSo!"
    }
}

Write-Host "`nALL ANDROID NATIVE LIBRARIES BUILT & VERIFIED!" -ForegroundColor Green
Get-ChildItem $outBase -Recurse -Filter *.so | Select-Object FullName, @{N='SizeKB';E={[math]::Round($_.Length/1KB,1)}} | Format-Table -AutoSize
