import type { PromptMode } from "./types";

export const MODE_EXAMPLES: Record<PromptMode, string> = {
  Allgemein:
    "Schreib mir eine nette E-Mail an einen Kunden, dass sich die Lieferung um eine Woche verzögert.",
  Coding:
    "Bau mir ein kleines Python-Skript das alle CSV-Dateien in einem Ordner zusammenfügt und Duplikate entfernt.",
  Bild:
    "Ein kleines gemütliches Café im Regen bei Nacht, warmes Licht drinnen, realistischer Foto-Stil."
};

export const MODE_DESCRIPTIONS: Record<PromptMode, string> = {
  Allgemein: "Ziel, Kontext, Tonfall und klare Struktur",
  Coding: "Stack, Ein-/Ausgabe, Randfälle und Tests",
  Bild: "Motiv, Perspektive, Licht, Stil und Format"
};
