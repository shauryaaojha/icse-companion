import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = { title: "Walkthrough", description: "How Abhyās works: setup, a study day, notebooks and the guardian console." };

type Step = { title: string; body: React.ReactNode; img?: string; alt?: string; phone?: boolean };

const SETUP: Step[] = [
  {
    title: "Sign in to the guardian console",
    body: (
      <>
        Open <b>/admin</b> on your phone or laptop and sign in with the guardian password. Bookmark it: this is where you watch everything, from anywhere.
      </>
    ),
    img: "admin-login",
    alt: "Guardian sign-in screen",
  },
  {
    title: "Pair the study laptop",
    body: (
      <>
        In <b>Settings</b>, press <b>Pair a laptop</b>. A 6-digit code appears for 10 minutes. On the laptop, open <b>/desk</b> in Edge, install it from the browser menu
        (Apps → Install this site as an app), and type the code. The laptop stays signed in after that.
      </>
    ),
    img: "admin-settings",
    alt: "Settings with the pairing code and laptop list",
  },
  {
    title: "Enter the code on the laptop",
    body: "The laptop asks for the code once. Give it a name like “Study laptop”.",
    img: "desk-pair",
    alt: "Laptop pairing screen with a code field",
  },
  {
    title: "Connect ChatGPT",
    body: (
      <>
        Still in Settings, copy the <b>connector URL</b>. In ChatGPT on the web, add it as a custom MCP server (Plugins → add custom MCP server, no authentication). Then create a
        Project for the student and paste the <b>tutor instructions</b> (Copy button) into it. Check it once: in that project, say “Call get_study_context and tell me if my laptop
        is reachable.” Note: OpenAI documents full write support for custom MCP servers on Business and Enterprise/Edu plans; test the save actions on the student’s account.
      </>
    ),
    img: "admin-connect",
    alt: "Connector URL and tutor instructions in Settings",
  },
  {
    title: "Tidy the syllabus once",
    body: (
      <>
        In <b>Syllabus</b>, untick the Hindi book her school does not teach (only two of Sahitya Sagar, Naya Raasta and Ekanki Sanchay are offered), and any chapter the school has
        dropped. In <b>Settings</b>, add her first name and check the break rules.
      </>
    ),
    img: "admin-syllabus",
    alt: "Syllabus tab with chapter status squares",
  },
];

const DAY: Step[] = [
  {
    title: "Morning: the desk shows the day",
    body: "Days to the next exam, the four session slots, breaks earned, a shloka for the day and the next chapters for the nearest exam. She can start a session herself, but usually the tutor starts it.",
    img: "desk-today",
    alt: "Laptop Today screen",
  },
  {
    title: "Send the sample paper in ChatGPT",
    body: (
      <>
        On her phone (or laptop), she opens the ChatGPT project and sends a photo or PDF of one sample paper. The tutor reads every question, maps it to a syllabus chapter, saves
        the paper and starts a session on the laptop. If the laptop is off or offline, the tutor says it <b>cannot reach the laptop</b> and asks her to open Abhyās.
      </>
    ),
  },
  {
    title: "Shloka and pledge",
    body: "The laptop switches to study mode. An Upanishad shloka with its meaning, then the sankalp. She presses and holds the button to take it, and the 2-hour timer starts.",
    img: "desk-pledge",
    alt: "Pledge screen with shloka and hold button",
  },
  {
    title: "Focus",
    body: "A large timer, the chapter and its notebook pages, a line that burns down like incense, and a Gita verse that changes every 20 minutes with what it means at the desk. Encouragement appears every 15 minutes. The screen stays awake.",
    img: "desk-focus",
    alt: "Focus screen with large timer and Gita verse",
  },
  {
    title: "Breaks",
    body: (
      <>
        One break is earned per 2 hours of focus, four a day; one of them can be the 30-minute meal break. Quick 5-minute breaks (water, washroom) are allowed three times a day.
        Any other break comes to you for approval. The timer pauses during a break, and an overrun shows in red and in your feed.
      </>
    ),
    img: "desk-break",
    alt: "Break countdown screen",
  },
  {
    title: "After the session: notebook photo",
    body: "When the 2 hours are up, the laptop asks for a photo of what she wrote in both notebooks. She sends it to the tutor, who checks it and marks the session and chapters done. The QR code opens a phone page that sends the same photo to you.",
    img: "desk-proof",
    alt: "Session complete screen with QR code",
  },
  {
    title: "Phone upload",
    body: "The page shrinks the photo before sending and keeps it private: only the signed-in guardian can open it.",
    img: "phone-snap",
    alt: "Phone page to upload the notebook photo",
    phone: true,
  },
];

const GUARDIAN: Step[] = [
  {
    title: "Live, from anywhere",
    body: "Whether the laptop is online, what she is studying and the time left, break requests with Approve and Decline, and every event as it happens: papers, notes, repeats, answers, breaks and photos.",
    img: "admin-live",
    alt: "Guardian live view with a break request",
  },
  {
    title: "On your phone",
    body: "The console is made for a phone first. Add it to your home screen from the browser menu.",
    img: "admin-phone",
    alt: "Guardian console on a phone",
    phone: true,
  },
  {
    title: "Notebooks and repeats",
    body: "Where every chapter lives in the Notes notebooks, the concepts that keep coming back (★×n, revise these first), the latest notes and the exam-answer feedback with marks.",
    img: "admin-notebooks",
    alt: "Notebooks tab with notebook map and repeated concepts",
  },
];

function Shot({ s }: { s: Step }) {
  if (!s.img) return null;
  return (
    <figure className={`${s.phone ? "max-w-[300px]" : ""} overflow-hidden rounded-md border border-rule bg-sheet shadow-[0_1px_0_var(--rule)]`}>
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src={`/guide/${s.img}.jpg`} alt={s.alt} loading="lazy" className="block h-auto w-full" />
    </figure>
  );
}

function Steps({ id, eyebrow, title, steps, start = 1 }: { id: string; eyebrow: string; title: string; steps: Step[]; start?: number }) {
  return (
    <section id={id} className="border-t border-rule py-14">
      <p className="eyebrow">{eyebrow}</p>
      <h2 className="mt-2 font-serif text-3xl sm:text-4xl">{title}</h2>
      <ol className="mt-10 space-y-14">
        {steps.map((s, i) => (
          <li key={s.title} className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.6fr)] lg:gap-12">
            <div>
              <p className="num font-serif text-2xl text-saffron">{String(start + i).padStart(2, "0")}</p>
              <h3 className="mt-1 font-serif text-xl">{s.title}</h3>
              <p className="mt-2 leading-relaxed text-ink-2">{s.body}</p>
            </div>
            <Shot s={s} />
          </li>
        ))}
      </ol>
    </section>
  );
}

export default function Guide() {
  return (
    <main className="min-h-dvh bg-paper">
      <div className="mx-auto max-w-6xl px-4 sm:px-8">
        <header className="flex items-center justify-between py-5">
          <Link href="/" className="font-serif text-xl">
            abhyās<span className="text-saffron">.</span>
          </Link>
          <nav className="flex gap-4 text-sm text-ink-2">
            <a href="#setup">Setup</a>
            <a href="#day">A study day</a>
            <a href="#notebooks">Notebooks</a>
            <a href="#guardian">Guardian</a>
          </nav>
        </header>

        <section className="py-12 sm:py-16">
          <p className="eyebrow">Walkthrough</p>
          <h1 className="mt-3 max-w-3xl font-serif text-4xl leading-tight sm:text-6xl">How Abhyās runs a study day.</h1>
          <p className="mt-5 max-w-2xl text-lg text-ink-2">
            The tutor teaches in ChatGPT. The laptop keeps the time and the breaks. Two notebooks hold her work. The guardian sees all of it, live. The screenshots below are from
            the real app with an example paper.
          </p>
          <div className="mt-8 grid max-w-3xl gap-3 text-sm sm:grid-cols-3">
            {[
              ["Phone or laptop", "ChatGPT project with the Abhyās connector"],
              ["Study laptop", "/desk, installed as an app"],
              ["Guardian", "/admin, on any phone"],
            ].map(([a, b]) => (
              <div key={a} className="card px-4 py-3">
                <p className="font-medium">{a}</p>
                <p className="text-ink-2">{b}</p>
              </div>
            ))}
          </div>
        </section>

        <Steps id="setup" eyebrow="Once, by the guardian" title="Setup" steps={SETUP} />
        <Steps id="day" eyebrow="Every day, by the student" title="A study day" steps={DAY} start={SETUP.length + 1} />

        <section id="notebooks" className="border-t border-rule py-14">
          <p className="eyebrow">The two notebooks</p>
          <h2 className="mt-2 font-serif text-3xl sm:text-4xl">What goes where</h2>
          <div className="mt-10 grid gap-6 md:grid-cols-2">
            <div className="ruled rounded-md border border-rule py-7 pl-12 pr-6">
              <h3 className="font-serif text-xl">Notes notebook (spiral)</h3>
              <p className="text-ink-2">Every chapter gets its own heading page with pages kept free under it. The page numbers are in Admin → Notebooks.</p>
              <p className="text-ink-2">After each question, the tutor gives a 2–5 line note. She writes it under that chapter.</p>
              <p className="text-ink-2">
                If the same idea comes up again in another question, she does not rewrite it. She marks the old note <span className="num font-semibold text-gold">★×2</span>, then{" "}
                <span className="num font-semibold text-gold">★×3</span>. Stars show what to revise first.
              </p>
              <p className="text-ink-2">The whole syllabus needs about 524 pages, so plan three 200-page spirals (one per group of subjects).</p>
            </div>
            <div className="card p-6">
              <h3 className="font-serif text-xl">Exam Answers notebook</h3>
              <ul className="mt-3 space-y-2 leading-relaxed text-ink-2">
                <li>The full board-style answer, written by her first, then checked.</li>
                <li>Question number in the left margin, working shown, units written.</li>
                <li>Labelled diagrams, tables and flow charts wherever the marking scheme expects them.</li>
                <li>The tutor records feedback, and marks only when the photo clearly supports them.</li>
              </ul>
            </div>
          </div>
        </section>

        <Steps id="guardian" eyebrow="Any time, by the guardian" title="The guardian console" steps={GUARDIAN} start={SETUP.length + DAY.length + 1} />

        <section className="border-t border-rule py-14">
          <h2 className="font-serif text-3xl">Good to know</h2>
          <dl className="mt-8 grid gap-x-12 gap-y-6 md:grid-cols-2">
            {[
              ["The tutor says it cannot reach the laptop", "The laptop is off, asleep or offline, or the desk window is closed. Open Abhyās on the laptop and ask the tutor to try again."],
              ["The laptop slept during a session", "Time when the laptop was unreachable for over 2 minutes is not counted. You see it in the feed."],
              ["She asked for a break too early", "It comes to you as a request. Approve or decline it in Live. You can also give a break any time."],
              ["A photo did not upload", "The upload link from the tutor works for 6 hours. Ask the tutor for a new one, or accept the session yourself in Live."],
              ["A chapter is wrong or missing", "Admin → Syllabus: rename, add or untick chapters. The tutor uses the updated list right away."],
              ["Exam dates", "From the official CISCE 2027 timetable: English Paper 1 on Mon 15 Feb to Computer Applications on Wed 17 Mar."],
            ].map(([q, a]) => (
              <div key={q}>
                <dt className="font-medium">{q}</dt>
                <dd className="mt-1 text-ink-2">{a}</dd>
              </div>
            ))}
          </dl>
        </section>

        <footer className="border-t border-rule py-10 text-sm text-ink-3">
          <Link href="/desk" className="mr-6 underline-offset-4 hover:underline">
            Open the desk
          </Link>
          <Link href="/admin" className="underline-offset-4 hover:underline">
            Open the guardian console
          </Link>
        </footer>
      </div>
    </main>
  );
}
