import { useEffect, useRef } from "react";

/** Fixed backdrop of the whole app: a static star field with a faint galactic band, drawn once per resize. */
export function Starfield() {
  const ref = useRef<HTMLCanvasElement>(null);
  useEffect(() => {
    const c = ref.current!;
    const draw = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      const w = window.innerWidth, h = window.innerHeight;
      c.width = w * dpr; c.height = h * dpr;
      const g = c.getContext("2d")!;
      g.scale(dpr, dpr);
      let seed = 7;
      const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);
      const n = Math.round((w * h) / 2600);
      for (let i = 0; i < n; i++) {
        // denser along a diagonal band
        const t = rnd();
        const bandY = h * 0.15 + t * h * 0.7 + (rnd() - 0.5) * h * 0.35;
        const x = rnd() < 0.55 ? t * w : rnd() * w;
        const y = rnd() < 0.55 ? bandY : rnd() * h;
        const r = rnd() ** 4 * 1.4 + 0.25;
        const a = 0.25 + rnd() * 0.75;
        const warm = rnd() < 0.25;
        g.fillStyle = warm ? `rgba(255,214,170,${a})` : `rgba(210,222,255,${a})`;
        g.beginPath(); g.arc(x, y, r, 0, Math.PI * 2); g.fill();
        if (r > 1.2) {
          g.fillStyle = `rgba(200,210,255,${a * 0.12})`;
          g.beginPath(); g.arc(x, y, r * 4, 0, Math.PI * 2); g.fill();
        }
      }
    };
    draw();
    let tm = 0;
    const onResize = () => { clearTimeout(tm); tm = window.setTimeout(draw, 150); };
    window.addEventListener("resize", onResize);
    return () => window.removeEventListener("resize", onResize);
  }, []);
  return (
    <div className="starfield" aria-hidden="true">
      <canvas ref={ref} />
    </div>
  );
}
