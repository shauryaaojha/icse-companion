"use client";

import { useCallback, useEffect, useState } from "react";
import { post, type Data, type Live } from "./api";
import { clock, minutes, timeOf, ago, dateOf } from "@/lib/format";
import { NotebooksTab, PapersTab, PhotosTab, SettingsTab, SyllabusTab } from "./Tabs";

const TABS = ["Live", "Syllabus", "Notebooks", "Papers", "Photos", "Settings"] as const;
type Tab = (typeof TABS)[number];

export default function Admin() {
  const [authed, setAuthed] = useState<boolean | null>(null);
  const [live, setLive] = useState<Live | null>(null);
  const [data, setData] = useState<Data | null>(null);
  const [fetchedAt, setFetchedAt] = useState(0);
  const [now, setNow] = useState(() => Date.now());
  const [tab, setTab] = useState<Tab>("Live");
  const [toast, setToast] = useState<string | null>(null);

  const loadLive = useCallback(async () => {
    const res = await fetch("/api/admin/live", { cache: "no-store" }).catch(() => null);
    if (!res) return;
    if (res.status === 401) return setAuthed(false);
    setAuthed(true);
    setLive(await res.json());
    setFetchedAt(Date.now());
  }, []);
  const loadData = useCallback(async () => {
    const res = await fetch("/api/admin/data", { cache: "no-store" }).catch(() => null);
    if (res?.ok) setData(await res.json());
  }, []);

  useEffect(() => {
    // Data fetching: state is set after the response arrives.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadLive();
    const id = setInterval(() => document.visibilityState === "visible" && void loadLive(), 5000);
    return () => clearInterval(id);
  }, [loadLive]);
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect
    if (authed) void loadData();
  }, [authed, tab, loadData]);
  useEffect(() => {
    const id = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(id);
  }, []);
  useEffect(() => {
    if (!toast) return;
    const id = setTimeout(() => setToast(null), 5000);
    return () => clearTimeout(id);
  }, [toast]);

  const run = useCallback(
    async (action: string, body: Record<string, unknown> = {}) => {
      try {
        const r = await post(action, body);
        if (typeof r.message === "string") setToast(r.message);
        await Promise.all([loadLive(), loadData()]);
        return r;
      } catch (e) {
        setToast(e instanceof Error ? e.message : "That did not work.");
        return null;
      }
    },
    [loadLive, loadData],
  );

  if (authed === false) return <Login onIn={() => void loadLive()} />;
  if (!live) return <main className="min-h-dvh bg-paper" />;

  return (
    <main className="min-h-dvh bg-paper">
      <header className="sticky top-0 z-10 border-b border-rule bg-paper/95 backdrop-blur-sm">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-6 px-4 sm:flex-nowrap sm:px-8">
          <span className="py-3 font-serif text-xl">
            abhyās<span className="text-saffron">.</span>
          </span>
          <nav className="-mx-4 -mb-px order-last flex w-[calc(100%+2rem)] gap-1 overflow-x-auto px-4 sm:order-none sm:mx-0 sm:w-auto sm:flex-1 sm:px-0" aria-label="Sections">
            {TABS.map((t) => (
              <button
                key={t}
                onClick={() => setTab(t)}
                className={`shrink-0 border-b-2 px-3 py-3.5 text-sm font-medium ${tab === t ? "border-saffron text-ink" : "border-transparent text-ink-3 hover:text-ink"}`}
                aria-current={tab === t ? "page" : undefined}
              >
                {t}
                {t === "Live" && live.desk.pendingBreak && <span className="ml-1.5 inline-block h-2 w-2 rounded-full bg-saffron align-middle" />}
              </button>
            ))}
          </nav>
          <a href="/guide" className="ml-auto text-xs text-ink-3 hover:text-ink">
            Guide
          </a>
          <button
            className="btn btn-quiet px-2 py-1 text-xs"
            onClick={async () => {
              await fetch("/api/admin/login", { method: "DELETE" });
              setAuthed(false);
            }}
          >
            Sign out
          </button>
        </div>
      </header>

      <div className="mx-auto max-w-6xl px-4 py-6 sm:px-8 sm:py-8">
        {tab === "Live" && <LiveTab live={live} data={data} now={now} drift={now - fetchedAt} run={run} />}
        {tab !== "Live" && !data && <p className="text-ink-3">Loading…</p>}
        {tab === "Syllabus" && data && <SyllabusTab data={data} run={run} />}
        {tab === "Notebooks" && data && <NotebooksTab data={data} />}
        {tab === "Papers" && data && <PapersTab data={data} />}
        {tab === "Photos" && data && <PhotosTab data={data} />}
        {tab === "Settings" && data && <SettingsTab data={data} run={run} />}
      </div>
      {toast && (
        <p className="fade-in fixed inset-x-4 bottom-4 z-20 mx-auto max-w-md rounded-md border border-rule-strong bg-sheet px-4 py-2.5 text-sm shadow-sm" role="status">
          {toast}
        </p>
      )}
    </main>
  );
}

export type Run = (action: string, body?: Record<string, unknown>) => Promise<Record<string, unknown> | null>;

// ------------------------------------------------------------------ login

function Login({ onIn }: { onIn: () => void }) {
  const [pw, setPw] = useState("");
  const [err, setErr] = useState<string | null>(null);
  return (
    <main className="lamp flex min-h-dvh items-center justify-center px-4">
      <form
        className="card w-full max-w-sm p-6 sm:p-8"
        onSubmit={async (e) => {
          e.preventDefault();
          const res = await fetch("/api/admin/login", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ password: pw }) });
          if (res.ok) onIn();
          else setErr(((await res.json().catch(() => ({}))) as { message?: string }).message ?? "Wrong password.");
        }}
      >
        <span className="font-serif text-xl">
          abhyās<span className="text-saffron">.</span>
        </span>
        <h1 className="mt-6 font-serif text-2xl">Guardian console</h1>
        <label className="mt-6 block text-sm font-medium">
          Password
          <input type="password" className="field mt-1.5" value={pw} onChange={(e) => setPw(e.target.value)} autoFocus autoComplete="current-password" />
        </label>
        {err && <p className="mt-3 text-sm text-alarm">{err}</p>}
        <button className="btn btn-primary mt-6 w-full">Sign in</button>
      </form>
    </main>
  );
}

// ------------------------------------------------------------------ live

function LiveTab({ live, data, now, drift, run }: { live: Live; data: Data | null; now: number; drift: number; run: Run }) {
  const d = live.desk;
  const s = d.session;
  const t = d.today;
  const focusMs = s ? s.focusElapsedMs + (s.focusRunning ? drift : 0) : 0;
  const b = d.activeBreak;
  const breakLeft = b?.startedAt ? b.plannedMinutes * 60_000 - (now - new Date(b.startedAt).getTime()) : 0;

  let headline = "Not studying right now";
  let detail = t.sessions.length ? `${t.coreDone} of ${t.coreSessions} sessions done today.` : "No session yet today.";
  let tone = "text-ink";
  if (b) {
    headline = breakLeft >= 0 ? `On a ${b.kind} break · ${clock(breakLeft, false)} left` : `Break overrun by ${minutes(-breakLeft)}`;
    detail = s ? `Session ${s.slot} is paused at ${minutes(focusMs)}.` : "Between sessions.";
    tone = breakLeft >= 0 ? "text-ink" : "text-alarm";
  } else if (s?.state === "pledge") {
    headline = "Session opened, waiting for the pledge";
    detail = `${s.subject ?? "General study"} · session ${s.slot}`;
  } else if (s?.state === "focus") {
    headline = `Studying ${s.subject ?? ""} · ${clock(Math.max(0, s.plannedMinutes * 60_000 - focusMs))} left`;
    detail = s.focusNote ?? (s.chapters.map((c) => c!.title).join(", ") || `Session ${s.slot}`);
  } else if (s?.state === "proof") {
    headline = "Session over, notebook photo due";
    detail = `Session ${s.slot} · ${minutes(s.focusElapsedMs)} of focus`;
    tone = "text-saffron";
  }

  return (
    <div className="grid gap-6 lg:grid-cols-[1.4fr_1fr]">
      <div className="space-y-6">
        <section className="card p-5 sm:p-6">
          <div className="flex items-center gap-2 text-sm">
            <span className={`inline-block h-2.5 w-2.5 rounded-full ${d.laptop.online ? "bg-leaf" : "bg-alarm"}`} />
            <span className="text-ink-2">
              {d.laptop.paired ? (d.laptop.online ? `${d.laptop.name} online` : `${d.laptop.name} unreachable · last seen ${d.laptop.lastSeenAt ? ago(d.laptop.lastSeenAt, now) : "never"}`) : "No laptop paired yet (Settings → Pair a laptop)"}
            </span>
          </div>
          <h1 className={`num mt-4 font-serif text-2xl leading-snug sm:text-3xl ${tone}`}>{headline}</h1>
          <p className="mt-1.5 text-ink-2">{detail}</p>

          {d.pendingBreak && (
            <div className="mt-5 rounded-md border border-saffron/50 bg-sheet-2 p-4">
              <p className="font-medium">
                Break request: {d.pendingBreak.kind}
                {d.pendingBreak.reason ? ` (${d.pendingBreak.reason})` : ""}
              </p>
              <p className="mt-1 text-sm text-ink-2">No break was earned yet, so it needs your answer.</p>
              <div className="mt-3 flex gap-2">
                <button className="btn btn-primary" onClick={() => run("approve_break", { breakId: d.pendingBreak!.id })}>
                  Approve
                </button>
                <button className="btn" onClick={() => run("deny_break", { breakId: d.pendingBreak!.id })}>
                  Decline
                </button>
              </div>
            </div>
          )}

          <div className="mt-5 flex flex-wrap gap-2 border-t border-rule pt-4">
            {b && (
              <button className="btn" onClick={() => run("end_break")}>
                End break now
              </button>
            )}
            {!b && (s?.state === "focus" || !s) && (
              <button className="btn" onClick={() => run("grant_break", { kind: "short" })}>
                Give a break
              </button>
            )}
            {s?.state === "focus" && (
              <button className="btn" onClick={() => run("finish_session")}>
                End session
              </button>
            )}
            {s?.state === "proof" && (
              <button className="btn btn-primary" onClick={() => run("accept_session")}>
                Accept without photo
              </button>
            )}
            {s && (
              <button className="btn btn-quiet" onClick={() => confirm("Cancel this session? Its time stays in the log.") && run("cancel_session")}>
                Cancel session
              </button>
            )}
          </div>
        </section>

        <section className="grid grid-cols-2 gap-3 sm:grid-cols-4">
          <Stat label="Focus today" value={minutes(t.focusMs + (s?.focusRunning ? drift : 0))} />
          <Stat label="Sessions" value={`${t.coreDone} / ${t.coreSessions}`} />
          <Stat label="Breaks" value={`${t.breaksUsed} / ${t.breaksPerDay}`} sub={t.mealUsed ? "meal taken" : "meal not yet"} />
          <Stat label="Quick breaks" value={`${t.quickUsed} / ${t.quickPerDay}`} />
        </section>

        {data && <FocusChart days={data.days} />}
      </div>

      <section className="card overflow-hidden">
        <h2 className="border-b border-rule px-5 py-3 font-serif text-lg">Activity</h2>
        <ol className="max-h-[70vh] divide-y divide-rule overflow-y-auto">
          {live.events.map((e) => (
            <li key={e.id} className="grid grid-cols-[3.75rem_1fr] gap-3 px-5 py-2.5 text-sm">
              <time className="num pt-px text-ink-3" dateTime={new Date(e.at).toISOString()} title={dateOf(e.at, { dateStyle: "medium", timeStyle: "short" })}>
                {timeOf(e.at)}
              </time>
              <p>
                <span className="mr-1.5 text-[0.6875rem] font-semibold uppercase tracking-wider text-ink-3">{e.actor}</span>
                {e.summary}
              </p>
            </li>
          ))}
          {live.events.length === 0 && <li className="px-5 py-6 text-sm text-ink-3">Nothing yet.</li>}
        </ol>
      </section>
    </div>
  );
}

function Stat({ label, value, sub }: { label: string; value: string; sub?: string }) {
  return (
    <div className="card px-4 py-3">
      <p className="eyebrow">{label}</p>
      <p className="num mt-1 font-serif text-2xl">{value}</p>
      {sub && <p className="text-xs text-ink-3">{sub}</p>}
    </div>
  );
}

/** Focus minutes per day, last 14 days. One series, so no legend. */
function FocusChart({ days }: { days: { day: string; minutes: number }[] }) {
  const [hover, setHover] = useState<number | null>(null);
  const max = Math.max(480, ...days.map((d) => d.minutes));
  const W = 560;
  const H = 150;
  const pad = { l: 34, b: 22, t: 8 };
  const bw = (W - pad.l) / days.length;
  const y = (m: number) => H - pad.b - ((H - pad.b - pad.t) * m) / max;
  const ticks = [0, 240, 480].filter((x) => x <= max);
  return (
    <section className="card p-5">
      <div className="flex items-baseline justify-between">
        <h2 className="font-serif text-lg">Focus, last 14 days</h2>
        <span className="text-xs text-ink-3">Target: 8 h a day (4 × 2 h)</span>
      </div>
      <svg viewBox={`0 0 ${W} ${H}`} className="mt-3 w-full" role="img" aria-label="Bar chart of focus minutes per day for the last 14 days">
        {ticks.map((tk) => (
          <g key={tk}>
            <line x1={pad.l} x2={W} y1={y(tk)} y2={y(tk)} stroke="var(--rule)" strokeWidth={1} />
            <text x={pad.l - 6} y={y(tk) + 4} textAnchor="end" fontSize={10} fill="var(--ink-3)" className="num">
              {tk / 60}h
            </text>
          </g>
        ))}
        {days.map((d, i) => {
          const x = pad.l + i * bw + 1;
          const h = H - pad.b - y(d.minutes);
          const w = bw - 2;
          return (
            <g key={d.day} onMouseEnter={() => setHover(i)} onMouseLeave={() => setHover(null)}>
              <rect x={pad.l + i * bw} y={pad.t} width={bw} height={H - pad.b - pad.t} fill="transparent" />
              {d.minutes > 0 && <path d={barPath(x, y(d.minutes), w, h)} fill="var(--saffron)" opacity={hover === null || hover === i ? 1 : 0.55} />}
              {(i % 2 === 1 || days.length <= 7) && (
                <text x={x + w / 2} y={H - 6} textAnchor="middle" fontSize={10} fill="var(--ink-3)" className="num">
                  {Number(d.day.slice(8))}
                </text>
              )}
            </g>
          );
        })}
        {hover !== null && (
          <g pointerEvents="none">
            <rect x={Math.min(W - 112, pad.l + hover * bw)} y={pad.t} width={110} height={34} rx={4} fill="var(--sheet)" stroke="var(--rule-strong)" />
            <text x={Math.min(W - 112, pad.l + hover * bw) + 8} y={pad.t + 14} fontSize={10} fill="var(--ink-3)">
              {dateOf(`${days[hover].day}T12:00:00+05:30`)}
            </text>
            <text x={Math.min(W - 112, pad.l + hover * bw) + 8} y={pad.t + 27} fontSize={11} fill="var(--ink)" fontWeight={600} className="num">
              {minutes(days[hover].minutes * 60000)}
            </text>
          </g>
        )}
      </svg>
      <details className="mt-2 text-sm">
        <summary className="cursor-pointer text-ink-3">Show as table</summary>
        <table className="num mt-2 w-full text-left">
          <tbody>
            {days.map((d) => (
              <tr key={d.day} className="border-b border-rule">
                <td className="py-1">{dateOf(`${d.day}T12:00:00+05:30`)}</td>
                <td className="py-1 text-right">{minutes(d.minutes * 60000)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </details>
    </section>
  );
}

/** Bar with 4px rounded top corners, square at the baseline. */
function barPath(x: number, y: number, w: number, h: number) {
  const r = Math.min(4, w / 2, h);
  return `M${x},${y + h}V${y + r}Q${x},${y} ${x + r},${y}H${x + w - r}Q${x + w},${y} ${x + w},${y + r}V${y + h}Z`;
}
