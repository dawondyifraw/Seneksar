; ============================================================================
;  Seneksar — Windows installer (Inno Setup 6)
;  Build:  "C:\Users\datae\AppData\Local\Programs\Inno Setup 6\ISCC.exe" installer\Seneksar.iss
;  Needs:  publish\Seneksar.exe from:
;          dotnet publish src\Seneksar\Seneksar.csproj -c Release -r win-x64 --self-contained true ^
;            -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
;            -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o publish
; ============================================================================

#define MyAppName "Seneksar"
#define MyAppVersion "1.2.0"
#define MyAppPublisher "DataTwinLabs"
#define MyAppExeName "Seneksar.exe"

[Setup]
; A stable AppId keeps upgrades and uninstall entries tied to the same product.
AppId={{1805EDE0-C262-4018-93D2-96CD0D7A9F91}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion=1.2.0.0
VersionInfoProductVersion=1.2.0
VersionInfoProductName={#MyAppName}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=Seneksar — Ethiopian Orthodox Tewahedo Calendar and desktop widget

; Per-user install: no administrator prompt, installs under %LocalAppData%\Programs\Seneksar.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
AllowNoIcons=yes

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763

OutputDir=..\dist
OutputBaseFilename=SeneksarSetup
SetupIconFile=..\src\Seneksar\Assets\Images\app.ico
WizardStyle=modern
WizardSmallImageFile=..\tools\wizard-small.bmp
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes
SetupLogging=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Comment: "Ethiopian Orthodox Tewahedo calendar and desktop widget"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon; Comment: "Ethiopian Orthodox Tewahedo calendar and desktop widget"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
