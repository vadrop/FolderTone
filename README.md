# FolderTone 3.2

**Choose the color of your Windows system folders.** A lightweight tool for Windows 11 x64: choose any HEX color, use a palette, recolor compatible system icons, and optionally match the desktop selection rectangle. Original Windows DLLs are never replaced.

[English](README.md) · [Русский](docs/README.ru.md) · [Download the latest version](https://github.com/vadrop/FolderTone/releases/latest) · [Changelog](CHANGELOG.md)

## Before and after

![Before and after: original Windows system folder icons and the same icons recolored in #9F70CD, with mint, gold and graphite examples](docs/images/before-after.png)

*Visual comparison rendered from genuine Windows icon resources and FolderTone-generated themes. This is an illustrative example, not a personal desktop screenshot.*

## Two language editions

Choose the separate application in your preferred language: [Download the English edition (EN)](https://github.com/vadrop/FolderTone/releases/download/v3.2/FolderTone-3.2-EN.exe) or [download the Russian edition (RU)](https://github.com/vadrop/FolderTone/releases/download/v3.2/FolderTone-3.2-RU.exe). [ZIP with both editions](https://github.com/vadrop/FolderTone/releases/download/v3.2/FolderTone-3.2-Windows-x64.zip).

Each edition always opens in its own language, regardless of the Windows display language. There is no language selector. Both editions have the same features.

![English FolderTone 3.2 interface with the color palette](docs/images/interface.en.png)

*Interface captured directly from the compiled English edition. Windows UAC prompts and technical messages produced by external components remain in their own language.*
## Features

- Separate English and Russian editions, including localized built-in dialogs and messages.
- Any folder color from the palette or a six-digit HEX value (for example, `779B62`).
- Preserves the original icon shape, depth, shading and transparency. Supports compatible ordinary and special system folders, including some File Explorer navigation icons.
- Optional synchronization of the mouse selection border and transparent fill on the desktop with the folder color.
- Restores previous settings and refreshes the icon cache after explicit confirmation.
- Source and build instructions are included here. No system DLLs or icon collections are included in the release; themes are generated locally from your installed Windows resources.

## Installation

**Requirements:** Windows 11 x64; .NET Framework 4.8/4.8.1 (included in modern Windows 11); Python 3.13 x64; Windhawk and the official Resource Redirect mod. Tested on Windows 11 25H2 (build 26200), Windhawk 1.7.3 and Resource Redirect 1.3. Version 3.2 has been tested for both compiled editions, their interfaces, and folder generator/selection behavior in automated tests; a fresh installation on a separate machine and live theme changes in version 3.2 have not been additionally tested. Other Windows builds and themes may differ; Windows 10 and ARM64 are untested. Applying a Windhawk theme requires administrator permission within the same Windows user account.

1. Download [Windhawk](https://windhawk.net/) from the official website, install it, and launch it.
2. In Windhawk, open Explore, find **Resource Redirect** by **m417z** ([mod page](https://windhawk.net/mods/icon-resource-redirect)), install it and enable it. Open Details → Settings and save the settings once. There is no need to manually replace system files or install third-party themes. Windhawk must remain enabled.
3. Install [Python 3.13 x64](https://www.python.org/downloads/windows/) with Python Launcher (the `py` command). Run the following in a Windows terminal:

   ```powershell
   py -3.13 -m pip install Pillow==12.3.0 numpy==2.5.3
   ```

4. Open [Releases](https://github.com/vadrop/FolderTone/releases/latest). Download `FolderTone-3.2-Windows-x64.zip` from **Assets** (not the Source code archive), extract it to a separate folder, and run `FolderTone-3.2-EN.exe`. You can also download `FolderTone-3.2-EN.exe` directly: both generator scripts are embedded in the EXE. The app is unsigned; if you are unsure, you can build it from the published source. Do not disable system protection.

## How to change the color

1. Select a palette color, use **Palette…** to choose RGB manually, or enter six HEX characters without `#`.
2. If you also want to recolor the desktop selection rectangle, check **Match selection border and fill to folder color**. This is off by default. It uses two Windows system colors, so it may also affect selections and links in legacy apps; high contrast mode is not modified.
3. Click **Apply color**. Approve the normal Windows UAC prompt when applying a new theme. Reapplying the same shade does not require another elevation.
4. If some icons have not changed, click **Refresh icon cache…** after finishing any file copy or move operations. File Explorer and the taskbar will restart briefly; the PC will not reboot.
5. To restore only selection colors, uncheck the selection option and apply again. **Restore original theme** restores previous Resource Redirect settings and the original selection colors. Refresh the cache afterward if necessary.

App data is saved in `%LOCALAPPDATA%\FolderToneResource`. Both editions share the theme data; the active theme can remain enabled when upgrading. Do not delete this folder or the Windhawk mod while the theme is active. To uninstall, restore the original theme first, then delete the downloaded EXE and your local FolderTone data.

## Troubleshooting

| Problem | What to do |
| --- | --- |
| Resource Redirect not found | Verify that m417z's official mod is installed, enabled and its settings have been saved. |
| Python not found | Run `py -3.13 --version` and install the dependencies using the command above. |
| Color has not changed | Check Windhawk and refresh the icon cache using FolderTone. If icons are unsupported, report your Windows version/build and a screenshot in Issues. |
| Selection rectangle remains blue | Check the selection option, click **Apply color** again, then start a new selection. Windows theme changes can reset system colors. |
| Some icons changed after a Windows update | System resources and identifiers can change; restore the original theme and report the problem. |
| A custom Windhawk theme already exists | FolderTone saves the settings it modifies and does not overwrite settings changed externally after applying a theme. |

FolderTone does not recolor every Windows or third-party app icon. The supported set depends on system resources and identifiers on your build. Low-level resource redirection is handled by the independent official Windhawk mod, whose **Redirect all loaded resources** mode is experimental. Save your work before applying changes. FolderTone never replaces DLLs in System32.

## Build from source

```powershell
git clone https://github.com/vadrop/FolderTone.git
cd FolderTone
py -3.13 -m pip install -r requirements.txt
.\build.ps1 -RunTests
```

Build output is in `dist/` (EXE, ZIP and SHA256). The build uses the standard .NET Framework C# compiler, without Visual Studio or the .NET SDK. The additional integration test for local Windows resources is `py -3.13 tests/test_generator.py --real`. It writes only to a temporary directory and does not activate a theme.

Important limitation: compilation and tests follow the published steps but byte-for-byte binary reproducibility is not guaranteed with the legacy compiler.

Windhawk, Resource Redirect, Python, Pillow and NumPy are independent projects. Windows and its resources belong to Microsoft. FolderTone does not include these dependencies or distribute Windows system DLLs, icon collections, third-party executables or credentials. FolderTone is not an official Microsoft or Windhawk product.
