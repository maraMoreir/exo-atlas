import { useEffect, useRef, useState } from "react";

/**
 * A Schwarzschild black hole rendered in a fragment shader: each pixel's light ray is bent toward the
 * singularity (Binet-style acceleration −1.5·h²·r/|r|⁵, units of rₛ = 1), so the far side of the accretion
 * disk shows up lensed above and below the shadow, with a photon ring and Doppler beaming on the approaching side.
 */

const VERT = `attribute vec2 p; void main(){ gl_Position = vec4(p, 0.0, 1.0); }`;

const FRAG = `
precision highp float;
uniform vec2 uRes;
uniform float uTime;
uniform vec2 uLook;
uniform vec2 uShift;
uniform float uZoom;

float hash(vec3 p){ p = fract(p*0.3183099 + 0.1); p *= 17.0; return fract(p.x*p.y*p.z*(p.x+p.y+p.z)); }
float noise(vec3 x){
  vec3 i = floor(x); vec3 f = fract(x); f = f*f*(3.0-2.0*f);
  return mix(mix(mix(hash(i+vec3(0,0,0)),hash(i+vec3(1,0,0)),f.x), mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
             mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x), mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y), f.z);
}
float fbm(vec3 p){ float a = 0.5, s = 0.0; for(int i=0;i<5;i++){ s += a*noise(p); p *= 2.03; a *= 0.5; } return s; }

vec3 sky(vec3 d){
  // star points
  vec3 q = d*260.0; vec3 id = floor(q); float h = hash(id);
  float star = step(0.9965, h) * smoothstep(0.55, 0.0, length(fract(q)-0.5)) * (0.6 + 0.4*sin(uTime*1.5 + h*80.0));
  vec3 col = 0.55 * vec3(star) * mix(vec3(0.75,0.82,1.0), vec3(1.0,0.85,0.7), hash(id+3.0));
  // galactic band, tilted
  vec3 axis = normalize(vec3(0.25, 1.0, 0.35));
  float band = exp(-pow(dot(d, axis)*3.2, 2.0));
  float dust = fbm(d*4.0 + vec3(0.0, 0.0, uTime*0.01));
  col += band * (0.10 + 0.22*dust) * mix(vec3(0.30,0.22,0.65), vec3(0.95,0.62,0.45), dust);
  col += band * 0.06 * smoothstep(0.55, 0.8, fbm(d*9.0)) * vec3(0.6,0.7,1.0);
  return col;
}

vec3 diskColor(vec3 p, vec3 rayDir, out float alpha){
  float r = length(p.xz);
  alpha = 0.0;
  if (r < 2.6 || r > 9.0) return vec3(0.0);
  float ang = atan(p.z, p.x);
  float omega = 1.6 / pow(r, 1.5);
  float swirl = ang + uTime*omega*2.2;
  vec3 np = vec3(r*1.6, cos(swirl)*2.5, sin(swirl)*2.5);
  float n = fbm(np + vec3(0.0, uTime*0.05, 0.0));
  float rings = 0.8 + 0.2*sin(r*5.0 + n*6.0);
  float edge = smoothstep(2.6, 3.2, r) * (1.0 - smoothstep(4.5, 9.0, r));
  float heat = clamp(1.0 - (r-2.6)/5.5, 0.0, 1.0);
  vec3 hot = vec3(1.0, 0.93, 0.80);
  vec3 warm = vec3(1.0, 0.62, 0.26);
  vec3 cool = vec3(0.62, 0.30, 0.85);
  vec3 c = mix(cool, warm, smoothstep(0.0, 0.55, heat));
  c = mix(c, hot, smoothstep(0.6, 1.0, heat));
  // relativistic beaming: disk rotates counter-clockwise seen from +y
  vec3 vel = normalize(vec3(-p.z, 0.0, p.x));
  float dop = 1.0 + 0.75*dot(vel, -rayDir);
  float b = pow(max(dop, 0.15), 3.0);
  alpha = edge * (0.35 + 0.65*n) * rings;
  return c * b * (0.35 + 1.25*heat) * (0.35 + n);
}

void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*uRes) / uRes.y;
  uv = uv*uZoom - uShift;
  float yaw = uLook.x*0.25, pitch = 0.16 + uLook.y*0.08;
  vec3 ro = vec3(0.0, 0.0, -30.0);
  mat3 rx = mat3(1,0,0, 0,cos(pitch),-sin(pitch), 0,sin(pitch),cos(pitch));
  mat3 ry = mat3(cos(yaw),0,sin(yaw), 0,1,0, -sin(yaw),0,cos(yaw));
  ro = ry*rx*ro;
  vec3 fw = normalize(-ro);
  vec3 rt = normalize(cross(vec3(0,1,0), fw));
  vec3 up = cross(fw, rt);
  vec3 rd = normalize(fw*1.7 + uv.x*rt + uv.y*up);

  vec3 pos = ro, vel = rd;
  float h2 = pow(length(cross(pos, vel)), 2.0);
  vec3 col = vec3(0.0);
  float trans = 1.0;
  bool captured = false;
  float minR = 100.0;

  for (int i = 0; i < 300; i++) {
    float r2 = dot(pos, pos);
    float r = sqrt(r2);
    minR = min(minR, r);
    if (r < 1.0) { captured = true; break; }
    if (r > 60.0 && dot(pos, vel) > 0.0) break;
    float dt = 0.06 * clamp(r*0.6, 0.35, 3.0);
    vec3 acc = -1.5 * h2 * pos / pow(r2, 2.5);
    vec3 prev = pos;
    vel += acc*dt;
    pos += vel*dt;
    if (prev.y*pos.y < 0.0) {
      vec3 hit = mix(prev, pos, prev.y/(prev.y-pos.y));
      float a;
      vec3 dc = diskColor(hit, normalize(vel), a);
      col += trans * dc * a;
      trans *= 1.0 - clamp(a*0.85, 0.0, 1.0);
      if (trans < 0.02) break;
    }
  }

  if (!captured) col += trans * sky(normalize(vel));
  // photon ring glow just outside the shadow
  float ring = exp(-pow((minR-1.55)*7.0, 2.0));
  col += trans * ring * vec3(1.0, 0.78, 0.5) * 0.35;

  col = 1.0 - exp(-col*1.25);            // filmic-ish tonemap
  col = pow(col, vec3(0.92));
  float vig = smoothstep(1.35, 0.25, length((gl_FragCoord.xy/uRes - 0.5)*vec2(1.3,1.0)));
  gl_FragColor = vec4(col*vig, 1.0);
}`;

function compile(gl: WebGLRenderingContext, type: number, src: string) {
  const s = gl.createShader(type)!;
  gl.shaderSource(s, src);
  gl.compileShader(s);
  if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s) ?? "shader");
  return s;
}

export function BlackHole({ className, shift = 0.42 }: { className?: string; shift?: number }) {
  // shift: horizontal offset of the hole, in screen heights, to leave room for the headline
  const ref = useRef<HTMLCanvasElement>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    const canvas = ref.current!;
    const gl = canvas.getContext("webgl", { antialias: false, powerPreference: "high-performance" });
    if (!gl) { setFailed(true); return; }
    let prog: WebGLProgram;
    try {
      prog = gl.createProgram()!;
      gl.attachShader(prog, compile(gl, gl.VERTEX_SHADER, VERT));
      gl.attachShader(prog, compile(gl, gl.FRAGMENT_SHADER, FRAG));
      gl.linkProgram(prog);
      if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(prog) ?? "link");
    } catch (e) {
      console.warn("BlackHole shader failed", e);
      setFailed(true);
      return;
    }
    gl.useProgram(prog);
    const buf = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buf);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const loc = gl.getAttribLocation(prog, "p");
    gl.enableVertexAttribArray(loc);
    gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);
    const uRes = gl.getUniformLocation(prog, "uRes");
    const uTime = gl.getUniformLocation(prog, "uTime");
    const uLook = gl.getUniformLocation(prog, "uLook");
    const uShift = gl.getUniformLocation(prog, "uShift");
    const uZoom = gl.getUniformLocation(prog, "uZoom");

    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    let raf = 0, visible = true, t0 = performance.now();
    const look = { x: 0, y: 0, tx: 0, ty: 0 };
    let scale = window.innerWidth < 700 ? 0.55 : 0.75;
    let slowFrames = 0;

    const resize = () => {
      const w = canvas.clientWidth, h = canvas.clientHeight;
      const dpr = Math.min(window.devicePixelRatio || 1, 2) * scale;
      canvas.width = Math.max(1, Math.round(w * dpr));
      canvas.height = Math.max(1, Math.round(h * dpr));
      gl.viewport(0, 0, canvas.width, canvas.height);
    };
    // wide screens: hole to the right of the headline; narrow screens: centred in its own band (see CSS)
    const narrowShift = (): [number, number] => (canvas.clientWidth < 760 ? [0, 0] : [shift, 0]);

    let last = performance.now();
    const frame = (now: number) => {
      look.x += (look.tx - look.x) * 0.04;
      look.y += (look.ty - look.y) * 0.04;
      gl.uniform2f(uRes, canvas.width, canvas.height);
      gl.uniform1f(uTime, reduced ? 12 : (now - t0) / 1000);
      gl.uniform2f(uLook, look.x, look.y);
      gl.uniform2f(uShift, ...narrowShift());
      gl.uniform1f(uZoom, canvas.clientWidth < 760 ? 1.35 : 1.0);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      // adaptive resolution: drop quality on slow GPUs instead of stuttering
      const dt = now - last; last = now;
      if (dt > 40 && scale > 0.3) { if (++slowFrames > 20) { scale -= 0.1; slowFrames = 0; resize(); } }
      else slowFrames = Math.max(0, slowFrames - 1);
      if (!reduced && visible) raf = requestAnimationFrame(frame);
    };

    resize();
    raf = requestAnimationFrame(frame);
    const ro = new ResizeObserver(() => { resize(); if (reduced) requestAnimationFrame(frame); });
    ro.observe(canvas);
    const io = new IntersectionObserver(([e]) => {
      const was = visible;
      visible = e.isIntersecting && !document.hidden;
      if (visible && !was && !reduced) { last = performance.now(); raf = requestAnimationFrame(frame); }
    });
    io.observe(canvas);
    const onVis = () => {
      const was = visible;
      visible = !document.hidden;
      if (visible && !was && !reduced) { last = performance.now(); raf = requestAnimationFrame(frame); }
    };
    document.addEventListener("visibilitychange", onVis);
    const onMove = (e: PointerEvent) => {
      look.tx = (e.clientX / window.innerWidth - 0.5) * 2;
      look.ty = (e.clientY / window.innerHeight - 0.5) * 2;
    };
    if (!reduced) window.addEventListener("pointermove", onMove);

    return () => {
      cancelAnimationFrame(raf);
      ro.disconnect();
      io.disconnect();
      document.removeEventListener("visibilitychange", onVis);
      window.removeEventListener("pointermove", onMove);
    };
  }, [shift]);

  return (
    <div className={`blackhole ${className ?? ""}`} aria-hidden="true">
      {failed ? <div className="blackhole-fallback" /> : <canvas ref={ref} />}
    </div>
  );
}
