# CLI-Anbindung (Codex & Antigravity)

Die Anwendung startet die gewählte CLI mit Sandbox, JSON-Schema und Ereignisausgabe. Bei jeder Optimierung, Verfeinerung und Wiederholung verlangt sie eine Websuche. Das gilt auch für eine reine Kürzung. Die App startet dafür keinen eigenen Webserver.

Der ausgewählte Anbieter verarbeitet wie bisher den Entwurf und gegebenenfalls den letzten Prompt. Seine Suche kann Begriffe an externe Suchdienste übermitteln. Die Anweisung beschränkt Suchanfragen auf allgemeine, öffentliche Fachbegriffe. Die App kann die von der CLI formulierte Suchanfrage vor dem Versand nicht kontrollieren. Keine vertraulichen Daten, Zugangsdaten oder privaten Inhalte eingeben.

## 1. Automatische Erkennung

Unter Linux und macOS wird ein ausführbarer, absoluter Pfad benötigt. Die App sucht nach `codex` und `agy` in den absoluten Verzeichnissen aus `PATH`, anschließend in `~/.local/bin` und `/usr/local/bin`. Auf macOS wird auch `/opt/homebrew/bin` vor `/usr/local/bin` geprüft. Eine über die grafische Oberfläche gestartete App kann andere Suchpfade als das Terminal haben.

In `CliRunner.ResolveBinary` gilt folgende Reihenfolge:

1. **Manueller Pfad** aus den Einstellungen (`codexPath` / `antigravityPath`). Wenn gesetzt, wird ausschließlich dieser Pfad geprüft (kein stilles Zurückfallen auf eine andere Installation).
2. **Umgebungsvariable `PATH`** (`codex.exe`, `codex.cmd`, `codex` bzw. `agy.exe`, `agy.cmd`, `agy`).
3. **Bekannte Installationsorte unter Windows:**
   - Codex: `%LOCALAPPDATA%\Programs\OpenAI\Codex\bin\codex.exe`
   - Antigravity: `%LOCALAPPDATA%\Microsoft\WinGet\Packages\Google.AntigravityCLI_*\agy.exe`

Die Ergebnisse werden beim Start sowie nach dem Speichern/Zurücksetzen der Einstellungen im Header als Status angezeigt.

## 2. Gemeinsames JSON-Ausgabeschema

Beide CLIs erhalten über eine temporäre Datei folgendes Schema (`ResponseParser.OutputSchemaJson`):

```json
{
  "type": "object",
  "additionalProperties": false,
  "properties": {
    "optimized_prompt": { "type": "string" },
    "improvements": {
      "type": "array",
      "items": { "type": "string" }
    },
    "notes": { "type": "string" }
  },
  "required": ["optimized_prompt", "improvements", "notes"]
}
```

Der Parser akzeptiert ein vollständiges Objekt auch in einem Markdown-Codeblock oder mit Begleittext. Leere Prompts, fehlende Felder, zusätzliche oder doppelte Schlüssel und erkennbare abgebrochene JSON-Antworten lösen einen Fehler aus. Der bisherige Klartext-Fallback im Parser enthält keinen Quellenbeleg und reicht damit für eine erfolgreiche Optimierung nicht mehr aus.

Die drei Modi und die Verfeinerung nutzen denselben Vertrag. Die [Hinweise zur Promptqualität](promptqualitaet.md) beschreiben den Umgang mit fehlenden Angaben, Quellen und den manuellen Vergleich.

## 3. Codex CLI (`codex.exe`)

**Aufruf** (Argumentliste über `ProcessStartInfo.ArgumentList`):

```text
--search exec --json
  --skip-git-repo-check
  --ephemeral
  --sandbox read-only
  --color never
  --output-schema <schemaPath>
  -o <outputPath>
  [-m <model>]
  -
```

- Der Prompt wird als **UTF-8 ohne BOM über `stdin`** übergeben; danach wird `stdin` explizit geschlossen (sonst wartet `codex exec` auf weitere Eingaben).
- `--ephemeral` verhindert, dass Optimierungen den normalen Codex-Verlauf füllen.
- `--sandbox read-only` stellt sicher, dass Codex keine Dateien im Arbeitsverzeichnis verändert.
- `--output-schema` + `-o <outputPath>` umgehen die Status-Banner auf `stdout`/`stderr`.
- Auf `stdout` liest die App JSON-Ereignisse. Fehlt die Ergebnisdatei, nutzt sie nur eine abgeschlossene `agent_message` der Phase `final_answer`.
- Die App verlangt ein abgeschlossenes `web_search`-Ereignis mit Trefferliste. Die HTTPS-Quellen in `notes` müssen unter den Treffern stehen. Der Vergleich ignoriert Sprungmarken. Er prüft die URL, die inhaltliche Aussage bleibt zu beurteilen.

## 4. Antigravity CLI (`agy.exe`)

**Aufruf** (Argumentliste über `ProcessStartInfo.ArgumentList`):

```text
--output-format stream-json
--disable-slash-commands
--sandbox
--print-timeout <timeoutSeconds>s
--json-schema <schemaPath>
[--model <model>]
```

- Der Prompt wird wie bei Codex als **UTF-8 ohne BOM über `stdin`** übergeben. Er steht damit nicht auf der Kommandozeile (keine Windows-Längengrenze, nicht in der Prozessliste sichtbar).
- `--disable-slash-commands` verhindert ungewollte Expansionen von `/`‑Befehlen im Nutzereingabetext.
- Die App prüft `step_update` auf das Werkzeug `search_web` im Zustand `DONE`. Der getestete CLI-Stream enthält keine Liste der Treffer. Hier sind nur der Suchschritt und die Form der HTTPS-Quellenangabe prüfbar.
- Die eigentliche Antwort steht im Ereignis `result` auf `stdout`.
  - `status`: Muss `"SUCCESS"` sein, sonst wird eine Fehlermeldung zurückgegeben.
  - `structured_output` hat als Objekt Vorrang. Andernfalls liest die App `response` als JSON-String oder Objekt. Direkt gelieferte Ergebnisobjekte werden ebenfalls unterstützt.
  - `duration_seconds`: Wird in der Ergebniskarte angezeigt.
- Die Gesamtlänge ist in `PromptBuilder` für beide CLIs auf `100.000` Zeichen begrenzt.

Eine Antwort ohne belegte Suche oder passende Quellenangabe wird als Fehler behandelt. Sie wird nicht als erfolgreiche Optimierung gespeichert. Die bestehende Wiederholung startet einen neuen Lauf mit eigener Suche. Ältere CLI-Versionen ohne diese Ereignisse können daher scheitern.

## 5. Sicherheit, Timeout & Abbruch

- `WorkingDirectory` ist das System-Temp-Verzeichnis (`Path.GetTempPath()`), damit keine CLI den Anwendungsordner als Repository behandelt.
- `stdout` und `stderr` werden parallel asynchron geleert, um Pipe-Deadlocks zu vermeiden.
- Ein Abbruch im UI (Button **Abbrechen** / **Stoppen** oder `Esc`) sowie ein Timeout beenden den gesamten Prozessbaum (`Kill(entireProcessTree: true)`).
- Temporäre Schema- und Ausgabedateien werden im `finally`-Block gelöscht.
