# Oberfläche (HeroUI v3) & Bedienung

Das Frontend liegt in `frontend/` und nutzt **HeroUI v3.2.9** (`@heroui/react` + `@heroui/styles`), **Tailwind CSS v4**, **React 19** und **lucide-react** im dunklen Theme (`class="dark"`, `data-theme="dark"`, `color-scheme: dark`).

## Aufbau

| Bereich | Datei | Inhalt |
| --- | --- | --- |
| Navbar | `components/NavBar.tsx` | Ersetzt die Windows-Titelleiste: Seiten **Optimieren**, **Verlauf**, **Einstellungen**, dazu **Neu** und die Fensterknöpfe. Freie Flächen verschieben das Fenster (`app-region: drag`). In schmalen Fenstern bleiben nur die Symbole. |
| Optimieren | `App.tsx`, `components/ResultCard.tsx` | Startseite mit Beispielen, Chat, Ergebniskarten und Eingabefeld. Bleibt beim Seitenwechsel aktiv, laufende Anfragen gehen weiter. |
| Eingabefeld | `App.tsx` | Modus und CLI-Anbieter (Punkt zeigt, ob die CLI gefunden wurde), Entwurf, **Optimieren** / **Stoppen** |
| Verlauf | `components/HistoryView.tsx` | Einträge öffnen, Prompt direkt kopieren, einzeln löschen, zweistufiges **Alle löschen** |
| Einstellungen | `components/SettingsView.tsx` | CLI-Pfade, Modelle, Timeout (`15–600 s`) |

Alle Bedienelemente und Farben kommen aus dem dunklen Standard-Theme von HeroUI v3 (`Tabs`, `Card`, `Chip`, `Button`, `TextField`, `Alert`, `EmptyState`, `Kbd`). Eigene Styles gibt es nur für die Fensterknöpfe. Die Fensterfarbe in `MainWindow.xaml` muss zu `--background` passen, weil dort ein schmaler Rand zum Ändern der Fenstergröße frei bleibt.

## Workflow

1. **Anbieter wählen:** `Codex` oder `Antigravity` oben rechts im Eingabefeld. Der Zustand wird gespeichert.
2. **Modus wählen:** `Allgemein`, `Coding` oder `Bild`.
3. **Entwurf senden:** Prompt eingeben und `Enter` drücken (oder **Optimieren** klicken).
4. **Ergebnis nutzen:**
   - **Optimierten Prompt kopieren** überträgt nur den optimierten Text samt Zeilenumbrüchen. Der Button ist im Ergebnis und im Verlauf verfügbar. Erst bei Erfolg erscheint kurz **Kopiert**. Bei einem Fehler erscheint der Grund direkt unter dem Button. Die Windows-App verwendet die WPF-Zwischenablage, Linux nutzt GTK und macOS das Systemprogramm `pbcopy`.
   - **Verfeinerung:** Nach jedem Ergebnis erscheint im Eingabefeld der Chip `Verfeinerung aktiv`. Die nächste Eingabe verfeinert den zuletzt optimierten Prompt weiter. Mit `×` oder **Neu** wird ein frischer Entwurf gestartet.
   - **In Eingabe übernehmen:** Lädt den optimierten Prompt als normalen Text ins Eingabefeld.
   - **Nochmal:** Führt denselben Originalentwurf mit dem aktuell gewählten Anbieter/Modus erneut aus (z. B. zum Vergleich Codex vs. Antigravity). Verfeinerungen laufen wieder auf Basis des damaligen Prompts; bei älteren Verlaufseinträgen ohne gespeicherte Basis ist der Button deaktiviert.

## Tastaturkürzel

| Taste | Wirkung |
| --- | --- |
| `Enter` | Optimierung starten |
| `Shift+Enter` | Zeilenumbruch im Eingabefeld |
| `Esc` | Laufende Optimierung abbrechen |
| `Strg+Shift+C` | Zuletzt optimierten Prompt kopieren |

## WebView2-Bridge (`frontend/src/bridge.ts` ↔ `MainWindow.xaml.cs`)

Nachrichtenformat:

- Anfrage: `{ "id": "req_...", "type": "...", "payload": { ... } }`
- Antwort: `{ "id": "req_...", "ok": true | false, "data": { ... }, "error": "..." }`

Unterstützte Befehle: `init`, `optimize`, `cancel`, `saveSettings`, `resetPaths`, `browseBinary`, `deleteHistory`, `clearHistory`, `copyText`, `window` (`minimize`, `toggleMaximize`, `close`).

Ohne Anfrage sendet der Host `{ "event": "windowState", "maximized": true | false }`, wenn sich der Fensterzustand ändert.

Die Windows-Fenstersteuerung gehört nur zur WPF-Fassung. Auf Linux und macOS übernimmt das System die Titelleiste. Dort lädt Photino die gebündelte Oberfläche direkt im Fenster und prüft bei jedem Aufruf die Kennung des geladenen Dokuments.
