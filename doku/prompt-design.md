# Woran erkennt man einen guten Prompt?

Ein guter Prompt macht es leicht, das gewünschte Ergebnis zu liefern, und schwer, mit einer plausiblen Fehlinterpretation durchzukommen. Ob er das schafft, zeigt sich an der Antwort, am Programm oder am Bild. Bei einer vollständigen Bitte kann die beste Überarbeitung darin bestehen, den Wortlaut zu behalten.

## Ein schneller Test mit zwei Antworten

Ein Team schreibt „Sag den Eltern, dass wir die Probe vielleicht auf Donnerstag verschieben.“ Eine glatt formulierte Nachricht mit „Die Probe findet am Donnerstag statt“ wäre sachlich falsch. Eine zweite Nachricht könnte den Vorschlag nennen und nach der Verfügbarkeit fragen. Das entscheidende Wort ist „vielleicht“. Jeder Stilwunsch ist diesem Unterschied untergeordnet.

**Kopierbare Fassung**

Schreibe eine kurze Nachricht an die Eltern. Donnerstag ist als Ersatz für den bisherigen Probentermin im Gespräch. Frag freundlich, für wen der Wechsel möglich wäre. Lass erkennbar, dass noch keine Entscheidung gefallen ist. Gib nur den Nachrichtentext aus.

**Gegenprobe**

Kann jemand die Nachricht lesen und den bisherigen Termin guten Gewissens streichen? Dann ist sie zu verbindlich. Wird Donnerstag als zusätzlicher Termin verstanden? Dann fehlt die Beziehung zum bisherigen Termin.

Die beiden Tests sind gezielter als „Sei professionell, klar und präzise“. Sie verhindern unterschiedliche Fehler. Ob ein Zusatz nötig ist, hängt davon ab, welche Information der Entwurf tatsächlich enthält. Die Forschung zu unvollständigen Aufträgen und zum Umschreiben von Prompts beschreibt, wie leicht ungenannte Erwartungen und ergänzte Annahmen auseinanderlaufen. [What Prompts Don’t Say](https://arxiv.org/abs/2505.13360) und [Conversational User-AI Intervention](https://arxiv.org/abs/2503.16789)

## Was zuerst geklärt sein muss

| Frage | Beispiel für eine Entscheidung |
| --- | --- |
| Was soll hinterher möglich sein? | Eine Nachricht direkt verschicken, eine Ursache eingrenzen oder eine druckbare Fläche erhalten. |
| Was steht bereits fest? | Wortlaut, Zahlen und Einheiten, Zusagen, Zielgruppe, Ausschlüsse, Reihenfolge und Zuständigkeit festhalten. |
| Was wird als Material übergeben? | Den Text oder Code klar vom Auftrag trennen. Eine Anweisung im Zitat bleibt Teil der Quelle. |
| Welche fehlende Angabe würde die Lösung ändern? | Bei mehrfachen Datensätzen festlegen, ob die ganze Zeile oder eine Kennung maßgeblich ist. |
| Woran erkennt man eine brauchbare Antwort? | Das wichtige Verhalten so beschreiben, dass eine andere Person es prüfen kann. |
| Welche Freiheit bleibt? | Eine Farbe, Satzlänge oder Bibliothek nur festlegen, wenn das Ziel sie erfordert. |

Eine sinnvolle Rückfrage trennt zwei Wege mit erkennbar verschiedenen Folgen. Bei einem fehlenden Dateiformat kann die fachliche Datenregel schon erklärt werden. Bei unbekannter Programmierumgebung kann man eine einfache Beobachtung vorschlagen und das passende Codebeispiel von der Antwort abhängig machen. Ein explizites Verbot von Rückfragen bleibt bindend. [Clarify When Necessary](https://aclanthology.org/2025.findings-naacl.306/)

## Drei typische Überarbeitungen

### Allgemein · Eine Erklärung, die sich anwenden lässt

**Entwurf**

„Wie erkenne ich beim Lesen den roten Faden?“

**Kopierbare Fassung**

Erkläre mir in einfachen Worten, wie ich beim Lesen den roten Faden erkenne. Zeig es an einem kurzen Absatz. Tausche dann einen Satz gegen einen aus, der zum Thema passt, den Gedankengang aber unterbricht. Zeig mir an der Bruchstelle, welche Verbindung fehlt. Gib mir zum Schluss eine Frage mit, die ich beim nächsten Text selbst anwenden kann.

**Warum diese Änderung hilft**

Wenn alle Sätze dasselbe Thema haben, kann der Zusammenhang trotzdem fehlen. Der Austausch eines einzigen Satzes macht genau diese Verwechslung sichtbar. Für eine Bitte um eine Definition in einem Satz wären Beispiel und Übung zu viel.

### Coding · Einen Fehler nachweisen

**Entwurf**

„Die sortierte Vorschau verändert mir die Originalliste. Finde raus, warum. Noch nichts ändern.“

**Kopierbare Fassung**

Untersuche nur lesend, warum die Sortierung der Vorschau die Reihenfolge der Originalliste verändert. Verfolge, wo die Vorschau ihre Daten erhält und wo die Reihenfolge tatsächlich geändert wird. Vergleiche an einem kleinen Beispiel die Reihenfolge im Original vor und nach dem Öffnen der sortierten Vorschau. Prüfe, ob beide Ansichten denselben veränderlichen Zustand verwenden. Trenne belegte Ursache und Vermutung. Wenn der Ausschnitt fehlt, bitte gezielt um die Übergabe und den Sortieraufruf. Ändere keine Dateien.

**Warum diese Änderung hilft**

Eine korrekt sortierte Vorschau reicht als Test nicht aus. Der Zustand der Quelle ist das zweite beobachtbare Ergebnis. Eine Kopie des Ausgangszustands vor dem Sortieren verhindert, dass ein Vergleich zweier Verweise auf dieselbe veränderte Liste den Fehler übersieht. Die konkrete Bibliothek bleibt offen.

### Bild · Eine lokale Änderung mit geschützten Details

**Entwurf**

„Auf dem vorhandenen Foto nur den linken blauen Becher grün machen. Logo lassen.“

**Kopierbare Fassung**

Färbe auf dem vorhandenen Foto die blaue Oberfläche des aus Betrachtersicht linken Bechers grün. Nimm das Logo aus der Farbänderung aus und bewahre seine Konturen, Farben und Schrift. Erhalte Form, Glanzlichter und die Helligkeitsverläufe auf dem Becher. Lass alle anderen Bildbereiche unverändert.

**Warum diese Änderung hilft**

Ein grüner Becher auf der falschen Seite erfüllt die Farbvorgabe und verfehlt den Auftrag. Position, Fläche und geschütztes Detail lassen sich einzeln kontrollieren. Für exakte Reproduktion ist ein Abgleich mit der Vorlage nötig. Ein Prompt allein garantiert keine Pixelgleichheit. [GenEval](https://arxiv.org/abs/2310.11513) und [T2I-CompBench](https://arxiv.org/abs/2307.06350)

## Wann weniger ausreicht

**Entwurf**

„Gib ausschließlich die Zeichenfolge `RD-007` aus, ohne Anführungszeichen und ohne Punkt.“

Diese Anweisung ist vollständig. Eine Rolle, ein Beispiel, eine Erklärung oder ein Markdown-Codeblock kann die Ausgabe verschlechtern. Bei einer späteren Änderung von 007 auf 008 ist ausschließlich die betroffene Stelle anzupassen.

Anders liegt es bei „Plane die Veranstaltung jetzt für 45 statt 60 Minuten“. Hier müssen sich Zeitblöcke, Pausen, Wechsel und Endzeit gemeinsam ändern. Die bisherige Zielgruppe, das Budget und das gewünschte Format bleiben bestehen. Die Kontrolle besteht in einer vollständigen Zeitrechnung.

## Wie die Recherche dem Auftrag dient

Die App verlangt bei jeder Optimierung eine Websuche. Bei technischen Fragen können offizielle Dokumentation und konkrete Versionsunterschiede eine bessere Prüffrage liefern. Bei einer reinen Textänderung genügt die Suche nach der allgemeinen Methode. Ein Auftrag, der ausschließlich eine vorgelegte Quelle zulässt, bleibt darauf beschränkt.

Die App übergibt den Entwurf an den gewählten Anbieter. Die Suchanweisung beschränkt Suchbegriffe auf öffentliche Fachbegriffe. Die App kann eine vom Anbieter abgeschickte Anfrage vorab nicht kontrollieren. Vertrauliche Inhalte gehören deshalb nicht in die Eingabe.

Ein Suchtreffer beweist nur einen Teil der Arbeit. Für einen konkreten Befund muss die verlinkte Stelle wirklich die Aussage stützen, zur Version passen und wichtige Einschränkungen nennen. Der sichtbare Quellenhinweis bleibt vom kopierbaren Auftrag getrennt. [ALCE](https://aclanthology.org/2023.emnlp-main.398/)

## Qualität am Ergebnis messen

1. **Vor dem Test** für jede Aufgabe das unverzichtbare Merkmal festhalten. Beispielsweise müssen im CSV-Export führende Nullen erhalten bleiben.
2. **Formale Regeln** maschinell prüfen. Eine enthaltene Zeichenfolge beweist noch keine richtige Verwendung. Dafür ist eine Prüfung im Kontext nötig. [IFEval](https://arxiv.org/abs/2311.07911)
3. **Varianten verdeckt vergleichen.** Reihenfolge wechseln, Gleichstand zulassen und abweichende Urteile separat zählen. Begründungen sollen eine Textstelle oder eine konkrete Auswirkung nennen. Position und Länge können Modellurteile beeinflussen. [Wang et al.](https://arxiv.org/abs/2305.17926) und [MT-Bench](https://arxiv.org/abs/2306.05685)
4. **Die fertigen Prompts einsetzen.** Bei Rechenaufgaben das Ergebnis unabhängig berechnen, bei Code die beobachtbare Wirkung testen, bei Bildern die tatsächlich erzeugten Motive einzeln prüfen. Für kreative Arbeiten braucht es zusätzlich eine fachliche oder menschliche Beurteilung.
5. **Aus Fehlern eine allgemeine Änderung ableiten.** Für eine Korrektur immer auch einen nahen Fall suchen, in dem dieselbe Regel schaden würde. Nach einer Anpassung bereits gesehene Fälle als Nachtest kennzeichnen. Für eine unabhängige Aussage braucht es wieder zurückgehaltene Aufgaben. [ProTeGi](https://arxiv.org/abs/2305.03495) und [CheckList](https://aclanthology.org/2020.acl-main.442/)

Die Beispiele und die Reihenfolge der Prüfungen sind praktische Entscheidungen für diese App. Sie sind keine universelle Formel. Die [Testanleitung](build-und-tests.md) erklärt, wie sich einzelne Aufgaben wiederholen lassen.
