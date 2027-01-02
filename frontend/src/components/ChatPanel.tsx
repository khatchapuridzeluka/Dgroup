import { type KeyboardEvent, useEffect, useRef, useState } from "react";
import { ArrowUp, Calculator, SquarePen, X } from "lucide-react";
import { Link } from "react-router";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import type { ChatMessage } from "../api/client";
import { useChat } from "../api/chat";
import { errorText, useText } from "../text";
import { mainSections } from "../navigation";
import { useProject, useProjectId } from "./project";
import { DraftCard } from "./DraftCard";
import { IconButton, Loading } from "./ui";

const MaxLength = 8_000;

/** The assistant beside the page. It stays mounted while it is closed, so a question that is on its way is not lost. */
export function ChatPanel({ isOpen, onClose }: { isOpen: boolean; onClose: () => void }) {
  const t = useText();
  const project = useProject();
  const { messages, isLoading, isGone, ask, startNew } = useChat(useProjectId());
  const [text, setText] = useState("");
  const end = useRef<HTMLDivElement>(null);
  const input = useRef<HTMLTextAreaElement>(null);
  const isWaiting = ask.isPending;

  const wasOpen = useRef(isOpen);
  useEffect(() => {
    if (isOpen && !wasOpen.current) {
      input.current?.focus();
    }
    wasOpen.current = isOpen;
  }, [isOpen]);
  useEffect(() => {
    if (isGone) {
      startNew();
    }
  }, [isGone]);
  useEffect(() => {
    void end.current?.scrollIntoView({ block: "end" });
  }, [messages.length, isWaiting, ask.isError, isOpen]);

  const send = (question: string) => {
    const asked = question.trim();
    if (asked === "" || isWaiting || isLoading) {
      return;
    }
    setText("");
    ask.mutate(asked, { onError: () => setText((typed) => (typed === "" ? asked : typed)) });
  };
  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      send(text);
    }
  };
  const isEmpty = messages.length === 0 && !isWaiting && !ask.isError && !isLoading;

  return (
    <aside
      aria-label={t.chat.title}
      onKeyDown={(event) => event.key === "Escape" && onClose()}
      className={`no-print fixed inset-y-0 right-0 z-30 w-full flex-col border-l border-line bg-surface sm:w-[400px] max-xl:shadow-overlay ${isOpen ? "flex" : "hidden"}`}
    >
      <div className="flex items-center gap-1 border-b border-line py-2.5 pl-4 pr-2">
        <div className="min-w-0 flex-1">
          <h2 className="text-base font-semibold leading-5">{t.chat.title}</h2>
          <div className="truncate text-xs text-faint">{project?.name}</div>
        </div>
        <IconButton label={t.chat.startNew} icon={<SquarePen />} disabled={isWaiting || messages.length === 0} onClick={startNew} />
        <IconButton label={t.common.close} icon={<X />} onClick={onClose} />
      </div>

      <div className="min-h-0 flex-1 overflow-y-auto px-4 py-4">
        {isLoading && <Loading rows={4} />}
        {isEmpty && (
          <div className="flex flex-col gap-3">
            <p className="text-subtle">{t.chat.intro}</p>
            <div className="flex flex-col items-start gap-2">
              {t.chat.examples.map((example) => (
                <button key={example} type="button" onClick={() => send(example)} className="rounded-md border border-line px-3 py-1.5 text-left transition-colors duration-100 hover:bg-neutral">
                  {example}
                </button>
              ))}
            </div>
          </div>
        )}
        <div className="flex flex-col gap-4" aria-live="polite">
          {messages.map((message) => (
            <Message key={message.id} message={message} isWaiting={isWaiting} />
          ))}
          {isWaiting && (
            <>
              <Question text={ask.variables} />
              <p className="animate-pulse text-faint">{t.chat.waiting}</p>
            </>
          )}
          {ask.isError && !isWaiting && <p className="rounded-md bg-bad-tint px-3 py-2 text-bad-ink">{errorText(t, ask.error)}</p>}
        </div>
        <div ref={end} />
      </div>

      <form
        className="border-t border-line p-3"
        onSubmit={(event) => {
          event.preventDefault();
          send(text);
        }}
      >
        <div className="flex items-end gap-2 rounded-md border border-field p-1.5 focus-within:outline-2 focus-within:-outline-offset-1 focus-within:outline-focus">
          <textarea
            ref={input}
            rows={2}
            value={text}
            maxLength={MaxLength}
            aria-label={t.chat.placeholder}
            placeholder={t.chat.placeholder}
            onChange={(event) => setText(event.target.value)}
            onKeyDown={onKeyDown}
            className="field-sizing-content max-h-40 min-h-10 flex-1 resize-none bg-transparent px-1.5 py-0.5 !outline-none placeholder:text-faint"
          />
          <button
            type="submit"
            aria-label={t.chat.send}
            title={t.chat.send}
            disabled={text.trim() === "" || isWaiting}
            className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md bg-brand text-on-brand transition-colors duration-100 hover:bg-brand-strong disabled:bg-neutral disabled:text-field"
          >
            <ArrowUp className="h-4 w-4" aria-hidden />
          </button>
        </div>
        <p className="mt-1.5 text-xs text-faint">{t.chat.note}</p>
      </form>
    </aside>
  );
}

function Message({ message, isWaiting }: { message: ChatMessage; isWaiting: boolean }) {
  return message.role === "User" ? (
    <Question text={message.text} />
  ) : (
    <div>
      <Answer text={message.text} />
      {message.drafts.map((draft) => (
        <DraftCard key={draft.id} draft={draft} isLocked={isWaiting} />
      ))}
      <Sources message={message} />
    </div>
  );
}

function Sources({ message }: { message: ChatMessage }) {
  const t = useText();
  const projectId = useProjectId();
  const calculated = message.tools.includes("calculate");
  if (message.links.length === 0 && !calculated) {
    return null;
  }

  return (
    <div className="mt-2 flex flex-wrap items-center gap-1.5 text-xs">
      {message.links.length > 0 && <span className="text-faint">{t.chat.basedOn}</span>}
      {message.links.map((link) => {
        const path = link.page === "overview" ? "" : link.page;
        const section = mainSections.find((s) => s.path === path);
        if (!section) {
          return null;
        }

        const Icon = section.icon;
        const to = `/p/${projectId}${path ? `/${path}` : ""}${link.query ? `?${link.query}` : ""}`;
        return (
          <Link
            key={`${link.page}?${link.query ?? ""}`}
            to={to}
            className="inline-flex items-center gap-1 rounded border border-line px-1.5 py-0.5 text-subtle hover:border-brand hover:text-brand"
          >
            <Icon className="h-3.5 w-3.5" aria-hidden />
            {section.label(t)}
          </Link>
        );
      })}
      {calculated && (
        <span className="inline-flex items-center gap-1 text-faint">
          <Calculator className="h-3.5 w-3.5" aria-hidden />
          {t.chat.calculated}
        </span>
      )}
    </div>
  );
}

function Answer({ text }: { text: string }) {
  return (
    <div className="answer">
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        disallowedElements={["img"]}
        components={{
          a: ({ href, children }) => (
            <a href={href} target="_blank" rel="noreferrer">
              {children}
            </a>
          ),
          table: ({ children }) => (
            <div className="overflow-x-auto">
              <table>{children}</table>
            </div>
          ),
        }}
      >
        {text}
      </ReactMarkdown>
    </div>
  );
}

function Question({ text }: { text: string }) {
  return <p className="max-w-[88%] self-end whitespace-pre-wrap break-words rounded-lg bg-brand-tint px-3 py-2">{text}</p>;
}
