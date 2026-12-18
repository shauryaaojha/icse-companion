/** A soft temple-bell chime made with Web Audio, no sound files. */
export function chime() {
  try {
    const Ctx = window.AudioContext ?? (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
    const ctx = new Ctx();
    const now = ctx.currentTime;
    for (const [freq, gain] of [
      [523.25, 0.18],
      [1046.5, 0.07],
      [1567.98, 0.035],
    ] as const) {
      const o = ctx.createOscillator();
      const g = ctx.createGain();
      o.type = "sine";
      o.frequency.value = freq;
      g.gain.setValueAtTime(0, now);
      g.gain.linearRampToValueAtTime(gain, now + 0.02);
      g.gain.exponentialRampToValueAtTime(0.0001, now + 3.2);
      o.connect(g).connect(ctx.destination);
      o.start(now);
      o.stop(now + 3.3);
    }
    setTimeout(() => void ctx.close(), 3600);
  } catch {
    // Audio is optional.
  }
}
