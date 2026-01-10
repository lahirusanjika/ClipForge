[Setup]
AppName=ClipForge
AppVersion=1.0.0
DefaultDirName={pf}\ClipForge
OutputBaseFilename=ClipForge_Setup

[Files]
Source: "..\ClipForge\bin\Release\net8.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: recursesubdirs

[Icons]
Name: "{desktop}\ClipForge"; Filename: "{app}\ClipForge.exe"
