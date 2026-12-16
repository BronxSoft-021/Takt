; Proba za PawnIo.iss bez diranja pravog drajvera: skida sa adrese i sa zbirom koji se daju pri pravljenju, pokrene
; skinuti fajl i ispise ishod kao izlazni kod. Nista ne instalira i ne trazi administratora. Nije deo izdanja.
;   ISCC /DPawnIoUrl=http://127.0.0.1:8099/lazni.exe /DPawnIoSha=<zbir> /O<folder> Instalacija\PawnIo-proba.iss
;   pawnio-proba.exe /VERYSILENT /SUPPRESSMSGBOXES /LOG=<fajl>
; Izlazni kod: 31 = uspelo, 32 = uspelo i trazi restart, 33 = nije uspelo.
#ifndef PawnIoUrl
  #error Proba trazi /DPawnIoUrl i /DPawnIoSha; pravi drajver se ovde ne skida.
#endif

[Setup]
AppName=Takt PawnIO proba
AppVersion=1
DefaultDirName={tmp}
CreateAppDir=no
Uninstallable=no
PrivilegesRequired=lowest
OutputBaseFilename=pawnio-proba
SetupLogging=yes

[CustomMessages]
PawnIoSkidam=Skidam...
PawnIoInstaliram=Instaliram...

#include "PawnIo.iss"

[Code]
var
  Ishod: Integer;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then Exit;
  if TrebaPawnIo() then Log('TrebaPawnIo: da') else Log('TrebaPawnIo: ne');
  if not PokreniPawnIo() then Ishod := 33
  else if PawnIoTraziRestart then Ishod := 32
  else Ishod := 31;
end;

function GetCustomSetupExitCode(): Integer;
begin
  Result := Ishod;
end;
