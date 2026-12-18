import type { Verse } from "@/content/wisdom";

export function VerseBlock({ verse, size = "md" }: { verse: Verse; size?: "sm" | "md" | "lg" }) {
  const sanskrit = size === "lg" ? "text-[1.65rem] sm:text-[2rem] leading-[1.55]" : size === "md" ? "text-xl leading-[1.6]" : "text-base leading-[1.6]";
  return (
    <figure className="fade-in" key={verse.id}>
      <blockquote lang="sa" className={`font-deva whitespace-pre-line text-ink ${sanskrit}`}>
        {verse.sanskrit}
      </blockquote>
      <figcaption className="mt-4 space-y-2">
        <p className={`font-serif italic text-ink-2 ${size === "sm" ? "text-sm" : "text-base sm:text-lg"}`}>{verse.meaning}</p>
        <p className={`text-ink-2 ${size === "sm" ? "text-[0.8125rem]" : "text-sm"}`}>{verse.forStudy}</p>
        <p className="eyebrow pt-1">{verse.source}</p>
      </figcaption>
    </figure>
  );
}
