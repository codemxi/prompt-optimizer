import { useState } from "react";
import { Button, Card } from "@heroui/react";
import { Download, RefreshCw } from "lucide-react";
import { bridge } from "../bridge";
import { messageKey, useLanguage, type TextKey } from "../i18n";
import type { UpdateInfo } from "../types";

export interface UpdateProps {
  version: string;
  installing: boolean;
  onInstallingChange: (installing: boolean) => void;
  isRunning: boolean;
  hasDraft: boolean;
}

interface UpdatesProps extends UpdateProps {
  saving: boolean;
  settingsChanged: boolean;
  save: () => Promise<boolean>;
}

export function Updates({
  version, installing, onInstallingChange, isRunning, hasDraft, saving, settingsChanged, save
}: UpdatesProps) {
  const { t } = useLanguage();
  const [update, setUpdate] = useState<UpdateInfo | null>(null);
  const [checking, setChecking] = useState(false);
  const [restarting, setRestarting] = useState(false);
  const [error, setError] = useState<TextKey | null>(null);
  const busy = checking || installing || saving || isRunning;

  async function check() {
    if (busy) return;
    setChecking(true);
    setError(null);
    setUpdate(null);
    try {
      setUpdate(await bridge.checkUpdate());
    } catch (err) {
      setError(messageKey(err, "errUpdateCheck"));
    } finally {
      setChecking(false);
    }
  }

  async function install() {
    if (busy || hasDraft || !update?.available) return;
    onInstallingChange(true);
    setError(null);
    try {
      if (settingsChanged && !(await save())) {
        onInstallingChange(false);
        return;
      }
      await bridge.installUpdate();
      // The host now owns the restart. Keep the editor locked until the window closes.
      setRestarting(true);
    } catch (err) {
      onInstallingChange(false);
      setError(messageKey(err, "errUpdateInstall"));
    }
  }

  return (
    <Card className="gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <Card.Title>{t.updates}</Card.Title>
          <p className="m-0 mt-1 text-xs text-muted">
            {t.installedVersion} <bdi dir="ltr">{version}</bdi>
          </p>
        </div>
        <Button
          className="h-auto min-h-9 max-w-full py-1.5 whitespace-normal"
          size="sm"
          variant="tertiary"
          isDisabled={busy}
          onPress={() => void check()}
        >
          <RefreshCw size={14} aria-hidden="true" />
          {t.checkUpdate}
        </Button>
      </div>
      <details className="text-sm leading-relaxed">
        <summary className="cursor-pointer rounded-sm text-foreground/90 focus-visible:outline-2 focus-visible:outline-focus">
          {t.changelog} <bdi dir="ltr">1.0.0</bdi>
        </summary>
        <ul className="m-0 mt-2 flex list-disc flex-col gap-1 ps-5 text-foreground/85">
          <li>{t.releaseDesktop}</li>
          <li>{t.releasePrompts}</li>
          <li>{t.releaseLanguages}</li>
        </ul>
      </details>

      <div className="text-sm leading-relaxed empty:hidden" role="status">
        {isRunning && t.updateWait}
        {checking && t.checkingUpdate}
        {restarting && t.restarting}
        {installing && !restarting && (saving ? t.saving : t.installing)}
        {update && !installing && (update.available
          ? <>{t.updateAvailable} <bdi dir="ltr">{update.version}</bdi></>
          : t.upToDate)}
      </div>
      {update?.available && !installing ? (
        <>
          {update.notes.trim() ? (
            <p dir="auto" className="m-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere] select-text">
              {update.notes.length > 1000 ? update.notes.slice(0, 1000) + "…" : update.notes}
            </p>
          ) : null}
          {hasDraft ? (
            <p className="m-0 text-sm text-muted" role="status">
              {t.updateDraft}
            </p>
          ) : null}
          <Button
            className="h-auto min-h-9 max-w-full self-start py-1.5 whitespace-normal"
            size="sm"
            variant="primary"
            isDisabled={busy || hasDraft}
            onPress={() => void install()}
          >
            <Download size={14} aria-hidden="true" />
            {settingsChanged ? t.saveAndInstall : t.installUpdate}
          </Button>
        </>
      ) : null}
      {error && <p role="alert" className="m-0 text-sm text-danger">{t[error]}</p>}
    </Card>
  );
}
