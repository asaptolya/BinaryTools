using System;
using System.Windows.Forms;

internal sealed class Caption {
    readonly string english, russian;
    internal Caption(string en,string ru){english=en;russian=ru;}
    public override string ToString(){return Ui.Russian?russian:english;}
    public static implicit operator string(Caption value){return value.ToString();}
    internal string Format(params object[] values){return String.Format(ToString(),values);}
}

internal static class Ui {
    internal static bool Russian{get;private set;}
    internal static string Normalize(string language){return String.Equals(language,"ru",StringComparison.OrdinalIgnoreCase)?"ru":"en";}
    internal static void Set(string language){Russian=Normalize(language)=="ru";}
    internal static void RefreshCaptions(Control root){foreach(Control child in root.Controls){var text=child.Tag as Caption;if(text!=null)child.Text=text.ToString();if(child.HasChildren)RefreshCaptions(child);child.Invalidate();}}

    internal static readonly Caption AreaHint=new Caption("Select the area containing the code   •   Esc to cancel","Выдели область с двоичным кодом   •   Esc — отмена");
    internal static readonly Caption Subtitle=new Caption("Encode and decode  /  on this device","Ввод и обратный перевод  /  локально");
    internal static readonly Caption InputBase=new Caption("INPUT BASE","СИСТЕМА ВВОДА");
    internal static readonly Caption Binary=new Caption("BIN  ·  2 — Binary","BIN  ·  2 — Двоичная");
    internal static readonly Caption Octal=new Caption("OCT  ·  8 — Octal","OCT  ·  8 — Восьмеричная");
    internal static readonly Caption Decimal=new Caption("DEC  ·  10 — Decimal","DEC  ·  10 — Десятичная");
    internal static readonly Caption Hex=new Caption("HEX  ·  16 — Hexadecimal","HEX  ·  16 — Шестнадцатеричная");
    internal static readonly Caption BaseWord=new Caption("  ·  Base ","  ·  Основание ");
    internal static readonly Caption Decoder=new Caption("02  /  Decode","02  /  Обратный перевод");
    internal static readonly Caption DecoderHint=new Caption("Select an area on screen or paste code below.","Выдели код на экране или вставь его вручную.");
    internal static readonly Caption CaptureF11=new Caption("Select area · F11","Выбрать область · F11");
    internal static readonly Caption Decode=new Caption("Decode","Перевести");
    internal static readonly Caption AutoBase=new Caption("Auto-detect base","Авто (система)");
    internal static readonly Caption Raw=new Caption("INPUT CODE","ВХОДНОЙ КОД");
    internal static readonly Caption Decoded=new Caption("DECODED TEXT","РАСШИФРОВАННЫЙ ТЕКСТ");
    internal static readonly Caption Copy=new Caption("Copy result","Копировать результат");
    internal static readonly Caption Copied=new Caption("Copied.","Скопировано.");
    internal static readonly Caption BusyClipboard=new Caption("Clipboard is busy.","Буфер обмена занят.");
    internal static readonly Caption CaptureHint=new Caption("Ctrl+Shift+F11  •  Esc to cancel","Ctrl+Shift+F11  •  Esc — отмена");
    internal static readonly Caption Scan=new Caption("Scan","Скан");
    internal static readonly Caption Compact=new Caption("Compact","Компактно");
    internal static readonly Caption Settings=new Caption("Settings","Настройки");
    internal static readonly Caption Expand=new Caption("Expand","Развернуть");
    internal static readonly Caption Area=new Caption("Select area","Выбрать область");
    internal static readonly Caption StartupFailed=new Caption("Startup settings were not changed: ","Автозапуск не изменён: ");
    internal static readonly Caption Reserved=new Caption("Windows reserved one of these shortcuts, or another app is using it. Your previous shortcuts were kept.","Одна из клавиш занята или зарезервирована Windows. Сохранены предыдущие сочетания.");
    internal static readonly Caption CaptureShortcut=new Caption(" — capture  ·  "," — захват  ·  ");
    internal static readonly Caption SelectionShortcut=new Caption(" — selection"," — выделение");
    internal static readonly Caption HotkeysBusy=new Caption("Some shortcuts are in use. Change them in Settings.","Некоторые горячие клавиши заняты. Измени их в настройках.");
    internal static readonly Caption NoWheel=new Caption("The radial menu is unavailable.","Радиальное меню недоступно.");
    internal static readonly Caption Open=new Caption("Open Binary Tools","Открыть Binary Tools");
    internal static readonly Caption StartEncoding=new Caption("Enable encoding","Включить кодирование");
    internal static readonly Caption DecodeArea=new Caption("Decode screen area","Перевести область экрана");
    internal static readonly Caption Exit=new Caption("Exit","Выход");
    internal static readonly Caption PlainTray=new Caption("Binary Tools — normal typing","Binary Tools — обычный ввод");
    internal static readonly Caption StopEncoding=new Caption("Disable encoding","Выключить кодирование");
    internal static readonly Caption ActiveTray=new Caption("Binary Tools — encoding on","Binary Tools — кодирование активно");
    internal static readonly Caption ReplaceError=new Caption("Could not replace the selection: ","Не удалось заменить выделение: ");
    internal static readonly Caption NeedByte=new Caption("Enter at least eight bits for one byte.","Нужно хотя бы восемь бит для одного байта.");
    internal static readonly Caption RecoveryBits=new Caption("Partial recovery: lookalike characters fixed: {0}; skipped: {1}; incomplete bits: {2}; damaged characters: {3}.","Частичное восстановление: исправлено похожих символов {0}, пропущено лишних {1}, неполных бит {2}, повреждённых символов {3}.");
    internal static readonly Caption Ready=new Caption("Decoded. Check the digits if the text looks wrong.","Готово. Код распознан; при необходимости поправь цифры.");
    internal static readonly Caption OcrTimeout=new Caption("Windows OCR timed out.","Windows OCR не завершился вовремя.");
    internal static readonly Caption OcrError=new Caption("Windows OCR failed. ","Windows OCR не сработал. ");
    internal static readonly Caption NoOcrLanguage=new Caption("Install a Windows OCR language pack, then try again.","Установи языковой пакет Windows OCR и попробуй ещё раз.");
    internal static readonly Caption AreaCancel=new Caption("Selection canceled.","Выделение отменено.");
    internal static readonly Caption AreaLarge=new Caption("The selected area is too large.","Слишком большая область.");
    internal static readonly Caption Scanning=new Caption("Reading code from the screen…","Распознаю двоичный код…");
    internal static readonly Caption StartupUnavailable=new Caption("Could not open Windows startup settings.","Не удалось открыть настройки автозапуска.");
    internal static readonly Caption PressKeys=new Caption("Press shortcut…","Нажми сочетание…");
    internal static readonly Caption Release=new Caption("RELEASE","ОТПУСТИ");
    internal static readonly Caption Select=new Caption("SELECT","ВЫБРАТЬ");
    internal static readonly Caption On=new Caption("On","Включено");
    internal static readonly Caption Off=new Caption("Off","Выключено");
    internal static readonly Caption SettingsTitle=new Caption("Binary Tools · Settings","Binary Tools · Настройки");
    internal static readonly Caption WidgetSettings=new Caption("Widget settings","Настройки виджета");
    internal static readonly Caption Opacity=new Caption("Opacity","Прозрачность");
    internal static readonly Caption Scale=new Caption("Scale","Масштаб");
    internal static readonly Caption Accent=new Caption("Accent color","Акцент");
    internal static readonly Caption Mint=new Caption("Mint","Мятный");
    internal static readonly Caption Blue=new Caption("Blue","Голубой");
    internal static readonly Caption Purple=new Caption("Purple","Фиолетовый");
    internal static readonly Caption Orange=new Caption("Orange","Оранжевый");
    internal static readonly Caption Pink=new Caption("Pink","Розовый");
    internal static readonly Caption TopMost=new Caption("Always on top","Поверх остальных окон");
    internal static readonly Caption CompactMode=new Caption("Compact mode","Компактный режим");
    internal static readonly Caption MinTray=new Caption("Minimize to tray","Сворачивать в системный трей");
    internal static readonly Caption CloseTray=new Caption("Close button hides to tray","Крестик скрывает в трей");
    internal static readonly Caption Startup=new Caption("Launch at Windows sign-in","Запускать вместе с Windows");
    internal static readonly Caption StartHidden=new Caption("Start in the tray at sign-in","Автозапуск сразу в трее");
    internal static readonly Caption Wheel=new Caption("Radial menu (Ctrl+Shift+right-click)","Радиальное меню Ctrl+Shift+ПКМ");
    internal static readonly Caption ToggleInput=new Caption("Toggle input mode","Переключить ввод");
    internal static readonly Caption CaptureCode=new Caption("Capture code","Захватить код");
    internal static readonly Caption EncodeSelection=new Caption("Encode selection","Кодировать текст");
    internal static readonly Caption KeysHint=new Caption("Click a shortcut field, then press your keys.","Нажми поле сочетания, затем нужные клавиши.");
    internal static readonly Caption LocalSettings=new Caption("Settings stay on this device. Startup is off unless you turn it on.","Настройки сохраняются локально. Автозапуск включается только по твоему выбору.");
    internal static readonly Caption Cancel=new Caption("Cancel","Отмена");
    internal static readonly Caption Reset=new Caption("Reset","Сброс");
    internal static readonly Caption Save=new Caption("Save","Сохранить");
    internal static readonly Caption KeyConflict=new Caption("Choose a different shortcut for each action.","Горячие клавиши не должны совпадать.");
    internal static readonly Caption Empty=new Caption("Enter some code.","Введите код.");
    internal static readonly Caption Prefix=new Caption("Prefix: ","Префикс: ");
    internal static readonly Caption Unknown=new Caption("Could not detect the base. Trying ","Не определено. Попытка ");
    internal static readonly Caption Auto=new Caption("Auto: ","Авто: ");
    internal static readonly Caption Possible=new Caption(" · other possibilities: "," · возможны ");
    internal static readonly Caption PickManual=new Caption(". You can choose a base manually.",". Можно выбрать вручную.");
    internal static readonly Caption Likely=new Caption(" · most likely match."," · наиболее вероятный вариант.");
    internal static readonly Caption MixedLabels=new Caption("Mixed (labels): ","Смешанный (метки): ");
    internal static readonly Caption MixedAuto=new Caption("Mixed (auto): ","Смешанный (авто): ");
    internal static readonly Caption AmbiguousParts=new Caption(". Some parts are ambiguous or damaged.",". Есть неоднозначные или повреждённые части.");
    internal static readonly Caption VerifyBases=new Caption(". Check the bases if the code has no labels.",". Проверь основания, если код без меток.");
    internal static readonly Caption Explicit=new Caption("Explicit base: ","Явное основание: ");
    internal static readonly Caption NoCode=new Caption("No code found for the selected base.","Код в выбранной системе не найден.");
    internal static readonly Caption Recovery=new Caption("Partial recovery: corrected: {0}; skipped: {1}; damaged: {2}.","Частичное восстановление: исправлено {0}, пропущено {1}, повреждено {2}.");
    internal static readonly Caption Encoder=new Caption("01  /  Encode text","01  /  Ввод текста");
    internal static readonly Caption TestHint=new Caption("Test field  •  Ctrl+Shift+F12  •  turn off before typing passwords","Тестовое поле  •  Ctrl+Shift+F12  •  выключай перед вводом паролей");
    internal static readonly Caption ByteWidth=new Caption(" digits per byte"," знаков на байт");
    internal static readonly Caption QuickHint=new Caption("Enter — encode field  ·  ","Enter — кодировать поле  ·  ");
    internal static readonly Caption ModeHint=new Caption(" — input mode  ·  "," — режим  ·  ");
    internal static readonly Caption EnableError=new Caption("Could not enable encoding. Normal typing is still on.","Не удалось включить преобразование. Обычный ввод сохранён.");
    internal static readonly Caption ModeOn=new Caption("● ENCODING ON","● РЕЖИМ ВКЛЮЧЁН");
    internal static readonly Caption ModeOff=new Caption("○ Normal typing","○ Обычный ввод");
    internal static readonly Caption Disable=new Caption("Disable mode","Выключить режим");
    internal static readonly Caption Enable=new Caption("Enable mode","Включить режим");
    internal static readonly Caption Language=new Caption("Language","Язык");
    internal static readonly Caption Local=new Caption("● LOCAL  /  3.1.0","● ЛОКАЛЬНО  /  3.1.0");
}
