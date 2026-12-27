; Modern Windows 11 Inno Setup 6.7+ installer for Liquid Metal Dock
; Features dynamic Dark/Light Windows 11 styling, high-DPI custom artwork,
; initial Look/Theme/Tone personalization, and clean per-user installation.
#define MyAppName "Liquid Metal Dock"
#define MyAppVersion "2.4.3"
#define MyAppPublisher "Samar-019"
#define MyAppURL "https://github.com/Samar-019/Liquid-Metal-Dock"
#define MyAppExeName "LiquidMetalDock.exe"

[Setup]
AppId={{8F5E3B72-41B9-4A6D-9B2C-6F3A21E0C4D1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
AppCopyright=Copyright (c) 2026 {#MyAppPublisher} (MIT License)
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
OutputDir=..\..\dist
OutputBaseFilename=LiquidMetalDock-InnoSetup
SetupIconFile=..\..\LiquidMetalDock.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
LicenseFile=..\..\LICENSE
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Modern Windows 11 dynamic Dark/Light wizard UI (Inno Setup 6.6+/6.7+)
WizardStyle=modern dynamic windows11 hidebevels
WizardSizePercent=115,115
WizardImageFile=wizard-side-light.bmp
WizardImageFileDynamicDark=wizard-side-dark.bmp
WizardSmallImageFile=wizard-small-light.bmp
WizardSmallImageFileDynamicDark=wizard-small-dark.bmp
WizardImageStretch=yes

; PE Version Metadata
VersionInfoVersion=2.4.3.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Modern Installer (MIT License)
VersionInfoCopyright=Copyright (c) 2026 {#MyAppPublisher} (MIT License)
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel1=Welcome to {#MyAppName} v{#MyAppVersion}
WelcomeLabel2=Install the free, open-source molten-chrome desktop dock for Windows 11.%n%nHighlights:%n  - 12 animated border glow themes & Auto / Dark / Light + 6 tones%n  - 18 live GPU wallpapers (incl. Prism) with fullscreen game auto-pause%n  - 13 zero-lag native cursor FX presets & 24 synthesized click sounds%n  - 30+ draggable widgets, Quick Settings & Volume Mixer%n%nPer-user install (~1.4 MB) with no administrator rights required. Your normal Windows taskbar comes straight back on uninstall.
FinishedHeadingLabel={#MyAppName} is ready!
FinishedLabelNoIcons={#MyAppName} v{#MyAppVersion} has been installed on your computer.
FinishedLabel={#MyAppName} v{#MyAppVersion} is installed and ready to launch.%n%nTip: Click the new Theme switcher widget on the dock to cycle all 12 themes, or right-click it to switch Auto / Dark / Light and tones.

[Tasks]
Name: "autostart"; Description: "Start {#MyAppName} when Windows signs in (recommended)"; GroupDescription: "Startup & Shortcuts:"
Name: "startmenuicon"; Description: "Create Start menu shortcut"; GroupDescription: "Startup & Shortcuts:"
Name: "desktopicon"; Description: "Create Desktop shortcut"; GroupDescription: "Startup & Shortcuts:"; Flags: unchecked

[Files]
Source: "..\..\LiquidMetalDock.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: startmenuicon
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "LiquidMetalDock"; ValueData: """{app}\{#MyAppExeName}"" --boot"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#MyAppExeName}"; Parameters: "--after 0 new"; Description: "Launch {#MyAppName} now"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Note: Add a silent --restore-taskbar flag in LiquidMetalDock.cs before enabling UninstallRun here,
; because --uninstall runs the standalone uninstall dialog and deletes app files itself.

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\{#MyAppName}"

[Code]
var
  LookPage: TWizardPage;
  StyleBox, ModeBox, ToneBox, GlowBox: TNewComboBox;
  CityEdit: TNewEdit;
  AutoHideBox, ApplyLookBox: TNewCheckBox;

function EscapeJson(const S: string): string;
begin
  Result := S;
  StringChangeEx(Result, '\', '\\', True);
  StringChangeEx(Result, '"', '\"', True);
  StringChangeEx(Result, #13, ' ', True);
  StringChangeEx(Result, #10, ' ', True);
end;

function OpacityFor(const Style: string): string;
begin
  if Style = 'Glass' then Result := '45'
  else if Style = 'Midnight' then Result := '75'
  else if Style = 'Black' then Result := '100'
  else if Style = 'White' then Result := '85'
  else Result := '30';
end;

procedure AddComboRow(Page: TWizardPage; var TopY: Integer; const LabelText: string; out Box: TNewComboBox; const Items: array of string; DefaultIdx: Integer);
var
  Lbl: TNewStaticText;
  I: Integer;
begin
  Lbl := TNewStaticText.Create(Page);
  Lbl.Parent := Page.Surface;
  Lbl.Caption := LabelText;
  Lbl.Left := 0;
  Lbl.Top := TopY + ScaleY(4);
  Lbl.Width := ScaleX(150);

  Box := TNewComboBox.Create(Page);
  Box.Parent := Page.Surface;
  Box.Style := csDropDownList;
  Box.Left := ScaleX(160);
  Box.Top := TopY;
  Box.Width := Page.SurfaceWidth - ScaleX(168);
  for I := 0 to GetArrayLength(Items) - 1 do
    Box.Items.Add(Items[I]);
  Box.ItemIndex := DefaultIdx;

  TopY := TopY + ScaleY(34);
end;

procedure InitializeWizard;
var
  Y: Integer;
  CityLbl: TNewStaticText;
  CfgPath: string;
begin
  LookPage := CreateCustomPage(
    wpSelectTasks,
    'Personalize Your Dock',
    'Choose your starting style, theme, appearance mode, and surface tone. You can change everything anytime in Settings > Look.'
  );

  Y := ScaleY(4);
  AddComboRow(LookPage, Y, 'Dock style:', StyleBox, ['Glass', 'Liquid metal', 'Midnight', 'Black', 'White'], 0);
  AddComboRow(LookPage, Y, 'Appearance:', ModeBox, ['Auto', 'Dark', 'Light'], 0);
  AddComboRow(LookPage, Y, 'Surface tone:', ToneBox, ['Vivid', 'Deep', 'Soft', 'Frost', 'Warm', 'Cool'], 0);
  AddComboRow(LookPage, Y, 'Border glow theme:', GlowBox, ['Rainbow', 'Neon', 'RGB', 'Aurora', 'Liquid Metal', 'Sunset', 'Ocean', 'Emerald', 'Sakura', 'Gold', 'Ice', 'Crimson', 'Off'], 0);

  CityLbl := TNewStaticText.Create(LookPage);
  CityLbl.Parent := LookPage.Surface;
  CityLbl.Caption := 'Weather city (optional):';
  CityLbl.Left := 0;
  CityLbl.Top := Y + ScaleY(4);
  CityLbl.Width := ScaleX(150);

  CityEdit := TNewEdit.Create(LookPage);
  CityEdit.Parent := LookPage.Surface;
  CityEdit.Left := ScaleX(160);
  CityEdit.Top := Y;
  CityEdit.Width := LookPage.SurfaceWidth - ScaleX(168);
  CityEdit.MaxLength := 80;
  Y := Y + ScaleY(36);

  AutoHideBox := TNewCheckBox.Create(LookPage);
  AutoHideBox.Parent := LookPage.Surface;
  AutoHideBox.Caption := 'Auto-hide dock while using apps';
  AutoHideBox.Left := 0;
  AutoHideBox.Top := Y;
  AutoHideBox.Width := LookPage.SurfaceWidth;
  AutoHideBox.Checked := False;
  Y := Y + ScaleY(26);

  CfgPath := ExpandConstant('{localappdata}\{#MyAppName}\settings.json');
  ApplyLookBox := TNewCheckBox.Create(LookPage);
  ApplyLookBox.Parent := LookPage.Surface;
  if FileExists(CfgPath) then
  begin
    ApplyLookBox.Caption := 'Overwrite existing settings with choices above (unchecked preserves your setup)';
    ApplyLookBox.Checked := False;
  end
  else
  begin
    ApplyLookBox.Caption := 'Save these starting look settings on install';
    ApplyLookBox.Checked := True;
  end;
  ApplyLookBox.Left := 0;
  ApplyLookBox.Top := Y;
  ApplyLookBox.Width := LookPage.SurfaceWidth;
end;

procedure WriteInitialSettings;
var
  DataDir, CfgPath, StyleVal, ModeVal, ToneVal, GlowVal, CityVal, AutoHideVal, Json: string;
begin
  if not ApplyLookBox.Checked then Exit;

  DataDir := ExpandConstant('{localappdata}\{#MyAppName}');
  ForceDirectories(DataDir);
  CfgPath := DataDir + '\settings.json';

  StyleVal := StyleBox.Items[StyleBox.ItemIndex];
  ModeVal := ModeBox.Items[ModeBox.ItemIndex];
  ToneVal := ToneBox.Items[ToneBox.ItemIndex];
  GlowVal := GlowBox.Items[GlowBox.ItemIndex];
  CityVal := Trim(CityEdit.Text);
  if AutoHideBox.Checked then AutoHideVal := 'true' else AutoHideVal := 'false';

  Json := '{' +
    '"AskedStart":true,' +
    '"Bar":true,' +
    '"Style":"' + EscapeJson(StyleVal) + '",' +
    '"Opacity":' + OpacityFor(StyleVal) + ',' +
    '"Appearance":"' + EscapeJson(ModeVal) + '",' +
    '"Tone":"' + EscapeJson(ToneVal) + '",' +
    '"BorderFx":"' + EscapeJson(GlowVal) + '",' +
    '"AutoHide":' + AutoHideVal;
  if CityVal <> '' then
    Json := Json + ',"City":"' + EscapeJson(CityVal) + '"';
  Json := Json + '}';

  SaveStringToFile(CfgPath, Json, False);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    WriteInitialSettings;
end;
