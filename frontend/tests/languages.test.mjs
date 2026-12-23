import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { direction, languageNames, resolveLanguage } from "../src/languages.ts";

const languages = ["ar", "bn", "de", "en", "es", "fr", "hi", "id", "pt", "ur", "zh"];

test("saved language takes priority over system preferences", () => {
  assert.deepEqual(Object.keys(languageNames).sort(), languages);
  for (const language of languages) {
    assert.equal(resolveLanguage(language, ["de-DE", "en"]), language);
    assert.equal(direction(language), ["ar", "ur"].includes(language) ? "rtl" : "ltr");
  }
});

test("system matching respects priority, region and script, then falls back to English", () => {
  assert.equal(resolveLanguage("", ["ja", "pt-BR", "de"]), "pt");
  assert.equal(resolveLanguage("", ["zh-Hans-CN"]), "zh");
  assert.equal(resolveLanguage("unknown", ["UR_pk"]), "ur");
  assert.equal(resolveLanguage("", ["ko", "it"]), "en");
  assert.equal(resolveLanguage("constructor", []), "en");
});

function readTranslation(language) {
  return JSON.parse(readFileSync(new URL(`../src/locales/${language}.json`, import.meta.url), "utf8"));
}

const reference = readTranslation("en");
const variables = text => (text.match(/\{[^{}]+\}/g) ?? []).sort();
for (const language of languages) {
  test(`${language} has every message and preserves substitution tokens`, () => {
    const messages = readTranslation(language);
    assert.deepEqual(Object.keys(messages).sort(), Object.keys(reference).sort());
    for (const [key, value] of Object.entries(messages)) {
      assert.ok(typeof value === "string" && value.trim(), key);
      assert.deepEqual(variables(value), variables(reference[key]), key);
    }
  });
}
