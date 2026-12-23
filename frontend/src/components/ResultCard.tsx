import { useEffect, useState } from "react";
import { Alert, Button, Card, Chip } from "@heroui/react";
import { ArrowUpRight, Check, Copy, RotateCcw } from "lucide-react";
import { useLanguage } from "../i18n";
import { bridge } from "../bridge";
import type { HistoryItem } from "../types";

interface ResultCardProps {
  item: HistoryItem;
  isBusy: boolean;
  onAdopt: (prompt: string) => void;
  onRerun: (item: HistoryItem) => void;
}

function ResultNotes({ text }: { text: string }) {
  const { language } = useLanguage();
  // Keep the questions visible even when the provider returns long redirect URLs.
  const start = text.search(/https:\/\//i);
  if (start < 0) return text;
  const suffix = text.slice(start);
  const urls = suffix.split(/\s+(?:und\s+)?/).filter(Boolean);
  if (!urls.every(url => /^https:\/\/[a-z0-9.-]+(\/|$)/i.test(url))) return text;
  const hosts = [...new Set(urls.map(url => url.split("/")[2]))];

  return (
    <>
      {text.slice(0, start).trimEnd()}
      <details dir="ltr" className="mt-1">
        <summary className="cursor-pointer rounded-sm text-foreground/90 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-current">
          {hosts.join(" · ")} ({urls.length.toLocaleString(language)})
        </summary>
        {urls.map((url, index) => (
          <div className="mt-1 select-all" key={index}>{url}</div>
        ))}
      </details>
    </>
  );
}

export function CopyPromptButton({ item, inHistory = false }: { item: HistoryItem; inHistory?: boolean }) {
  const { t } = useLanguage();
  const [copyState, setCopyState] = useState<"idle" | "pending" | "copied">("idle");
  const [copyError, setCopyError] = useState(false);

  useEffect(() => {
    if (copyState !== "copied") return;
    const timer = window.setTimeout(() => setCopyState("idle"), 1600);
    return () => window.clearTimeout(timer);
  }, [copyState]);

  async function handleCopy() {
    setCopyError(false);
    setCopyState("pending");
    try {
      const { copied } = await bridge.copyText(item.optimizedPrompt);
      if (!copied) throw new Error("errClipboard");
      setCopyState("copied");
    } catch {
      setCopyState("idle");
      setCopyError(true);
    }
  }

  return (
    <div className="flex w-60 max-w-full min-w-0 flex-col gap-1">
      <Button
        size="sm"
        fullWidth
        className="h-auto min-h-9 py-1.5 whitespace-normal"
        variant={inHistory || copyState === "copied" ? "secondary" : "primary"}
        onPress={handleCopy}
        isPending={copyState === "pending"}
        isDisabled={!item.optimizedPrompt.trim()}
        aria-label={copyState === "copied" ? t.copied : t.copy}
        aria-describedby={inHistory ? `history-prompt-${item.id}` : undefined}
      >
        {copyState === "copied" ? (
          <Check size={14} aria-hidden="true" />
        ) : (
          <Copy size={14} aria-hidden="true" />
        )}
        {copyState === "copied" ? t.copied : t.copy}
      </Button>
      <span role="status" className="sr-only">{copyState === "copied" ? t.copied : ""}</span>
      {copyError ? (
        <p role="alert" className="m-0 text-sm text-danger [overflow-wrap:anywhere]">{t.errClipboard}</p>
      ) : null}
    </div>
  );
}

export function ResultCard({ item, isBusy, onAdopt, onRerun }: ResultCardProps) {
  const { language, t, modeNames } = useLanguage();
  const durationFormatter = new Intl.NumberFormat(language, {
    style: "unit", unit: "second", minimumFractionDigits: 1, maximumFractionDigits: 1
  });
  return (
    <Card className="[&_button]:scroll-mt-28 [&_summary]:scroll-mt-28">
      <Card.Header className="top-0 z-10 -my-2 flex-row flex-wrap items-center justify-between gap-2 bg-surface py-2 [@media(min-height:30rem)]:sticky">
        <div className="flex min-w-0 flex-wrap items-center gap-1.5">
          <Chip size="sm" variant="soft" color="accent">
            <Chip.Label>{modeNames[item.mode]}</Chip.Label>
          </Chip>
          <Chip size="sm" variant="soft" color="default">
            <Chip.Label>{item.provider}</Chip.Label>
          </Chip>
          {item.durationSeconds > 0 ? (
            <span className="text-xs text-muted tabular-nums">
              {durationFormatter.format(item.durationSeconds)}
            </span>
          ) : null}
        </div>
        <CopyPromptButton key={item.id} item={item} />
      </Card.Header>

      <Card.Content className="gap-4">
        <p dir="auto" className="result-text m-0 text-sm leading-relaxed break-words whitespace-pre-wrap select-text">
          {item.optimizedPrompt}
        </p>

        {item.improvements.length > 0 ? (
          <div className="flex flex-col gap-1.5">
            <h3 className="m-0 text-xs font-medium text-muted">{t.improvements}</h3>
            <ul className="m-0 flex list-disc flex-col gap-1 ps-4 text-[13px] leading-relaxed text-foreground/85 marker:text-muted">
              {item.improvements.map((point, index) => (
                <li key={index} className="break-words" dir="auto">
                  {point}
                </li>
              ))}
            </ul>
          </div>
        ) : null}

        {item.notes ? (
          <Alert status="default">
            <Alert.Indicator />
            <Alert.Content className="min-w-0">
              <div dir="auto" className="text-xs leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere] select-text">
                <ResultNotes text={item.notes} />
              </div>
            </Alert.Content>
          </Alert>
        ) : null}
      </Card.Content>

      <Card.Footer className="flex-wrap gap-2">
        <Button
          size="sm"
          variant="tertiary"
          onPress={() => onAdopt(item.optimizedPrompt)}
        >
          <ArrowUpRight size={14} aria-hidden="true" />
          {t.adopt}
        </Button>
        <Button
          size="sm"
          variant="ghost"
          isDisabled={isBusy || (item.isRefinement && !item.previousPrompt)}
          onPress={() => onRerun(item)}
        >
          <RotateCcw size={14} aria-hidden="true" />
          {t.rerun}
        </Button>
      </Card.Footer>
    </Card>
  );
}
