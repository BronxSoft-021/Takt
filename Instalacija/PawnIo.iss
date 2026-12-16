; The PawnIO driver from its author (16. 12. 2026), included by Takt.iss and by PawnIo-proba.iss.
; The driver is GPL 2.0 and not ours to hand out, so Setup does not carry it: when the task is ticked it downloads the
; official installer, accepts it only if the SHA-256 is the one below, and runs it without questions.
; A new PawnIO version: change the address and the checksum together. Both stand in the release on GitHub (the asset's
; "digest") and in winget (manifests/n/namazso/PawnIO); they have to agree.
#ifndef PawnIoUrl
  #define PawnIoUrl "https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe"
  #define PawnIoSha "1f519a22e47187f70a1379a48ca604981c4fcf694f4e65b734aaa74a9fba3032"
#endif

[Code]
const
  PawnIoKljuc = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO';
  PawnIoServis = 'SYSTEM\CurrentControlSet\Services\PawnIO';

var
  PawnIoTraziRestart: Boolean;

function ImaPawnIo(): Boolean;
begin
  Result := RegKeyExists(HKLM64, PawnIoServis) or RegKeyExists(HKLM32, PawnIoServis);
end;

{ The task is offered when the driver is missing or older than 2.1.0, the oldest that the sensor library works with.
  An unreadable version counts as good: better not to touch a driver that other programs use too. }
function TrebaPawnIo(): Boolean;
var
  Tekst: String;
  Ova, Najmanja: Int64;
begin
  Result := not ImaPawnIo();
  if Result then Exit;
  if not RegQueryStringValue(HKLM64, PawnIoKljuc, 'DisplayVersion', Tekst) then
    if not RegQueryStringValue(HKLM32, PawnIoKljuc, 'DisplayVersion', Tekst) then Exit;
  if StrToVersion(Tekst, Ova) and StrToVersion('2.1.0.0', Najmanja) then
    Result := ComparePackedVersion(Ova, Najmanja) < 0;
end;

function PawnIoNapredak(const Adresa, Ime: String; const Stiglo, Ukupno: Int64): Boolean;
begin
  if Ukupno > 0 then
    WizardForm.StatusLabel.Caption := CustomMessage('PawnIoSkidam') + ' ' + IntToStr(Stiglo * 100 div Ukupno) + ' %';
  Result := True;
end;

{ True when the installer ran and reported success (0, or 3010 = finished, Windows wants a restart). Nothing here stops
  Takt's own installation: without the driver the program works with fewer sensors. }
function PokreniPawnIo(): Boolean;
var
  Kod: Integer;
begin
  Result := False;
  WizardForm.StatusLabel.Caption := CustomMessage('PawnIoSkidam');
  try
    DownloadTemporaryFile('{#PawnIoUrl}', 'PawnIO_setup.exe', '{#PawnIoSha}', @PawnIoNapredak);
  except
    Log('PawnIO nije skinut ili kontrolni zbir nije dobar: ' + GetExceptionMessage);
    Exit;
  end;

  WizardForm.StatusLabel.Caption := CustomMessage('PawnIoInstaliram');
  if not Exec(ExpandConstant('{tmp}\PawnIO_setup.exe'), '-install -silent', ExpandConstant('{tmp}'), SW_HIDE,
      ewWaitUntilTerminated, Kod) then
  begin
    Log('PawnIO instalacija se nije pokrenula. Windows kod: ' + IntToStr(Kod));
    Exit;
  end;
  Log('PawnIO instalacija je zavrsila. Izlazni kod: ' + IntToStr(Kod));
  PawnIoTraziRestart := Kod = 3010;
  Result := (Kod = 0) or (Kod = 3010);
end;
