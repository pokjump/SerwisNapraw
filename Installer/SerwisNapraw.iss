#define MyAppName "SerwisNapraw"
#define MyAppVersion "2.5"
#define MyAppPublisher "pokjump"
#define MyAppURL "https://github.com/pokjump/SerwisNapraw"
#define MyAppExeName "SerwisNapraw.exe"

[Setup]
AppId={{8F2C9B1E-6A3D-4E5F-9C7B-2D4A1F8E3B6C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir=..\SerwisNapraw\release-artifacts
OutputBaseFilename=SerwisNapraw-Setup-v2.5
SetupIconFile=..\SerwisNapraw\Assets\icon.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "serwerwww"; Description: "Uruchamiaj serwer WWW podglądu zleceń w sieci lokalnej"; GroupDescription: "Opcje dodatkowe:"
Name: "desktopicon"; Description: "Utwórz skrót na pulpicie"; GroupDescription: "Dodatkowe skróty:"

[Files]
Source: "..\SerwisNapraw\publish-standalone\SerwisNapraw.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Odinstaluj {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Uruchom {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
var
  DataDirPage: TInputDirWizardPage;

// Po zaakceptowaniu UAC Windows czasem nie przenosi okna instalatora na wierzch
// (blokada "focus stealing") - wymuszamy to jawnie, żeby okno nie chowało się za innymi.
function SetForegroundWindow(hWnd: LongInt): LongInt;
  external 'SetForegroundWindow@user32.dll stdcall';

procedure PrzywrocOknoNaWierzch;
begin
  WizardForm.BringToFront;
  SetForegroundWindow(WizardForm.Handle);
end;

procedure InitializeWizard;
begin
  PrzywrocOknoNaWierzch;

  DataDirPage := CreateInputDirPage(wpSelectTasks,
    'Lokalizacja danych', 'Gdzie aplikacja ma przechowywać bazę zleceń i konfigurację?',
    'Domyślnie dane są zapisywane w profilu bieżącego użytkownika. Możesz wskazać inny folder (np. na dysku sieciowym), albo kliknąć Dalej, aby zostawić ustawienie domyślne.',
    False, '');
  DataDirPage.Add('');
  DataDirPage.Values[0] := ExpandConstant('{userappdata}\SerwisNapraw');
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpWelcome then
    PrzywrocOknoNaWierzch;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  SciezkaDanych, CzySerwer, Tresc: String;
begin
  if CurStep = ssPostInstall then
  begin
    SciezkaDanych := DataDirPage.Values[0];

    if WizardIsTaskSelected('serwerwww') then
      CzySerwer := 'true'
    else
      CzySerwer := 'false';

    Tresc := '# Plik wygenerowany przez instalator SerwisNapraw' + #13#10;
    if SciezkaDanych <> ExpandConstant('{userappdata}\SerwisNapraw') then
      Tresc := Tresc + 'SciezkaDanych=' + SciezkaDanych + #13#10;
    Tresc := Tresc + 'SerwerWww=' + CzySerwer + #13#10;

    SaveStringToFile(ExpandConstant('{app}\ustawienia.ini'), Tresc, False);
  end;
end;
