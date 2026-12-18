import type { Metadata } from "next";
import Snap from "./Snap";

export const metadata: Metadata = { title: "Notebook photo" };

export default function SnapPage() {
  return (
    <main className="min-h-dvh bg-paper px-4 py-10">
      <div className="mx-auto max-w-md">
        <p className="font-serif text-xl">
          abhyās<span className="text-saffron">.</span>
        </p>
        <h1 className="mt-6 font-serif text-3xl">Notebook photo</h1>
        <p className="mt-2 text-ink-2">One clear photo of what you wrote this session, both notebooks if you can fit them.</p>
        <div className="mt-6">
          <Snap />
        </div>
      </div>
    </main>
  );
}
