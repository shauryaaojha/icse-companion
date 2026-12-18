import Link from "next/link";

export default function Home() {
  return (
    <main className="lamp flex min-h-dvh items-center px-4">
      <div className="mx-auto w-full max-w-2xl py-16">
        <p className="font-serif text-xl">
          abhyās<span className="text-saffron">.</span>
        </p>
        <h1 className="mt-8 font-serif text-4xl leading-tight sm:text-5xl">A quiet desk for ICSE 2027.</h1>
        <p className="mt-4 max-w-xl text-lg text-ink-2">
          The tutor teaches in the chat. This app keeps the timer, the breaks, both notebooks and the syllabus in one place, and shows the guardian how the day is going.
        </p>
        <div className="mt-10 grid gap-3 sm:grid-cols-2">
          <Link href="/desk" className="card block p-5 hover:border-rule-strong">
            <span className="eyebrow">Student</span>
            <span className="mt-2 block font-serif text-xl">Open the study desk</span>
            <span className="mt-1 block text-sm text-ink-2">On the laptop. Install it from the browser menu to keep it in Start.</span>
          </Link>
          <Link href="/admin" className="card block p-5 hover:border-rule-strong">
            <span className="eyebrow">Guardian</span>
            <span className="mt-2 block font-serif text-xl">Open the console</span>
            <span className="mt-1 block text-sm text-ink-2">Live status, breaks, notebooks and progress from any phone.</span>
          </Link>
        </div>
        <Link href="/guide" className="mt-6 inline-block text-saffron underline-offset-4 hover:underline">
          See the walkthrough →
        </Link>
        <p className="mt-12 font-deva text-ink-3" lang="sa">अभ्यासेन तु कौन्तेय वैराग्येण च गृह्यते ॥ <span className="font-sans text-xs">Gita 6.35</span></p>
      </div>
    </main>
  );
}
