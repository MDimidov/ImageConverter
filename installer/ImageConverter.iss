#define AppName "Image Converter"
#define AppVersion "8.0.0"
#define SourceDir "..\artifacts\releases\ImageConverter-win-x64-portable"
[Setup]
AppId={{D09603FC-D557-4D41-AF4D-A27C1FE971A7}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\ImageConverter
DefaultGroupName=Image Converter
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=ImageConverter-{#AppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\ImageConverter.App.exe
CloseApplications=yes
RestartApplications=no
DisableProgramGroupPage=yes
SetupLogging=yes
[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "Data\*"
[Icons]
Name: "{group}\Image Converter"; Filename: "{app}\ImageConverter.App.exe"
Name: "{autodesktop}\Image Converter"; Filename: "{app}\ImageConverter.App.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\ImageConverter.App.exe"; Description: "Launch Image Converter"; Flags: nowait postinstall skipifsilent
[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
    if MsgBox('Remove Image Converter settings, presets, history, and logs?', mbConfirmation, MB_YESNO) = IDYES then
      DelTree(ExpandConstant('{userappdata}\ImageConverter'), True, True, True);
end;
