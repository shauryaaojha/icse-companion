"use client";

import { useState } from "react";
import { useParams } from "next/navigation";

/** Shrinks a phone photo to at most 1800px on the long side, JPEG ~0.82. */
async function shrink(file: File): Promise<Blob> {
  const bmp = await createImageBitmap(file);
  const scale = Math.min(1, 1800 / Math.max(bmp.width, bmp.height));
  const canvas = document.createElement("canvas");
  canvas.width = Math.round(bmp.width * scale);
  canvas.height = Math.round(bmp.height * scale);
  canvas.getContext("2d")!.drawImage(bmp, 0, 0, canvas.width, canvas.height);
  return new Promise((res, rej) => canvas.toBlob((b) => (b ? res(b) : rej(new Error("encode"))), "image/jpeg", 0.82));
}

export default function Snap() {
  const { token } = useParams<{ token: string }>();
  const [file, setFile] = useState<File | null>(null);
  const [preview, setPreview] = useState<string | null>(null);
  const [note, setNote] = useState("");
  const [state, setState] = useState<"idle" | "busy" | "done" | "error">("idle");
  const [msg, setMsg] = useState("");

  async function send() {
    if (!file) return;
    setState("busy");
    try {
      const body = new FormData();
      body.set("token", token);
      body.set("note", note);
      body.set("photo", await shrink(file), "notebook.jpg");
      const res = await fetch("/api/snap", { method: "POST", body });
      const data = (await res.json().catch(() => ({}))) as { message?: string };
      if (!res.ok) throw new Error(data.message ?? "Upload failed.");
      setState("done");
    } catch (e) {
      setState("error");
      setMsg(e instanceof Error ? e.message : "Upload failed.");
    }
  }

  if (state === "done")
    return (
      <div className="card p-6 text-center">
        <p className="font-serif text-2xl">Sent.</p>
        <p className="mt-2 text-ink-2">Your guardian can see the photo now. Enjoy your break.</p>
      </div>
    );

  return (
    <div className="card p-5">
      <label className="block">
        <span className="btn btn-primary w-full py-4">{file ? "Choose a different photo" : "Take or choose a photo"}</span>
        <input
          type="file"
          accept="image/*"
          capture="environment"
          className="sr-only"
          onChange={(e) => {
            const f = e.target.files?.[0] ?? null;
            setFile(f);
            setPreview(f ? URL.createObjectURL(f) : null);
          }}
        />
      </label>
      {preview && (
        // eslint-disable-next-line @next/next/no-img-element
        <img src={preview} alt="Selected notebook photo" className="mt-4 max-h-80 w-full rounded-md border border-rule object-contain" />
      )}
      <label className="mt-4 block text-sm font-medium">
        Note for your guardian (optional)
        <input className="field mt-1.5" value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} placeholder="e.g. Finished Q1 to Q4, Q5 left" />
      </label>
      {state === "error" && <p className="mt-3 text-sm text-alarm">{msg}</p>}
      <button className="btn mt-4 w-full" disabled={!file || state === "busy"} onClick={send}>
        {state === "busy" ? "Sending…" : "Send to guardian"}
      </button>
    </div>
  );
}
