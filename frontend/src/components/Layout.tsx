import { useCallback, useEffect, useState } from "react";
import { Link, NavLink, Outlet, useLocation, useNavigate } from "react-router";
import { Check, ChevronsUpDown, LogOut, Menu, MessageSquare, Plus, Search, X } from "lucide-react";
import { type DataChange } from "../api/client";
import { chooseTheme, type Theme, themes, useTheme } from "../appearance";
import { useCurrentUser, useProjects, useSignOut } from "../api/hooks";
import { useLiveState, useLiveUpdates } from "../api/live";
import { mainSections, type Section, toolSections } from "../navigation";
import { recall, remember } from "../storage";
import { currentText, useLanguage, useText } from "../text";
import { ChatPanel } from "./ChatPanel";
import { CreateProvider, useCreate } from "./CreateDialog";
import { recordTitle, useProject, useProjectId } from "./project";
import { SearchDialog } from "./SearchDialog";
import { showToast } from "./toasts";
import { Button, IconButton, MenuItem, Popover, Segmented } from "./ui";

/** Where the assistant fits beside the page; on narrower screens it would cover it, so it starts closed there. */
const WideScreen = "(min-width: 1280px)";

const isTyping = (target: EventTarget | null) =>
  target instanceof HTMLElement && (target.isContentEditable || target.matches("input, textarea, select") || target.closest("[data-dialog]") !== null);

function announce(change: DataChange) {
  const t = currentText();
  const what = `${t.action[change.action].toLowerCase()}, ${t.shell.changedCount(recordTitle(t, change.title), change.count)}`;
  showToast({ tone: "info", text: t.shell.changedByOther(change.by, what) });
}

export function Layout() {
  return (
    <CreateProvider>
      <Shell />
    </CreateProvider>
  );
}

function Shell() {
  const t = useText();
  const projectId = useProjectId();
  const create = useCreate();
  const [isSearching, setIsSearching] = useState(false);
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  const [isChatOpen, setIsChatOpen] = useState(() => window.matchMedia(WideScreen).matches && recall("chat") !== "closed");
  const location = useLocation();
  useLiveUpdates(announce);

  useEffect(() => remember("project", projectId), [projectId]);
  useEffect(() => setIsMenuOpen(false), [location.pathname]);
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.code === "KeyK") {
        event.preventDefault();
        setIsSearching(true);
      } else if (event.code === "KeyC" && !event.ctrlKey && !event.metaKey && !event.altKey && !isTyping(event.target)) {
        event.preventDefault();
        create({ kind: "expense" });
      }
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [create]);

  const openChat = () => {
    remember("chat", "open");
    setIsChatOpen(true);
  };
  const closeChat = useCallback(() => {
    remember("chat", "closed");
    setIsChatOpen(false);
  }, []);
  const closeSearch = useCallback(() => setIsSearching(false), []);
  return (
    <div className="min-h-dvh">
      <a href="#content" className="sr-only z-80 rounded bg-surface px-3 py-2 shadow-overlay focus:not-sr-only focus:fixed focus:left-2 focus:top-2">
        {t.shell.skip}
      </a>
      <header className="no-print sticky top-0 z-30 flex h-12 items-center gap-2 border-b border-line bg-surface px-3 lg:hidden">
        <IconButton label={t.shell.menu} icon={<Menu className="!h-5 !w-5" />} aria-expanded={isMenuOpen} onClick={() => setIsMenuOpen(true)} />
        <Wordmark />
        <span className="flex-1" />
        <IconButton label={t.shell.search} icon={<Search />} onClick={() => setIsSearching(true)} />
        <Button variant="primary" icon={<Plus />} aria-label={t.shell.create} onClick={() => create({ kind: "expense" })} />
      </header>

      <div className="lg:flex">
        {isMenuOpen && <div className="fixed inset-0 z-40 bg-[rgb(9_30_66/0.3)] lg:hidden" onClick={() => setIsMenuOpen(false)} />}
        <aside
          className={`no-print fixed inset-y-0 left-0 w-60 shrink-0 flex-col overflow-y-auto border-r border-line bg-surface px-3 py-3 lg:sticky lg:top-0 lg:z-20 lg:flex lg:h-dvh ${
            isMenuOpen ? "z-40 flex animate-appear shadow-overlay lg:shadow-none" : "hidden"
          }`}
        >
          <div className="flex items-center justify-between px-1 pb-3">
            <Wordmark />
            <IconButton label={t.common.close} icon={<X />} className="lg:hidden" onClick={() => setIsMenuOpen(false)} />
          </div>
          <button
            type="button"
            onClick={() => {
              setIsMenuOpen(false);
              setIsSearching(true);
            }}
            className="flex h-8 w-full shrink-0 items-center gap-2 rounded-md border border-line bg-sunken px-2.5 text-[13px] text-faint transition-colors duration-100 hover:border-field hover:text-ink"
          >
            <Search className="h-4 w-4 shrink-0" aria-hidden />
            <span className="flex-1 truncate text-left">{t.shell.search}</span>
            <kbd className="rounded border border-line bg-surface px-1 font-sans text-[11px] leading-4">Ctrl K</kbd>
          </button>
          <Button variant="primary" icon={<Plus />} className="mt-2 w-full shrink-0 max-lg:!hidden" onClick={() => create({ kind: "expense" })} title="C">
            {t.shell.create}
          </Button>
          <div className="mt-3 border-t border-line pt-2">
            <ProjectSwitcher />
          </div>
          <nav className="mt-2 flex flex-col gap-0.5">
            {mainSections.map((section) => (
              <SectionLink key={section.path} section={section} />
            ))}
          </nav>
          <span className="min-h-3 flex-1" />
          <nav className="flex flex-col gap-0.5 border-t border-line pt-2">
            {toolSections.map((section) => (
              <SectionLink key={section.path} section={section} />
            ))}
          </nav>
          <div className="mt-2 flex shrink-0 items-center gap-1 border-t border-line pt-2">
            <UserMenu />
            <span className="flex-1" />
            <LiveState />
            <LanguageButton />
          </div>
        </aside>
        <main id="content" tabIndex={-1} className={`min-w-0 flex-1 px-4 pb-20 pt-5 outline-none sm:px-6 lg:px-8 ${isChatOpen ? "xl:mr-[400px]" : ""}`}>
          <Outlet key={projectId} />
        </main>
      </div>
      {!isChatOpen && (
        <button
          type="button"
          onClick={openChat}
          className="no-print fixed bottom-4 right-4 z-20 flex h-10 items-center gap-2 rounded-full bg-brand px-4 font-medium text-on-brand shadow-overlay transition-colors duration-100 hover:bg-brand-strong"
        >
          <MessageSquare className="h-4 w-4" aria-hidden />
          {t.chat.title}
        </button>
      )}
      <ChatPanel key={projectId} isOpen={isChatOpen} onClose={closeChat} />
      {isSearching && <SearchDialog onClose={closeSearch} />}
    </div>
  );
}

function Wordmark() {
  const projectId = useProjectId();
  return (
    <Link to={`/p/${projectId}`} className="flex items-center gap-2 rounded-md px-1 text-[17px] font-semibold tracking-[-0.01em]">
      <Logo />
      BuildMore
    </Link>
  );
}

export function Logo() {
  return (
    <svg viewBox="0 0 32 32" className="h-7 w-7 shrink-0" aria-hidden>
      <rect width="32" height="32" rx="7" style={{ fill: "var(--color-brand)" }} />
      <path style={{ fill: "var(--color-on-brand)" }} d="M8 7h9v4H8zm0 6h13v4H8zm0 6h13v4H8zM5 25h22v2H5z" />
    </svg>
  );
}

function SectionLink({ section }: { section: Section }) {
  const t = useText();
  const projectId = useProjectId();
  return (
    <NavLink
      end={section.path === ""}
      to={`/p/${projectId}${section.path === "" ? "" : `/${section.path}`}`}
      className={({ isActive }) =>
        `flex h-9 items-center gap-3 rounded-md px-2.5 transition-colors duration-100 lg:h-8 ${
          isActive ? "bg-brand-tint font-medium text-brand-strong" : "text-subtle hover:bg-neutral"
        }`
      }
    >
      <section.icon className="h-4 w-4 shrink-0" aria-hidden />
      <span className="truncate">{section.label(t)}</span>
    </NavLink>
  );
}

function ProjectSwitcher() {
  const t = useText();
  const navigate = useNavigate();
  const project = useProject();
  const projects = useProjects().data ?? [];
  return (
    <Popover
      className="w-64 py-1"
      trigger={(props) => (
        <button
          type="button"
          {...props}
          title={t.shell.switchProject}
          className="flex w-[215px] items-center gap-2.5 rounded-md px-2 py-1.5 text-left transition-colors duration-100 hover:bg-neutral"
        >
          <ProjectMark name={project?.name ?? ""} />
          <span className="min-w-0 flex-1">
            <span className="block truncate font-semibold">{project?.name}</span>
            <span className="block truncate text-xs text-faint">{project?.company ?? project?.address}</span>
          </span>
          <ChevronsUpDown className="h-4 w-4 shrink-0 text-subtle" aria-hidden />
        </button>
      )}
    >
      {(close) => (
        <>
          {projects.map((option) => (
            <MenuItem
              key={option.id}
              selected={option.id === project?.id}
              icon={option.id === project?.id ? <Check className="text-brand" /> : <span className="h-4 w-4" />}
              onClick={() => {
                close();
                void navigate(`/p/${option.id}`);
              }}
            >
              {option.name}
            </MenuItem>
          ))}
          <div className="my-1 border-t border-line" />
          <MenuItem
            icon={<Plus />}
            onClick={() => {
              close();
              void navigate("/new");
            }}
          >
            {t.shell.newProject}
          </MenuItem>
        </>
      )}
    </Popover>
  );
}

function ProjectMark({ name }: { name: string }) {
  const logo = `/project-logos/${encodeURIComponent(name.trim().toLowerCase().replace(/[^\p{L}\p{N}]+/gu, "-"))}.svg`;
  const [missing, setMissing] = useState<string | null>(null);
  if (name.trim() && missing !== logo) {
    return <img src={logo} alt="" aria-hidden className="h-8 w-8 shrink-0 rounded" onError={() => setMissing(logo)} />;
  }
  return (
    <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded bg-brand-deep text-[15px] font-semibold text-white" aria-hidden>
      {name.trim().charAt(0)}
    </span>
  );
}

function LiveState() {
  const t = useText();
  const state = useLiveState();
  const text = { live: t.shell.live, connecting: t.shell.connecting, offline: t.shell.offline }[state];
  return (
    <span
      role="status"
      title={state === "offline" ? t.shell.offlineHint : t.shell.liveHint}
      className={`flex items-center gap-1.5 rounded-md px-1.5 text-[13px] ${state === "offline" ? "bg-bad-tint py-1 text-bad-ink" : "text-faint"}`}
    >
      <span className={`h-2 w-2 rounded-full ${state === "live" ? "bg-good" : state === "offline" ? "bg-bad" : "bg-field"}`} aria-hidden />
      <span className={state === "offline" ? "" : "sr-only"}>{text}</span>
    </span>
  );
}

function LanguageButton() {
  const { t, language, switchLanguage } = useLanguage();
  return (
    <button
      type="button"
      onClick={switchLanguage}
      title={t.shell.language}
      aria-label={t.shell.language}
      className="h-8 rounded-md px-2 text-[13px] font-medium text-subtle transition-colors duration-100 hover:bg-neutral"
    >
      {language === "ka" ? "EN" : "ქარ"}
    </button>
  );
}

const themeSwatch: Record<Theme, [string, string]> = {
  light: ["#ffffff", "#0c66e4"],
  night: ["#16181c", "#e6e9ee"],
  silvermoon: ["#1a1322", "#d9a93d"],
};

function ThemeChoice() {
  const t = useText();
  const theme = useTheme();
  return (
    <div className="mt-4">
      <p className="mb-1.5 text-xs text-faint">{t.shell.theme}</p>
      <Segmented
        label={t.shell.theme}
        value={theme}
        onChange={chooseTheme}
        className="w-full"
        options={themes.map((name) => ({
          value: name,
          label: (
            <>
              <span
                className="h-3 w-3 shrink-0 rounded-full border border-field"
                style={{ background: `linear-gradient(135deg, ${themeSwatch[name][0]} 50%, ${themeSwatch[name][1]} 50%)` }}
                aria-hidden
              />
              {t.shell.themes[name]}
            </>
          ),
        }))}
      />
    </div>
  );
}

function UserMenu() {
  const t = useText();
  const user = useCurrentUser().data;
  const signOut = useSignOut();
  const label = user?.name ?? user?.email ?? "";
  return (
    <Popover
      className="w-80 p-4"
      trigger={(props) => (
        <button
          type="button"
          {...props}
          title={label}
          aria-label={label}
          className="flex h-8 w-8 items-center justify-center overflow-hidden rounded-full bg-brand-deep text-[13px] font-semibold text-white"
        >
          {user?.pictureUrl ? <img src={user.pictureUrl} alt="" referrerPolicy="no-referrer" className="h-8 w-8" /> : label.trim().slice(0, 1)}
        </button>
      )}
    >
      {(close) => (
        <div>
          <p className="text-xs text-faint">{t.auth.signedInAs}</p>
          {user?.name && <p className="mt-1 font-medium text-ink">{user.name}</p>}
          <p className="break-all text-sm text-subtle">{user?.email}</p>
          <ThemeChoice />
          <div className="mt-3 flex justify-end gap-2">
            <Button variant="subtle" onClick={close}>
              {t.common.close}
            </Button>
            <Button variant="default" onClick={() => signOut.mutate()} disabled={signOut.isPending}>
              <LogOut className="h-4 w-4" aria-hidden />
              {t.auth.signOut}
            </Button>
          </div>
        </div>
      )}
    </Popover>
  );
}
