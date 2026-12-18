# Design system

## Idea

Abhyās looks like what the student actually uses: a ruled notebook, ink and a desk lamp.

- **Paper** is used for planning and the guardian console.
- **Night desk** is used for study mode. It is a warm near-black with lamp light at the top, so the timer is the only bright thing in the room.

Nothing here is decoration for its own sake. Each motif maps to something real:

| Motif | Meaning |
|---|---|
| Ruled lines with a red margin | Notes and the shloka card: things she writes |
| Incense line with an ember | Session progress, burning down |
| ★×n in gold | Repeated concept, as in her notebook |
| Small squares per chapter | Attendance-register view of syllabus coverage |
| Saffron | The single action colour: begin, pledge, approve |

## Tokens

All colours are CSS variables in `web/src/app/globals.css`, with a light and a dark
set. The dark set is used under `prefers-color-scheme: dark` and always in study mode
(`.night`).

| Token | Paper | Night |
|---|---|---|
| `paper` (page) | `#f3ede2` | `#12110f` |
| `sheet` (card) | `#fbf8f1` | `#1b1916` |
| `ink` / `ink-2` / `ink-3` | `#1d1a16` / `#4a433b` / `#776d61` | `#ede5d6` / `#c4baa8` / `#8f8574` |
| `rule` | `#e1d7c6` | `#2e2a25` |
| `saffron` (action) | `#b8501a` | `#e2763a` |
| `gold` (stars) | `#9c7110` | `#deb24a` |
| `leaf` (done) | `#37694a` | `#7fb490` |
| `ember` | `#f08a3c` | `#f08a3c` |

The chart bar colour (saffron) passes chroma and 3:1 contrast checks on both card surfaces.

## Type

- **Fraunces** for display text: headings, the timer and quotes.
- **Hanken Grotesk** for UI text.
- **Tiro Devanagari Sanskrit** for shlokas and Hindi chapter names.
- Numbers use tabular figures everywhere (`.num`).

## Rules we keep

- No purple or blue gradients, glass panels, emoji icons, gradient text or bouncy easing.
- One action colour. Status is never colour alone: it always has a word next to it.
- Radius is 6 px, borders are 1 px, and there are almost no shadows.
- Every screen works at phone width. The guardian console is used mostly on a phone.
- `prefers-reduced-motion` turns animation off.
