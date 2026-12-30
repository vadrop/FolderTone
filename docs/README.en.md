# FolderTone 3.1

A Windows 11 x64 utility for recoloring compatible system folder icons with a chosen HEX color. It generates a local resource theme and uses the independent Windhawk Resource Redirect mod instead of replacing Windows system DLLs. An opt-in setting also synchronizes the desktop selection rectangle.

[Download](https://github.com/vadrop/FolderTone/releases/latest) · [Русский](../README.md)

## Before and after

![Before and after: original Windows system folder icons and the same icons recolored in #9F70CD, with mint, gold and graphite examples](images/before-after.png)

*Visual comparison rendered from genuine Windows icon resources and FolderTone-generated themes. This is an illustrative example, not a personal desktop screenshot.*

## Quick start

1. Install [Windhawk](https://windhawk.net/). Install and enable [Resource Redirect](https://windhawk.net/mods/icon-resource-redirect) by m417z; open its settings and save once.
2. Install [Python 3.13 x64](https://www.python.org/downloads/windows/) with the Python Launcher and run in a Windows terminal:

   ```powershell
   py -3.13 -m pip install Pillow==12.3.0 numpy==2.5.3
   ```

3. Download `FolderTone-3.1-Windows-x64.zip` from the release Assets and extract it, or download `FolderTone3.exe` directly (the generator scripts are embedded). The unsigned EXE can alternatively be built from source. The UI is currently in Russian.
4. Choose a palette color or enter a six-digit HEX without #. Click **Применить цвет** (Apply color). A new Windhawk theme requires normal administrator approval under the same Windows user account.
5. To match the desktop selection rectangle, enable **Рамка и заливка выделения в цвет папок** before applying. This is opt-in because the two Windows colors may also affect selection and links in legacy apps. High contrast mode is not modified.
6. **Обновить кэш значков…** (Refresh icon cache) restarts Explorer briefly after confirmation; finish file operations first. **Вернуть исходную тему** (Restore original theme) restores the previous settings. Uncheck the selection checkbox and reapply to restore only the selection colors.

Works with compatible system folder resources, not every icon or app. Tested on Windows 11 25H2 x64 (build 26200), Windhawk 1.7.3 and Resource Redirect 1.3. Other OS builds, stock themes, and ARM64 have not been validated end-to-end. Windhawk must remain active. It uses the mod's experimental all-resource redirection option. Data is stored in `%LOCALAPPDATA%\FolderToneResource`; restore the theme before deleting it. Windows theme updates may reset system colors or change resource IDs.

## Build

Requires Windows 11 x64 and .NET Framework 4.8/4.8.1. Install Python dependencies with `py -3.13 -m pip install -r requirements.txt`, then run `.\build.ps1 -RunTests`. Outputs are in `dist/`. Run `py -3.13 tests/test_generator.py --real` for a local-resource integration test in a temporary directory. Bit-for-bit reproducibility is not guaranteed with the legacy compiler.

Only original FolderTone code and build assets are distributed here. No Windows DLLs, extracted resources, third-party executables, or credentials are included. Microsoft and Windhawk are independent of this project.
