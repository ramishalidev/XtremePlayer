#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\publish\win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

[Setup]
AppId={{8F6C2B41-9A3D-4E7B-B102-4E8C7D1A9F52}
AppName=Xtreme IPTV Player
AppVersion={#MyAppVersion}
AppVerName=Xtreme IPTV Player {#MyAppVersion}
AppPublisher=XtremePlayer
AppMutex=XtremePlayerSingleInstanceMutex
DefaultDirName={autopf}\XtremePlayer
DefaultGroupName=Xtreme IPTV Player
UsePreviousAppDir=yes
UsePreviousTasks=yes
DisableDirPage=auto
DisableProgramGroupPage=yes
CloseApplications=force
CloseApplicationsFilter=XtremePlayer.exe
RestartApplications=yes
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=XtremePlayer-Setup-v{#MyAppVersion}
SetupIconFile=..\XtremePlayer\Assets\app.ico
UninstallDisplayIcon={app}\XtremePlayer.exe
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
Type: files; Name: "{app}\*.dll"
Type: files; Name: "{app}\*.exe"
Type: files; Name: "{app}\*.json"
Type: filesandordirs; Name: "{app}\libvlc"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Xtreme IPTV Player"; Filename: "{app}\XtremePlayer.exe"; IconFilename: "{app}\XtremePlayer.exe"
Name: "{autodesktop}\Xtreme IPTV Player"; Filename: "{app}\XtremePlayer.exe"; IconFilename: "{app}\XtremePlayer.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\XtremePlayer.exe"; Description: "{cm:LaunchProgram,Xtreme IPTV Player}"; Flags: nowait postinstall skipifsilent
