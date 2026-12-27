[Setup]
AppName=KalyxCare
AppVersion=1.0.2
DefaultDirName={pf}\KalyxCare
DefaultGroupName=KalyxCare
OutputDir=..\dist\installer
OutputBaseFilename=KalyxCare-Setup
Compression=lzma
SolidCompression=yes
SetupIconFile=..\assets\kalyxcare.ico
PrivilegesRequired=admin

[Files]
Source: "..\dist\portable\KalyxCare.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\KalyxCare"; Filename: "{app}\KalyxCare.exe"; IconFilename: "{app}\KalyxCare.exe"
Name: "{userdesktop}\KalyxCare"; Filename: "{app}\KalyxCare.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Desktop icon"; GroupDescription: "Additional icons:"; Flags: unchecked

[Run]
Filename: "{app}\KalyxCare.exe"; Description: "Launch KalyxCare"; Flags: nowait postinstall skipifsilent