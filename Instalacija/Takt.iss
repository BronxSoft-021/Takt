; BronxSoft Takt - pravi Windows Setup (Inno Setup 7).
; Pravi se sa "Napravi instalaciju.bat": prvo dist-prenos (sa .NET-om u sebi), pa ova skripta.
; Setup nosi sve sto treba: na drugom racunaru ne treba ni .NET ni bilo sta drugo osim PawnIO drajvera.

; Ver is the program's full version (1.0.Y.Z.MMDD.YYYY, Izmene.cs); Windows holds only four parts, so the
; file version is VerBroj. The file is UTF-8 with a BOM, so the Serbian texts keep their letters.
#define Ver "1.0.58.130.1211.2026"
#define VerBroj "1.0.58.130"

[Setup]
AppId={{8E4C1D62-77A5-4B21-9E3C-5A1B7D0F2C64}
AppName=BronxSoft Takt
AppVersion={#Ver}
AppVerName=BronxSoft Takt {#Ver}
AppPublisher=BronxSoft
AppPublisherURL=https://github.com/BronxSoft-021/Takt
DefaultDirName={autopf}\BronxSoft Takt
DisableDirPage=yes
UsePreviousAppDir=no
SetupLogging=yes
DefaultGroupName=BronxSoft Takt
DisableProgramGroupPage=yes
UninstallDisplayName=BronxSoft Takt
UninstallDisplayIcon={app}\Takt.exe
OutputDir=..\setup
OutputBaseFilename=BronxSoft-Takt-Setup-{#Ver}
SetupIconFile=..\assets\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#VerBroj}
VersionInfoCompany=BronxSoft
VersionInfoDescription=BronxSoft Takt Setup
VersionInfoProductName=BronxSoft Takt

[Languages]
; English first (11. 12. 2026). Inno Setup has no Serbian messages file, so the wizard's own buttons stay in
; English, and everything Takt adds (tasks, shortcuts, messages) is in the chosen language.
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "sr"; MessagesFile: "compiler:Default.isl"

[LangOptions]
sr.LanguageName=Srpski
sr.LanguageID=$241A

[CustomMessages]
en.ZadatakUsluga=Background monitoring (service) - reads the sensors even when the window is closed
sr.ZadatakUsluga=Nadzor u pozadini (usluga) - čita senzore i kad je prozor zatvoren
en.GrupaRad=What to do:
sr.GrupaRad=Šta da se uradi:
en.ZadatakPrecica=Desktop shortcut
sr.ZadatakPrecica=Prečica na radnoj površini
en.GrupaPrecice=Shortcuts:
sr.GrupaPrecice=Prečice:
en.Ukloni=Uninstall BronxSoft Takt
sr.Ukloni=Ukloni BronxSoft Takt
en.OtvoriPawnIo=Open pawnio.eu - the PawnIO driver for the CPU temperature and fans
sr.OtvoriPawnIo=Otvori pawnio.eu - PawnIO drajver za temperaturu procesora i ventilatore
en.Pokreni=Start BronxSoft Takt
sr.Pokreni=Pokreni BronxSoft Takt
en.IstiFolder=Takt and its service are installed together in %1.
sr.IstiFolder=Takt i usluga se instaliraju zajedno u %1.
en.UslugaNije=Takt was copied, but the monitoring service could not be registered or started. Check the log before installing again.
sr.UslugaNije=Takt je kopiran, ali usluga nadzora nije mogla da se registruje ili pokrene. Proveri dnevnik pre ponovne instalacije.

[Tasks]
Name: "usluga"; Description: "{cm:ZadatakUsluga}"; GroupDescription: "{cm:GrupaRad}"; Flags: checkedonce
Name: "desktopicon"; Description: "{cm:ZadatakPrecica}"; GroupDescription: "{cm:GrupaPrecice}"; Flags: unchecked

[Files]
Source: "..\dist-prenos\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
; Up to 0.55 the uninstall shortcut was only in Serbian; an English install over it would leave two.
Type: files; Name: "{group}\Ukloni BronxSoft Takt.lnk"; Languages: en

[Icons]
Name: "{group}\BronxSoft Takt"; Filename: "{app}\Takt.exe"; WorkingDir: "{app}"
Name: "{group}\{cm:Ukloni}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\BronxSoft Takt"; Filename: "{app}\Takt.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
; PawnIO is a separate, free download and is not ours to hand out: the Setup only opens the page, and only if it
; is missing. Without it the program still runs, with fewer sensors, and says so.
Filename: "https://pawnio.eu"; Description: "{cm:OtvoriPawnIo}"; Flags: postinstall shellexec nowait skipifsilent unchecked; Check: not ImaPawnIo
Filename: "{app}\Takt.exe"; Description: "{cm:Pokreni}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Stops and removes the service, deletes the shortcuts that point into {app}; the history and the user's settings stay.
Filename: "{app}\TaktSluzba.exe"; Parameters: "--ukloni"; RunOnceId: "UkloniUslugu"; Flags: runhidden waituntilterminated

[UninstallDelete]
; --ukloni deletes the folder itself; the uninstaller then recreates it for its own log and would leave it empty.
Type: dirifempty; Name: "{app}"

[Code]
var
  KodUsluge: Integer;

function ImaPawnIo(): Boolean;
begin
  Result := RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\PawnIO')
         or RegKeyExists(HKLM32, 'SYSTEM\CurrentControlSet\Services\PawnIO');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if CompareText(RemoveBackslashUnlessRoot(WizardDirValue), ExpandConstant('{autopf}\BronxSoft Takt')) <> 0 then
    Result := FmtMessage(CustomMessage('IstiFolder'), [ExpandConstant('{autopf}\BronxSoft Takt')]);
end;

function GetCustomSetupExitCode(): Integer;
begin
  Result := KodUsluge;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Kod: Integer;
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('usluga') then
  begin
    if not Exec(ExpandConstant('{app}\TaktSluzba.exe'),
        ExpandConstant('--instaliraj --korisnik "{userappdata}\BronxSoft Takt"'),
        ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, Kod) then
    begin
      Log('Pokretanje registracije usluge nije uspelo. Windows kod: ' + IntToStr(Kod));
      KodUsluge := 20;
    end
    else if Kod <> 0 then
    begin
      Log('Registracija ili pokretanje usluge nije uspelo. Izlazni kod: ' + IntToStr(Kod));
      KodUsluge := 20;
    end;
    if (KodUsluge <> 0) and not WizardSilent then
      SuppressibleMsgBox(CustomMessage('UslugaNije'), mbError, MB_OK, IDOK);
  end;

  if CurStep <> ssInstall then Exit;

  { An older Takt and its service hold their files open: stop them before Setup replaces anything, or the copy
    fails on TaktSluzba.exe (a running service is not something Inno's CloseApplications can close). The service
    is registered again after the copy. }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM Takt.exe', '', SW_HIDE, ewWaitUntilTerminated, Kod);
  Exec(ExpandConstant('{sys}\sc.exe'), 'stop BronxSoftTakt', '', SW_HIDE, ewWaitUntilTerminated, Kod);
  Sleep(2000);
  Exec(ExpandConstant('{sys}\sc.exe'), 'delete BronxSoftTakt', '', SW_HIDE, ewWaitUntilTerminated, Kod);
  Sleep(500);
end;
