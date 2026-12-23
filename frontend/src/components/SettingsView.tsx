import { useState } from "react";
import { Alert, Button, Card, Chip, Description, Input, Label, TextField } from "@heroui/react";
import { FolderOpen, Languages } from "lucide-react";
import { languageNames } from "../languages";
import { messageKey, useLanguage, type TextKey } from "../i18n";
import { bridge } from "../bridge";
import { Updates, type UpdateProps } from "./Updates";
import type { AppSettings, CliProvider, CliStatus, CliStatusMap } from "../types";

interface SettingsViewProps extends UpdateProps {
  settings: AppSettings;
  cliStatus: CliStatusMap;
  onSave: (settings: AppSettings) => Promise<void>;
  onResetPaths: () => Promise<void>;
}

interface CliSectionProps {
  provider: CliProvider;
  status: CliStatus;
  path: string;
  onPathChange: (value: string) => void;
  model: string;
  onModelChange: (value: string) => void;
  onBrowse: () => void;
}

function CliSection({ provider, status, path, onPathChange, model, onModelChange, onBrowse }: CliSectionProps) {
  const { t } = useLanguage();
  return (
    <Card className="gap-4">
      <Card.Header>
        <div className="flex items-center justify-between gap-2">
          <Card.Title><bdi dir="ltr" translate="no">{provider} CLI</bdi></Card.Title>
          <Chip size="sm" variant="soft" color={status.found ? "success" : "warning"}>
            <Chip.Label>{status.found ? t.found : t.notFound}</Chip.Label>
          </Chip>
        </div>
        {status.resolvedPath ? (
          <p className="mt-1 text-xs leading-snug break-all text-muted" dir="ltr" translate="no">
            {status.resolvedPath}
          </p>
        ) : null}
      </Card.Header>

      <TextField name={`${provider}Path`} value={path} onChange={onPathChange} fullWidth>
        <Label>{t.customPath}</Label>
        <div className="flex items-center gap-2">
          <Input
            variant="secondary"
            dir={path ? "ltr" : undefined}
            placeholder={t.detect}
            autoComplete="off"
            spellCheck={false}
            className="min-w-0 flex-1 text-sm"
          />
          <Button size="sm" variant="tertiary" isIconOnly aria-label={t.chooseCli.replace("{provider}", provider)} onPress={onBrowse}>
            <FolderOpen size={15} aria-hidden="true" />
          </Button>
        </div>
      </TextField>

      <TextField name={`${provider}Model`} value={model} onChange={onModelChange} fullWidth>
        <Label>{t.model}</Label>
        <Input variant="secondary" className="text-sm" dir={model ? "ltr" : undefined} placeholder={t.defaultModel} autoComplete="off" spellCheck={false} />
      </TextField>
    </Card>
  );
}

/** Mounted whenever the page opens, so the form always starts from the saved settings. */
export function SettingsView({ settings, cliStatus, onSave, onResetPaths, ...updates }: SettingsViewProps) {
  const { t } = useLanguage();
  const [language, setLanguage] = useState(settings.language || "");
  const [codexPath, setCodexPath] = useState(settings.codexPath);
  const [codexModel, setCodexModel] = useState(settings.codexModel);
  const [agyPath, setAgyPath] = useState(settings.antigravityPath);
  const [agyModel, setAgyModel] = useState(settings.antigravityModel);
  const [timeoutValue, setTimeoutValue] = useState(String(settings.timeoutSeconds));
  const [feedback, setFeedback] = useState<{ kind: "success" | "danger"; text: TextKey } | null>(null);
  const [saving, setSaving] = useState(false);
  const locked = saving || updates.installing;
  const settingsChanged = language !== settings.language || codexPath !== settings.codexPath
    || codexModel !== settings.codexModel || agyPath !== settings.antigravityPath
    || agyModel !== settings.antigravityModel || timeoutValue !== String(settings.timeoutSeconds);

  async function handleBrowse(provider: CliProvider) {
    try {
      const { path } = await bridge.browseBinary(provider);
      if (!path) return;
      if (provider === "Codex") {
        setCodexPath(path);
      } else {
        setAgyPath(path);
      }
    } catch (err) {
      setFeedback({
        kind: "danger",
        text: messageKey(err, "browseError")
      });
    }
  }

  async function run(action: () => Promise<void>, successText: TextKey, errorText: TextKey) {
    setSaving(true);
    setFeedback(null);
    try {
      await action();
      setFeedback({ kind: "success", text: successText });
      return true;
    } catch (err) {
      setFeedback({ kind: "danger", text: messageKey(err, errorText) });
      return false;
    } finally {
      setSaving(false);
    }
  }

  async function handleSave() {
    const parsedTimeout = Number(timeoutValue.trim());
    if (!Number.isInteger(parsedTimeout) || parsedTimeout < 15 || parsedTimeout > 600) {
      setFeedback({ kind: "danger", text: "errTimeoutSetting" });
      return false;
    }

    return run(
      () =>
        onSave({
          ...settings,
          language,
          codexPath: codexPath.trim(),
          codexModel: codexModel.trim(),
          antigravityPath: agyPath.trim(),
          antigravityModel: agyModel.trim(),
          timeoutSeconds: parsedTimeout
        }),
      "saved",
      "saveError"
    );
  }

  function handleReset() {
    void run(
      async () => {
        await onResetPaths();
        setCodexPath("");
        setAgyPath("");
      },
      "resetDone",
      "resetError"
    );
  }

  return (
    <>
      <main className="app-scroll min-h-0 flex-1 overflow-y-auto px-4 pt-4 pb-6">
        <div className="page flex flex-col gap-4">
          <h1 className="m-0 text-xl font-semibold tracking-tight">{t.settings}</h1>

          <label className="flex flex-wrap items-center justify-between gap-2 font-medium text-sm">
            <span className="flex items-center gap-2">
              <Languages size={17} aria-hidden="true" />
              {t.language}
            </span>
            <select
              className="min-h-10 max-w-full rounded-xl bg-surface px-3 text-foreground focus-visible:outline-2 focus-visible:outline-focus"
              name="language"
              disabled={locked}
              value={language}
              onChange={event => {
                setLanguage(event.target.value);
                setFeedback(null);
              }}
            >
              <option value="">{t.automatic}</option>
              {Object.entries(languageNames).map(([code, name]) => (
                <option key={code} value={code} lang={code} dir="auto">{name}</option>
              ))}
            </select>
          </label>

          {updates.version && (
            <Updates {...updates} saving={saving} settingsChanged={settingsChanged} save={handleSave} />
          )}

          <fieldset disabled={locked} className="m-0 flex min-w-0 flex-col gap-4 border-0 p-0">
            <CliSection
              provider="Codex"
              status={cliStatus.codex}
              path={codexPath}
              onPathChange={setCodexPath}
              model={codexModel}
              onModelChange={setCodexModel}
              onBrowse={() => void handleBrowse("Codex")}
            />
            <CliSection
              provider="Antigravity"
              status={cliStatus.antigravity}
              path={agyPath}
              onPathChange={setAgyPath}
              model={agyModel}
              onModelChange={setAgyModel}
              onBrowse={() => void handleBrowse("Antigravity")}
            />

            <Card>
              <TextField name="timeoutSeconds" value={timeoutValue} onChange={setTimeoutValue}>
                <Label>{t.timeout}</Label>
                <Input variant="secondary" type="number" inputMode="numeric" min={15} max={600} className="w-28 text-sm tabular-nums" />
                <Description>{t.waitTime}</Description>
              </TextField>
            </Card>
          </fieldset>
        </div>
      </main>

      <footer className="scroll-gutter shrink-0 overflow-y-hidden px-4 pt-2 pb-4">
        <div className="page flex flex-col gap-2">
          {feedback ? (
            <Alert status={feedback.kind}>
              <Alert.Indicator />
              <Alert.Content>
                <Alert.Description>{t[feedback.text]}</Alert.Description>
              </Alert.Content>
            </Alert>
          ) : null}
          <div className="flex flex-wrap items-center justify-between gap-2">
            <Button size="sm" variant="ghost" isDisabled={locked} onPress={handleReset}>
              {t.reset}
            </Button>
            <Button size="sm" variant="primary" isDisabled={locked} onPress={() => void handleSave()}>
              {saving ? t.saving : t.save}
            </Button>
          </div>
        </div>
      </footer>
    </>
  );
}
