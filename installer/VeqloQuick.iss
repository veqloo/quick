; Inno Setup script for Veqlo Quick 1.3.0
; Alternative packaging path. The primary installer is VeqloQuickSetup.exe
; (installer/VeqloQuickSetup.cs), which also registers the classic menu.
; This script installs the same payload and registers both menus.

#define MyAppName "Veqlo Quick"
#define MyAppVersion "1.3.0"
#define MyAppPublisher "Veqlo"
#define MyAppURL "https://veqlo.me"
#define MyAppExeName "VeqloQuick.exe"

[Setup]
AppId={{65863AF6-B22D-4C52-BB0F-610D11268E04}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={localappdata}\Programs\Veqlo Quick
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputBaseFilename=VeqloQuickSetup_Inno
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "..\package\VeqloQuick.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\package\VeqloQuickShell.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\package\AppxManifest.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\package\cwebp.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\package\dwebp.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\package\Assets\*"; DestDir: "{app}\Assets"; Flags: ignoreversion recursesubdirs createallsubdirs

[Registry]
; Classic Explorer cascading menu (Windows 10 / "Show more options")
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Veqlo Quick"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick"; ValueType: string; ValueName: "SubCommands"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\{#MyAppExeName}"",0"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\1_Convert"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Convert"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\1_Convert"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\1_Convert\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" convert %*"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\2_Compress"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Compress"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\2_Compress"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\2_Compress\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" compress %*"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\3_Resize"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Resize"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\3_Resize"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\3_Resize\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" resize %*"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\4_Inspect"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Inspect details"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\4_Inspect"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"
Root: HKCU; Subkey: "Software\Classes\SystemFileAssociations\image\shell\VeqloQuick\Shell\4_Inspect\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" inspect %*"

[Run]
; Register the modern Windows 11 menu (sparse package). If this fails
; (Developer Mode / sideloading off), the classic menu above still works.
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""try {{ Add-AppxPackage -Register '{app}\AppxManifest.xml' -ExternalLocation '{app}' -ErrorAction Stop }} catch {{ }}"""; Flags: runhidden waituntilterminated

[UninstallRun]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""$p = Get-AppxPackage -Name 'Veqlo.Quick' -ErrorAction SilentlyContinue; if ($p) {{ Remove-AppxPackage -Package $p.PackageFullName }}"""; Flags: runhidden waituntilterminated
