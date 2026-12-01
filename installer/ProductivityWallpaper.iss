; Script de Inno Setup para generar el instalador de Productivity Wallpaper.
;
; Qué hace:
;  - Empaqueta todo lo que haya en la carpeta "publish\" (el resultado de
;    `dotnet publish`, self-contained) dentro de un instalador .exe.
;  - Instala solo para el usuario actual: no pide permisos de administrador.
;  - Crea accesos directos en el Menú Inicio y, opcionalmente, en el
;    Escritorio, y puede activar el inicio con Windows.
;  - Deja un desinstalador real (Configuración > Aplicaciones) que cierra la
;    app y quita el inicio automático.
;  - No necesita que la persona que lo instala tenga .NET: el publish ya
;    es self-contained.
;
; Forma más simple de generarlo (desde la carpeta del proyecto):
;     .\Crear-Portable.ps1 -Instalador
;
; A mano:
;  1. Instalá Inno Setup 6:  winget install JRSoftware.InnoSetup
;  2. dotnet publish src/ProductivityWallpaper.App -c Release -r win-x64 --self-contained true -o publish
;  3. "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyAppVersion=1.2.0 installer\ProductivityWallpaper.iss
;  4. El instalador queda en installer\output\ProductivityWallpaper-1.2.0-Setup.exe

#define MyAppName "Productivity Wallpaper"
#ifndef MyAppVersion
  #define MyAppVersion "1.2.0"
#endif
#define MyAppPublisher "Fran Barreto"
#define MyAppURL "https://github.com/franbarreto/ProductivityWallpaper"
#define MyAppExeName "ProductivityWallpaper.exe"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"
#define RunValue "ProductivityWallpaper"

[Setup]
AppId={{B6F2B6C4-6C2E-4C9C-9B5D-9B6C2A6B9A11}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
; Instala para el usuario actual: no requiere ser administrador.
PrivilegesRequired=lowest
OutputDir=output
OutputBaseFilename=ProductivityWallpaper-{#MyAppVersion}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
; Si la app está abierta (por ejemplo en la bandeja), el instalador ofrece
; cerrarla antes de reemplazar los archivos.
CloseApplications=yes
RestartApplications=no
SetupIconFile=..\src\ProductivityWallpaper.App\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
spanish.StartWithWindows=Iniciar {#MyAppName} automáticamente con Windows
english.StartWithWindows=Start {#MyAppName} automatically with Windows
spanish.StartupGroup=Inicio:
english.StartupGroup=Startup:

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "{cm:StartWithWindows}"; GroupDescription: "{cm:StartupGroup}"

[Files]
; Todo el contenido del publish self-contained, carpetas incluidas
; (imágenes del catálogo, DLLs nativas, el .exe, etc.)
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
; Inicio con Windows: el MISMO valor del registro que usa el interruptor
; "Iniciar automáticamente con Windows" de la app, así ambos quedan siempre
; sincronizados (y no se abre dos veces).
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "{#RunValue}"; \
    ValueData: """{app}\{#MyAppExeName}"" --minimized"; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Cerrar la app (suele quedar en la bandeja) antes de borrar sus archivos.
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM {#MyAppExeName}"; Flags: runhidden; RunOnceId: "CloseApp"

[UninstallDelete]
; Las preferencias en %LOCALAPPDATA%\ProductivityWallpaper se conservan a
; propósito, para que una reinstalación recuerde la configuración.

[Code]
// Al desinstalar, quitar también el inicio automático si se activó desde la
// app (y no desde el instalador), para no dejar una entrada rota.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, '{#RunKey}', '{#RunValue}');
end;
