import { useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent } from "react";
import { Alert, Button, Card, Chip, EmptyState, I18nProvider, Kbd, Spinner, Tabs, TextArea, TextField } from "@heroui/react";
import { RotateCcw, Send, Square, X } from "lucide-react";
import { direction, resolveLanguage } from "./languages";
import { LanguageContext, locale, messageKey } from "./i18n";
import { bridge } from "./bridge";
import { HistoryView } from "./components/HistoryView";
import { NavBar, type View } from "./components/NavBar";
import { ResultCard } from "./components/ResultCard";
import { SettingsView } from "./components/SettingsView";
import { MODE_DESCRIPTIONS, MODE_EXAMPLES } from "./prompts";
import type {
  AppSettings,
  ChatMessage,
  CliProvider,
  CliStatusMap,
  HistoryItem,
  PromptMode
} from "./types";

const DEFAULT_SETTINGS: AppSettings = {
  language: "",
  lastProvider: "Codex",
  lastMode: "Allgemein",
  codexPath: "",
  antigravityPath: "",
  codexModel: "",
  antigravityModel: "",
  timeoutSeconds: 120
};

const MODES: PromptMode[] = ["Allgemein", "Coding", "Bild"];

const EMPTY_CLI_STATUS: CliStatusMap = {
  codex: { found: false, resolvedPath: "", isOverride: false },
  antigravity: { found: false, resolvedPath: "", isOverride: false }
};

export default function App() {
  const [settings, setSettings] = useState<AppSettings>(DEFAULT_SETTINGS);
  const [preferences, setPreferences] = useState(navigator.languages);
  const { language, t, modeNames } = locale(resolveLanguage(settings.language, preferences));

  useLayoutEffect(() => {
    document.documentElement.lang = language;
    document.documentElement.dir = direction(language);
  }, [language]);

  useEffect(() => {
    const update = () => setPreferences(navigator.languages);
    window.addEventListener("languagechange", update);
    return () => window.removeEventListener("languagechange", update);
  }, []);

  const [cliStatus, setCliStatus] = useState<CliStatusMap>(EMPTY_CLI_STATUS);
  const [history, setHistory] = useState<HistoryItem[]>([]);
  const [historyIssue, setHistoryIssue] = useState<string | null>(null);
  const [provider, setProvider] = useState<CliProvider>("Codex");
  const [mode, setMode] = useState<PromptMode>("Allgemein");
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [input, setInput] = useState("");
  const [refinementBase, setRefinementBase] = useState<string | null>(null);
  const [isLoadingInit, setIsLoadingInit] = useState(true);
  const [initError, setInitError] = useState<string | null>(null);
  const [version, setVersion] = useState("");
  const [updateFailed, setUpdateFailed] = useState(false);
  const [installing, setInstalling] = useState(false);
  const [isRunning, setIsRunning] = useState(false);
  const [view, setView] = useState<View>("chat");
  const [isMaximized, setIsMaximized] = useState(false);

  const scrollRef = useRef<HTMLDivElement | null>(null);
  const inputRef = useRef<HTMLTextAreaElement | null>(null);
  // Identifies the run whose outcome belongs to the visible chat.
  const activeRunRef = useRef(0);

  useEffect(() => {
    let active = true;
    bridge.onWindowState(setIsMaximized);
    bridge
      .init()
      .then((data) => {
        if (!active) return;
        setVersion(data.version);
        setUpdateFailed(data.updateFailed === true);
        setSettings(data.settings);
        setHistory(data.history);
        setHistoryIssue(data.historyError ?? null);
        setCliStatus(data.cliStatus);
        setProvider(data.settings.lastProvider);
        setMode(data.settings.lastMode);
      })
      .catch((err) => {
        if (!active) return;
        setInitError(messageKey(err, "initError"));
      })
      .finally(() => {
        if (active) setIsLoadingInit(false);
      });

    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    const el = scrollRef.current;
    if (!el) return;
    el.scrollTo({ top: messages.length ? el.scrollHeight : 0, behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth" });
  }, [messages, isRunning, view]);

  useEffect(() => {
    function onKeyDown(e: globalThis.KeyboardEvent) {
      if (e.key === "Escape" && isRunning) {
        e.preventDefault();
        void bridge.cancel();
      } else if (
        e.key.toLowerCase() === "c" &&
        e.ctrlKey &&
        e.shiftKey &&
        refinementBase
      ) {
        e.preventDefault();
        void bridge.copyText(refinementBase);
      }
    }
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [isRunning, refinementBase]);

  const activeCliFound =
    provider === "Codex" ? cliStatus.codex.found : cliStatus.antigravity.found;

  async function handleProviderChange(next: CliProvider) {
    setProvider(next);
    const updated = { ...settings, lastProvider: next };
    setSettings(updated);
    if (bridge.isAvailable()) {
      try {
        const res = await bridge.saveSettings(updated);
        setCliStatus(res.cliStatus);
      } catch {
        // Provider switch remains active in UI even if disk write fails temporarily.
      }
    }
  }

  async function handleModeChange(next: PromptMode) {
    setMode(next);
    const updated = { ...settings, lastMode: next };
    setSettings(updated);
    if (bridge.isAvailable()) {
      try {
        await bridge.saveSettings(updated);
      } catch {
        // Mode switch remains active in UI.
      }
    }
  }

  async function submitPrompt(forcedText?: string, forcedPrevious?: string | null) {
    const raw = (forcedText ?? input).trim();
    if (!raw || isRunning || installing) return;

    const previousPrompt = forcedText !== undefined ? forcedPrevious ?? null : refinementBase;
    const isRefinement = Boolean(previousPrompt);

    if (forcedText === undefined) {
      setInput("");
    }

    const userMsg: ChatMessage = {
      id: `u_${Date.now()}`,
      kind: "user",
      text: raw,
      mode,
      isRefinement
    };

    const runId = ++activeRunRef.current;
    setMessages((prev) => [...prev, userMsg]);
    setIsRunning(true);

    try {
      const response = await bridge.optimize({
        prompt: raw,
        language,
        provider,
        mode,
        previousOptimizedPrompt: previousPrompt
      });

      setHistory(response.history);
      setHistoryIssue(response.historyError ?? null);
      if (activeRunRef.current !== runId) return;

      const { item, historyError } = response;
      setMessages((prev) => [
        ...prev,
        { id: `r_${item.id}`, kind: "result", item },
        ...(historyError
          ? [{ id: `w_${item.id}`, kind: "warning" as const, message: historyError }]
          : [])
      ]);
      setRefinementBase(response.item.optimizedPrompt);
    } catch (err) {
      if (activeRunRef.current !== runId) return;
      const message = messageKey(err, "failed");
      setMessages((prev) => [
        ...prev,
        {
          id: `e_${Date.now()}`,
          kind: "error",
          message,
          detail: err instanceof Error && typeof err.cause === "number" ? err.cause : undefined,
          retryInput: raw,
          retryPreviousPrompt: previousPrompt
        }
      ]);
    } finally {
      if (activeRunRef.current === runId) {
        setIsRunning(false);
        window.setTimeout(() => inputRef.current?.focus(), 20);
      }
    }
  }

  function abandonRun() {
    if (!isRunning) return;
    activeRunRef.current++;
    setIsRunning(false);
    void bridge.cancel();
  }

  function handleComposerKeyDown(e: KeyboardEvent<HTMLTextAreaElement>) {
    if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing && e.nativeEvent.keyCode !== 229) {
      e.preventDefault();
      void submitPrompt();
    }
  }

  function handleNewChat() {
    abandonRun();
    setView("chat");
    setMessages([]);
    setRefinementBase(null);
    window.setTimeout(() => inputRef.current?.focus(), 20);
  }

  function handleSelectHistory(item: HistoryItem) {
    abandonRun();
    setView("chat");
    setMessages([
      {
        id: `hu_${item.id}`,
        kind: "user",
        text: item.originalPrompt,
        mode: item.mode,
        isRefinement: item.isRefinement
      },
      {
        id: `hr_${item.id}`,
        kind: "result",
        item
      }
    ]);
    setRefinementBase(item.optimizedPrompt);
    setProvider(item.provider);
    setMode(item.mode);
  }

  async function removeHistory(id?: string) {
    try {
      const res = id === undefined ? await bridge.clearHistory() : await bridge.deleteHistory(id);
      setHistory(res.history);
      setHistoryIssue(null);
    } catch (error) {
      setHistoryIssue(messageKey(error, "errHistorySave"));
    }
  }

  async function handleSaveSettings(next: AppSettings) {
    const res = await bridge.saveSettings(next);
    setSettings(res.settings);
    setCliStatus(res.cliStatus);
  }

  async function handleResetPaths() {
    const res = await bridge.resetPaths();
    setSettings(res.settings);
    setCliStatus(res.cliStatus);
  }

  return (
    <LanguageContext.Provider value={language}>
    <I18nProvider locale={language}>
    <div className="flex h-full w-full flex-col bg-background text-foreground">
      <NavBar
        view={view}
        onNavigate={setView}
        onNewChat={handleNewChat}
        isRunning={isRunning}
        isLoading={isLoadingInit}
        installing={installing}
        isMaximized={isMaximized}
      />

      {view === "history" ? (
        <HistoryView
          items={history}
          onSelect={handleSelectHistory}
          error={historyIssue}
          onDelete={(id) => void removeHistory(id)}
          onClearAll={() => void removeHistory()}
        />
      ) : null}

      {view === "settings" ? (
        <SettingsView
          version={version}
          installing={installing}
          onInstallingChange={setInstalling}
          isRunning={isRunning}
          hasDraft={Boolean(input.trim())}
          settings={settings}
          cliStatus={cliStatus}
          onSave={handleSaveSettings}
          onResetPaths={handleResetPaths}
        />
      ) : null}

      {/* Stays mounted, so a draft and a running request survive page changes. */}
      <div className={view === "chat" ? "flex min-h-0 flex-1 flex-col" : "hidden"}>
        <main ref={scrollRef} className="app-scroll min-h-0 flex-1 overflow-y-auto px-4" aria-live="polite">
          <div className="page flex min-h-full flex-col gap-4 py-4">
        {updateFailed && (
          <Alert status="danger" role="alert">
            <Alert.Indicator />
            <Alert.Content className="flex flex-row items-center justify-between gap-2">
              <Alert.Description>{t.errUpdateInstall}</Alert.Description>
              <Button size="sm" isIconOnly variant="ghost" aria-label={t.dismiss} onPress={() => setUpdateFailed(false)}>
                <X size={14} aria-hidden="true" />
              </Button>
            </Alert.Content>
          </Alert>
        )}

        {initError ? (
          <Alert status="danger">
            <Alert.Indicator />
            <Alert.Content>
              <Alert.Title>{t.connection}</Alert.Title>
              <Alert.Description>{t[messageKey(initError, "initError")]}</Alert.Description>
            </Alert.Content>
          </Alert>
        ) : null}

        {isLoadingInit ? (
          <div className="flex flex-1 items-center justify-center gap-2 text-sm text-muted">
            <Spinner size="sm" />
            <span>{t.loading}</span>
          </div>
        ) : messages.length === 0 ? (
          <EmptyState className="my-auto flex w-full flex-col gap-5 px-0 py-4 text-center">
            <div>
              <h1 className="m-0 text-xl font-semibold tracking-tight text-foreground">{t.welcome}</h1>
              <p className="mt-1.5 text-sm leading-relaxed text-muted">
                {t.intro}
              </p>
            </div>
            <div className="flex flex-col gap-2">
              {MODES.map((m) => (
                <Button
                  key={m}
                  variant="tertiary"
                  fullWidth
                  className="h-auto flex-col items-start gap-1 rounded-2xl px-4 py-3 text-start whitespace-normal"
                  onPress={() => {
                    void handleModeChange(m);
                    setInput(t[MODE_EXAMPLES[m]]);
                    inputRef.current?.focus();
                  }}
                >
                  <span className="flex flex-wrap items-center gap-2">
                    <Chip size="sm" variant="soft" color="accent">
                      <Chip.Label>{modeNames[m]}</Chip.Label>
                    </Chip>
                    <span className="text-xs font-normal text-muted">{t[MODE_DESCRIPTIONS[m]]}</span>
                  </span>
                  <span className="text-sm leading-relaxed font-normal"><q>{t[MODE_EXAMPLES[m]]}</q></span>
                </Button>
              ))}
            </div>
          </EmptyState>
        ) : (
          messages.map((msg) => {
            if (msg.kind === "user") {
              return (
                <div key={msg.id} className="ms-10 min-w-0 self-end">
                  <div className="rounded-2xl rounded-ee-sm bg-surface-secondary px-3.5 py-2.5 text-sm leading-relaxed break-words whitespace-pre-wrap">
                    {msg.isRefinement ? <span className="block text-xs text-muted">{t.refinement}</span> : null}
                    <span dir="auto" className="block [overflow-wrap:anywhere]">{msg.text}</span>
                  </div>
                </div>
              );
            }

            if (msg.kind === "result") {
              return (
                <ResultCard
                  key={msg.id}
                  item={msg.item}
                  isBusy={isRunning}
                  onAdopt={(prompt) => {
                    setInput(prompt);
                    setRefinementBase(null);
                    inputRef.current?.focus();
                  }}
                  onRerun={(item) => {
                    void submitPrompt(item.originalPrompt, item.previousPrompt ?? null);
                  }}
                />
              );
            }

            if (msg.kind === "warning") {
              return (
                <Alert key={msg.id} status="warning">
                  <Alert.Indicator />
                  <Alert.Content>
                    <Alert.Description className="text-xs break-words">{t[messageKey(msg.message, "errHistorySave")]}</Alert.Description>
                  </Alert.Content>
                </Alert>
              );
            }

            return (
              <Alert key={msg.id} status="danger">
                <Alert.Indicator />
                <Alert.Content className="flex flex-col gap-2">
                  <Alert.Title>{t.failed}</Alert.Title>
                  <Alert.Description className="max-h-36 overflow-y-auto text-xs whitespace-pre-wrap break-words">
                    {t[messageKey(msg.message, "failed")]}
                    {msg.detail !== undefined && <bdi dir="ltr"> ({msg.detail})</bdi>}
                  </Alert.Description>
                  <div>
                    <Button
                      size="sm"
                      variant="tertiary"
                      isDisabled={isRunning}
                      onPress={() => void submitPrompt(msg.retryInput, msg.retryPreviousPrompt)}
                    >
                      <RotateCcw size={14} aria-hidden="true" />
                      {t.retry}
                    </Button>
                  </div>
                </Alert.Content>
              </Alert>
            );
          })
        )}

        {isRunning ? (
          <div className="flex items-center gap-2.5 py-1 text-sm text-muted">
            <Spinner size="sm" />
            <span>{t.working.replace("{provider}", provider)}</span>
          </div>
        ) : null}
          </div>
        </main>

        <footer className="scroll-gutter max-h-[75vh] shrink-0 overflow-y-auto px-4 pt-1 pb-4">
          <div className="page flex flex-col gap-2">
            {!isLoadingInit && !activeCliFound ? (
              <Alert status="warning">
                <Alert.Indicator />
                <Alert.Content className="flex flex-row flex-wrap items-center justify-between gap-2">
                  <Alert.Description>{t.missing.replace("{provider}", provider)}</Alert.Description>
                  <Button size="sm" variant="tertiary" onPress={() => setView("settings")}>
                    {t.setPath}
                  </Button>
                </Alert.Content>
              </Alert>
            ) : null}

            <Card className="gap-3 p-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <Tabs selectedKey={mode} onSelectionChange={(key) => void handleModeChange(String(key) as PromptMode)}>
                  <Tabs.ListContainer>
                    <Tabs.List aria-label={t.mode}>
                      {MODES.map((m) => (
                        <Tabs.Tab key={m} id={m} isDisabled={isRunning} className="px-3">
                          {modeNames[m]}
                          <Tabs.Indicator />
                        </Tabs.Tab>
                      ))}
                    </Tabs.List>
                  </Tabs.ListContainer>
                </Tabs>
                <Tabs
                  selectedKey={provider}
                  onSelectionChange={(key) => void handleProviderChange(String(key) as CliProvider)}
                >
                  <Tabs.ListContainer>
                    <Tabs.List aria-label={t.provider}>
                      {(["Codex", "Antigravity"] as const).map((p) => {
                        const found = p === "Codex" ? cliStatus.codex.found : cliStatus.antigravity.found;
                        return (
                          <Tabs.Tab
                            key={p}
                            id={p}
                            isDisabled={isRunning}
                            className="gap-1.5 px-3"
                            aria-label={`${p} (${found ? t.ready : t.notFound})`}
                          >
                            <span
                              className={`size-1.5 shrink-0 rounded-full ${found ? "bg-success" : "bg-warning"}`}
                              aria-hidden="true"
                            />
                            {p}
                            <Tabs.Indicator />
                          </Tabs.Tab>
                        );
                      })}
                    </Tabs.List>
                  </Tabs.ListContainer>
                </Tabs>
              </div>

              <TextField
                name="prompt"
                aria-label={t.draft}
                value={input}
                onChange={setInput}
                isDisabled={isRunning || isLoadingInit}
                fullWidth
              >
                <TextArea
                  ref={inputRef}
                  dir="auto"
                  variant="secondary"
                  fullWidth
                  rows={3}
                  autoComplete="off"
                  onKeyDown={handleComposerKeyDown}
                  className="field-sizing-content max-h-[35vh] min-h-20 resize-none text-sm leading-relaxed"
                  placeholder={
                    refinementBase
                      ? t.changePlaceholder
                      : t.draftPlaceholder
                  }
                />
              </TextField>

              <div className="flex min-h-9 flex-wrap items-center justify-between gap-2">
                {refinementBase ? (
                  <div className="flex items-center gap-1">
                    <Chip size="sm" variant="soft" color="accent">
                      <Chip.Label>{t.refining}</Chip.Label>
                    </Chip>
                    <Button
                      size="sm"
                      variant="ghost"
                      isIconOnly
                      aria-label={t.endRefinement}
                      onPress={() => {
                        setRefinementBase(null);
                        inputRef.current?.focus();
                      }}
                    >
                      <X size={13} aria-hidden="true" />
                    </Button>
                  </div>
                ) : (
                  <div className="flex items-center gap-1.5 text-xs text-muted">
                    <Kbd>
                      <Kbd.Content>Shift+Enter</Kbd.Content>
                    </Kbd>
                    <span>{t.newLine}</span>
                  </div>
                )}

                {isRunning ? (
                  <Button size="sm" variant="danger-soft" onPress={() => void bridge.cancel()}>
                    <Square size={13} aria-hidden="true" />
                    {t.stop}
                  </Button>
                ) : (
                  <Button
                    size="sm"
                    variant="primary"
                    isDisabled={!input.trim() || isLoadingInit}
                    onPress={() => void submitPrompt()}
                  >
                    <Send size={14} aria-hidden="true" />
                    {t.optimize}
                  </Button>
                )}
              </div>
            </Card>
          </div>
        </footer>
      </div>
    </div>
    </I18nProvider>
    </LanguageContext.Provider>
  );
}
