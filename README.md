# Half-Life Asset Manager Modernized

An unofficial, free-to-use modernization of [Sam Vanheer's Half-Life Asset Manager](https://github.com/SamVanheer/HalfLifeAssetManager) for GoldSource studio models (MDL version 10). This project retains the original interface, credits, and license; it is not an official Valve or upstream release.

## Changes

- Migrated the Windows build to Qt 6.8+ and 64-bit MSVC.
- Fixed a rendering state issue that could display certain custom models as black silhouettes without wireframe overlay.
- Corrected the framebuffer viewport dimensions on high-DPI displays.
- Added Light, Dark, and System appearance modes under **Tools > Options > General > Style**.
- Retained the original model editing panels and optional custom Qt style sheets.
- Added a portable settings marker and a separate Windows installation wizard.
- Default x64 installation in Program Files and Windows 10/11 `.mdl` registration.

## Downloads

See [Releases](https://github.com/moises4863/half-life-asset-manager-modernized/releases) for the Windows x64 installer, portable ZIP, SHA-256 checksums and corresponding third-party source archives. No separate Qt installation is needed to run the binaries. The app is for GoldSource MDL v10; Source 1 and Source 2 models are not supported.

## Requirements

Windows 10/11 x64, OpenGL 2.1 or newer, Qt 6.8+ MSVC x64, Visual Studio with desktop C++, CMake 3.25+ and Git. The current development build was locally tested using Qt 6.12.1 and Visual Studio 2026. Other configurations are not yet verified.

## Building

Use PowerShell:

```powershell
.\Build-HLAM-Qt6.ps1 -QtRoot 'C:\Qt\6.12.1\msvc2022_64'
```

The script bootstraps a standalone vcpkg checkout and uses the dependency baseline in vcpkg.json. For other Visual Studio installations, use the CMake generator appropriate to your installed version. The output is build-qt6-x64-local/HLAM.exe.

The packaging script expects a complete, deployed portable directory containing HLAM.exe, its Qt plugins and DLLs, licenses, and portable marker. Example:

```powershell
.\Build-Release-Win64.ps1 -PortableSource 'C:\path\to\deployed-HLAM'
```

The Windows installer implementation is in installer/windows/Setup.cs. The upstream Qt Installer Framework scripts are preserved for reference, not used by the new installer.

## Installing on Windows

Run the x64 setup and approve the administrator prompt. The default destination is `%ProgramFiles%\Half-Life Asset Manager Modernized`. Uninstall the previous Modernized build first; the original x86 viewer may remain installed. The setup registers `.mdl` by default. Select **Half-Life Asset Manager (Modernized)** in Settings > Apps > Default apps > `.mdl` to make double-click open this viewer. HLAM does not change existing default choices automatically. To use the portable version, extract the ZIP and run HLAM.exe.

## Status

Development preview. Texture rendering and themes were tested on a local Windows system with custom models. Fullscreen behavior, other GPU drivers, exporting, animation tools, and the complete installation/uninstallation lifecycle still need broader testing. The binaries are unsigned.

## License and credits

The original [HLAM license](LICENSE.md) permits free use, modification and publication but prohibits sublicensing or selling the software. This is a source-available project, not an OSI-approved open-source relicense. See [third-party dependencies](docs/third-party-dependencies.md), the [Half-Life SDK license](licenses/Valve/LICENSE.txt), and upstream credits.

Qt 6 is used dynamically under its applicable LGPLv3 terms; Qt itself remains separately licensed. Any binary distribution must include the applicable notices and make the corresponding Qt/library sources available as required by their licenses. No private models or game character assets are included in this repository. See [runtime license and source information](THIRD-PARTY-RUNTIME.md).

## Documentation

- [Original user manual](docs/manual/HalfLifeAssetManagerManual.md)
- [Upstream changelog](docs/CHANGELOG.md)
- [Modernization notes](MODERNIZATION.md)
- [Renderer regression notes](RENDER_DIAGNOSTICS.md)
