; ─────────────────────────────────────────────────────────────────────────────
; RestLock — Inno Setup Installer Script (v1.1.0+)
;
; v1.1.0 CHANGES:
;   • Install location changed from {localappdata} to {pf} (Program Files)
;     because the Windows Service needs to be in a machine-wide location.
;   • PrivilegesRequired changed from 'lowest' to 'admin' — installing a
;     Windows Service requires admin rights (writes to HKLM\...\Services).
;   • Added service installation/uninstallation via sc.exe.
;   • Added {commonappdata}\RestLock directory creation (for clean-exit flag).
;
; Usage:
;   1. Publish the app first:
;      dotnet publish src/RestLock.UI/RestLock.UI.csproj -c Release -r win-x64 ^
;          --self-contained true -p:PublishSingleFile=true -o .\out\RestLock
;   2. Open this file in Inno Setup Compiler → Ctrl+F9 to compile.
;   3. Output: installer\output\RestLock-Setup-1.1.0.exe
; ─────────────────────────────────────────────────────────────────────────────

#define MyAppName "RestLock"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "RestLock"
#define MyAppURL "https://github.com/Hachiiki/RestLockPro"
#define MyAppExeName "RestLock.UI.exe"
#define MyAppWatchdogExeName "RestLock.Watchdog.exe"
#define MyAppServiceExeName "RestLock.WatchdogService.exe"
#define MyAppServiceName "RestLockWatchdog"

[Setup]
AppId={{8F4E3A2B-1C5D-4E3B-9A7F-2D8C6E5B3A4D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
AppContact={#MyAppURL}

; v1.1.0+: Install to Program Files (machine-wide) instead of LocalAppData.
; The Windows Service needs to be in a machine-wide location accessible by SYSTEM.
; {autopf} auto-selects Program Files or Program Files (x86) based on the
; installer's architecture (x64 → Program Files).
DefaultDirName={autopf}\RestLock
DefaultGroupName={#MyAppName}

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

; v1.1.0+: Admin rights required to install the Windows Service.
; This triggers a UAC prompt during install — expected behavior.
PrivilegesRequired=admin
; x64compatible is the modern (Inno Setup 6.3+) replacement for the deprecated 'x64'.
; It means: install on 64-bit Windows, in 64-bit mode.
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Uninstaller
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}

; Misc UI
WizardStyle=modern
ShowLanguageDialog=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Dirs]
; Create C:\ProgramData\RestLock\ with Users-modify permissions.
; This is where the clean-exit flag file lives — both the UI (running as the
; user) and the service (running as SYSTEM) need to read/write this file.
Name: "{commonappdata}\RestLock"; Permissions: users-modify

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop icon"; GroupDescription: "Additional shortcuts:"
; v1.1.0+: 'Start with Windows' task removed. The Windows Service (Layer 3)
; already starts RestLock.UI.exe at boot via CreateProcessAsUser, so the
; HKCU\...\Run registry key is no longer needed. This also avoids the Inno
; Setup warning about using HKCU with PrivilegesRequired=admin (which would
; write the key for the installing admin, not necessarily the end user).
; Users who want the old behavior can still launch RestLock manually at any time.

[Files]
Source: "out\RestLock\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Install the Windows Service (v1.1.0+)
; sc.exe create with binPath= pointing to the service exe, start= auto means
; it starts at boot. The space after each "=" is required by sc.exe syntax.
Filename: "{sys}\sc.exe"; Parameters: "create {#MyAppServiceName} binPath= ""{app}\{#MyAppServiceExeName}"" start= auto DisplayName= ""RestLock Watchdog"""; Flags: runhidden
Filename: "{sys}\sc.exe"; Parameters: "description {#MyAppServiceName} ""Monitors and restarts RestLock.UI.exe if it is killed or crashes. Runs as SYSTEM for boot-time protection."""; Flags: runhidden
Filename: "{sys}\sc.exe"; Parameters: "start {#MyAppServiceName}"; Flags: runhidden

; Launch the app after install (optional — user can uncheck)
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Stop and delete the Windows Service BEFORE deleting files (otherwise sc.exe
; can't find the exe to stop it).
Filename: "{sys}\sc.exe"; Parameters: "stop {#MyAppServiceName}"; Flags: runhidden; RunOnceId: "StopService"
Filename: "{sys}\sc.exe"; Parameters: "delete {#MyAppServiceName}"; Flags: runhidden; RunOnceId: "DeleteService"

; Kill any running instances before uninstalling
Filename: "taskkill"; Parameters: "/F /IM {#MyAppWatchdogExeName}"; Flags: runhidden; RunOnceId: "KillWatchdog"
Filename: "taskkill"; Parameters: "/F /IM {#MyAppExeName}"; Flags: runhidden; RunOnceId: "KillMainApp"

[UninstallDelete]
; We DON'T delete the user's settings DB (in LocalAppData) by default —
; but if you want a truly clean uninstall, uncomment the next line:
; Type: filesandordirs; Name: "{localappdata}\RestLock"

[Registry]
; v1.1.0+: The HKCU\...\Run registry entry has been REMOVED. The Windows
; Service (Layer 3) now handles boot-time startup via CreateProcessAsUser,
; which works for ALL users on the machine, not just the installing user.
; This also eliminates the Inno Setup warning about using HKCU with admin privileges.
;
; If you ever need to re-add the per-user Run key (e.g., for a fallback when
; the service is stopped), uncomment the lines below. Note that with
; PrivilegesRequired=admin, HKCU refers to the admin who ran the installer —
; so this would only work for that specific user.
; Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
;     ValueType: string; ValueName: "RestLock"; ValueData: """{app}\{#MyAppExeName}"""; \
;     Flags: uninsdeletevalue

[Code]
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
  v100UninstallString: String;
begin
  Result := True;

  // ── v1.0.0 → v1.1.0 Migration ─────────────────────────────────────────────
  // v1.0.0 installed to {localappdata}\RestLock (per-user, no admin).
  // v1.1.0 installs to {pf}\RestLock (machine-wide, admin required) and adds
  // a Windows Service. The two install locations are incompatible — we must
  // uninstall v1.0.0 first.
  //
  // Detection: v1.0.0's uninstall registry entry is in HKCU (because it used
  // PrivilegesRequired=lowest). v1.1.0's entry will be in HKLM (admin install).
  // So checking HKCU for our AppId reliably identifies a v1.0.0 install.

  if RegQueryStringValue(HKCU,
      'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#emit SetupSetting("AppId")}',
      'UninstallString', v100UninstallString) then
  begin
    // v1.0.0 detected. Ask the user before uninstalling.
    if MsgBox('An older version of RestLock (v1.0.0) was detected in your user profile.'#13#10#13#10 +
              'RestLock v1.1.0 installs to Program Files and adds a Windows Service for boot-time protection. ' +
              'Your settings, schedule, and lock session history will be preserved.'#13#10#13#10 +
              'The installer will now uninstall v1.0.0 and then install v1.1.0. Continue?',
              mbConfirmation, MB_YESNO) = IDNO then
    begin
      Result := False;
      Exit;
    end;

    // Kill any running RestLock processes BEFORE running the v1.0.0 uninstaller.
    // Without this, the v1.0.0 watchdog might restart RestLock.UI.exe during the
    // brief window between the uninstaller killing the watchdog and killing the
    // UI — causing file-in-use errors when the uninstaller tries to delete exes.
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM RestLock.Watchdog.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM RestLock.UI.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Sleep(1000);

    // Run the v1.0.0 uninstaller silently.
    // RemoveQuotes strips the surrounding double-quotes that Inno Setup stores
    // in the registry, giving us the bare exe path for Exec.
    v100UninstallString := RemoveQuotes(v100UninstallString);
    if not Exec(v100UninstallString, '/SILENT /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    begin
      // Uninstall failed — ask the user if they want to continue anyway.
      if MsgBox('Failed to automatically uninstall v1.0.0 (exit code: ' + IntToStr(ResultCode) + ').'#13#10#13#10 +
                'You can try uninstalling it manually via Settings → Apps → RestLock → Uninstall, ' +
                'then run this installer again.'#13#10#13#10 +
                'Continue with the v1.1.0 installation anyway?',
                mbError, MB_YESNO) = IDNO then
      begin
        Result := False;
        Exit;
      end;
    end;

    // Wait a moment for the uninstaller to fully release file locks
    // before the v1.1.0 installer tries to write to the new location.
    Sleep(2000);
  end;
end;

function GetUninstallString(): String;
var
  sUnInstPath: String;
  sUnInstallString: String;
begin
  sUnInstPath := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#emit SetupSetting("AppId")}';
  sUnInstallString := '';
  // v1.1.0+ installs to HKLM (admin). Also check HKCU as a fallback (e.g.,
  // if a previous v1.1.0 install was somehow registered per-user).
  if not RegQueryStringValue(HKLM, sUnInstPath, 'UninstallString', sUnInstallString) then
    RegQueryStringValue(HKCU, sUnInstPath, 'UninstallString', sUnInstallString);
  Result := sUnInstallString;
end;

function IsUpgrade(): Boolean;
begin
  Result := (GetUninstallString() <> '');
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := False;
  if (PageID = wpReady) and IsUpgrade() then
    Result := True;
end;