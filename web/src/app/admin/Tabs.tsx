"use client";

import { useState } from "react";
import type { Data } from "./api";
import type { Run } from "./Admin";
import { dateOf, ago } from "@/lib/format";
import { TUTOR_INSTRUCTIONS } from "@/content/tutor";

const STATUS_LABEL: Record<string, string> = { not_started: "Not started", studying: "Studying", done: "Done", revise: "Revise" };
const STATUS_CLASS: Record<string, string> = {
  not_started: "border-rule-strong bg-transparent",
  studying: "border-saffron bg-saffron/25",
  done: "border-leaf bg-leaf",
  revise: "border-gold bg-gold/40",
};

// ------------------------------------------------------------------ syllabus

export function SyllabusTab({ data, run }: { data: Data; run: Run }) {
  const [open, setOpen] = useState<string | null>(null);
  const [newCh, setNewCh] = useState<{ subjectId: string; title: string }>({ subjectId: "", title: "" });
  return (
    <div className="space-y-4">
      <p className="max-w-3xl text-sm text-ink-2">
        ICSE Class X 2027 chapters, preloaded from the CISCE syllabus and the 2027 prescribed-books list. The tutor maps every sample-paper question to these chapters. Each square is a chapter; tap a subject to edit it.
      </p>
      <div className="flex flex-wrap gap-4 text-xs text-ink-2">
        {Object.entries(STATUS_LABEL).map(([k, v]) => (
          <span key={k} className="flex items-center gap-1.5">
            <span className={`inline-block h-3 w-3 rounded-[3px] border ${STATUS_CLASS[k]}`} />
            {v}
          </span>
        ))}
      </div>
      {data.subjects.map((s) => {
        const cs = s.chapters.filter((c) => c.enabled);
        const done = cs.filter((c) => c.status === "done").length;
        const isOpen = open === s.id;
        return (
          <section key={s.id} className="card">
            <button className="flex w-full flex-wrap items-center gap-x-5 gap-y-2 px-5 py-4 text-left" onClick={() => setOpen(isOpen ? null : s.id)} aria-expanded={isOpen}>
              <span className="min-w-48 flex-1">
                <span className="font-serif text-lg">{s.name}</span>
                <span className="ml-2 text-sm text-ink-3">{s.examAt ? dateOf(s.examAt) : "no date"}</span>
              </span>
              <span className="flex flex-wrap gap-1" aria-hidden>
                {cs.map((c) => (
                  <span key={c.id} title={`${c.title}: ${STATUS_LABEL[c.status]}`} className={`inline-block h-3.5 w-3.5 rounded-[3px] border ${STATUS_CLASS[c.status]}`} />
                ))}
              </span>
              <span className="num w-20 text-right text-sm text-ink-2">
                {done}/{cs.length} done
              </span>
            </button>
            {isOpen && (
              <div className="border-t border-rule">
                <table className="w-full text-sm">
                  <thead className="text-left text-ink-3">
                    <tr className="border-b border-rule">
                      <th className="px-5 py-2 font-medium">Chapter</th>
                      <th className="hidden px-2 py-2 font-medium sm:table-cell">Qs</th>
                      <th className="hidden px-2 py-2 font-medium sm:table-cell">Notes</th>
                      <th className="hidden px-2 py-2 font-medium md:table-cell">Notebook</th>
                      <th className="px-2 py-2 font-medium">Status</th>
                      <th className="px-5 py-2 font-medium">In use</th>
                    </tr>
                  </thead>
                  <tbody>
                    {s.chapters.map((c) => (
                      <tr key={c.id} className={`border-b border-rule last:border-0 ${c.enabled ? "" : "opacity-50"}`}>
                        <td className="px-5 py-2">
                          {c.section && <span className="block text-xs text-ink-3">{c.section}</span>}
                          {c.title}
                          {c.caveat && <span className="mt-0.5 block text-xs text-saffron">{c.caveat}</span>}
                        </td>
                        <td className="num hidden px-2 py-2 sm:table-cell">{c.questions}</td>
                        <td className="num hidden px-2 py-2 sm:table-cell">{c.notes}</td>
                        <td className="hidden px-2 py-2 text-xs text-ink-2 md:table-cell">
                          {c.notebook}
                          <input
                            aria-label="Pages reserved"
                            type="number"
                            min={1}
                            max={40}
                            defaultValue={c.notePages}
                            className="field num ml-2 inline-block w-14 px-1.5 py-0.5 text-xs"
                            onBlur={(e) => Number(e.target.value) !== c.notePages && run("chapter", { chapterId: c.id, patch: { notePages: Number(e.target.value) } })}
                          />
                        </td>
                        <td className="px-2 py-2">
                          <select className="field px-1.5 py-1 text-xs" value={c.status} onChange={(e) => run("chapter", { chapterId: c.id, patch: { status: e.target.value } })}>
                            {Object.entries(STATUS_LABEL).map(([k, v]) => (
                              <option key={k} value={k}>
                                {v}
                              </option>
                            ))}
                          </select>
                        </td>
                        <td className="px-5 py-2">
                          <input type="checkbox" checked={c.enabled} onChange={(e) => run("chapter", { chapterId: c.id, patch: { enabled: e.target.checked } })} aria-label={`Use ${c.title}`} />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
                <form
                  className="flex flex-col gap-2 border-t border-rule px-5 py-3 sm:flex-row"
                  onSubmit={async (e) => {
                    e.preventDefault();
                    if (await run("add_chapter", { subjectId: s.id, title: newCh.title })) setNewCh({ subjectId: "", title: "" });
                  }}
                >
                  <input className="field flex-1" placeholder="Add a chapter the school teaches" value={newCh.subjectId === s.id ? newCh.title : ""} onChange={(e) => setNewCh({ subjectId: s.id, title: e.target.value })} />
                  <button className="btn" disabled={newCh.subjectId !== s.id || !newCh.title.trim()}>
                    Add
                  </button>
                </form>
              </div>
            )}
          </section>
        );
      })}
    </div>
  );
}

// ------------------------------------------------------------------ notebooks

export function NotebooksTab({ data }: { data: Data }) {
  const nb = data.notebook;
  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <section className="card p-5">
        <h2 className="font-serif text-lg">Notes notebook (spiral)</h2>
        <p className="mt-1 text-sm text-ink-2">
          Each chapter starts on its own heading page, with pages kept free below it. All enabled chapters need <span className="num font-semibold text-ink">{nb.totalPages}</span> pages, which is{" "}
          <span className="num font-semibold text-ink">
            {nb.books} notebook{nb.books > 1 ? "s" : ""}
          </span>{" "}
          of {nb.perBook} pages. Change pages per chapter in Syllabus, or the notebook size in Settings.
        </p>
        <div className="mt-4 max-h-[60vh] overflow-y-auto">
          {data.subjects.map((s) => (
            <div key={s.id} className="mb-4">
              <h3 className="eyebrow mb-1">{s.name}</h3>
              <ul className="text-sm">
                {s.chapters
                  .filter((c) => c.enabled)
                  .map((c) => (
                    <li key={c.id} className="flex justify-between gap-3 border-b border-rule py-1">
                      <span>{c.title}</span>
                      <span className="num shrink-0 text-ink-2">{c.notebook}</span>
                    </li>
                  ))}
              </ul>
            </div>
          ))}
        </div>
      </section>

      <div className="space-y-6">
        <section className="card p-5">
          <h2 className="font-serif text-lg">Repeated concepts</h2>
          <p className="mt-1 text-sm text-ink-2">Notes that more than one question needed. These are the ones to revise first.</p>
          <ul className="mt-3 divide-y divide-rule text-sm">
            {data.topNotes.map((n) => (
              <li key={n.id} className="flex items-baseline gap-3 py-2">
                <span className="num w-12 shrink-0 font-semibold text-gold">★×{n.stars}</span>
                <span className="flex-1">
                  {n.concept}
                  <span className="block text-xs text-ink-3">{n.chapter}</span>
                </span>
              </li>
            ))}
            {data.topNotes.length === 0 && <li className="py-3 text-ink-3">No repeats yet. They appear as the tutor links more questions to the same note.</li>}
          </ul>
        </section>

        <section className="card p-5">
          <h2 className="font-serif text-lg">Latest notes</h2>
          <ul className="mt-3 space-y-3 text-sm">
            {data.recentNotes.map((n) => (
              <li key={n.id} className="ruled rounded-md border border-rule pl-10 pr-3">
                <p className="font-medium">
                  {n.concept} {n.stars > 1 && <span className="num text-gold">★×{n.stars}</span>}
                </p>
                <p className="whitespace-pre-line text-ink-2">{n.body}</p>
                <p className="text-xs text-ink-3">
                  {n.chapter} · {ago(n.updatedAt)}
                </p>
              </li>
            ))}
            {data.recentNotes.length === 0 && <li className="text-ink-3">No notes yet.</li>}
          </ul>
        </section>

        <section className="card p-5">
          <h2 className="font-serif text-lg">Exam Answers notebook</h2>
          <ul className="mt-3 divide-y divide-rule text-sm">
            {data.answers.map((a) => (
              <li key={a.id} className="py-2">
                <p className="font-medium">
                  {a.paper} · {a.label}
                  {a.marksAwarded != null && a.marksTotal ? <span className="num ml-2 text-leaf">{a.marksAwarded}/{a.marksTotal}</span> : null}
                  {!a.written && <span className="ml-2 text-xs text-saffron">not written yet</span>}
                </p>
                <p className="text-ink-2">{a.feedback}</p>
              </li>
            ))}
            {data.answers.length === 0 && <li className="py-3 text-ink-3">No answers recorded yet.</li>}
          </ul>
        </section>
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ papers

export function PapersTab({ data }: { data: Data }) {
  const name = (id: string) => data.subjects.find((s) => s.id === id)?.name ?? id;
  return (
    <section className="card overflow-hidden">
      <h2 className="border-b border-rule px-5 py-3 font-serif text-lg">Sample papers</h2>
      <table className="w-full text-sm">
        <thead className="text-left text-ink-3">
          <tr className="border-b border-rule">
            <th className="px-5 py-2 font-medium">Paper</th>
            <th className="px-2 py-2 font-medium">Subject</th>
            <th className="px-2 py-2 font-medium">Questions</th>
            <th className="hidden px-5 py-2 font-medium sm:table-cell">Added</th>
          </tr>
        </thead>
        <tbody>
          {data.papers.map((p) => (
            <tr key={p.id} className="border-b border-rule last:border-0">
              <td className="px-5 py-2">
                {p.title}
                {p.source && <span className="block text-xs text-ink-3">{p.source}</span>}
              </td>
              <td className="px-2 py-2">{name(p.subjectId)}</td>
              <td className="num px-2 py-2">{p.questions}</td>
              <td className="hidden px-5 py-2 text-ink-2 sm:table-cell">{dateOf(p.createdAt)}</td>
            </tr>
          ))}
          {data.papers.length === 0 && (
            <tr>
              <td className="px-5 py-6 text-ink-3" colSpan={4}>
                No papers yet. They appear when the student sends one to the tutor.
              </td>
            </tr>
          )}
        </tbody>
      </table>
    </section>
  );
}

// ------------------------------------------------------------------ photos

export function PhotosTab({ data }: { data: Data }) {
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      {data.proofs.map((p) => (
        <figure key={p.id} className="card overflow-hidden">
          {p.url ? (
            <a href={`/api/admin/photo?ref=${encodeURIComponent(p.url)}`} target="_blank" rel="noreferrer">
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={`/api/admin/photo?ref=${encodeURIComponent(p.url)}`} alt={`Notebook photo, session ${p.slot}`} className="aspect-[4/3] w-full bg-sheet-2 object-cover" loading="lazy" />
            </a>
          ) : (
            <div className="flex aspect-[4/3] items-center justify-center bg-sheet-2 px-6 text-center text-sm text-ink-3">{p.kind === "tutor" ? "Checked by the tutor in the chat" : "Accepted by guardian"}</div>
          )}
          <figcaption className="p-4 text-sm">
            <p className="font-medium">
              {dateOf(`${p.day}T12:00:00+05:30`)} · session {p.slot}
            </p>
            {p.summary && <p className="mt-1 text-ink-2">{p.summary}</p>}
          </figcaption>
        </figure>
      ))}
      {data.proofs.length === 0 && <p className="text-ink-3">No notebook photos yet.</p>}
    </div>
  );
}

// ------------------------------------------------------------------ settings

export function SettingsTab({ data, run }: { data: Data; run: Run }) {
  const [rules, setRules] = useState(data.rules);
  const [code, setCode] = useState<string | null>(null);
  const [copied, setCopied] = useState<string | null>(null);
  const copy = async (k: string, v: string) => {
    await navigator.clipboard.writeText(v).catch(() => {});
    setCopied(k);
    setTimeout(() => setCopied(null), 2000);
  };
  const num = (k: keyof typeof rules, label: string, unit = "min") => (
    <label className="block text-sm">
      <span className="text-ink-2">{label}</span>
      <span className="mt-1 flex items-center gap-2">
        <input type="number" min={0} className="field num w-24" value={rules[k] as number} onChange={(e) => setRules({ ...rules, [k]: Number(e.target.value) })} />
        <span className="text-ink-3">{unit}</span>
      </span>
    </label>
  );
  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <section className="card p-5">
        <h2 className="font-serif text-lg">Study day rules</h2>
        <form
          className="mt-4 space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            void run("save_rules", { rules });
          }}
        >
          <label className="block text-sm">
            <span className="text-ink-2">Student’s first name (for the greeting)</span>
            <input className="field mt-1" value={rules.studentName} onChange={(e) => setRules({ ...rules, studentName: e.target.value })} />
          </label>
          <div className="grid grid-cols-2 gap-4">
            {num("sessionMinutes", "Core session length")}
            {num("coreSessions", "Core sessions a day", "")}
            {num("addOnMinutes", "Add-on session length")}
            {num("breakEveryMinutes", "One break earned every")}
            {num("breaksPerDay", "Breaks a day (incl. meal)", "")}
            {num("shortBreakMinutes", "Short break")}
            {num("mealBreakMinutes", "Meal break")}
            {num("quickBreakMinutes", "Quick break")}
            {num("quickBreaksPerDay", "Quick breaks a day", "")}
            {num("notebookPages", "Pages in one Notes notebook", "pages")}
          </div>
          <label className="block text-sm">
            <span className="text-ink-2">Pledge shown before every session</span>
            <textarea className="field mt-1 min-h-28" value={rules.pledge} onChange={(e) => setRules({ ...rules, pledge: e.target.value })} />
          </label>
          <label className="block text-sm">
            <span className="text-ink-2">Apps closed on the laptop during a session</span>
            <textarea
              className="field mt-1 min-h-24 font-mono text-[13px]"
              value={Array.isArray(rules.blockedApps) ? rules.blockedApps.join("\n") : String(rules.blockedApps ?? "")}
              onChange={(e) => setRules({ ...rules, blockedApps: e.target.value.split("\n") })}
            />
            <span className="mt-1 block text-xs text-ink-3">
              One Windows process name per line, as Task Manager’s Details tab shows it, without .exe. Closed from the pledge until a break; ChatGPT is never closed.
            </span>
          </label>
          <button className="btn btn-primary">Save rules</button>
        </form>
      </section>

      <div className="space-y-6">
        <section className="card p-5">
          <h2 className="font-serif text-lg">Study laptop</h2>
          <p className="mt-1 text-sm text-ink-2">
            On the laptop, open <span className="font-medium text-ink">{data.connect.deskUrl}</span> in Edge or Chrome, install it from the browser menu (Apps → Install), then enter a pairing code.
          </p>
          <div className="mt-3 flex items-center gap-3">
            <button className="btn" onClick={async () => setCode(((await run("pair_code")) as { code?: string } | null)?.code ?? null)}>
              Pair a laptop
            </button>
            {code && (
              <span className="num font-serif text-3xl tracking-[0.25em]" aria-label="Pairing code">
                {code}
              </span>
            )}
          </div>
          {code && <p className="mt-1 text-xs text-ink-3">Valid for 10 minutes, one use.</p>}
          <ul className="mt-4 divide-y divide-rule text-sm">
            {data.devices.map((d) => (
              <li key={d.id} className="flex items-center justify-between gap-3 py-2">
                <span>
                  {d.name} {d.revoked && <span className="text-xs text-ink-3">(removed)</span>}
                  <span className="block text-xs text-ink-3">Last seen {d.lastSeenAt ? ago(d.lastSeenAt) : "never"}</span>
                </span>
                {!d.revoked && (
                  <button className="btn btn-quiet px-2 py-1 text-xs" onClick={() => confirm(`Remove ${d.name}?`) && run("revoke_device", { deviceId: d.id })}>
                    Remove
                  </button>
                )}
              </li>
            ))}
          </ul>
        </section>

        <section className="card p-5">
          <h2 className="font-serif text-lg">Connect the AI tutor</h2>
          <p className="mt-1 text-sm text-ink-2">Add this URL as a custom connector (remote MCP server, no authentication) in the tutor app, then paste the instructions into the project the student uses. Keep the URL private: it is the key.</p>
          {data.connect.mcpUrl ? (
            <div className="mt-3 flex gap-2">
              <input readOnly className="field num flex-1 text-xs" value={data.connect.mcpUrl} onFocus={(e) => e.target.select()} />
              <button className="btn" onClick={() => copy("url", data.connect.mcpUrl!)}>
                {copied === "url" ? "Copied" : "Copy"}
              </button>
            </div>
          ) : (
            <p className="mt-3 text-sm text-alarm">MCP_KEY is not set (24+ characters). Set it in the Vercel environment variables.</p>
          )}
          <div className="mt-4">
            <div className="flex items-center justify-between">
              <span className="eyebrow">Tutor instructions</span>
              <button className="btn btn-quiet px-2 py-1 text-xs" onClick={() => copy("ins", TUTOR_INSTRUCTIONS)}>
                {copied === "ins" ? "Copied" : "Copy"}
              </button>
            </div>
            <pre className="mt-2 max-h-56 overflow-y-auto whitespace-pre-wrap rounded-md border border-rule bg-sheet-2 p-3 text-xs leading-relaxed text-ink-2">{TUTOR_INSTRUCTIONS}</pre>
          </div>
        </section>

        <section className="card p-5 text-sm">
          <h2 className="font-serif text-lg">System</h2>
          <dl className="mt-3 grid grid-cols-[auto_1fr] gap-x-6 gap-y-1.5">
            <dt className="text-ink-3">Database</dt>
            <dd>{data.connect.storage}</dd>
            <dt className="text-ink-3">Photos</dt>
            <dd>{data.connect.photos}</dd>
            <dt className="text-ink-3">Phone alerts</dt>
            <dd>{data.connect.phonePush ? "On (ntfy)" : "Off. Set NTFY_TOPIC to get alerts on your phone."}</dd>
          </dl>
        </section>
      </div>
    </div>
  );
}
