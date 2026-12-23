import type { AppSettings, CliProvider, CliStatusMap, HistoryItem, InitPayload, PromptMode, UpdateInfo } from "./types";

interface BridgeResponse<T = unknown> {
  id: string;
  ok: boolean;
  data?: T;
  error?: string;
  detail?: number;
}

interface WebViewHost {
  postMessage: (message: unknown) => void;
  addEventListener: (event: "message", handler: (event: MessageEvent<BridgeResponse>) => void) => void;
  removeEventListener: (event: "message", handler: (event: MessageEvent<BridgeResponse>) => void) => void;
}

interface PhotinoHost {
  sendMessage: (message: string) => void;
  receiveMessage: (handler: (message: string) => void) => void;
}

declare global {
  interface Window {
    chrome?: {
      webview?: WebViewHost;
    };
  }
}

const pending = new Map<
  string,
  { resolve: (value: unknown) => void; reject: (reason: Error) => void }
>();

let listenerAttached = false;
let nextId = 1;
let windowStateListener: ((maximized: boolean) => void) | null = null;

// Only the in-memory document loaded by the native host receives this value.
const script = document.querySelector<HTMLScriptElement>("script[data-session]");
const session = script?.dataset.session;
script?.removeAttribute("data-session");
const photino = session ? window.external as unknown as PhotinoHost : undefined;
const webview = session ? undefined : window.chrome?.webview;

if (photino) {
  // The app renders source URLs as text. Never navigate this privileged window.
  for (const event of ["drop", "dragover", "submit", "contextmenu"]) {
    window.addEventListener(event, e => e.preventDefault(), true);
  }
  for (const event of ["click", "auxclick"]) {
    window.addEventListener(event, e => {
      if (e.target instanceof Element && e.target.closest("a[href], area[href]")) e.preventDefault();
    }, true);
  }
  window.addEventListener("pagehide", () => photino.sendMessage(JSON.stringify({ session, type: "detach" })));
}

function ensureListener() {
  if (listenerAttached) return;

  function receive(data: BridgeResponse | string) {
    const response = typeof data === "string" ? JSON.parse(data) as BridgeResponse : data;
    if (!response?.id) {
      const push = response as { event?: string; maximized?: boolean };
      if (push?.event === "windowState") {
        windowStateListener?.(Boolean(push.maximized));
      }
      return;
    }

    const entry = pending.get(response.id);
    if (!entry) return;
    pending.delete(response.id);

    if (response.ok) {
      entry.resolve(response.data);
    } else {
      entry.reject(new Error(response.error || "unknownError", {
        cause: response.error === "errCliFailed" && Number.isSafeInteger(response.detail) ? response.detail : undefined
      }));
    }
  }

  if (photino) photino.receiveMessage(receive);
  else webview?.addEventListener("message", event => receive(event.data));
  listenerAttached = true;
}

function invoke<T>(type: string, payload?: unknown): Promise<T> {
  if (!webview && !photino) {
    return Promise.reject(
      new Error("bridgeError")
    );
  }

  const id = `req_${nextId++}_${Date.now()}`;

  return new Promise<T>((resolve, reject) => {
    ensureListener();
    pending.set(id, {
      resolve: (value) => resolve(value as T),
      reject
    });
    try {
      if (photino) photino.sendMessage(JSON.stringify({ session, id, type, payload }));
      else webview?.postMessage({ id, type, payload });
    } catch {
      pending.delete(id);
      reject(new Error("connection"));
    }
  });
}

export const bridge = {
  isAvailable: () => Boolean(webview || photino),
  hasWindowControls: Boolean(webview),
  init: () => invoke<InitPayload>("init"),
  checkUpdate: async () => {
    const update = await invoke<UpdateInfo>("checkUpdate");
    if (typeof update?.available !== "boolean" || typeof update.notes !== "string"
      || typeof update.version !== "string" || (update.available && !update.version.trim())) {
      throw new Error("errUpdateCheck");
    }
    return update;
  },
  installUpdate: async () => {
    const result = await invoke<{ restarting: boolean }>("installUpdate");
    if (result?.restarting !== true) throw new Error("errUpdateInstall");
    return result;
  },
  optimize: (payload: {
    prompt: string;
    language: string;
    provider: CliProvider;
    mode: PromptMode;
    previousOptimizedPrompt: string | null;
  }) => invoke<{ item: HistoryItem; history: HistoryItem[]; historyError: string | null }>(
      "optimize",
      payload
    ),
  cancel: () => invoke<{ cancelled: boolean }>("cancel"),
  saveSettings: (settings: AppSettings) =>
    invoke<{ settings: AppSettings; cliStatus: CliStatusMap }>("saveSettings", settings),
  resetPaths: () =>
    invoke<{ settings: AppSettings; cliStatus: CliStatusMap }>("resetPaths"),
  browseBinary: (provider: CliProvider) =>
    invoke<{ path: string | null }>("browseBinary", { provider }),
  deleteHistory: (id: string) => invoke<{ history: HistoryItem[] }>("deleteHistory", { id }),
  clearHistory: () => invoke<{ history: HistoryItem[] }>("clearHistory"),
  windowAction: async (action: "minimize" | "toggleMaximize" | "close") => {
    if (webview) await invoke<unknown>("window", { action });
  },
  onWindowState: (listener: (maximized: boolean) => void) => {
    windowStateListener = listener;
  },
  copyText: async (text: string) => {
    if (webview || photino) {
      return invoke<{ copied: boolean }>("copyText", { text });
    }
    await navigator.clipboard.writeText(text);
    return { copied: true };
  }
};
