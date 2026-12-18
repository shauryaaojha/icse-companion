// Writes the verses, pledge and cheers to the desktop app, so both use one source.
// Run: npm run export:desktop
import { writeFileSync, mkdirSync } from "node:fs";
import path from "node:path";
import { CHEERS, DEFAULT_PLEDGE, GITA_VERSES, MEAL_VERSE, UPANISHAD_SHLOKAS } from "../src/content/wisdom";

const out = path.join(__dirname, "..", "..", "desktop", "Abhyas.Desktop", "Content", "wisdom.json");
mkdirSync(path.dirname(out), { recursive: true });
writeFileSync(out, JSON.stringify({ upanishad: UPANISHAD_SHLOKAS, gita: GITA_VERSES, meal: MEAL_VERSE, pledge: DEFAULT_PLEDGE, cheers: CHEERS }, null, 2) + "\n", "utf8");
console.log("wrote", out);
