; Makes the installer in release. See "Build" in the README.

#define App "Salah Times"
#define Exe "Salah Times.exe"
#define Build "..\Salah Times\bin\Release"
#define Major
#define Minor
#define Rev
#define Patch
#expr GetVersionComponents(AddBackslash(SourcePath) + Build + "\" + Exe, Major, Minor, Rev, Patch)
#define Version Str(Major) + "." + Str(Minor) + "." + Str(Rev)
; The same id as in Core\Toasts.cs, so the taskbar and notifications know it is one app.
#define WindowsId "ArionUkshini.SalahTimes"

[Setup]
AppId={{6E0B7A53-52D4-4D0B-9E0C-0C1B7B5C2F43}
AppName={#App}
AppVersion={#Version}
AppVerName={#App} {#Version}
AppPublisher=Arion Ukshini
AppPublisherURL=https://github.com/arionukshini/Salah-Times
AppSupportURL=https://github.com/arionukshini/Salah-Times/issues
AppUpdatesURL=https://github.com/arionukshini/Salah-Times/releases
VersionInfoVersion={#Version}
; Only for the current user, so Windows does not ask for an administrator.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#App}
DisableProgramGroupPage=yes
DisableReadyPage=yes
MinVersion=10.0
OutputDir=..\release
OutputBaseFilename=Salah-Times-{#Version}-setup
Compression=lzma2/max
SolidCompression=yes
SetupIconFile=..\assets\icon\windows.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#App}
WizardStyle=modern dark windows11 hidebevels
WizardBackColor=#030A12
WizardImageFile=side.png
WizardSmallImageFile=logo.png
ShowLanguageDialog=no
; Setup closes the app itself, see below.
CloseApplications=no

[Languages]
Name: "sq"; MessagesFile: "compiler:Default.isl,Albanian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
sq.NeedsDotNet=Salah Times ka nevojë për .NET Framework 4.8. Përditëso Windows dhe provo përsëri.
en.NeedsDotNet=Salah Times needs .NET Framework 4.8. Update Windows and try again.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[Files]
Source: "{#Build}\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\{#Exe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\icon.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Salah Times\Fonts\OFL-*.txt"; DestDir: "{app}\Licenses"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#App}"; Filename: "{app}\{#Exe}"; AppUserModelID: "{#WindowsId}"
Name: "{autodesktop}\{#App}"; Filename: "{app}\{#Exe}"; AppUserModelID: "{#WindowsId}"; Tasks: desktopicon

[Registry]
; Written by the app, removed with it.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "{#App}"; ValueType: none; Flags: dontcreatekey uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\AppUserModelId\{#WindowsId}"; ValueType: none; Flags: dontcreatekey uninsdeletekey

[UninstallDelete]
; The downloaded recitations can be big. The settings stay, for the next time.
Type: filesandordirs; Name: "{localappdata}\{#App}\Recitations"
Type: filesandordirs; Name: "{localappdata}\{#App}\Surahs"
Type: filesandordirs; Name: "{localappdata}\{#App}\Quran"
Type: files; Name: "{localappdata}\{#App}\startup.profile"

[Run]
Filename: "{app}\{#Exe}"; Description: "{cm:LaunchProgram,{#App}}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup: Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then SuppressibleMsgBox(CustomMessage('NeedsDotNet'), mbCriticalError, MB_OK, IDOK);
end;

// After the window is closed the app keeps running next to the clock, from any folder.
procedure CloseApp(const Exe: String);
var
  Code: Integer;
begin
  Exec(Exe, '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  ExtractTemporaryFile('{#Exe}');
  CloseApp(ExpandConstant('{tmp}\{#Exe}'));
  Result := '';
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then CloseApp(ExpandConstant('{app}\{#Exe}'));
end;
