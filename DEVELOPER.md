# Developer notes

## Requirements

- Windows 10 (1809+) x64 or Windows 11 x64
- .NET 10 SDK (`dotnet --version`)
- Inno Setup 6 (`ISCC.exe`) for the installer

## Build and test

```powershell
dotnet build src\Seneksar\Seneksar.csproj -c Release
dotnet publish src\Seneksar\Seneksar.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o publish
.\publish\Seneksar.exe --selftest
```

`--selftest` runs the headless verification suite (1,331 checks; exit code 0 on pass).

## Installer

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\Seneksar.iss
```

Output: `dist\SeneksarSetup.exe`. Per-user install to `%LocalAppData%\Programs\Seneksar`, no elevation. Silent install: `SeneksarSetup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART`.

## Layout

- `src/Seneksar/Calendar/` — Bahire Hasab computus, feasts, fasts, Synaxarium store
- `src/Seneksar/Assets/Data/synaxarium.json` — 365 daily titles (AM/EN/Ge'ez)
- `src/Seneksar/Assets/Fonts/` — Inter, Space Grotesk, Noto Sans Ethiopic + OFL licences
- `src/Seneksar/Assets/Images/` — icon and art from the Detroit Institute of Arts triptych
- `src/Seneksar/Localization.cs` — English/Amharic strings, dates, numerals
- `src/Seneksar/Reminders.cs`, `RemindersWindow.xaml(.cs)`, `ReminderToast.xaml(.cs)` — reminders
- `src/Seneksar/SelfTest.cs` — verification suite
- `installer/Seneksar.iss` — Inno Setup script
- `tools/make_icon.py`, `tools/scrape_atrons.py`, `tools/wizard-small.bmp` — asset tooling
- `docs/` — application screenshots

## Data sources

Feasts and fasts follow Bahire Hasab and the Ethiopian Orthodox Tewahedo calendar. Synaxarium titles come from Atrons.et; full readings open on their website and are not mirrored. Artwork is public domain (Detroit Institute of Arts). Typefaces are under the SIL Open Font License 1.1.

## Credit

Daniel Wondyifraw · [DataTwinLabs](https://datatwinlabs.com) · HabeshaApps
