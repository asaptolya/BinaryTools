# Binary Tools

A small Windows desktop utility that converts typed text to numeric UTF-8 bytes in any base from 2 to 36 and reads them from a user-selected screen region using local Windows OCR.

![Binary Tools 2.4 widget interface](ui-preview.png)

## Download and run

Download [BinaryTools.exe](bin/BinaryTools.exe) and open it on Windows 10 or 11. No installation, administrator rights, internet connection or separate OCR download is required. Windows must have an OCR language pack installed.

- **Ctrl + Shift + F12** — toggle numeric typing in the selected base (off by default).
- **Ctrl + Shift + F10** — encode selected text in an editable field using the selected input base (the clipboard is restored when possible).
- **Ctrl + Shift + F11** — select a region of the screen and decode the numeric text.
- **Esc** — cancel the selection.
- Paste binary into the upper decoder field to decode manually.

`A` → `01000001`  
`А` → `11010000 10010000`

The decoder accepts separated and concatenated bytes, including mixed whitespace, and tolerates common OCR misread characters. Irrecoverable portions are marked with U+FFFD (�) rather than discarding the rest of the message. Exact recovery cannot be guaranteed after a missing or extra bit.

## Number systems (v2.4)

Select binary (2), octal (8), decimal (10), hexadecimal (16), or any other base through 36 for live typing. The decoder has a separate AUTO mode (default) that tries possible bases and prioritizes plausible readable text. Explicit 0b, 0o, 0d and 0x prefixes take priority. Some strings are ambiguous: use the manual decoder dropdown to select another base; the status shows likely alternatives. AUTO is a heuristic, not a guarantee. Each UTF-8 byte is zero-padded to a fixed width appropriate for that base, e.g. A = 01000001 (binary), 101 (octal), 065 (decimal), 41 (hexadecimal). Spaced or joined fixed-width sequences are accepted. The text encoding selector controls decoding as UTF-8 or Windows-1251; typing uses UTF-8.

Version 2.3 includes rounded dark controls, custom dropdown arrows and dark scrollbars.

![Dark base selector](dropdown-preview.png)

## Widget settings (v2.4)

A frameless draggable desktop widget with its own pixel-art icon, system tray, compact mode, opacity, always-on-top, UI scale, accent color and configurable Ctrl+Shift function-key shortcuts. Settings and position are stored locally. Windows autostart is optional and off by default; no administrator access is required. Close the application with the tray menu's Exit command when configured to hide on close.

![Compact mode](compact-preview.png)

![Widget settings](settings-preview.png)

## Privacy and limitations

Binary typing uses a local Windows input hook only during explicitly enabled conversion; no keystrokes are saved or transmitted. The selected-text hotkey explicitly copies, converts, and replaces the selected text in the active editable field. It does not run continuously and attempts to restore the previous clipboard when no other app has changed it. The selected screenshot is processed locally and the temporary image is removed after OCR. Disable binary typing before typing passwords. Some elevated applications, games and complex input methods may not accept injected Unicode text. OCR accuracy depends on font size and image quality.

## Build from source

From PowerShell:

```powershell
.\build.ps1
```

The script uses Windows' built-in .NET Framework C# compiler and runs the self-test with generated light and dark test images. Tests include UTF-8 Cyrillic, joined bytes, split groups, unknown characters, incomplete bits and invalid UTF-8.

## Русский

Одна программа для двоичного ввода и обратного преобразования изображения с экрана. Включи нужную функцию горячей клавишей либо кнопкой. Если код повреждён, приложение покажет исправную часть текста и отметит неопределённые символы.
