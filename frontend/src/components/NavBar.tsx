import { Button, Tabs } from "@heroui/react";
import { Copy, History, Minus, PenLine, Settings, Sparkles, Square, SquarePen, X, type LucideIcon } from "lucide-react";
import { useLanguage, type TextKey } from "../i18n";
import { bridge } from "../bridge";

export type View = "chat" | "history" | "settings";

const NAV_ITEMS: { id: View; label: TextKey; icon: LucideIcon }[] = [
  { id: "chat", label: "optimize", icon: PenLine },
  { id: "history", label: "history", icon: History },
  { id: "settings", label: "settings", icon: Settings }
];

interface NavBarProps {
  view: View;
  onNavigate: (view: View) => void;
  onNewChat: () => void;
  isRunning: boolean;
  isLoading: boolean;
  installing: boolean;
  isMaximized: boolean;
}

/** Replaces the Windows title bar: free areas drag the window (see .app-drag). */
export function NavBar({ view, onNavigate, onNewChat, isRunning, isLoading, installing, isMaximized }: NavBarProps) {
  const { t } = useLanguage();
  return (
    <header className={`flex h-14 shrink-0 items-center gap-2 bg-background ps-3 select-none ${bridge.hasWindowControls ? "app-drag" : "pe-3"}`}>
      <Sparkles size={18} className="mx-1 shrink-0 text-accent max-[419px]:hidden" aria-hidden="true" />

      <Tabs selectedKey={view} onSelectionChange={(key) => onNavigate(String(key) as View)} className="no-drag min-w-0">
        <Tabs.ListContainer>
          <Tabs.List aria-label={t.navigation}>
            {NAV_ITEMS.map(({ id, label, icon: Icon }) => (
              <Tabs.Tab key={id} id={id} aria-label={t[label]} isDisabled={installing || (id === "settings" && isLoading)} className="gap-2">
                <Icon size={15} className="shrink-0" aria-hidden="true" />
                <span className="max-[599px]:hidden">{t[label]}</span>
                {id === "chat" && isRunning && view !== "chat" ? (
                  <span className="size-1.5 shrink-0 animate-pulse rounded-full bg-accent" aria-hidden="true" />
                ) : null}
                <Tabs.Indicator />
              </Tabs.Tab>
            ))}
          </Tabs.List>
        </Tabs.ListContainer>
      </Tabs>

      <Button
        size="sm"
        variant="ghost"
        isIconOnly
        className="no-drag ms-auto shrink-0"
        isDisabled={installing}
        aria-label={t.newChat}
        onPress={onNewChat}
      >
        <SquarePen size={16} aria-hidden="true" />
      </Button>

      {bridge.hasWindowControls && (
        <div className="no-drag flex h-full shrink-0">
          <button type="button" className="window-button" aria-label={t.minimize} onClick={() => void bridge.windowAction("minimize")}>
            <Minus size={15} aria-hidden="true" />
          </button>
          <button
            type="button"
            className="window-button"
            aria-label={isMaximized ? t.restore : t.maximize}
            onClick={() => void bridge.windowAction("toggleMaximize")}
          >
            {isMaximized ? (
              <Copy size={13} className="-scale-x-100" aria-hidden="true" />
            ) : (
              <Square size={12} aria-hidden="true" />
            )}
          </button>
          <button
            type="button"
            className="window-button window-button-close"
            disabled={installing}
            aria-label={t.close}
            onClick={() => void bridge.windowAction("close")}
          >
            <X size={16} aria-hidden="true" />
          </button>
        </div>
      )}
    </header>
  );
}
