; BunBot Inno Setup Installer Script (Windows 10 / Windows 11 x64)
; 1. Publish BunBot.App first:
;      dotnet publish BunBot.App\BunBot.App.csproj -p:PublishProfile=Win64Release
; 2. Compile this script in Inno Setup 6 (or run ISCC.exe installer\BunBot.iss)

#define MyAppName "BunBot"
#define MyAppVersion "1.1.0-beta"
#define MyAppVerDisplay "1.1.0 (Beta)"
#define MyAppPublisher "Oussama Azzouz"
#define MyAppURL "https://github.com/OussamaSpring/BunBot"
#define MyAppExeName "BunBot.exe"
#define PublishDir "..\BunBot.App\bin\publish\win-x64"

[Setup]
AppId={{8F5E3B4A-2C6D-4E7A-9B10-6A8C4D5E7F01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVerDisplay}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=Output
OutputBaseFilename=BunBot-1.1.0-Beta-Setup
SetupIconFile=..\BunBot.App\Assets\Images\Icon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
