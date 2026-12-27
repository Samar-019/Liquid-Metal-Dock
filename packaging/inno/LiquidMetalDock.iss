; Standard Inno Setup script for Liquid Metal Dock (avoids embedded-EXE resource extraction)
#define MyAppName "Liquid Metal Dock"
#define MyAppVersion "2.4.0"
#define MyAppPublisher "Samar-019"
#define MyAppURL "https://github.com/Samar-019/Liquid-Metal-Dock"
#define MyAppExeName "LiquidMetalDock.exe"

[Setup]
AppId={{8F5E3B72-41B9-4A6D-9B2C-6F3A21E0C4D1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\..\dist
OutputBaseFilename=LiquidMetalDock-InnoSetup
SetupIconFile=..\..\LiquidMetalDock.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "Launch {#MyAppName} when Windows signs in"; GroupDescription: "Startup:"

[Files]
Source: "..\..\LiquidMetalDock.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "LiquidMetalDock"; ValueData: """{app}\{#MyAppExeName}"" --boot"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#MyAppExeName}"; Parameters: "--after 0 new"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Note: Add a silent --restore-taskbar flag in LiquidMetalDock.cs before enabling UninstallRun here,
; because --uninstall runs the standalone uninstall dialog and deletes app files itself.

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\Liquid Metal Dock"
