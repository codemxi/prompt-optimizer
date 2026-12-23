import type { PromptMode } from "./types";
import type { TextKey } from "./i18n";

export const MODE_EXAMPLES = {
  Allgemein: "generalExample",
  Coding: "codingExample",
  Bild: "imageExample"
} as const satisfies Record<PromptMode, TextKey>;

export const MODE_DESCRIPTIONS = {
  Allgemein: "generalDescription",
  Coding: "codingDescription",
  Bild: "imageDescription"
} as const satisfies Record<PromptMode, TextKey>;
