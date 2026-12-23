; Compiled from the verified publish directory. No elevation or machine-wide registration.
[Setup]
AppId=io.github.codemxi.promptoptimizer
AppName=Prompt Optimizer
AppVersion={#ReleaseVersion}
AppPublisher=codemxi
AppPublisherURL=https://github.com/codemxi/prompt-optimizer
AppUpdatesURL=https://github.com/codemxi/prompt-optimizer/releases
DefaultDirName={localappdata}\Programs\Prompt Optimizer
DisableDirPage=no
DisableProgramGroupPage=yes
UsePreviousAppDir=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
UninstallDisplayIcon={app}\PromptOptimizer.exe
OutputBaseFilename=PromptOptimizer-win-x64.setup
Compression=lzma2
SolidCompression=yes
CloseApplications=no
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"

[CustomMessages]
en.EmptyLocation=Choose a new or empty folder. To update an existing copy, open Settings in Prompt Optimizer.
de.EmptyLocation=Wähle einen neuen oder leeren Ordner. Eine vorhandene Installation kannst du in den Einstellungen von Prompt Optimizer aktualisieren.
es.EmptyLocation=Elige una carpeta nueva o vacía. Para actualizar una instalación existente, abre la configuración de Prompt Optimizer.
fr.EmptyLocation=Choisissez un dossier nouveau ou vide. Pour mettre à jour une installation existante, ouvrez les paramètres de Prompt Optimizer.
pt.EmptyLocation=Escolha uma pasta nova ou vazia. Para atualizar uma instalação existente, abra as configurações do Prompt Optimizer.
ar.EmptyLocation=اختر مجلدًا جديدًا أو فارغًا. لتحديث نسخة موجودة، افتح الإعدادات في Prompt Optimizer.

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\Prompt Optimizer"; Filename: "{app}\PromptOptimizer.exe"; WorkingDir: "{app}"; Check: not FileOrDirExists(ExpandConstant('{userprograms}\Prompt Optimizer.lnk'))

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Dir: String;
  Entry: TFindRec;
begin
  Result := '';
  Dir := WizardDirValue;
  if not FileOrDirExists(Dir) then Exit;

  Result := CustomMessage('EmptyLocation');
  if not FindFirst(AddBackslash(Dir) + '*', Entry) then Exit;
  try
    repeat
      if (Entry.Name <> '.') and (Entry.Name <> '..') then Exit;
    until not FindNext(Entry);
    Result := '';
  finally
    FindClose(Entry);
  end;
end;
