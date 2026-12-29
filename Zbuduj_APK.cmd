@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "MODE=%~1"
if not defined MODE set "MODE=debug"
if /I "%MODE%"=="release" goto :prerequisites
if /I not "%MODE%"=="debug" (
  echo Zbuduj_APK.cmd [debug^|release]
  exit /b 2
)
:prerequisites
if not defined ANDROID_HOME if defined ANDROID_SDK_ROOT set "ANDROID_HOME=%ANDROID_SDK_ROOT%"
if not defined ANDROID_HOME set "ANDROID_HOME=%LOCALAPPDATA%\Android\Sdk"
set "BT=%ANDROID_HOME%\build-tools\34.0.0"
if not exist "%BT%\apksigner.bat" (
  echo Ustaw ANDROID_HOME i zainstaluj Android SDK Build-Tools 34.0.0.
  exit /b 1
)
if defined JAVA_HOME set "PATH=%JAVA_HOME%\bin;%PATH%"
set "PATH=%ProgramFiles%\dotnet;%PATH%"
pwsh -NoProfile -File ".\Przygotuj_zaleznosci.ps1" || exit /b 1
dotnet build VexikQOL.sln -c Release || exit /b 1
pwsh -NoProfile -File ".\Sprawdz_modul.ps1" || exit /b 1
set "OUT=%CD%\Quest_Loader_App\app\build\outputs\apk"
pushd Quest_Loader_App || exit /b 1
if /I "%MODE%"=="release" (
    call gradlew.bat --console=plain --max-workers=4 :app:assembleRelease :app:lintRelease
) else (
    call gradlew.bat --console=plain --max-workers=4 :app:assembleDebug :app:lintDebug
)
if errorlevel 1 (popd & exit /b 1)
popd
if not exist "APK" mkdir "APK" || exit /b 1
if /I "%MODE%"=="release" goto :release
set "DEST=%CD%\APK\VexikQOL_debug.apk"
copy /Y "%OUT%\debug\app-debug.apk" "%DEST%" >nul || exit /b 1
goto :verify

:release
if not defined QOL_KEYSTORE goto :unsigned
if not defined QOL_KEY_ALIAS goto :unsigned
if not exist "%QOL_KEYSTORE%" (
  echo Nie znaleziono pliku QOL_KEYSTORE.
  exit /b 1
)
set "DEST=%CD%\APK\VexikQOL_release.apk"
"%BT%\zipalign.exe" -f -p 4 "%OUT%\release\app-release-unsigned.apk" "%OUT%\release\aligned.tmp" || exit /b 1
call "%BT%\apksigner.bat" sign --ks "%QOL_KEYSTORE%" --ks-key-alias "%QOL_KEY_ALIAS%" --v4-signing-enabled false --out "%DEST%" "%OUT%\release\aligned.tmp"
if errorlevel 1 exit /b 1
goto :verify

:unsigned
set "DEST=%CD%\APK\VexikQOL_unsigned.apk"
copy /Y "%OUT%\release\app-release-unsigned.apk" "%DEST%" >nul || exit /b 1
echo Wydanie bez podpisu. Aby je podpisac, ustaw QOL_KEYSTORE i QOL_KEY_ALIAS.
goto :compare

:verify
call "%BT%\apksigner.bat" verify --verbose "%DEST%"
if errorlevel 1 exit /b 1
"%BT%\zipalign.exe" -c -p 4 "%DEST%" || exit /b 1

:compare
pwsh -NoProfile -Command "$ErrorActionPreference='Stop'; $z=[IO.Compression.ZipFile]::OpenRead($env:DEST); try { $s=$z.GetEntry('assets/plugin/QoL_Plugin.dll').Open(); try { if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($s)) -ne (Get-FileHash 'QoL_Plugin\bin\Release\net8.0\QoL_Plugin.dll').Hash){ throw 'DLL mismatch' } } finally { $s.Dispose() } } finally { $z.Dispose() }"
if errorlevel 1 exit /b 1
echo OK  %DEST%
exit /b 0
