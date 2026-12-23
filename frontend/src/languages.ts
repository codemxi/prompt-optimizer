export const languageNames = {
  ar: "العربية", bn: "বাংলা", de: "Deutsch", en: "English", es: "Español",
  fr: "Français", hi: "हिन्दी", id: "Bahasa Indonesia", pt: "Português", ur: "اردو", zh: "简体中文"
};

export type Language = keyof typeof languageNames;

export function resolveLanguage(setting: string, preferences: readonly string[]): Language {
  for (const tag of [setting, ...preferences]) {
    const code = tag?.split(/[-_]/, 1)[0].toLowerCase();
    if (Object.hasOwn(languageNames, code)) return code as Language;
  }
  return "en";
}

export function direction(language: Language) {
  return language === "ar" || language === "ur" ? "rtl" : "ltr";
}
