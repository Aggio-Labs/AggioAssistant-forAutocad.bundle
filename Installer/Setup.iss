; Setup.iss - the setup of AggioAssistant for AutoCAD (Inno Setup 6)
; Copyright (C) 2026  Samuel Martineau
;
; This program is free software: you can redistribute it and/or modify
; it under the terms of the GNU General Public License as published by
; the Free Software Foundation, either version 3 of the License, or
; (at your option) any later version.
;
; This program is distributed in the hope that it will be useful,
; but WITHOUT ANY WARRANTY; without even the implied warranty of
; MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
; GNU General Public License for more details.
;
; You should have received a copy of the GNU General Public License
; along with this program.  If not, see <https://www.gnu.org/licenses/>.
;
; Build it with Installer/Build.ps1 (never ISCC on its own): the script builds the bundle
; and passes:
;   /DAppVersion=1.0.0          the AppVersion of PackageContents.xml
;   /DStageDir=...              the bundle to install (the root of the repository)
;   /DLicenseFile=...\LICENSE   the licence shown
;   /DOutDir=...\Releases       where the setup goes
;
; Install: for the current user only (no admin rights), into the plug-ins folder of
; AutoCAD, as AggioAssistant-forAutocad.bundle (the name of its repository), never over a git clone (updated with git pull);
; the folder of the versions before, AggioLabs.Assistant.AutoCAD.bundle, is removed. An update removes the Contents folder before
; copying the new one (a file removed from the plug-in is not loaded any more). It waits for
; AutoCAD to close: silent (/VERYSILENT), in the background; otherwise it asks.
;
; Uninstall: the bundle, the working folder of the Assistant
; (%LOCALAPPDATA%\AggioLabs\Assistant\AutoCAD: its last conversation and instructions), the
; conversations Claude Code kept for it (its own folder of projects, named after that working
; folder) and its settings in every AutoCAD (AggioLabsAssistantLisp). Claude Code itself, its
; sign-in and its other projects are the user's: they stay.

#ifndef AppVersion
  #error Build the setup with Installer/Build.ps1
#endif

[Setup]
; Its own AppId, never the ProductCode of DynALisp nor of its PackageContents.xml: Windows
; tells the versions of this setup apart by it, and an update of one never replaces the other.
AppId={{7015460A-5832-45E7-B6CE-96A7C140671A}
AppName=AggioAssistant for AutoCAD
AppVersion={#AppVersion}
AppVerName=AggioAssistant for AutoCAD {#AppVersion}
AppPublisher=Aggio Labs
AppPublisherURL=https://github.com/Aggio-Labs/AggioAssistant-forAutocad
AppSupportURL=https://github.com/Aggio-Labs/AggioAssistant-forAutocad/issues
AppUpdatesURL=https://github.com/Aggio-Labs/AggioAssistant-forAutocad/releases
AppCopyright=Copyright (C) 2026 Samuel Martineau, GNU General Public License v3
DefaultDirName={userappdata}\Autodesk\ApplicationPlugins\AggioAssistant-forAutocad.bundle
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
LicenseFile={#LicenseFile}
OutputDir={#OutDir}
OutputBaseFilename=AggioLabsAssistant-AutoCAD-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallFilesDir={app}\Uninstall
UninstallDisplayName=AggioAssistant for AutoCAD {#AppVersion}
; AutoCAD is waited for by the code below: the Restart Manager would close it (and the
; drawings open) in a silent update.
CloseApplications=no
RestartApplications=no
SetupMutex=AggioLabsAssistantAutoCADSetup
SetupLogging=yes
ShowLanguageDialog=auto

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[CustomMessages]
en.NeedsAcad=AggioAssistant for AutoCAD needs AutoCAD 2025 or later, and none was found on this computer.
fr.NeedsAcad=AggioAssistant pour AutoCAD demande AutoCAD 2025 ou plus récent, et aucun n'a été trouvé sur cet ordinateur.
en.CloseAcad=Close AutoCAD (every AutoCAD window) to install AggioAssistant, then click OK.
fr.CloseAcad=Fermez AutoCAD (toutes ses fenêtres) pour installer AggioAssistant, puis cliquez sur OK.
en.CloseAcadAgain=Close AutoCAD, then run the setup again.
fr.CloseAcadAgain=Fermez AutoCAD, puis relancez l'installation.
en.CloseAcadUninstall=Close AutoCAD (every AutoCAD window) to uninstall AggioAssistant, then click OK.
fr.CloseAcadUninstall=Fermez AutoCAD (toutes ses fenêtres) pour désinstaller AggioAssistant, puis cliquez sur OK.
en.GitClone=This AggioAssistant folder is a git clone:%n%1%n%nUpdate it with git pull instead.
fr.GitClone=Ce dossier d'AggioAssistant est un clone git :%n%1%n%nMettez-le à jour avec git pull.
en.Finished=AggioAssistant is installed. Start AutoCAD and click AggioAssistant on the AggioAssistant tab, or type AGLBASSISTANT. It needs Claude Code, signed in with your own Claude account: the palette helps you install it.
fr.Finished=AggioAssistant est installé. Démarrez AutoCAD et cliquez sur AggioAssistant dans l'onglet AggioAssistant, ou tapez AGLBASSISTANT. Il demande Claude Code, connecté avec votre propre compte Claude : la palette vous aide à l'installer.

[Messages]
en.FinishedLabel=AggioAssistant is installed.
fr.FinishedLabel=AggioAssistant est installé.

[InstallDelete]
; The shipped folder, removed before the new one is copied (files removed from the plug-in):
Type: filesandordirs; Name: "{app}\Contents"
; The folder of the versions before 1.1 (never a git clone: PrepareToInstall refuses one):
Type: filesandordirs; Name: "{userappdata}\Autodesk\ApplicationPlugins\AggioLabs.Assistant.AutoCAD.bundle"

[Files]
Source: "{#StageDir}\PackageContents.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#StageDir}\Contents\*"; DestDir: "{app}\Contents"; Flags: ignoreversion recursesubdirs createallsubdirs

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
const
  AcadKey = 'Software\Autodesk\AutoCAD';
  Workspace = '{localappdata}\AggioLabs\Assistant\AutoCAD';
  OldDir = '{userappdata}\Autodesk\ApplicationPlugins\AggioLabs.Assistant.AutoCAD.bundle';

// T when an AutoCAD (acad.exe: AutoCAD and its verticals) is running:
function AcadRunning(): Boolean;
var
  Locator, Service, Procs: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Procs := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''acad.exe''');
    Result := Procs.Count > 0;
  except
    Result := False;
  end;
end;

// T when an AutoCAD 2025 or later (R25.0 and later) is installed, for this user (a release
// key of HKCU, made when it first started) or for the computer (HKLM):
function HasAcad2025(): Boolean;
var
  Releases: TArrayOfString;
  I: Integer;
begin
  Result := False;
  if RegGetSubkeyNames(HKCU, AcadKey, Releases) then
    for I := 0 to GetArrayLength(Releases) - 1 do
      if CompareText(Releases[I], 'R25.0') >= 0 then
        Result := True;
  if not Result and IsWin64 and RegGetSubkeyNames(HKLM64, AcadKey, Releases) then
    for I := 0 to GetArrayLength(Releases) - 1 do
      if CompareText(Releases[I], 'R25.0') >= 0 then
        Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not HasAcad2025() then
  begin
    Result := CustomMessage('NeedsAcad');
    Exit;
  end;
  // Never over a git clone: it is updated with git pull, and the files of a setup copied over
  // it would leave the clone with changes git did not make.
  if DirExists(ExpandConstant('{app}\.git')) then
  begin
    Result := FmtMessage(CustomMessage('GitClone'), [ExpandConstant('{app}')]);
    Exit;
  end;
  // Nor over a clone made under the former name of the folder, removed by [InstallDelete]:
  if DirExists(ExpandConstant(OldDir + '\.git')) then
  begin
    Result := FmtMessage(CustomMessage('GitClone'), [ExpandConstant(OldDir)]);
    Exit;
  end;
  while AcadRunning() do
  begin
    if WizardSilent() then
      Sleep(3000)
    else if MsgBox(CustomMessage('CloseAcad'), mbInformation, MB_OKCANCEL) = IDCANCEL then
    begin
      Result := CustomMessage('CloseAcadAgain');
      Exit;
    end;
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
    WizardForm.FinishedLabel.Caption := CustomMessage('Finished');
end;

// ---------------------------------------------------------------------------
// Uninstall
// ---------------------------------------------------------------------------

function InitializeUninstall(): Boolean;
begin
  Result := True;
  while AcadRunning() do
    if MsgBox(CustomMessage('CloseAcadUninstall'), mbInformation, MB_OKCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
end;

// The settings of the Assistant (AggioLabsAssistant*) in every AutoCAD of this user:
procedure CleanSettings;
var
  Releases, Products, Names: TArrayOfString;
  I, J, K: Integer;
  Gen: String;
begin
  if not RegGetSubkeyNames(HKCU, AcadKey, Releases) then
    Exit;
  for I := 0 to GetArrayLength(Releases) - 1 do
    if RegGetSubkeyNames(HKCU, AcadKey + '\' + Releases[I], Products) then
      for J := 0 to GetArrayLength(Products) - 1 do
      begin
        Gen := AcadKey + '\' + Releases[I] + '\' + Products[J] + '\FixedProfile\General';
        if RegGetValueNames(HKCU, Gen, Names) then
          for K := 0 to GetArrayLength(Names) - 1 do
            if Pos('AGGIOLABSASSISTANT', Uppercase(Names[K])) = 1 then
              RegDeleteValue(HKCU, Gen, Names[K]);
      end;
end;

// The working folder and the conversations Claude Code kept for it, in its folder of projects
// named after that working folder (C--Users-<user>-AppData-Local-AggioLabs-Assistant-AutoCAD):
procedure CleanWorkspace;
var
  Projects: String;
  F: TFindRec;
begin
  DelTree(ExpandConstant(Workspace), True, True, True);
  RemoveDir(ExpandConstant('{localappdata}\AggioLabs\Assistant'));
  RemoveDir(ExpandConstant('{localappdata}\AggioLabs'));
  Projects := GetEnv('USERPROFILE') + '\.claude\projects';
  if FindFirst(Projects + '\*-AggioLabs-Assistant-AutoCAD', F) then
  begin
    try
      repeat
        if (F.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0 then
          DelTree(Projects + '\' + F.Name, True, True, True);
      until not FindNext(F);
    finally
      FindClose(F);
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  CleanSettings;
  CleanWorkspace;
end;
