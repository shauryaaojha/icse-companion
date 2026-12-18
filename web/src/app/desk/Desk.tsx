"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import QRCode from "qrcode";
import type { DeskState } from "@/server/views";
import { CHEERS, GITA_VERSES, MEAL_VERSE, UPANISHAD_SHLOKAS } from "@/content/wisdom";
import { VerseBlock } from "@/components/Verse";
import { chime } from "@/components/Chime";
import { clock, dateOf, dayNumber, greeting, minutes } from "@/lib/format";

const TOKEN_KEY = "abhyas_desk_token";
const POLL_MS = 4000;

function readToken() {
  try {
    return localStorage.getItem(TOKEN_KEY);
  } catch {
    return null;
  }
}

export default function Desk() {
  const [token, setToken] = useState<string | null | undefined>(undefined);
  const [state, setState] = useState<DeskState | null>(null);
  const [fetchedAt, setFetchedAt] = useState(0);
  const [offline, setOffline] = useState(false);
  const [now, setNow] = useState(() => Date.now());
  const [flash, setFlash] = useState<string | null>(null);
  const prevPhase = useRef<string>("");

  // localStorage only exists in the browser, so read the token after mount.
  // eslint-disable-next-line react-hooks/set-state-in-effect
  useEffect(() => setToken(readToken()), []);

  const poll = useCallback(async () => {
    const t = readToken();
    if (!t) return;
    try {
      const res = await fetch("/api/desk/state", { headers: { authorization: `Bearer ${t}` }, cache: "no-store" });
      if (res.status === 401) {
        localStorage.removeItem(TOKEN_KEY);
        setToken(null);
        return;
      }
      const data = (await res.json()) as DeskState;
      setState(data);
      setFetchedAt(Date.now());
      setOffline(false);
    } catch {
      setOffline(true);
    }
  }, []);

  useEffect(() => {
    if (!token) return;
    // Data fetching: state is set after the response arrives.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void poll();
    const id = setInterval(poll, POLL_MS);
    const onVis = () => document.visibilityState === "visible" && void poll();
    document.addEventListener("visibilitychange", onVis);
    return () => {
      clearInterval(id);
      document.removeEventListener("visibilitychange", onVis);
    };
  }, [token, poll]);

  useEffect(() => {
    const id = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(id);
  }, []);

  const act = useCallback(
    async (action: string, extra: Record<string, unknown> = {}) => {
      const t = readToken();
      if (!t) return;
      try {
        const res = await fetch("/api/desk/action", {
          method: "POST",
          headers: { authorization: `Bearer ${t}`, "content-type": "application/json" },
          body: JSON.stringify({ action, ...extra }),
        });
        const data = (await res.json().catch(() => ({}))) as { message?: string };
        if (data.message) setFlash(data.message);
      } catch {
        setFlash("Could not reach Abhyas. Check the internet.");
      }
      await poll();
    },
    [poll],
  );

  useEffect(() => {
    if (!flash) return;
    const id = setTimeout(() => setFlash(null), 7000);
    return () => clearTimeout(id);
  }, [flash]);

  // Chime when the phase changes (session over, break over etc.).
  const phase = state ? (state.activeBreak ? "break" : state.session?.state ?? "idle") : "";
  useEffect(() => {
    if (prevPhase.current && phase && prevPhase.current !== phase && (phase === "proof" || prevPhase.current === "break" || phase === "focus")) chime();
    prevPhase.current = phase;
  }, [phase]);

  // Keep the screen awake while studying.
  useEffect(() => {
    if (phase !== "focus" && phase !== "break") return;
    let lock: WakeLockSentinel | null = null;
    navigator.wakeLock?.request("screen").then((l) => (lock = l)).catch(() => {});
    return () => void lock?.release().catch(() => {});
  }, [phase]);

  if (token === undefined) return <div className="min-h-dvh bg-paper" />;
  if (!token) return <Pair onPaired={(t) => setToken(t)} />;
  if (!state) return <Loading offline={offline} />;

  const drift = now - fetchedAt; // time since the last server snapshot
  const s = state.session;
  const focusMs = s ? s.focusElapsedMs + (s.focusRunning ? drift : 0) : 0;
  const common = { state, act, offline, flash };

  if (state.activeBreak) return <BreakScreen {...common} now={now} />;
  if (s?.state === "pledge") return <PledgeScreen {...common} />;
  if (s?.state === "focus") return <FocusScreen {...common} focusMs={focusMs} />;
  if (s?.state === "proof") return <ProofScreen {...common} />;
  return <TodayScreen {...common} now={now} />;
}

type Common = {
  state: DeskState;
  act: (action: string, extra?: Record<string, unknown>) => Promise<void>;
  offline: boolean;
  flash: string | null;
};

// ------------------------------------------------------------------ shared bits

function Wordmark({ className = "" }: { className?: string }) {
  return (
    <span className={`font-serif text-xl tracking-tight ${className}`}>
      abhyās<span className="text-saffron">.</span>
    </span>
  );
}

function StatusLine({ offline, flash }: { offline: boolean; flash: string | null }) {
  return (
    <div className="pointer-events-none fixed inset-x-0 bottom-4 z-20 flex justify-center px-4" aria-live="polite">
      {flash ? (
        <p className="fade-in pointer-events-auto max-w-lg rounded-md border border-rule-strong bg-sheet px-4 py-2.5 text-sm text-ink shadow-sm">{flash}</p>
      ) : offline ? (
        <p className="rounded-md border border-rule bg-sheet px-3 py-1.5 text-xs text-ink-2">Offline. The timer keeps running and will sync when the internet is back.</p>
      ) : null}
    </div>
  );
}

function FullscreenButton() {
  const [fs, setFs] = useState(false);
  useEffect(() => {
    const f = () => setFs(!!document.fullscreenElement);
    document.addEventListener("fullscreenchange", f);
    return () => document.removeEventListener("fullscreenchange", f);
  }, []);
  return (
    <button
      className="btn btn-quiet px-2.5 py-1.5 text-xs"
      onClick={() => (fs ? document.exitFullscreen() : document.documentElement.requestFullscreen()).catch(() => {})}
    >
      {fs ? "Exit full screen" : "Full screen"}
    </button>
  );
}

function BreakBank({ state }: { state: DeskState }) {
  const t = state.today;
  return (
    <div className="flex flex-wrap items-center gap-x-5 gap-y-2 text-sm text-ink-2">
      <span className="flex items-center gap-1.5" aria-label={`${t.breaksUsed} of ${t.breaksPerDay} breaks used`}>
        {Array.from({ length: t.breaksPerDay }, (_, i) => (
          <span
            key={i}
            className={`inline-block h-2.5 w-2.5 rounded-full border ${i < t.breaksUsed ? "border-ink-3 bg-ink-3" : i < t.breaksEarned ? "border-saffron bg-saffron" : "border-rule-strong"}`}
          />
        ))}
        <span className="ml-1.5 num">
          Breaks {t.breaksUsed}/{t.breaksPerDay}
        </span>
      </span>
      {t.breaksAvailable > 0 ? (
        <span className="text-saffron">{t.breaksAvailable} ready to take</span>
      ) : t.nextEarnInMs != null ? (
        <span className="num">Next break in {minutes(Math.max(0, t.nextEarnInMs))}</span>
      ) : (
        <span>All breaks used today</span>
      )}
      <span className="num">Meal {t.mealUsed ? "taken" : "not yet"}</span>
    </div>
  );
}

// ------------------------------------------------------------------ pairing

function Pair({ onPaired }: { onPaired: (t: string) => void }) {
  const [code, setCode] = useState("");
  const [name, setName] = useState("Study laptop");
  const [err, setErr] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setErr(null);
    const res = await fetch("/api/desk/pair", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ code, name }) }).catch(() => null);
    const data = (await res?.json().catch(() => ({}))) as { token?: string; message?: string } | undefined;
    setBusy(false);
    if (data?.token) {
      localStorage.setItem(TOKEN_KEY, data.token);
      onPaired(data.token);
    } else setErr(data?.message ?? "Could not reach Abhyas.");
  }
  return (
    <main className="lamp flex min-h-dvh items-center justify-center px-4">
      <form onSubmit={submit} className="card w-full max-w-sm p-6 sm:p-8">
        <Wordmark />
        <h1 className="mt-6 font-serif text-2xl">Connect this laptop</h1>
        <p className="mt-2 text-sm text-ink-2">On the Admin page, open Settings and press “Pair a laptop”. Enter the 6-digit code here.</p>
        <label className="mt-6 block text-sm font-medium" htmlFor="code">
          Pairing code
        </label>
        <input
          id="code"
          className="field num mt-1.5 text-center text-2xl tracking-[0.4em]"
          inputMode="numeric"
          autoComplete="one-time-code"
          maxLength={6}
          value={code}
          onChange={(e) => setCode(e.target.value.replace(/\D/g, ""))}
          autoFocus
        />
        <label className="mt-4 block text-sm font-medium" htmlFor="name">
          Laptop name
        </label>
        <input id="name" className="field mt-1.5" value={name} onChange={(e) => setName(e.target.value)} />
        {err && <p className="mt-3 text-sm text-alarm">{err}</p>}
        <button className="btn btn-primary mt-6 w-full" disabled={code.length !== 6 || busy}>
          {busy ? "Connecting…" : "Connect"}
        </button>
      </form>
    </main>
  );
}

function Loading({ offline }: { offline: boolean }) {
  return (
    <main className="lamp flex min-h-dvh items-center justify-center px-4">
      <p className="text-ink-2">{offline ? "Can't reach Abhyas. Check the internet; this page keeps trying." : "Opening your desk…"}</p>
    </main>
  );
}

// ------------------------------------------------------------------ today (idle)

function TodayScreen({ state, act, offline, flash, now }: Common & { now: number }) {
  const [subject, setSubject] = useState(state.nextExam?.id ?? state.subjects[0]?.id ?? "");
  const verse = UPANISHAD_SHLOKAS[dayNumber(state.today.day) % UPANISHAD_SHLOKAS.length];
  const t = state.today;
  const name = state.studentName ? `, ${state.studentName}` : "";
  const exams = state.subjects.filter((x) => (x.days_left ?? -1) >= 0);
  const done = t.sessions.filter((x) => x.state === "done").length;
  const slots = Math.max(t.coreSessions, t.sessions.length);

  return (
    <main className="min-h-dvh bg-paper">
      <header className="mx-auto flex max-w-6xl items-center justify-between px-4 py-4 sm:px-8">
        <Wordmark />
        <span className="flex items-center gap-5 text-sm text-ink-3">
          <a href="/guide" className="hover:text-ink">
            How it works
          </a>
          {dateOf(new Date(now), { weekday: "long", day: "numeric", month: "long" })}
        </span>
      </header>

      <div className="mx-auto grid max-w-6xl gap-6 px-4 pb-16 sm:px-8 lg:grid-cols-[1.25fr_1fr] lg:gap-10">
        <section>
          <h1 className="font-serif text-[2.1rem] leading-tight sm:text-5xl">
            {greeting(new Date(now))}
            {name}.
          </h1>
          {state.nextExam && (
            <p className="mt-3 text-lg text-ink-2">
              <span className="font-semibold text-ink num">{state.nextExam.days_left} days</span> to {state.nextExam.name} ({dateOf(state.nextExam.exam_at!)}).
            </p>
          )}

          {/* Today's ledger */}
          <div className="card mt-8 overflow-hidden">
            <div className="flex items-baseline justify-between border-b border-rule px-5 py-3">
              <h2 className="font-serif text-lg">Today</h2>
              <span className="num text-sm text-ink-2">
                {minutes(t.focusMs)} focused · {done} of {t.coreSessions} sessions
              </span>
            </div>
            <ol className="divide-y divide-rule">
              {Array.from({ length: slots }, (_, i) => {
                const row = t.sessions[i];
                const label = i < t.coreSessions ? `Session ${i + 1}` : `Add-on ${i - t.coreSessions + 1}`;
                return (
                  <li key={i} className="flex items-center gap-4 px-5 py-3">
                    <span className={`num w-24 shrink-0 text-sm ${row ? "text-ink" : "text-ink-3"}`}>{label}</span>
                    <span className="flex-1 truncate text-sm text-ink-2">{row?.subject ?? (row ? "General study" : "")}</span>
                    <span className="num text-sm text-ink-2">{row ? `${row.minutes} min` : ""}</span>
                    <span
                      className={`w-20 text-right text-xs font-semibold uppercase tracking-wider ${row?.state === "done" ? "text-leaf" : row ? "text-saffron" : "text-ink-3"}`}
                    >
                      {row ? (row.state === "done" ? "Done" : row.state === "proof" ? "Photo due" : "Open") : "—"}
                    </span>
                  </li>
                );
              })}
            </ol>
            <div className="border-t border-rule px-5 py-3">
              <BreakBank state={state} />
            </div>
          </div>

          {/* Start */}
          <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-end">
            <label className="flex-1">
              <span className="eyebrow">Start a session yourself</span>
              <select className="field mt-1.5" value={subject} onChange={(e) => setSubject(e.target.value)}>
                {state.subjects.map((x) => (
                  <option key={x.id} value={x.id}>
                    {x.name}
                  </option>
                ))}
              </select>
            </label>
            <button className="btn btn-primary sm:w-48" onClick={() => act("start", { subjectId: subject })}>
              Begin session
            </button>
          </div>
          <p className="mt-2 text-sm text-ink-3">Usually the tutor starts it for you once you send the sample paper in the chat.</p>

          {t.breaksAvailable > 0 && (
            <div className="mt-4 flex flex-wrap gap-2">
              <button className="btn" onClick={() => act("break")}>
                Take a {state.rules.shortBreakMinutes}-min break
              </button>
              {!t.mealUsed && (
                <button className="btn" onClick={() => act("meal")}>
                  Meal break ({state.rules.mealBreakMinutes} min)
                </button>
              )}
            </div>
          )}
          {state.pendingBreak && <p className="mt-3 text-sm text-saffron">Break request waiting for your guardian.</p>}

          {state.suggestions.length > 0 && (
            <div className="mt-10">
              <h2 className="eyebrow">Next in {state.nextExam?.name}</h2>
              <ul className="mt-3 space-y-2">
                {state.suggestions.map((c) => (
                  <li key={c.id} className="flex items-baseline justify-between gap-4 border-b border-rule pb-2">
                    <span>{c.title}</span>
                    <span className="shrink-0 text-xs text-ink-3">{c.notebook}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </section>

        <aside className="space-y-6">
          <div className="margin-rule rounded-md border border-rule py-6 pl-12 pr-6">
            <p className="eyebrow mb-4">Shloka for today</p>
            <VerseBlock verse={verse} />
          </div>
          <div className="card p-5">
            <h2 className="eyebrow">Board exams 2027</h2>
            <ul className="mt-3 divide-y divide-rule text-sm">
              {exams.map((x) => (
                <li key={x.id} className="flex items-baseline justify-between gap-3 py-2">
                  <span>{x.name}</span>
                  <span className="num shrink-0 text-ink-2">
                    {dateOf(x.exam_at!)} · <span className="text-ink">{x.days_left}d</span>
                  </span>
                </li>
              ))}
            </ul>
          </div>
        </aside>
      </div>
      <StatusLine offline={offline} flash={flash} />
    </main>
  );
}

// ------------------------------------------------------------------ pledge

function PledgeScreen({ state, act, offline, flash }: Common) {
  const verse = UPANISHAD_SHLOKAS[dayNumber(state.today.day) % UPANISHAD_SHLOKAS.length];
  const s = state.session!;
  return (
    <main className="night lamp min-h-dvh text-ink">
      <div className="mx-auto flex min-h-dvh max-w-3xl flex-col px-5 py-6 sm:px-8">
        <header className="flex items-center justify-between">
          <Wordmark />
          <FullscreenButton />
        </header>
        <div className="flex flex-1 flex-col justify-center py-10">
          <p className="eyebrow">
            {s.addOn ? "Add-on session" : `Session ${s.slot} of ${state.today.coreSessions}`}
            {s.subject ? ` · ${s.subject}` : ""} · {s.plannedMinutes} min
          </p>
          <div className="mt-8">
            <VerseBlock verse={verse} size="lg" />
          </div>
          <div className="mt-12 border-t border-rule pt-8">
            <h1 className="font-serif text-2xl">Sankalp</h1>
            <p className="mt-3 max-w-2xl text-lg leading-relaxed text-ink-2">{state.pledge}</p>
            <HoldButton label="Hold to take the pledge" onDone={() => act("pledge")} />
          </div>
        </div>
      </div>
      <StatusLine offline={offline} flash={flash} />
    </main>
  );
}

function HoldButton({ label, onDone }: { label: string; onDone: () => void }) {
  const [p, setP] = useState(0);
  const raf = useRef<number | null>(null);
  const fired = useRef(false);
  const HOLD = 1400;
  const down = () => {
    fired.current = false;
    const startAt = performance.now();
    const loop = () => {
      const v = Math.min(1, (performance.now() - startAt) / HOLD);
      setP(v);
      if (v >= 1 && !fired.current) {
        fired.current = true;
        onDone();
        return;
      }
      raf.current = requestAnimationFrame(loop);
    };
    raf.current = requestAnimationFrame(loop);
  };
  const up = () => {
    if (raf.current) cancelAnimationFrame(raf.current);
    if (!fired.current) setP(0);
  };
  return (
    <button
      className="btn btn-primary relative mt-8 w-full overflow-hidden py-4 text-base select-none sm:w-80"
      onPointerDown={down}
      onPointerUp={up}
      onPointerLeave={up}
      onKeyDown={(e) => (e.key === " " || e.key === "Enter") && !e.repeat && down()}
      onKeyUp={up}
    >
      <span className="hold-fill" style={{ "--p": p } as React.CSSProperties} />
      <span className="relative">{p >= 1 ? "Sankalp taken" : label}</span>
    </button>
  );
}

// ------------------------------------------------------------------ focus

function FocusScreen({ state, act, offline, flash, focusMs }: Common & { focusMs: number }) {
  const s = state.session!;
  const planned = s.plannedMinutes * 60_000;
  const left = Math.max(0, planned - focusMs);
  const progress = Math.min(1, focusMs / planned);
  const elapsedMin = Math.floor(focusMs / 60000);
  const verse = GITA_VERSES[(dayNumber(state.today.day) * 3 + s.slot * 2 + Math.floor(elapsedMin / 20)) % GITA_VERSES.length];
  const cheer = [...CHEERS].reverse().find((c) => elapsedMin >= c.atMinute)?.text ?? CHEERS[0].text;
  const [confirmEnd, setConfirmEnd] = useState(false);
  const [breakMenu, setBreakMenu] = useState(false);
  const t = state.today;

  return (
    <main className="night lamp min-h-dvh text-ink">
      <div className="mx-auto flex min-h-dvh max-w-6xl flex-col px-5 py-5 sm:px-10">
        <header className="flex items-center justify-between gap-4">
          <Wordmark />
          <p className="hidden text-sm text-ink-2 sm:block">{cheer}</p>
          <FullscreenButton />
        </header>

        <section className="flex flex-1 flex-col justify-center py-10">
          <p className="eyebrow">
            {s.addOn ? "Add-on session" : `Session ${s.slot} of ${t.coreSessions}`}
            {s.subject ? ` · ${s.subject}` : ""}
          </p>
          <h1 className="mt-3 max-w-4xl font-serif text-2xl leading-snug text-ink-2 sm:text-3xl">
            {s.focusNote ?? (s.chapters.length ? s.chapters.map((c) => c!.title).join(", ") : "Open your notebooks and begin.")}
          </h1>
          <p className="num mt-8 font-serif text-[22vw] font-light leading-none tracking-tight sm:text-[10rem]" aria-label="Time left in this session">
            {clock(left)}
          </p>
          <div className="mt-8 max-w-4xl">
            <div className="incense" role="progressbar" aria-valuenow={Math.round(progress * 100)} aria-valuemin={0} aria-valuemax={100}>
              <div className="burnt" style={{ width: `${progress * 100}%` }} />
              <div className="ember" style={{ left: `${progress * 100}%` }} />
            </div>
            <div className="num mt-3 flex justify-between text-sm text-ink-3">
              <span>{minutes(focusMs)} focused</span>
              <span>{s.plannedMinutes} min session</span>
            </div>
          </div>
          {s.chapters.length > 0 && (
            <ul className="mt-6 flex flex-wrap gap-x-6 gap-y-1 text-sm text-ink-2">
              {s.chapters.map((c) => (
                <li key={c!.id}>
                  <span className="text-ink">{c!.title}</span> · {c!.notebook}
                </li>
              ))}
            </ul>
          )}
          {state.pendingBreak && <p className="mt-6 text-saffron">Break request sent. Keep going until your guardian answers.</p>}
        </section>

        <footer className="grid gap-6 border-t border-rule pt-6 pb-16 lg:grid-cols-[1fr_auto] lg:items-end">
          <div className="max-w-2xl">
            <VerseBlock verse={verse} size="sm" />
          </div>
          <div className="space-y-4">
            <BreakBank state={state} />
            <div className="flex flex-wrap gap-2 lg:justify-end">
              {breakMenu ? (
                <>
                  <button className="btn" onClick={() => (setBreakMenu(false), act("break"))}>
                    Short · {state.rules.shortBreakMinutes} min
                  </button>
                  {!t.mealUsed && (
                    <button className="btn" onClick={() => (setBreakMenu(false), act("meal"))}>
                      Meal · {state.rules.mealBreakMinutes} min
                    </button>
                  )}
                  <button className="btn" onClick={() => (setBreakMenu(false), act("quick", { reason: "water / washroom" }))}>
                    Quick · {state.rules.quickBreakMinutes} min ({t.quickPerDay - t.quickUsed} left)
                  </button>
                  <button className="btn btn-quiet" onClick={() => setBreakMenu(false)}>
                    Back
                  </button>
                </>
              ) : confirmEnd ? (
                <>
                  <span className="self-center text-sm text-ink-2">End {minutes(left)} early?</span>
                  <button className="btn" onClick={() => (setConfirmEnd(false), act("finish"))}>
                    Yes, end session
                  </button>
                  <button className="btn btn-quiet" onClick={() => setConfirmEnd(false)}>
                    Keep studying
                  </button>
                </>
              ) : (
                <>
                  <button className="btn" onClick={() => setBreakMenu(true)} disabled={!!state.pendingBreak}>
                    Take a break
                  </button>
                  <button className="btn btn-quiet" onClick={() => setConfirmEnd(true)}>
                    End session
                  </button>
                </>
              )}
            </div>
          </div>
        </footer>
      </div>
      <StatusLine offline={offline} flash={flash} />
    </main>
  );
}

// ------------------------------------------------------------------ break

function BreakScreen({ state, act, offline, flash, now }: Common & { now: number }) {
  const b = state.activeBreak!;
  const started = b.startedAt ? new Date(b.startedAt).getTime() : now;
  const left = b.plannedMinutes * 60_000 - (now - started);
  const over = left < 0;
  const verse = b.kind === "meal" ? MEAL_VERSE : GITA_VERSES.find((v) => v.id === "6.17")!;
  const title = b.kind === "meal" ? "Meal break" : b.kind === "quick" ? "Quick break" : "Break";
  return (
    <main className="night lamp min-h-dvh text-ink">
      <div className="mx-auto flex min-h-dvh max-w-4xl flex-col px-5 py-5 sm:px-10">
        <header className="flex items-center justify-between">
          <Wordmark />
          <FullscreenButton />
        </header>
        <section className="flex flex-1 flex-col justify-center py-10">
          <p className="eyebrow">{title}</p>
          <p className={`num mt-4 font-serif text-[22vw] font-light leading-none sm:text-[9rem] ${over ? "text-alarm" : ""}`}>{over ? clock(left, false) : clock(left, false)}</p>
          <p className="mt-4 text-lg text-ink-2">
            {over
              ? `You are ${minutes(-left)} over. Your guardian can see this.`
              : b.kind === "meal"
                ? "Eat away from the screen. Come back when the clock ends."
                : "Stand up, drink water, look out of a window. No phone scrolling."}
          </p>
          <button className="btn btn-primary mt-8 w-full py-4 text-base sm:w-72" onClick={() => act("end_break")}>
            I’m back. Resume
          </button>
          <div className="mt-14 max-w-2xl">
            <VerseBlock verse={verse} size="sm" />
          </div>
        </section>
      </div>
      <StatusLine offline={offline} flash={flash} />
    </main>
  );
}

// ------------------------------------------------------------------ proof

function ProofScreen({ state, act, offline, flash }: Common) {
  const s = state.session!;
  const [qr, setQr] = useState<string | null>(null);
  useEffect(() => {
    if (!s.snapUrl) return;
    QRCode.toDataURL(s.snapUrl, { margin: 1, width: 220, color: { dark: "#1d1a16", light: "#fbf8f1" } })
      .then(setQr)
      .catch(() => setQr(null));
  }, [s.snapUrl]);
  const t = state.today;
  return (
    <main className="night lamp min-h-dvh text-ink">
      <div className="mx-auto flex min-h-dvh max-w-5xl flex-col px-5 py-5 sm:px-10">
        <header className="flex items-center justify-between">
          <Wordmark />
          <FullscreenButton />
        </header>
        <section className="grid flex-1 items-center gap-10 py-10 md:grid-cols-[1.3fr_1fr]">
          <div>
            <p className="eyebrow">Session {s.slot} complete · {minutes(s.focusElapsedMs)}</p>
            <h1 className="mt-4 font-serif text-4xl leading-tight sm:text-5xl">Show what you wrote.</h1>
            <ol className="mt-6 space-y-3 text-lg text-ink-2">
              <li>1. Take one clear photo of today’s pages in both notebooks.</li>
              <li>2. Send it to your tutor in the chat. The tutor checks it and marks the session done.</li>
              <li>3. Or scan the code with your phone to upload it for your guardian.</li>
            </ol>
            {t.breaksAvailable > 0 && (
              <div className="mt-8 flex flex-wrap gap-2">
                <button className="btn" onClick={() => act("break")}>
                  Start {state.rules.shortBreakMinutes}-min break
                </button>
                {!t.mealUsed && (
                  <button className="btn" onClick={() => act("meal")}>
                    Start meal break
                  </button>
                )}
              </div>
            )}
          </div>
          <div className="justify-self-start md:justify-self-end">
            {qr ? (
              // eslint-disable-next-line @next/next/no-img-element
              <img src={qr} alt="QR code to upload the notebook photo" width={220} height={220} className="rounded-md border border-rule" />
            ) : (
              <div className="h-[220px] w-[220px] rounded-md border border-rule" />
            )}
            <p className="mt-3 text-sm text-ink-3">Scan to upload from your phone</p>
          </div>
        </section>
      </div>
      <StatusLine offline={offline} flash={flash} />
    </main>
  );
}
