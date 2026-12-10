import { useEffect, useRef, useState } from "react";

const VERTEX_SHADER = `attribute vec2 position; void main(){ gl_Position = vec4(position, 0.0, 1.0); }`;

/**
 * Schwarzschild black hole: each pixel's light ray is bent toward the singularity (acceleration −1.5·h²·r/|r|⁵,
 * units of rₛ = 1), so the far side of the accretion disk shows up lensed above and below the shadow.
 */
const FRAGMENT_SHADER = `
precision highp float;
uniform vec2 uResolution;
uniform float uTime;
uniform vec2 uLook;
uniform vec2 uShift;
uniform float uZoom;

float hash(vec3 point){
  point = fract(point*0.3183099 + 0.1);
  point *= 17.0;
  return fract(point.x*point.y*point.z*(point.x+point.y+point.z));
}

float noise(vec3 point){
  vec3 cell = floor(point);
  vec3 local = fract(point);
  local = local*local*(3.0-2.0*local);
  return mix(
    mix(mix(hash(cell+vec3(0,0,0)), hash(cell+vec3(1,0,0)), local.x), mix(hash(cell+vec3(0,1,0)), hash(cell+vec3(1,1,0)), local.x), local.y),
    mix(mix(hash(cell+vec3(0,0,1)), hash(cell+vec3(1,0,1)), local.x), mix(hash(cell+vec3(0,1,1)), hash(cell+vec3(1,1,1)), local.x), local.y),
    local.z);
}

float fbm(vec3 point){
  float amplitude = 0.5, total = 0.0;
  for(int octave = 0; octave < 5; octave++){ total += amplitude*noise(point); point *= 2.03; amplitude *= 0.5; }
  return total;
}

vec3 sky(vec3 direction){
  vec3 grid = direction*260.0;
  vec3 cellId = floor(grid);
  float cellHash = hash(cellId);
  float star = step(0.9965, cellHash) * smoothstep(0.55, 0.0, length(fract(grid)-0.5)) * (0.6 + 0.4*sin(uTime*1.5 + cellHash*80.0));
  vec3 color = 0.55 * vec3(star) * mix(vec3(0.75,0.82,1.0), vec3(1.0,0.85,0.7), hash(cellId+3.0));
  vec3 bandAxis = normalize(vec3(0.25, 1.0, 0.35));
  float band = exp(-pow(dot(direction, bandAxis)*3.2, 2.0));
  float dust = fbm(direction*4.0 + vec3(0.0, 0.0, uTime*0.01));
  color += band * (0.10 + 0.22*dust) * mix(vec3(0.30,0.22,0.65), vec3(0.95,0.62,0.45), dust);
  color += band * 0.06 * smoothstep(0.55, 0.8, fbm(direction*9.0)) * vec3(0.6,0.7,1.0);
  return color;
}

vec3 diskColor(vec3 hitPoint, vec3 rayDirection, out float alpha){
  float radius = length(hitPoint.xz);
  alpha = 0.0;
  if (radius < 2.6 || radius > 9.0) return vec3(0.0);
  float angle = atan(hitPoint.z, hitPoint.x);
  float angularVelocity = 1.6 / pow(radius, 1.5);
  float swirl = angle + uTime*angularVelocity*2.2;
  vec3 noisePoint = vec3(radius*1.6, cos(swirl)*2.5, sin(swirl)*2.5);
  float turbulence = fbm(noisePoint + vec3(0.0, uTime*0.05, 0.0));
  float rings = 0.8 + 0.2*sin(radius*5.0 + turbulence*6.0);
  float edge = smoothstep(2.6, 3.2, radius) * (1.0 - smoothstep(4.5, 9.0, radius));
  float heat = clamp(1.0 - (radius-2.6)/5.5, 0.0, 1.0);
  vec3 hot = vec3(1.0, 0.93, 0.80);
  vec3 warm = vec3(1.0, 0.62, 0.26);
  vec3 cool = vec3(0.62, 0.30, 0.85);
  vec3 color = mix(cool, warm, smoothstep(0.0, 0.55, heat));
  color = mix(color, hot, smoothstep(0.6, 1.0, heat));
  vec3 orbitalVelocity = normalize(vec3(-hitPoint.z, 0.0, hitPoint.x));
  float doppler = 1.0 + 0.75*dot(orbitalVelocity, -rayDirection);
  float beaming = pow(max(doppler, 0.15), 3.0);
  alpha = edge * (0.35 + 0.65*turbulence) * rings;
  return color * beaming * (0.35 + 1.25*heat) * (0.35 + turbulence);
}

void main(){
  vec2 screen = (gl_FragCoord.xy - 0.5*uResolution) / uResolution.y;
  screen = screen*uZoom - uShift;
  float yaw = uLook.x*0.25, pitch = 0.16 + uLook.y*0.08;
  vec3 rayOrigin = vec3(0.0, 0.0, -30.0);
  mat3 pitchRotation = mat3(1,0,0, 0,cos(pitch),-sin(pitch), 0,sin(pitch),cos(pitch));
  mat3 yawRotation = mat3(cos(yaw),0,sin(yaw), 0,1,0, -sin(yaw),0,cos(yaw));
  rayOrigin = yawRotation*pitchRotation*rayOrigin;
  vec3 forward = normalize(-rayOrigin);
  vec3 right = normalize(cross(vec3(0,1,0), forward));
  vec3 up = cross(forward, right);
  vec3 rayDirection = normalize(forward*1.7 + screen.x*right + screen.y*up);

  vec3 position = rayOrigin, velocity = rayDirection;
  float angularMomentumSquared = pow(length(cross(position, velocity)), 2.0);
  vec3 color = vec3(0.0);
  float transmittance = 1.0;
  bool captured = false;
  float closestApproach = 100.0;

  for (int step = 0; step < 300; step++) {
    float distanceSquared = dot(position, position);
    float distanceToCenter = sqrt(distanceSquared);
    closestApproach = min(closestApproach, distanceToCenter);
    if (distanceToCenter < 1.0) { captured = true; break; }
    if (distanceToCenter > 60.0 && dot(position, velocity) > 0.0) break;
    float stepSize = 0.06 * clamp(distanceToCenter*0.6, 0.35, 3.0);
    vec3 acceleration = -1.5 * angularMomentumSquared * position / pow(distanceSquared, 2.5);
    vec3 previous = position;
    velocity += acceleration*stepSize;
    position += velocity*stepSize;
    if (previous.y*position.y < 0.0) {
      vec3 hitPoint = mix(previous, position, previous.y/(previous.y-position.y));
      float diskAlpha;
      vec3 diskLight = diskColor(hitPoint, normalize(velocity), diskAlpha);
      color += transmittance * diskLight * diskAlpha;
      transmittance *= 1.0 - clamp(diskAlpha*0.85, 0.0, 1.0);
      if (transmittance < 0.02) break;
    }
  }

  if (!captured) color += transmittance * sky(normalize(velocity));
  float photonRing = exp(-pow((closestApproach-1.55)*7.0, 2.0));
  color += transmittance * photonRing * vec3(1.0, 0.78, 0.5) * 0.35;

  color = 1.0 - exp(-color*1.25);
  color = pow(color, vec3(0.92));
  float vignette = smoothstep(1.35, 0.25, length((gl_FragCoord.xy/uResolution - 0.5)*vec2(1.3,1.0)));
  gl_FragColor = vec4(color*vignette, 1.0);
}`;

const NARROW_SCREEN_PX = 760;
const SLOW_FRAME_MS = 40;

function compileShader(gl: WebGLRenderingContext, type: number, source: string) {
  const shader = gl.createShader(type)!;
  gl.shaderSource(shader, source);
  gl.compileShader(shader);
  if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader) ?? "shader");
  return shader;
}

function createProgram(gl: WebGLRenderingContext) {
  const program = gl.createProgram()!;
  gl.attachShader(program, compileShader(gl, gl.VERTEX_SHADER, VERTEX_SHADER));
  gl.attachShader(program, compileShader(gl, gl.FRAGMENT_SHADER, FRAGMENT_SHADER));
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program) ?? "link");
  return program;
}

export function BlackHole({ className, shift = 0.42 }: { className?: string; shift?: number }) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    const canvas = canvasRef.current!;
    const gl = canvas.getContext("webgl", { antialias: false, powerPreference: "high-performance" });
    if (!gl) { setFailed(true); return; }

    let program: WebGLProgram;
    try {
      program = createProgram(gl);
    } catch (error) {
      console.warn("BlackHole shader failed", error);
      setFailed(true);
      return;
    }
    gl.useProgram(program);

    const vertexBuffer = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, vertexBuffer);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const positionLocation = gl.getAttribLocation(program, "position");
    gl.enableVertexAttribArray(positionLocation);
    gl.vertexAttribPointer(positionLocation, 2, gl.FLOAT, false, 0, 0);

    const uniforms = {
      resolution: gl.getUniformLocation(program, "uResolution"),
      time: gl.getUniformLocation(program, "uTime"),
      look: gl.getUniformLocation(program, "uLook"),
      shift: gl.getUniformLocation(program, "uShift"),
      zoom: gl.getUniformLocation(program, "uZoom"),
    };

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const startTime = performance.now();
    let animationFrame = 0;
    let visible = true;
    let lastFrameTime = performance.now();
    let renderScale = window.innerWidth < 700 ? 0.55 : 0.75;
    let slowFrames = 0;
    const look = { current: { x: 0, y: 0 }, target: { x: 0, y: 0 } };

    const isNarrow = () => canvas.clientWidth < NARROW_SCREEN_PX;

    const resize = () => {
      const pixelRatio = Math.min(window.devicePixelRatio || 1, 2) * renderScale;
      canvas.width = Math.max(1, Math.round(canvas.clientWidth * pixelRatio));
      canvas.height = Math.max(1, Math.round(canvas.clientHeight * pixelRatio));
      gl.viewport(0, 0, canvas.width, canvas.height);
    };

    const adaptResolution = (frameDuration: number) => {
      if (frameDuration > SLOW_FRAME_MS && renderScale > 0.3) {
        slowFrames++;
        if (slowFrames > 20) {
          renderScale -= 0.1;
          slowFrames = 0;
          resize();
        }
      } else {
        slowFrames = Math.max(0, slowFrames - 1);
      }
    };

    const renderFrame = (now: number) => {
      look.current.x += (look.target.x - look.current.x) * 0.04;
      look.current.y += (look.target.y - look.current.y) * 0.04;
      gl.uniform2f(uniforms.resolution, canvas.width, canvas.height);
      gl.uniform1f(uniforms.time, reducedMotion ? 12 : (now - startTime) / 1000);
      gl.uniform2f(uniforms.look, look.current.x, look.current.y);
      gl.uniform2f(uniforms.shift, isNarrow() ? 0 : shift, 0);
      gl.uniform1f(uniforms.zoom, isNarrow() ? 1.35 : 1.0);
      gl.drawArrays(gl.TRIANGLES, 0, 3);

      adaptResolution(now - lastFrameTime);
      lastFrameTime = now;
      if (!reducedMotion && visible) animationFrame = requestAnimationFrame(renderFrame);
    };

    const setVisible = (nowVisible: boolean) => {
      const wasVisible = visible;
      visible = nowVisible;
      if (visible && !wasVisible && !reducedMotion) {
        lastFrameTime = performance.now();
        animationFrame = requestAnimationFrame(renderFrame);
      }
    };

    resize();
    animationFrame = requestAnimationFrame(renderFrame);

    const resizeObserver = new ResizeObserver(() => {
      resize();
      if (reducedMotion) requestAnimationFrame(renderFrame);
    });
    resizeObserver.observe(canvas);

    const intersectionObserver = new IntersectionObserver(([entry]) => setVisible(entry.isIntersecting && !document.hidden));
    intersectionObserver.observe(canvas);

    const onVisibilityChange = () => setVisible(!document.hidden);
    document.addEventListener("visibilitychange", onVisibilityChange);

    const onPointerMove = (event: PointerEvent) => {
      look.target.x = (event.clientX / window.innerWidth - 0.5) * 2;
      look.target.y = (event.clientY / window.innerHeight - 0.5) * 2;
    };
    if (!reducedMotion) window.addEventListener("pointermove", onPointerMove);

    return () => {
      cancelAnimationFrame(animationFrame);
      resizeObserver.disconnect();
      intersectionObserver.disconnect();
      document.removeEventListener("visibilitychange", onVisibilityChange);
      window.removeEventListener("pointermove", onPointerMove);
    };
  }, [shift]);

  return (
    <div className={`blackhole ${className ?? ""}`} aria-hidden="true">
      {failed ? <div className="blackhole-fallback" /> : <canvas ref={canvasRef} />}
    </div>
  );
}
