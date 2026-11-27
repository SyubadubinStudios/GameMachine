; Game Machine — Windows Inno Setup Installer Script
; Created by Ariana Mischa Fadhila — Syubadubin Studios

[Setup]
AppId={{8C9E5A14-4F2B-4E91-9A3C-7D1F6E20B511}
AppName=Game Machine — Ultimate Arcade Reborn Collection
AppVersion=2.0.0
AppPublisher=Syubadubin Studios (Ariana Mischa Fadhila)
AppPublisherURL=https://github.com/SyubadubinStudios/GameMachine
DefaultDirName={autopf}\Syubadubin Studios\Game Machine
DefaultGroupName=Game Machine
OutputDir=..\release-artifacts
OutputBaseFilename=GameMachine-v2.0.0-win-x64-Setup
SetupIconFile=..\Assets\app_icon.ico
Compression=lzma2/ultra64
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\dist\self-contained\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Game Machine"; Filename: "{app}\GameMachine.exe"
Name: "{group}\Uninstall Game Machine"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Game Machine"; Filename: "{app}\GameMachine.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\GameMachine.exe"; Description: "Launch Game Machine"; Flags: nowait postinstall skipifsilent
