import { Logo } from "../components/Layout";
import { useLanguage } from "../text";

export function PrivacyPage() {
  const { t, switchLanguage } = useLanguage();
  return (
    <main className="min-h-dvh bg-sunken px-4 py-10">
      <article className="mx-auto max-w-[680px] rounded-lg border border-line bg-surface px-6 py-8 shadow-sm">
        <div className="flex items-center justify-between gap-4">
          <div className="flex items-center gap-2.5 text-lg font-semibold text-ink">
            <Logo />
            BuildMore
          </div>
          <button type="button" onClick={switchLanguage} className="text-sm text-brand hover:underline">
            {t.privacy.switchTo}
          </button>
        </div>
        <h1 className="mt-6 text-2xl font-semibold text-ink">{t.privacy.title}</h1>
        <p className="mt-1 text-sm text-subtle">{t.privacy.updated}</p>
        {t.privacy.sections.map((section) => (
          <section key={section.heading} className="mt-6">
            <h2 className="font-semibold text-ink">{section.heading}</h2>
            <p className="mt-1.5 leading-relaxed text-ink">{section.body}</p>
          </section>
        ))}
      </article>
    </main>
  );
}
