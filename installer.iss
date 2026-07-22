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
#define MyAppVersion "1.1.1"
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

; v1.1.0+: CloseApplications=force tells Inno Setup to automatically close any
; running applications that are using files in the install directory. This is
; important for v1.1.0 → v1.2.0+ upgrades (same install directory). For the
; v1.0.0 → v1.1.0 migration, we handle process killing manually in [Code]
; because v1.0.0 is in a different directory.
CloseApplications=force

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

; v1.1.1: Configure service recovery actions. If the service stops (whether
; crashed, killed, or manually stopped via services.msc), Windows will
; automatically restart it:
;   • 1st failure: restart after 10 seconds
;   • 2nd failure: restart after 30 seconds
;   • Subsequent failures: restart after 60 seconds
;   • Reset failure counter after 1 day of successful running
; This makes it MUCH harder for a user to permanently stop the service — even
; if they stop it via Task Manager, it will come back within 10-60 seconds.
; The only way to permanently stop it is to delete the service (sc.exe delete)
; or disable it (sc.exe config start= disabled), both of which require admin rights.
Filename: "{sys}\sc.exe"; Parameters: "failure {#MyAppServiceName} reset= 86400 actions= restart/10000/restart/30000/restart/60000"; Flags: runhidden
; v1.1.1: Also set the failure flag — this tells Windows to treat the recovery
; actions as "always restart", not just on the first N failures.
Filename: "{sys}\sc.exe"; Parameters: "failureflag {#MyAppServiceName} on"; Flags: runhidden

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
// ─────────────────────────────────────────────────────────────────────────────
// Helper: Finds the v1.0.0 uninstaller by scanning C:\Users\*\AppData\Local\RestLock\
//
// Why we can't use the registry: when the v1.1.0 installer runs with
// PrivilegesRequired=admin, Windows UAC elevates the process to the admin
// account. HKCU then refers to the ADMIN's registry hive, not the original
// user's. The v1.0.0 uninstall entry lives in the original user's HKCU, so
// RegQueryStringValue(HKCU, ...) returns false.
//
// Filesystem scan is more reliable: we enumerate all user profile directories
// under C:\Users\ and check each one for AppData\Local\RestLock\unins000.exe.
// This works regardless of which user installed v1.0.0 or which admin is
// running the v1.1.0 installer.
// ─────────────────────────────────────────────────────────────────────────────
function FindV100Uninstaller(var UninstallPath: String): Boolean;
var
  UsersDir: String;
  FindRec: TFindRec;
  CandidatePath: String;
begin
  Result := False;
  UsersDir := ExpandConstant('{sd}\Users');  // C:\Users
  if not DirExists(UsersDir) then Exit;

  if FindFirst(UsersDir + '\*', FindRec) then
  begin
    try
      repeat
        // Skip '.', '..', and system folders like 'Public', 'Default', 'All Users'
        if (FindRec.Name = '.') or (FindRec.Name = '..') then Continue;
        if (FindRec.Name = 'Public') or (FindRec.Name = 'Default') or
           (FindRec.Name = 'Default User') or (FindRec.Name = 'All Users') then Continue;
        if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) = 0 then Continue;

        CandidatePath := UsersDir + '\' + FindRec.Name + '\AppData\Local\RestLock\unins000.exe';
        if FileExists(CandidatePath) then
        begin
          UninstallPath := CandidatePath;
          Result := True;
          // Return the first match — there should only be one v1.0.0 install per machine
          Break;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

// ─────────────────────────────────────────────────────────────────────────────
// Helper: Kills all RestLock processes with a retry loop.
//
// v1.0.0's watchdog restarts the UI within milliseconds of the UI being killed.
// A single taskkill is not enough — we need to kill the watchdog FIRST, then
// the UI, then check if either resurrected, and repeat until both stay dead.
//
// Returns True if both processes are dead after the loop, False if they're
// still running after maxAttempts attempts.
// ─────────────────────────────────────────────────────────────────────────────
function KillRestLockProcesses: Boolean;
var
  ResultCode: Integer;
  Attempt: Integer;
  MaxAttempts: Integer;
begin
  Result := True;
  MaxAttempts := 5;

  for Attempt := 1 to MaxAttempts do
  begin
    // Kill the watchdog FIRST — so it can't restart the UI.
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM RestLock.Watchdog.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    // Then kill the UI.
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM RestLock.UI.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    // Brief wait for processes to fully exit and release file locks.
    Sleep(500);

    // Check if either process is still running (or was restarted by the watchdog).
    // Using tasklist with a filter — exit code 0 means the process was found.
    if (Exec(ExpandConstant('{sys}\tasklist.exe'), '/FI "IMAGENAME eq RestLock.UI.exe"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0)) or
       (Exec(ExpandConstant('{sys}\tasklist.exe'), '/FI "IMAGENAME eq RestLock.Watchdog.exe"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0)) then
    begin
      // At least one process is still running — retry.
      Log(Format('KillRestLockProcesses: attempt %d — processes still running, retrying...', [Attempt]));
      if Attempt = MaxAttempts then
      begin
        Result := False;
        Log('KillRestLockProcesses: max attempts reached — processes still running');
      end;
    end
    else
    begin
      // Both processes are dead — success.
      Log(Format('KillRestLockProcesses: attempt %d — both processes killed successfully', [Attempt]));
      Exit;
    end;
  end;
end;

function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
  v100UninstallPath: String;
begin
  Result := True;

  // ── v1.0.0 → v1.1.0 Migration ─────────────────────────────────────────────
  // v1.0.0 installed to {localappdata}\RestLock (per-user, no admin).
  // v1.1.0 installs to {pf}\RestLock (machine-wide, admin required) and adds
  // a Windows Service. The two install locations are incompatible — we must
  // uninstall v1.0.0 first.
  //
  // Detection: scan C:\Users\*\AppData\Local\RestLock\unins000.exe.
  // We can't use the registry because PrivilegesRequired=admin makes HKCU
  // refer to the admin's hive, not the original user's hive where v1.0.0's
  // uninstall entry lives.

  if FindV100Uninstaller(v100UninstallPath) then
  begin
    // v1.0.0 detected. Ask the user before uninstalling.
    if MsgBox('An older version of RestLock (v1.0.0) was detected in your user profile.'#13#10#13#10 +
              'RestLock v1.1.0 installs to Program Files and adds a Windows Service for boot-time protection. ' +
              'Your settings, schedule, and lock session history will be preserved.'#13#10#13#10 +
              'If RestLock is currently running, it will be closed automatically.'#13#10#13#10 +
              'The installer will now uninstall v1.0.0 and then install v1.1.0. Continue?',
              mbConfirmation, MB_YESNO) = IDNO then
    begin
      Result := False;
      Exit;
    end;

    // Kill any running RestLock processes BEFORE running the v1.0.0 uninstaller.
    // Uses a retry loop because the v1.0.0 watchdog restarts the UI within
    // milliseconds — a single taskkill is not enough.
    if not KillRestLockProcesses then
    begin
      // After 5 attempts, processes are still running. Ask the user to close
      // them manually before continuing.
      if MsgBox('Could not automatically close RestLock after 5 attempts.'#13#10#13#10 +
                'Please close RestLock and the watchdog process via Task Manager, ' +
                'then click OK to continue.'#13#10#13#10 +
                'Continue with the installation?',
                mbError, MB_YESNO) = IDNO then
      begin
        Result := False;
        Exit;
      end;
      // Try one more time after the user clicked OK.
      KillRestLockProcesses;
    end;

    // Run the v1.0.0 uninstaller silently.
    if not Exec(v100UninstallPath, '/SILENT /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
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

// ─────────────────────────────────────────────────────────────────────────────
// PrepareToInstall: runs AFTER the user clicks "Install" but BEFORE files are
// copied. This is the last chance to kill any remaining processes.
//
// This handles two scenarios:
//   1. v1.0.0 processes that resurrected after InitializeSetup killed them
//   2. v1.1.0 processes that are running during a v1.1.0 → v1.2.0 upgrade
// ─────────────────────────────────────────────────────────────────────────────
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  // Final process kill check before file copying starts.
  KillRestLockProcesses;
end;

function GetUninstallString(): String;
var
  sUnInstPath: String;
  sUnInstallString: String;
begin
  // IMPORTANT: Inno Setup appends "_is1" to the AppId for the uninstall key.
  sUnInstPath := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#emit SetupSetting("AppId")}_is1';
  sUnInstallString := '';
  // v1.1.0+ installs to HKLM (admin). Also check HKCU as a fallback.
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
