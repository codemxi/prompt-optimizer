# Prompt Optimizer bauen und testen

Die Befehle beginnen im Projektordner. Zum Bauen brauchst du das .NET 11 SDK, Node.js 24 und npm. Das gemeinsame Frontend entsteht vor dem Desktop-Build. Bei einer frischen Kopie ist der Schritt erforderlich.

```sh
npm --prefix frontend ci --ignore-scripts
npm --prefix frontend run typecheck
npm --prefix frontend run build
dotnet run --project PromptOptimizer.Tests -c Release
```

Der vollständige lokale Prüflauf in einem sauberen Git-Checkout verwendet PowerShell ab 7.3. Er installiert die Abhängigkeiten aus der Sperrdatei neu, erstellt die Oberfläche, startet die lokalen Tests, baut die jeweilige App und prüft das Git-Diff.

```powershell
pwsh -NoProfile -File ./scripts/check.ps1
```

## Windows

Die WPF-Fassung benötigt die WebView2 Runtime. Der folgende Build enthält die .NET-Laufzeit. Ein Doppelklick auf `Start.cmd` startet anschließend die lokale App.

```powershell
dotnet publish PromptOptimizer.csproj -c Release -r win-x64 --self-contained true -o ./bin/PromptOptimizer
.\Start.cmd
```

## Linux und macOS

Beide Systeme verwenden ein Photino-Fenster mit dem WebKit des Betriebssystems. Unter Ubuntu 24.04 sind `libwebkit2gtk-4.1-0`, `libgtk-3-0t64` und `libnotify4` erforderlich. Für macOS ist Version 14 oder neuer vorgesehen. Wähle die Plattformkennung des Zielgeräts aus `linux-x64`, `linux-arm64`, `osx-x64` oder `osx-arm64`. Unten steht die Variante für Linux auf x64.

```sh
dotnet publish Portable/Portable.csproj -c Release -r linux-x64 --self-contained true -o publish
./publish/PromptOptimizer --smoke-test
./publish/PromptOptimizer
```

Der Fenstertest läuft mit isoliertem Profil und benötigt eine grafische Sitzung. Unter Linux kann ihn auch `xvfb-run -a ./publish/PromptOptimizer --smoke-test` ausführen. Erst Exitcode 0 und die Ausgabe `Desktop smoke test passed.` bestätigen den erfolgreichen Test. Für macOS erstellt `bash scripts/package-macos.sh osx-arm64` aus einem frischen, passenden Publish-Verzeichnis eine App und ein Disk-Image. Für Intel ersetze die Kennung durch `osx-x64`.

## 200 weitere Aufgaben

Die Sammlung `PromptOptimizer.Tests/BenchmarkCases.json` enthält 67 allgemeine, 67 technische und 66 bildbezogene Aufgaben, darunter je 14 Änderungen. Die alternativen Aufrufe starten einen, 66 oder 200 externe Modellläufe mit Websuche und verbrauchen Kontingent.

```sh
dotnet run --project PromptOptimizer.Tests -- --benchmark Codex A101
dotnet run --project PromptOptimizer.Tests -- --benchmark Codex Bild
dotnet run --project PromptOptimizer.Tests -- --benchmark Codex
```

### Optionaler Modellvergleich

Der normale Testlauf bleibt lokal. Mit `--live` sendet das Testprogramm anschließend sechs fest eingebaute synthetische Beispiele an die gewählte CLI und nutzt deren Websuche. Das verbraucht Modellkontingent und kann beim Anbieter protokolliert werden. Die App-Einstellungen und der persönliche Verlauf werden dabei nicht geladen. Der Test verwendet die automatisch erkannte CLI und deren Standardmodell.

```powershell
dotnet run --project PromptOptimizer.Tests -- --live Codex
dotnet run --project PromptOptimizer.Tests -- --live Antigravity
```

Für die erweiterte Prüfung mit `--suite` kann man eine Fallnummer, einen Modus oder alle 60 Aufgaben wählen. Die folgenden Befehle sind Alternativen. Sie starten einen, 20 beziehungsweise 60 Modellaufrufe.

```powershell
dotnet run --project PromptOptimizer.Tests -- --suite Codex A03
dotnet run --project PromptOptimizer.Tests -- --suite Antigravity Bild
dotnet run --project PromptOptimizer.Tests -- --suite Codex
```

Jede erfolgreiche Ergebniszeile enthält ein JSON-Objekt mit Fallnummer, Entwurf, optionaler Basis, Modellantwort, fehlenden wörtlichen Bestandteilen (`missing`) und fachlichem Prüfkriterium (`rubric`). Nur der Entwurf und gegebenenfalls die Basis gehen in den Prompt ein. Die Prüfkriterien stehen in `PromptOptimizer.Tests/PromptCases.json`. Die fachliche Bewertung erfolgt getrennt von den automatischen Tests. Ein leerer Eintrag in `missing` sagt allein noch nichts über die Güte der Formulierung aus.

Ungültige Argumente ergeben Exitcode 2, fehlende Pflichtbestandteile oder CLI-Fehler 1 und ein Abbruch des Live-Laufs per Strg+C 130. Die Meldung zu bestandenen lokalen Prüfungen erscheint vor dem Live-Teil und bezieht sich nur auf die lokalen Prüfungen.

### Weitere 100 Aufgaben

Für den Vergleich mit 100 neuen Aufgaben liegt eine eigene Sammlung in `PromptOptimizer.Tests/FreshCases.json`. `--fresh` greift nur darauf zu. Die bisherigen Befehle `--live` und `--suite` behalten ihren Umfang. Diese Beispiele sind Alternativen für einen, 33 beziehungsweise 100 externe Aufrufe mit Websuche.

```powershell
dotnet run --project PromptOptimizer.Tests -- --fresh Codex C49
dotnet run --project PromptOptimizer.Tests -- --fresh Codex Coding
dotnet run --project PromptOptimizer.Tests -- --fresh Codex
```

Für Antigravity den Anbieternamen austauschen. Die Sammlung umfasst 34 Aufgaben in Allgemein und je 33 in Coding und Bild. Pro Modus sind sieben Verfeinerungen enthalten. Beim erneuten Lauf gelten die aktuelle Programmfassung und das aktuelle Standardmodell der gewählten CLI. Die gespeicherten Blindurteile beziehen sich auf die dokumentierten Läufe. Der Testbefehl erzeugt neue Antworten und prüft vorgegebene Zeichenfolgen. Er vergibt keine automatischen Präferenzurteile.

## Bekannte Grenzen & offene Punkte

- **Eingabelänge:** Der vollständige Prompt inklusive interner Anweisungen ist auf `100.000` Zeichen begrenzt (`PromptBuilder.MaxPromptLength`). Bei sehr langen Eingaben verwendet die App eine kürzere Anleitung für den gewählten Modus. Reicht das nicht aus, weist sie die Eingabe zurück. Der Entwurf wird nicht abgeschnitten.
- **Keine Live-Streaming-Ausgabe:** Das Ergebnis erscheint vollständig nach Abschluss der CLI-Antwort (inkl. Ladeanzeige und Abbruch-Button), da beide CLIs JSON nach Schema zurückliefern.
- **Offline-/Regel-Fallback:** Es gibt keinen regelbasierten Offline-Optimierer; die App delegiert bewusst an die konfigurierten CLIs.
- Die Anwendung installiert keine Updates automatisch. Für die Optimierung ist eine angemeldete, lokal installierte CLI mit Websuche erforderlich.
