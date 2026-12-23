import { useState } from "react";
import { Alert, Button, Card, Chip, Description, Input, Label, TextField } from "@heroui/react";
import { FolderOpen } from "lucide-react";
import { bridge } from "../bridge";
import type { AppSettings, CliProvider, CliStatus, CliStatusMap } from "../types";

interface SettingsViewProps {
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
  return (
    <Card className="gap-4">
      <Card.Header>
        <div className="flex items-center justify-between gap-2">
          <Card.Title>{provider} CLI</Card.Title>
          <Chip size="sm" variant="soft" color={status.found ? "success" : "warning"}>
            <Chip.Label>{status.found ? "Gefunden" : "Nicht gefunden"}</Chip.Label>
          </Chip>
        </div>
        {status.resolvedPath ? (
          <p className="mt-1 text-xs leading-snug break-all text-muted" translate="no">
            {status.resolvedPath}
          </p>
        ) : null}
      </Card.Header>

      <TextField name={`${provider}Path`} value={path} onChange={onPathChange} fullWidth>
        <Label>Eigener Pfad</Label>
        <div className="flex items-center gap-2">
          <Input
            variant="secondary"
            placeholder="Automatisch erkennen"
            autoComplete="off"
            spellCheck={false}
            className="min-w-0 flex-1 text-sm"
          />
          <Button size="sm" variant="tertiary" isIconOnly aria-label={`${provider} CLI auswählen`} onPress={onBrowse}>
            <FolderOpen size={15} aria-hidden="true" />
          </Button>
        </div>
      </TextField>

      <TextField name={`${provider}Model`} value={model} onChange={onModelChange} fullWidth>
        <Label>Modell</Label>
        <Input variant="secondary" className="text-sm" placeholder="Standardmodell der CLI" autoComplete="off" spellCheck={false} />
      </TextField>
    </Card>
  );
}

/** Mounted whenever the page opens, so the form always starts from the saved settings. */
export function SettingsView({ settings, cliStatus, onSave, onResetPaths }: SettingsViewProps) {
  const [codexPath, setCodexPath] = useState(settings.codexPath);
  const [codexModel, setCodexModel] = useState(settings.codexModel);
  const [agyPath, setAgyPath] = useState(settings.antigravityPath);
  const [agyModel, setAgyModel] = useState(settings.antigravityModel);
  const [timeoutValue, setTimeoutValue] = useState(String(settings.timeoutSeconds));
  const [feedback, setFeedback] = useState<{ kind: "success" | "danger"; text: string } | null>(null);
  const [saving, setSaving] = useState(false);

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
        text: err instanceof Error ? err.message : "Dateiauswahl fehlgeschlagen."
      });
    }
  }

  async function run(action: () => Promise<void>, successText: string, errorText: string) {
    setSaving(true);
    setFeedback(null);
    try {
      await action();
      setFeedback({ kind: "success", text: successText });
    } catch (err) {
      setFeedback({ kind: "danger", text: err instanceof Error ? err.message : errorText });
    } finally {
      setSaving(false);
    }
  }

  function handleSave() {
    const parsedTimeout = Number.parseInt(timeoutValue.trim(), 10);
    if (!Number.isFinite(parsedTimeout) || parsedTimeout < 15 || parsedTimeout > 600) {
      setFeedback({ kind: "danger", text: "Bitte ein Timeout zwischen 15 und 600 Sekunden eingeben." });
      return;
    }

    void run(
      () =>
        onSave({
          ...settings,
          codexPath: codexPath.trim(),
          codexModel: codexModel.trim(),
          antigravityPath: agyPath.trim(),
          antigravityModel: agyModel.trim(),
          timeoutSeconds: parsedTimeout
        }),
      "Einstellungen gespeichert.",
      "Speichern fehlgeschlagen."
    );
  }

  function handleReset() {
    void run(
      async () => {
        await onResetPaths();
        setCodexPath("");
        setAgyPath("");
      },
      "Pfade auf automatische Erkennung zurückgesetzt.",
      "Zurücksetzen fehlgeschlagen."
    );
  }

  return (
    <>
      <main className="app-scroll min-h-0 flex-1 overflow-y-auto px-4 pt-4 pb-6">
        <div className="page flex flex-col gap-4">
          <h1 className="m-0 text-xl font-semibold tracking-tight">Einstellungen</h1>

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
              <Label>Timeout in Sekunden</Label>
              <Input variant="secondary" type="number" inputMode="numeric" min={15} max={600} className="w-28 text-sm tabular-nums" />
              <Description>So lange wartet die App auf eine Antwort (15 bis 600).</Description>
            </TextField>
          </Card>
        </div>
      </main>

      <footer className="scroll-gutter shrink-0 overflow-y-hidden px-4 pt-2 pb-4">
        <div className="page flex flex-col gap-2">
          {feedback ? (
            <Alert status={feedback.kind}>
              <Alert.Indicator />
              <Alert.Content>
                <Alert.Description>{feedback.text}</Alert.Description>
              </Alert.Content>
            </Alert>
          ) : null}
          <div className="flex flex-wrap items-center justify-between gap-2">
            <Button size="sm" variant="ghost" isDisabled={saving} onPress={handleReset}>
              Pfade zurücksetzen
            </Button>
            <Button size="sm" variant="primary" isDisabled={saving} onPress={handleSave}>
              {saving ? "Speichert…" : "Speichern"}
            </Button>
          </div>
        </div>
      </footer>
    </>
  );
}
