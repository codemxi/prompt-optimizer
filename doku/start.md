# Prompt Optimizer für Windows, Linux und macOS

[Wie gute Prompts entstehen](prompt-design.md) zeigt an Beispielen, welche Änderung bei Texten, Code und Bildern den Unterschied macht.

Mit Prompt Optimizer kannst du einen Entwurf für Text, Code oder Bilder verbessern, weiterbearbeiten und kopieren. Die App öffnet ein eigenes Fenster. Sie braucht eine angemeldete Codex CLI oder Antigravity CLI mit Websuche.

## Schnellstart

1. Lade das passende [Paket](https://github.com/codemxi/prompt-optimizer/releases/latest) herunter oder [baue die App aus dem Quellcode](build-und-tests.md).
2. Starte die App und wähle den Anbieter. Falls die automatische Erkennung scheitert, wähle in **Einstellungen** die installierte ausführbare Datei aus.
3. Wähle **Allgemein**, **Coding** oder **Bild**. Schreibe deinen Entwurf und drücke die Eingabetaste.
4. **Optimierten Prompt kopieren** übernimmt den fertigen Text mit allen Zeilenumbrüchen. Die Verbesserungsliste und die Quellen bleiben in der App.
5. Schreibe für Änderungen einfach weiter. Über **Verlauf** kannst du ein älteres Ergebnis auch direkt kopieren.

Windows nutzt WebView2. Unter Linux und macOS öffnet sich die App in einem eigenen Photino-Fenster. Die macOS-Version ist nicht notarisiert. Einzelheiten zur Installation und den Paketen findest du in der [Paketübersicht](../README.md#get-started).

## Daten

Der gewählte Anbieter bekommt den Entwurf und bei Änderungen den bisherigen Prompt. Jede Optimierung löst eine Webrecherche aus. Verwende keine vertraulichen Inhalte oder Zugangsdaten. Die App speichert die letzten 100 Ergebnisse lokal unverschlüsselt. [Datenschutz und Sicherheit](../SECURITY.md)

## Dokumentation

- [Oberfläche und Bedienung](ui-und-bedienung.md)
- [Anbindung der Anbieter](cli-anbindung.md)
- [Optimierungsregeln und Recherche](promptqualitaet.md)
- [Build und Tests](build-und-tests.md)
