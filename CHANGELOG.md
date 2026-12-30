# Changelog

## 3.2 - Separate English and Russian editions

- Two separate builds, each with a fixed interface language.
- Localized app text, custom color picker, confirmation/error dialogs and user-facing status/error messages.
- Existing icon generation, Windhawk configuration and selection-color rollback behavior preserved.
- Added compiled-executable UI regression tests, updated both documentation languages and interface previews.

## 3.2 - Отдельные русская и английская версии

- Две отдельные сборки, каждая с фиксированным языком интерфейса.
- Локализованы интерфейс, выбор цвета, диалоги подтверждения и ошибок, пользовательские статусы.
- Сохранены функции генерации иконок, настройки Windhawk и восстановления цвета выделения.
- Добавлены тесты интерфейса обеих сборок EXE, обновлены инструкции на двух языках и иллюстрации.
## 3.1 — Public release

- Optional desktop selection rectangle synchronization; instant per-user color change and original-value recovery.
- The active folder HEX is shown when reopening the palette.
- Reapplying the current theme does not require another elevation.
- Standalone EXE includes the Python generator scripts.
- Base hue detection handles blue and yellow folder resources; no system library replacements.
- Source build script, automated tests, Russian and English installation instructions, checksums and ZIP distribution.

Known limits: Windows 11 x64 only tested; the new public build was compiled and tested on Windows 11 25H2, while the installed 3.1 selection behavior was verified on that machine. A separate stock-Windows installation was not tested.
