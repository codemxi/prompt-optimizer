import { useState } from "react";
import { Button, Card, Chip, EmptyState } from "@heroui/react";
import { Trash2 } from "lucide-react";
import { messageKey, useLanguage } from "../i18n";
import type { HistoryItem } from "../types";
import { CopyPromptButton } from "./ResultCard";

interface HistoryViewProps {
  error?: string | null;
  items: HistoryItem[];
  onSelect: (item: HistoryItem) => void;
  onDelete: (id: string) => void;
  onClearAll: () => void;
}

export function HistoryView({ items, error, onSelect, onDelete, onClearAll }: HistoryViewProps) {
  const { language, t, modeNames } = useLanguage();
  const dateFormatter = new Intl.DateTimeFormat(language, { dateStyle: "short", timeStyle: "short" });
  const [confirmClear, setConfirmClear] = useState(false);

  return (
    <main className="app-scroll min-h-0 flex-1 overflow-y-auto px-4 pt-4 pb-6">
      <div className="page flex flex-col gap-4">
        <div className="flex min-h-9 flex-wrap items-center justify-between gap-2">
          <h1 className="m-0 text-xl font-semibold tracking-tight">{t.history}</h1>
          {items.length === 0 ? null : confirmClear ? (
            <div className="flex flex-wrap items-center gap-2">
              <Button size="sm" variant="ghost" onPress={() => setConfirmClear(false)}>
                {t.cancel}
              </Button>
              <Button
                size="sm"
                variant="danger"
                onPress={() => {
                  onClearAll();
                  setConfirmClear(false);
                }}
              >
                {t.confirmDelete}
              </Button>
            </div>
          ) : (
            <Button size="sm" variant="danger-soft" onPress={() => setConfirmClear(true)}>
              {t.deleteAll}
            </Button>
          )}
        </div>

        {error && <p role="alert" className="m-0 text-sm text-danger [overflow-wrap:anywhere]">{t[messageKey(error, "errHistoryLoad")]}</p>}
        {items.length === 0 ? error ? null : (
          <EmptyState className="py-16 text-center">
            <p className="text-sm text-muted">{t.noHistory}</p>
          </EmptyState>
        ) : (
          <ul className="m-0 flex list-none flex-col gap-2 p-0">
            {items.map((item) => (
              <li key={item.id}>
                <Card className="gap-2 p-2 sm:flex-row sm:items-center">
                  <button
                    type="button"
                    onClick={() => onSelect(item)}
                    className="flex min-w-0 flex-1 cursor-pointer flex-col gap-2 rounded-2xl p-2 text-start transition-colors hover:bg-surface-hover focus-visible:outline-2 focus-visible:outline-focus"
                  >
                    <span dir="auto" id={`history-prompt-${item.id}`} className="line-clamp-2 text-sm leading-relaxed break-words">{item.originalPrompt}</span>
                    <span className="flex flex-wrap items-center gap-1.5">
                      <Chip size="sm" variant="soft" color="accent">
                        <Chip.Label>{modeNames[item.mode]}</Chip.Label>
                      </Chip>
                      <Chip size="sm" variant="soft" color="default">
                        <Chip.Label>{item.provider}</Chip.Label>
                      </Chip>
                      <span className="text-xs text-muted tabular-nums">
                        {dateFormatter.format(new Date(item.createdAt))}
                      </span>
                    </span>
                  </button>
                  <div className="flex min-w-0 items-center justify-between gap-2">
                    <CopyPromptButton item={item} inHistory />
                    <Button
                      size="sm"
                      variant="ghost"
                      isIconOnly
                      className="shrink-0"
                      aria-label={`${t.deleteItem} ${item.originalPrompt.slice(0, 40)}`}
                      onPress={() => onDelete(item.id)}
                    >
                      <Trash2 size={14} aria-hidden="true" />
                    </Button>
                  </div>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </div>
    </main>
  );
}
