# HLAM Modernization

Unofficial Qt 6 x64 modernization of Sam Vanheer's Half-Life Asset Manager. Original layout, toolbar controls and application resources are retained.

## Appearance
Open Options > General > Style. Select Dark, Light, or System (follow Windows). Qt 6.8+ uses the native color scheme override, with no custom UI geometry or icon pack. The original custom QSS option remains available.

## Compatibility
The previous rendering and high-DPI fixes are retained. See RENDER_DIAGNOSTICS.md.

## Distribution
Retain LICENSE.md and third-party notices. The upstream license permits free modification and publication but prohibits sublicensing and selling copies; it is not an OSI open-source relicense. Do not include local model files, private screenshots or build folders in the public repository.
## Windows x64 installer and .mdl files
The modernized installer defaults to `%ProgramFiles%\Half-Life Asset Manager Modernized` (the original x86 installer used Program Files (x86)). Installation and removal require administrator approval; HLAM itself runs normally without elevation. Uninstall the previous Modernized per-user version before reinstalling. The original viewer can remain installed separately.

The installer registers a distinct GoldSource `.mdl` handler and advertises it in Windows Default apps. On Windows 10/11, select **Half-Life Asset Manager (Modernized)** for `.mdl` in Settings > Apps > Default apps; the installer does not override the protected user choice or other Source viewers. The portable package does not register file types.
