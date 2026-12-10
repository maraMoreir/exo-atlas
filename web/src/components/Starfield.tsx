import { useEffect, useRef } from "react";

const PIXELS_PER_STAR = 2600;
const RESIZE_DEBOUNCE_MS = 150;

function createRandom(seed: number) {
  let state = seed;
  return () => (state = (state * 16807) % 2147483647) / 2147483647;
}

function drawStars(canvas: HTMLCanvasElement) {
  const pixelRatio = Math.min(window.devicePixelRatio || 1, 2);
  const width = window.innerWidth;
  const height = window.innerHeight;
  canvas.width = width * pixelRatio;
  canvas.height = height * pixelRatio;
  const context = canvas.getContext("2d")!;
  context.scale(pixelRatio, pixelRatio);

  const random = createRandom(7);
  const starCount = Math.round((width * height) / PIXELS_PER_STAR);
  for (let star = 0; star < starCount; star++) {
    const bandPosition = random();
    const bandY = height * 0.15 + bandPosition * height * 0.7 + (random() - 0.5) * height * 0.35;
    const starX = random() < 0.55 ? bandPosition * width : random() * width;
    const starY = random() < 0.55 ? bandY : random() * height;
    const radius = random() ** 4 * 1.4 + 0.25;
    const alpha = 0.25 + random() * 0.75;
    const warm = random() < 0.25;

    context.fillStyle = warm ? `rgba(255,214,170,${alpha})` : `rgba(210,222,255,${alpha})`;
    context.beginPath();
    context.arc(starX, starY, radius, 0, Math.PI * 2);
    context.fill();
    if (radius > 1.2) {
      context.fillStyle = `rgba(200,210,255,${alpha * 0.12})`;
      context.beginPath();
      context.arc(starX, starY, radius * 4, 0, Math.PI * 2);
      context.fill();
    }
  }
}

export function Starfield() {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  useEffect(() => {
    const canvas = canvasRef.current!;
    drawStars(canvas);
    let resizeTimeout = 0;
    const onResize = () => {
      clearTimeout(resizeTimeout);
      resizeTimeout = window.setTimeout(() => drawStars(canvas), RESIZE_DEBOUNCE_MS);
    };
    window.addEventListener("resize", onResize);
    return () => window.removeEventListener("resize", onResize);
  }, []);
  return (
    <div className="starfield" aria-hidden="true">
      <canvas ref={canvasRef} />
    </div>
  );
}
