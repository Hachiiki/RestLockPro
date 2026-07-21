; ─────────────────────────────────────────────────────────────────────────────
; RestLock — Inno Setup Installer Script
;
; Usage:
;   1. Open Inno Setup Compiler on your PC
;   2. Open this file (installer.iss)
;   3. Press Ctrl+F9 to compile
;   4. Output: installer\RestLock-Setup-1.0.0.exe
;
; Before compiling, publish the app:
;   dotnet publish src/RestLock.UI/RestLock.UI.csproj -c Release -r win-x64 ^
;       --self-contained true -p:PublishSingleFile=true -o .\out\RestLock
;
; The publish step produces both RestLock.UI.exe and RestLock.Watchdog.exe in
; .\out\RestLock — this installer packages that entire folder.
; ─────────────────────────────────────────────────────────────────────────────

#define MyAppName "RestLock"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "RestLock"
#define MyAppURL "https://github.com/Hachiiki/RestLockPro"
#define MyAppExeName "RestLock.UI.exe"
#define MyAppWatchdogExeName "RestLock.Watchdog.exe"

[Setup]
; NOTE: The value of AppId uniquely identifies this application.
; Do not use the same AppId value in installers for other applications.
AppId={{8F4E3A2B-1C5D-4E3B-9A7F-2D8C6E5B3A4D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
AppContact={#MyAppURL}

; Install to per-user LocalAppData (no admin rights required)
; Alternative: "{autopf}\RestLock" for all-users install (requires admin)
DefaultDirName={localappdata}\RestLock
DefaultGroupName={#MyAppName}

; Don't allow custom install location for v1 — keep it simple, prevent user error
DisableDirPage=yes
DisableProgramGroupPage=yes

; Output
OutputDir=installer\output
OutputBaseFilename=RestLock-Setup-{#MyAppVersion}
SetupIconFile=src\RestLock.UI\Assets\app.ico
Compression=lzma2/ultra64
SolidCompression=yes

; Windows version requirements
MinVersion=10.0.10240

; Single-user install — no admin required, no UAC prompt during install
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

; Uninstaller
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}

; Misc UI
WizardStyle=modern
ShowLanguageDialog=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop icon"; GroupDescription: "Additional shortcuts:"
Name: "startup"; Description: "Start with Windows (recommended)"; GroupDescription: "Additional shortcuts:"; Flags: checkedonce

[Files]
; Pull in everything from the publish output folder.
; This includes RestLock.UI.exe, RestLock.Watchdog.exe, Sounds\, and all runtime DLLs.
Source: "out\RestLock\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Start Menu shortcut
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

; Optional desktop shortcut (only if user checked the box)
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Launch the app after install (optional — user can uncheck)
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Kill any running instances before uninstalling
; (using taskkill with /F to force, ignored if process isn't running)
Filename: "taskkill"; Parameters: "/F /IM {#MyAppWatchdogExeName}"; Flags: runhidden; RunOnceId: "KillWatchdog"
Filename: "taskkill"; Parameters: "/F /IM {#MyAppExeName}"; Flags: runhidden; RunOnceId: "KillMainApp"

[UninstallDelete]
; Clean up the LocalAppData\RestLock folder contents (DB, crash log, etc.)
; We DON'T delete the user's settings DB by default — but if you want a truly
; clean uninstall, uncomment the next line:
; Type: filesandordirs; Name: "{localappdata}\RestLock"

[Registry]
; Auto-start with Windows (only if user checked the box)
; Writes to HKCU\Software\Microsoft\Windows\CurrentVersion\Run
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
    ValueType: string; ValueName: "RestLock"; ValueData: """{app}\{#MyAppExeName}"""; \
    Flags: uninsdeletevalue; Tasks: startup

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
end;

function GetUninstallString(): String;
var
  sUnInstPath: String;
  sUnInstallString: String;
begin
  sUnInstPath := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#emit SetupSetting("AppId")}';
  sUnInstallString := '';
  if not RegQueryStringValue(HKCU, sUnInstPath, 'UninstallString', sUnInstallString) then
    RegQueryStringValue(HKLM, sUnInstPath, 'UninstallString', sUnInstallString);
  Result := sUnInstallString;
end;

function IsUpgrade(): Boolean;
begin
  Result := (GetUninstallString() <> '');
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := False;
  // Skip the "Ready to Install" page on upgrades — just go straight to install
  if (PageID = wpReady) and IsUpgrade() then
    Result := True;
end;
