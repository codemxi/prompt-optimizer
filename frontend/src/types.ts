export type CliProvider = "Codex" | "Antigravity";
export type PromptMode = "Allgemein" | "Coding" | "Bild";

export interface CliStatus {
  found: boolean;
  resolvedPath: string;
  isOverride: boolean;
}

export interface CliStatusMap {
  codex: CliStatus;
  antigravity: CliStatus;
}

export interface AppSettings {
  language: string;
  lastProvider: CliProvider;
  lastMode: PromptMode;
  codexPath: string;
  antigravityPath: string;
  codexModel: string;
  antigravityModel: string;
  timeoutSeconds: number;
}

export interface HistoryItem {
  id: string;
  createdAt: string;
  provider: CliProvider;
  mode: PromptMode;
  originalPrompt: string;
  optimizedPrompt: string;
  improvements: string[];
  notes: string;
  durationSeconds: number;
  isRefinement: boolean;
  previousPrompt?: string | null;
}

export interface UpdateInfo {
  available: boolean;
  version: string;
  notes: string;
}

export interface InitPayload {
  version: string;
  updateFailed?: boolean;
  historyError?: string | null;
  settings: AppSettings;
  history: HistoryItem[];
  cliStatus: CliStatusMap;
}

export type ChatMessage =
  | {
      id: string;
      kind: "user";
      text: string;
      mode: PromptMode;
      isRefinement: boolean;
    }
  | {
      id: string;
      kind: "result";
      item: HistoryItem;
    }
  | {
      id: string;
      kind: "warning";
      message: string;
    }
  | {
      id: string;
      kind: "error";
      message: string;
      detail?: number;
      retryInput: string;
      retryPreviousPrompt: string | null;
    };
