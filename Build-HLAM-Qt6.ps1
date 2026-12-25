param(
    [string]$QtRoot = 'C:\Qt\6.12.1\msvc2022_64',
    [string]$VcpkgRoot = (Join-Path $env:LOCALAPPDATA 'vcpkg-hlam')
)
$ErrorActionPreference = 'Stop'
$qtConfig = Join-Path $QtRoot 'lib\cmake\Qt6\Qt6Config.cmake'
if (-not (Test-Path -LiteralPath $qtConfig)) {
    throw "Qt6Config.cmake not found at $qtConfig. Specify a Qt 6.8+ MSVC x64 kit."
}
$cmake = 'C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
if (-not (Test-Path -LiteralPath $cmake)) {
    $cmake = (Get-Command cmake -ErrorAction Stop).Source
}
# Prefer Git from Visual Studio if Git for Windows is not installed separately.
$vsGit = 'C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TeamFoundation\Team Explorer\Git\cmd'
if (Test-Path -LiteralPath (Join-Path $vsGit 'git.exe')) {
    $env:PATH = "$vsGit;$env:PATH"
}
$env:PATH = "$(Split-Path -Parent $cmake);$env:PATH"
Get-Command git -ErrorAction Stop | Out-Null
# A standalone checkout is writable and can fetch the historical manifest baseline.
if (-not (Test-Path -LiteralPath $VcpkgRoot)) {
    & git clone https://github.com/microsoft/vcpkg.git $VcpkgRoot
    if ($LASTEXITCODE -ne 0) { throw 'vcpkg clone failed.' }
}
$VcpkgRoot = (Resolve-Path -LiteralPath $VcpkgRoot).Path
if (-not (Test-Path -LiteralPath (Join-Path $VcpkgRoot 'vcpkg.exe'))) {
    & (Join-Path $VcpkgRoot 'bootstrap-vcpkg.bat') -disableMetrics
    if ($LASTEXITCODE -ne 0) { throw 'vcpkg bootstrap failed.' }
}
$env:VCPKG_ROOT = $VcpkgRoot
$build = Join-Path $PSScriptRoot 'build-qt6-x64-local'
& $cmake -S $PSScriptRoot -B $build -G 'Visual Studio 18 2026' -A x64 `
    '-DHLAM_QT_MAJOR=6' "-DQt6_DIR=$(Split-Path -Parent $qtConfig)" `
    "-DCMAKE_TOOLCHAIN_FILE=$(Join-Path $VcpkgRoot 'scripts\buildsystems\vcpkg.cmake')" `
    '-DVCPKG_TARGET_TRIPLET=x64-windows'
if ($LASTEXITCODE -ne 0) { throw 'CMake configuration failed.' }
& $cmake --build $build --config Release -- /fl "/flp:logfile=$build\msbuild.log;verbosity=normal"
if ($LASTEXITCODE -ne 0) { throw 'HLAM compilation failed.' }
Write-Host "HLAM executable: $(Join-Path $build 'HLAM.exe')"