import { createContext, useContext } from "react";
import type { Language } from "./languages";
import ar from "./locales/ar.json";
import bn from "./locales/bn.json";
import de from "./locales/de.json";
import en from "./locales/en.json";
import es from "./locales/es.json";
import fr from "./locales/fr.json";
import hi from "./locales/hi.json";
import id from "./locales/id.json";
import pt from "./locales/pt.json";
import ur from "./locales/ur.json";
import zh from "./locales/zh.json";

export type TextKey = keyof typeof en;
const translations: Record<Language, typeof en> = { ar, bn, de, en, es, fr, hi, id, pt, ur, zh };

export function locale(language: Language) {
  const t = translations[language];
  return { language, t, modeNames: { Allgemein: t.general, Coding: t.coding, Bild: t.image } };
}

export const LanguageContext = createContext<Language>("en");
export function useLanguage() {
  return locale(useContext(LanguageContext));
}

export function messageKey(error: unknown, fallback: TextKey): TextKey {
  const key = error instanceof Error ? error.message : error;
  return typeof key === "string" && Object.hasOwn(en, key) ? key as TextKey : fallback;
}
