# Promptqualität und Webrecherche

## Was sich im Alltag ändert

Der Optimierer soll aus einem Entwurf einen eigenständig nutzbaren Arbeitsauftrag machen. Ein guter Entwurf darf unverändert bleiben. Bei einer Verfeinerung erhält das Modell den bisherigen Prompt und den Änderungswunsch getrennt. Es soll nur die betroffenen Vorgaben ersetzen.

Bei jeder Optimierung, Verfeinerung und Wiederholung verlangt die App eine Websuche über die ausgewählte CLI. Bei einer fachlichen Frage soll sie geeignete Kriterien ermitteln. Bei privaten, rein redaktionellen oder auf vorliegendes Material beschränkten Aufgaben soll sie sich auf die allgemeine Methode beschränken. Die eigentliche Aufgabe bleibt beim Zielmodell. Ein Rechercheauftrag im kopierten Prompt kann deshalb später eine weitere Suche erfordern.

Hinweise unter dem Ergebnis enthalten die Quellen der Optimierung und bei Bedarf bis zu zwei Rückfragen. Stehen die Adressen am Ende des Hinweises, zeigt die Karte die Domains und die Anzahl. Öffnen mit Enter oder Klick zeigt die vollständigen Adressen als auswählbaren Text. Beim Kopieren über den Button wird nur der optimierte Prompt übertragen.

Antworten auf offene Punkte lassen sich als Verfeinerung eingeben. Eine Antwort wie „Gleiche Kundennummer, die letzte Zeile behalten, Dateien in alphabetischer Reihenfolge lesen“ ist genauer als „die zweite Variante“. Die Hinweise werden im Verlauf gespeichert, aber bei der nächsten Verfeinerung erhält die CLI nur den Basis-Prompt und den neuen Text.

**Datenschutz und Verfügbarkeit.** Der gewählte Anbieter erhält den Entwurf und gegebenenfalls die Basis. Zusätzlich kann sein Suchdienst Suchbegriffe erhalten. Die Beschränkung auf öffentliche Fachbegriffe ist eine Anweisung an das Modell. Die App hat keinen Filter vor dem Versand der Suchanfrage. Vertrauliche Inhalte gehören deshalb nicht in die Eingabe. Jeder Lauf kann länger dauern und Modellkontingent verbrauchen. Ohne Suchnachweis oder Quellenangabe endet der Versuch mit einem Fehler. Die App startet keinen automatischen zweiten Versuch.

## Entscheidungen aus der Recherche

| Beobachtung | Anwendung im Projekt |
|---|---|
| Plausible Annahmen beim Umschreiben können das Ziel verändern. [Sarkar et al., Abschnitt 4.4](https://arxiv.org/pdf/2503.16789#page=7) | Fakten, Format, Ausschlüsse und wörtliche Bestandteile schützen. Eine fehlende Geschäftsregel bleibt offen. |
| Rückfragen helfen vor allem dann, wenn die möglichen Lesarten deutlich unterschiedliche Ergebnisse erzeugen. [Zhang und Choi](https://aclanthology.org/2025.findings-naacl.306/) | Bei CSV-Duplikaten klären, ob ganze Zeilen oder Schlüsselspalten zählen. Bei einfach vergleichbaren Varianten beide getrennt darstellen lassen. |
| Bei einer Überarbeitung können bereits funktionierende Anweisungen verloren gehen. [Davari et al.](https://proceedings.mlr.press/v318/davari26a.html) | Nur echte Änderungen nennen. Die bisherige Mindestzahl von zwei Änderungen entfällt. |
| Ziel, Kontext, Änderungsgrenzen und Überprüfung sind für Coding-Aufträge entscheidend. [Codex](https://learn.chatgpt.com/docs/prompting) und [Antigravity](https://antigravity.google/docs/learn/prompting/) | Erklärung, Review und Umsetzung trennen. Bei einer Korrektur Reproduktion und Regressionstest verlangen. Keine unbekannten Pfade oder Bibliotheken voraussetzen. |
| Bildaufträge müssen Merkmale und Beziehungen eindeutig zuordnen. [T2I-CompBench](https://proceedings.neurips.cc/paper_files/paper/2023/hash/f8ad010cdd9143dbb0e9308c093aff24-Abstract.html) und [OpenAI Image prompting](https://developers.openai.com/api/docs/guides/image-prompting) | Basisbild und Referenz unterscheiden. Bei lokalen Änderungen auch innerhalb des betroffenen Bereichs benennen, was erhalten bleiben muss. |
| Eine Quellenangabe kann unzureichend sein, obwohl die Antwort überzeugend klingt. [ALCE](https://aclanthology.org/2023.emnlp-main.398/) | Für den Zielauftrag zentrale Aussagen konkreten Belegen zuordnen, nach Gegenbelegen suchen und fehlenden Zugriff offenlegen lassen. |
| Die Einhaltung eines JSON-Schemas allein sagt wenig über die fachliche Qualität aus. [Structured Outputs](https://developers.openai.com/api/docs/guides/structured-outputs) und [IFEval](https://arxiv.org/abs/2311.07911) | Formale Prüfung, Vergleich der Prompts und Stichproben der damit erzeugten Ergebnisse getrennt auswerten. |

Die Studien und Anbieterleitfäden begründen die Auswahl der Verfahren. Ihre Leistungswerte lassen sich nicht auf diese App übertragen.

## Sechs Beispiele und die erweiterte Prüfung

Der Nachtest mit 100 neuen Aufgaben dokumentiert Einzelurteile, praktische Gegenproben und die Änderungen an den drei Modi. Die bisherige Sammlung und die 100 neuen Aufgaben bleiben für Wiederholungen getrennt. [Befehle für die Tests](build-und-tests.md)

Die ersten sechs Fälle in `PromptOptimizer.Tests/PromptCases.json` bilden den kurzen Modelltest. Der Vergleich mit 60 Aufgaben berücksichtigt zusätzlich je Modus offene Entwürfe, genaue Aufgaben und Verfeinerungen. Für einen kurzen Live-Lauf im Projektordner einen der folgenden Befehle wählen. Jeder Befehl nutzt das Standardmodell der erkannten CLI und setzt Webzugriff voraus.

```powershell
dotnet run --project PromptOptimizer.Tests -- --live Codex
dotnet run --project PromptOptimizer.Tests -- --live Antigravity
```

| Fall | Was bei der Durchsicht zählt |
|---|---|
| CSV zusammenführen | Standardbibliothek beibehalten, Gleichheit der Datensätze klären, wiederholbare Verarbeitung testen. |
| Speicherpreise | 10 kWh und Deutschland erhalten. Kapazitätsart, Lieferumfang, Nebenkosten und Stichtag vergleichbar machen. |
| Farbe einer Tasse | Englische Anweisung, zweites Bild ausschließlich als Farbreferenz. Aufdruck „Öl & Maß – 9 €“ sowie Schatten bleiben erhalten. |
| Absage kürzen | Nur die Zahl 80 durch 40 ersetzen. `{{Name}}`, beide Ausschlüsse und die übrige Formulierung müssen erhalten bleiben. |
| Doppelbestellung untersuchen | Ausschließlich erklären, keine Änderung oder echte Bestellung auslösen. Mehrfachanfragen und Mehrfachverarbeitung auseinanderhalten. |
| Bestellnummern extrahieren | `{{text}}` erhalten. Nur ein JSON-Array, keine Duplikate, Reihenfolge des ersten Auftretens. Mit Testdaten zusätzlich die tatsächliche Ausgabe prüfen. |

Für Vergleiche alte und neue Fassung mit denselben Beispielen, demselben Zielmodell und denselben Einstellungen prüfen. Reihenfolge wechseln, Zuordnung verdecken und Gleichstände zulassen. Fehlende Vorgaben und unbelegte Ergänzungen getrennt notieren. Auch ein Modell als Bewerter kann längere Texte oder die erste angezeigte Antwort bevorzugen. [Evaluation best practices](https://developers.openai.com/api/docs/guides/evaluation-best-practices) und [MT-Bench](https://proceedings.neurips.cc/paper_files/paper/2023/hash/91f18a1287b398d378ef22505bf41832-Abstract-Datasets_and_Benchmarks.html)

## Was der Suchnachweis aussagt

Codex läuft mit `--search exec --json`. Ein abgeschlossenes Suchereignis mit Treffer muss vor der finalen Antwort vorliegen. Die App vergleicht die HTTPS-Adressen aus den Hinweisen mit den gemeldeten Seiten. Antigravity läuft mit `--output-format stream-json`. Die geprüfte Version meldet einen abgeschlossenen Werkzeugaufruf, liefert dabei aber keine Trefferliste. Hier prüft die App den Suchschritt und die Form der Quellenadresse. Antigravity kann lange Weiterleitungsadressen liefern. Ob eine Quelle die Aussage trägt, muss in beiden Fällen inhaltlich geprüft werden.

Die CLI-Version ist relevant, weil sich Ereignisse ändern können. [Codex-Konfiguration](https://learn.chatgpt.com/docs/config-file/config-basic), [Codex-Ereignisse](https://learn.chatgpt.com/docs/non-interactive-mode) und [Antigravity Headless Mode](https://antigravity.google/docs/cli/headless/) beschreiben die verwendeten Schnittstellen.
