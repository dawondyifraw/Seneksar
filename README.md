# Seneksar · ስንክሳር

A native Windows desktop calendar and widget for the **Ethiopian Orthodox Tewahedo Church** — the daily and monthly round of feasts, fasts and Synaxarium readings — designed as a calm, modern night-sky companion. Built with .NET 10 and WPF; fully bilingual in English and Amharic.

ስንክሳር ለዊንዶውስ የተሰራ የ**ኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ቤተ ክርስቲያን** ቀን መቁጠሪያና ዴስክቶፕ ዊጀት ነው። የዕለት ተዕለት በዓላት፣ ጾሞች፣ ወርሃዊ መታሰቢያዎችና የስንክሳር ንባቦችን በአማርኛና በእንግሊዝኛ ያቀርባል፤ ሁሉም ስሌት በመሣሪያዎ ላይ ብቻ ይከናወናል።

![Seneksar — Midnight Aurora UI, Amharic](docs/screenshot-full.png)

*Screenshots of the shipped build: `docs/screenshot-full.png` (Amharic, full window), `docs/screenshot-english.png` (English, full window), `docs/screenshot-compact.png` (Amharic, compact widget).*

---

## Install

1. Download **`SeneksarSetup.exe`** from the latest [Release](https://github.com/dawondyifraw/Seneksar/releases/latest).
2. Seneksar installs per-user — no administrator prompt — to `%LocalAppData%\Programs\Seneksar`, adds a Start Menu shortcut, and optionally a desktop shortcut. Leave “Launch Seneksar” ticked to start it straight away.

- **Requirements:** Windows 10 (1809 or later) or Windows 11, x64.
- **Note:** the installer is not code-signed, so Windows SmartScreen may ask for confirmation on another PC — choose **More info → Run anyway**.
- **Uninstall:** Settings → Apps → Seneksar, or the Start Menu uninstall shortcut. Your preferences in `%AppData%\Seneksar\settings.json` are kept.
- **Silent install:** `SeneksarSetup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART`

The portable single-file build (`Seneksar.exe`, about 74 MB, self-contained) is also attached to each Release.

---

## What it does

### Today, at a glance
- Today's **Ethiopian and Gregorian dates**, weekday, evangelist of the year (Luke for 2019 E.C.), Amete Alem and the month's Gregorian span.
- **The month** as a grid of rounded day tiles: all 13 months in a segmented index, weekdays in both languages, and tiles carrying the Gregorian date, fasts, feasts and monthly commemorations. Today is marked in a glowing periwinkle tile, the selected day in solar amber; Sundays and major feasts are rose.
- **Reading column** with the day's hero date, framed triptych, status chips (today, required fast, voluntary fast, weekly fast, feast rank), tinted **callout cards** for the fast or feast with a progress bar and a brief explanation, the monthly commemoration, and the day's **Synaxarium** commemorations.
- **Upcoming** — the next 30 feasts and fasts as rounded rows with tinted date tiles, relative days and a jump-to-day click.
- **Search** across the year's feasts and Synaxarium titles (English, Amharic and Ge'ez), with instant results and click-through to the day.

### Calendar engine
- **Bahire Hasab computus** for every movable feast (Fasika, Hosanna, Siklet, Erket/Erget, Peraklitos, Debre Zeit, Rikbe Kahnat, Sibket, Birhan, Nolawi) and fast.
- **Fasts:** Abiy Tsom (55 days), Nineveh (3 days), Hawaryat, Filseta (15 days), Nebiyat (through the eve of Genna), Gahad of Timket, weekly Wednesday and Friday fasts (suspended from Fasika to Pentecost and on Genna and Timket), and voluntary Tsome Tsige — each with Amharic and English names and descriptions.
- **Fixed feasts** (18 annual observances), including Genna and Timket with their correct Ethiopian dates, including the Tahsas 28 shift after an Ethiopian leap year.
- **Monthly commemorations** (days 1, 3, 5, 7, 8, 12, 13, 15, 16, 17, 19, 21–30; none in Pagume), hidden when a full annual feast already covers the same commemoration.
- **Synaxarium:** 365 daily pages and 1,195 commemorations from Atrons.et, searchable in three languages, with a link to the full reading on Atrons.et. Seneksar bundles the titles only and never mirrors the translations.

### Reminders
- **Master switch** plus independent **Morning summary** (default 6:00 AM) and **Evening reminder** (default 7:00 PM, optionally including weekly Wednesday/Friday fasts).
- Morning summarises the day's feasts, fasting rule, monthly commemoration and first Synaxarium entry; the evening reminder looks ahead to tomorrow's feasts and any fast that begins.
- Times are chosen with hour and minute pickers; a **Send a test alert** button is always available.
- Each reminder fires **at most once a day** within a four-hour delivery window, only while Seneksar is running, as a non-intrusive, themed desktop toast that opens the day in the app.
- Alerts, the reminders window and the toast are fully localised in Amharic, including Ethiopic numerals for times.

### Two modes, one midnight canvas
- **Full window** (1260 × 860): the month panel and reading panel floating side by side, resizable down to 1120 × 720.
- **Compact widget** (450 × 780): recomposed — not squeezed — around the date, art and today's reading, anchored to the top-right of the monitor's work area and re-anchored only when the work area changes.
- Closing the window hides Seneksar to the notification area; exit from the tray menu. The tray menu follows the interface language.

### Keyboard
| Key | Action |
| --- | --- |
| `←` / `→` | Previous / next day |
| `Page Up` / `Page Down` | Previous / next month |
| `Home` or `T` | Jump to today |
| `Ctrl + F` | Open Search and focus the box |
| `Esc` | Clear search / close a dialog |

---

## Design direction — “Midnight Aurora”

Seneksar 1.2 replaces the earlier paper-almanac look with **Midnight Aurora**: a nocturnal, layered interface that keeps the editorial calm of the calendar while feeling contemporary and native to Windows 11.

- **Palette & surfaces:** a deep indigo canvas `#0A1020` with layered panels `#111B33`, 1 px borders `#233356`, and soft aurora glows — periwinkle, rose and solar amber — drifting behind the panels. The masthead is a glassy gradient `#162546 → #0C152B`.
- **Semantic accents:** **periwinkle** `#7C9CFF` for primary controls and the selected day; **solar amber** `#F5B64C` for feasts, highlights and month accents; **rose** `#FF7285` for major feasts, Sundays and today; **mint** `#42D3A0` for required fasts; **sky** `#6FB7FF` for Marian feasts; **tangerine** `#FF9D5C` for voluntary fasts and minor feasts. Every accent has a matching soft wash and border for dark surfaces.
- **Rounded, layered geometry:** 20 px panels, 10–12 px buttons, inputs and list rows, rounded day tiles floating inside the month panel, segmented rails for the 13-month index and the Day / Upcoming / Search tabs. No square-cornered letterpress rules.
- **Three embedded typefaces carry the hierarchy:** **Space Grotesk** (Bold) for the wordmark, month nameplates, hero date and dialog titles; **Inter** (Regular / Medium / SemiBold / Bold) for interface and running text; **Noto Sans Ethiopic** (Regular / Medium / SemiBold / Bold) for Ge'ez and Amharic. Sizes remain editorial: a 34 px month nameplate against 10–11 px tracked labels.
- **Luminous dots, not rubric squares:** labels are a small rounded dot followed by semibold text; hero status labels become softly tinted, rounded chips with a coloured dot and matching translucent border.
- **Callouts, not cards on paper:** fasts and feasts sit in rounded, state-tinted surfaces with a hairline matching border; fasting progress uses a rounded track with an accent fill. Dates in Upcoming and Search become rounded tiles tinted with the event's accent colour.
- **Modern switches & controls:** the toggles in Reminders and Settings are real pill switches (accent track, white thumb); combo boxes, scrollbars, tooltips, search field and calendar navigation all share the same rounded, periwinkle-accented language, with distinct hover, pressed, focus and disabled states.
- **African Orthodox art, looked after:** the Detroit Institute of Arts Ethiopian triptych (Virgin and Child, public domain) is used unaltered, first as the app icon art and then as rounded museum plates with a periwinkle-to-amber gradient bezel in the masthead, reading column, About window, reminder toast and installer wizard. The application icon wraps the same painting in a midnight-indigo aurora tile. No invented crosses or symbols.

### Amharic mode
The default interface language is Amharic; the `EN` / `አማርኛ` control in the masthead (or the tray) switches on the fly with no restart.
In Amharic mode every visible string is Amharic and **every number is an Ethiopic numeral** — the date lines, month, Gregorian calendar column, day numbers, year in Amete Alem, progress counts, days remaining, search result counts, reminder descriptions, times in the reminder pickers (`ጠዋት ፮ ሰዓት`, `ምሽት ፯ ሰዓት`), toasts, the About window, dialogs and tray menu. The only Latin-script text that remains is the proper name of the Synaxarium source, Atrons.et, alongside the `EN` language switch. English mode in turn keeps the Amharic month name and Ethiopic weekday names as secondary labels, as an almanac would.

### Localisation & accessibility notes
- Inter, Space Grotesk and Noto Sans Ethiopic are embedded in the executable (see `Assets/Fonts/` and the three OFL licence files); the same faces are loaded for the Win32 tray menu.
- Long Amharic strings wrap deliberately; the compact layout trims margins instead of shrinking type into illegibility.
- Controls are real WPF `Button`, `CheckBox`, `ComboBox` and `TextBox` elements with visible keyboard focus; dialogs move with `Esc`.
- No text is rendered as images; colour is never the only carrier of meaning (rank and fast type are also written out).

---

## Build from source

Requirements: .NET SDK 10, Inno Setup 6 (for the installer only).

```powershell
# 1. Debug build
C:\Users\datae\.dotnet\dotnet.exe build src\Seneksar\Seneksar.csproj -c Debug

# 2. Headless verification (1,331 assertions)
cd src\Seneksar\bin\Debug\net10.0-windows
C:\Users\datae\.dotnet\dotnet.exe Seneksar.dll --selftest

# 3. Self-contained single-file publish
C:\Users\datae\.dotnet\dotnet.exe publish src\Seneksar\Seneksar.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o publish

# 4. Installer (writes dist\SeneksarSetup.exe)
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\Seneksar.iss
```

### Diagnostics
- `Seneksar.exe --selftest` — runs the headless verification suite (calendar conversions, computus, fasts, feasts, monthly commemorations, Synaxarium data, Amharic localisation completeness, reminder planner and settings normalisation) and exits with code 0 on success.
- `Seneksar.exe --ui-snapshot <file.png>` — renders the live window off-screen to a PNG at the current display scale and exits, using the saved settings for language and mode. Used for visual regression checks without an unlocked desktop.

---

## Project layout

```
Seneksar/
├─ README.md
├─ dist/
│  └─ SeneksarSetup.exe          ← ready Windows installer (69 MB, v1.2.0)
├─ publish/
│  └─ Seneksar.exe               ← portable self-contained build (74 MB)
├─ docs/                         ← screenshots of the shipped build
├─ installer/
│  └─ Seneksar.iss               ← Inno Setup script
├─ tools/
│  ├─ art_src/                   ← original public-domain artwork sources
│  ├─ cache/, data/              ← Atrons scrape cache and raw scrape output
│  ├─ make_icon.py               ← regenerates app icon and wizard bitmap from the art
│  ├─ scrape_atrons.py           ← reproducible Atrons title scrape
│  └─ wizard-small.bmp           ← installer wizard graphic
└─ src/Seneksar/
   ├─ App.xaml, App.xaml.cs      ← startup, Midnight Aurora design tokens, all control styles
   ├─ MainWindow.xaml(.cs)       ← masthead, month panel, reading panel, reminders glue
   ├─ RemindersWindow.xaml(.cs)  ← reminder settings dialog (auto-saves)
   ├─ ReminderToast.xaml(.cs)    ← desktop alert
   ├─ AboutWindow.xaml(.cs)      ← sources and credits
   ├─ Reminders.cs               ← morning/evening planner and formatting
   ├─ Settings.cs                ← %AppData%\Seneksar\settings.json
   ├─ Localization.cs            ← English/Amharic strings, dates, numerals
   ├─ SelfTest.cs                ← headless verification suite
   ├─ Calendar/                  ← computus, fasts, feasts, Synaxarium store
   ├─ Ui/                        ← palette, tray icon, startup manager
   └─ Assets/
      ├─ Data/synaxarium.json    ← Atrons titles (AM/EN/Ge'ez)
      ├─ Fonts/                  ← Inter, Space Grotesk, Noto Sans Ethiopic + OFL licences
      └─ Images/                 ← icon and art derived from the DIA triptych
```

---

## Data, art & licences

- **Icon & hero art** — *Ethiopian Triptych, Icon of the Virgin Mary* (2002.3), Detroit Institute of Arts. Public-domain artwork, used unaltered via Wikimedia Commons. The About window links to the source file.
- **Synaxarium titles** — daily commemorations in Amharic, Ge'ez and English are taken from [Atrons.et](https://atrons.et/senkessar) as titles only. Every day links to the full reading on Atrons.et; readings are not mirrored in the app.
- **Feasts & fasts** — movable feasts follow the traditional Bahire Hasab reckoning; fixed feasts and fasts follow the Ethiopian Orthodox Tewahedo calendar.
- **Typefaces** — Inter (The Inter Project Authors), Space Grotesk (The Space Grotesk Project Authors) and Noto Sans Ethiopic (The Noto Project Authors), all distributed under the SIL Open Font License 1.1 (`Assets/Fonts/OFL-Inter.txt`, `OFL-SpaceGrotesk.txt`, `OFL-NotoSansEthiopic.txt`).
- **Privacy** — everything is computed on this device. Seneksar makes no network requests. Preferences live in `%AppData%\Seneksar\settings.json`.

---

## Verification summary

- `--selftest`: **1,331 passed, 0 failed** — including 2019/2020 E.C. computus, fast boundaries, monthly commemoration suppression rules, Genna's Tahsas 29/28 shift, all 365 Synaxarium pages, every feast/fast label in Amharic without Latin digits, all 1,195 Synaxarium titles in Amharic, reminder scheduling/delivery windows and settings normalisation.
- Installer (v1.2.0): silent install with desktop-shortcut task, hash match against `publish\Seneksar.exe`, Start Menu shortcuts, HKCU uninstall entry 1.2.0, installed `Seneksar.exe --selftest` and off-screen render — all pass; silent uninstall removes files, shortcuts and uninstall key while keeping user settings.
- UI: full and compact layouts, English and Amharic, Day/Upcoming/Search, Reminders dialog (on/off, AM/EN), test toast (AM/EN), About window (AM/EN), live language switching and compact/full switching reviewed on the desktop and at 150 % display scaling.

---

## Credit

Built by Daniel Wondyifraw · [DataTwinLabs](https://datatwinlabs.com) · HabeshaApps

Licensed under the MIT License — see [LICENSE](LICENSE). Developer build notes: [DEVELOPER.md](DEVELOPER.md).

*Version 1.2.0 — Windows desktop widget.*
