// Nedidelės SVG iliustracijos: logotipas, trasos schema ir FPV kadro miniatiūra.
import { useEffect, useRef, useState } from "react";

export function DroneMark({ size = 24 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 32 32" aria-hidden className="drone-mark">
      <path d="M8 8 L24 24 M24 8 L8 24" stroke="currentColor" strokeWidth="2.6" strokeLinecap="round" />
      {[[8, 8], [24, 8], [8, 24], [24, 24]].map(([x, y]) => (
        <circle key={`${x}${y}`} cx={x} cy={y} r="5.2" fill="none" stroke="currentColor" strokeWidth="1.8" />
      ))}
      <rect x="12.5" y="12.5" width="7" height="7" rx="2" fill="var(--accent)" />
    </svg>
  );
}

const TRACK = "M140 250 C140 150 230 92 330 112 C420 130 450 210 545 214 C640 218 650 112 760 96 C880 80 935 170 900 248 C870 314 760 322 650 300 C540 278 470 318 360 326 C240 334 140 330 140 250 Z";
const TRACK_B = "M150 230 C150 120 300 100 380 150 C450 194 520 120 600 104 C700 84 880 110 890 200 C900 300 760 330 620 300 C520 278 420 330 300 320 C200 312 150 300 150 230 Z";
const TRACK_C = "M130 200 C130 110 260 90 360 110 C470 132 520 90 640 96 C780 104 920 130 910 220 C900 310 780 330 640 312 C520 296 470 340 340 330 C200 320 130 290 130 200 Z";

/** Trasos schema su vartais. */
export function TrackMini({ gates = 12, color = "var(--ink)", variant = 0 }: { gates?: number; color?: string; variant?: number }) {
  const d = [TRACK, TRACK_B, TRACK_C][variant % 3];
  const ref = useRef<SVGPathElement>(null);
  const [pts, setPts] = useState<{ x: number; y: number }[]>([]);
  useEffect(() => {
    const p = ref.current;
    if (!p) return;
    const L = p.getTotalLength();
    setPts(Array.from({ length: gates }, (_, i) => { const a = p.getPointAtLength((L * i) / gates); return { x: a.x, y: a.y }; }));
  }, [gates, d]);
  return (
    <svg className="track-mini" viewBox="100 70 860 290" role="img" aria-label={`Trasos schema, ${gates} vartai`}>
      <path ref={ref} d={d} fill="none" stroke="var(--line)" strokeWidth="26" strokeLinejoin="round" />
      <path d={d} fill="none" stroke="var(--ink-3)" strokeWidth="1.5" strokeDasharray="6 10" />
      {pts.map((p, i) => <circle key={i} cx={p.x} cy={p.y} r={i === 0 ? 10 : 7} fill={i === 0 ? "var(--accent)" : "#fff"} stroke={color} strokeWidth="3" />)}
    </svg>
  );
}

/** FPV kadro miniatiūra su OSD informacija. */
export function FpvThumb({ pilot, time, led = "#ff5a1f", play = true }: { pilot: string; time: string; led?: string; play?: boolean }) {
  return (
    <svg className="fpv" viewBox="0 0 320 180" role="img" aria-label={`FPV vaizdo įrašas: ${pilot}, ${time}`}>
      <rect width="320" height="180" fill="#1d2027" />
      <rect y="98" width="320" height="82" fill="#23262e" />
      {[-200, -120, -40, 40, 120, 200, 280, 360, 440, 520].map((x) => <line key={x} x1="160" y1="98" x2={x} y2="180" stroke="#30343e" strokeWidth="1" />)}
      {[110, 126, 148, 178].map((y) => <line key={y} x1="0" y1={y} x2="320" y2={y} stroke="#30343e" strokeWidth="1" />)}
      <rect x="138" y="72" width="44" height="32" rx="4" fill="none" stroke={led} strokeWidth="2.5" opacity=".55" />
      <rect x="96" y="44" width="128" height="92" rx="10" fill="none" stroke={led} strokeWidth="7" />
      <g className="osd">
        <text x="12" y="20">16.4V</text>
        <text x="308" y="20" textAnchor="end">{time}</text>
        <text x="12" y="170">{pilot}</text>
        <text x="308" y="170" textAnchor="end">LQ 99</text>
      </g>
      <path d="M152 89 H168 M160 81 V97" stroke="#fff" strokeWidth="1.5" opacity=".7" />
      {play && (
        <g className="play">
          <circle cx="160" cy="89" r="20" fill="rgba(0,0,0,.55)" />
          <path d="M154 80 L170 89 L154 98Z" fill="#fff" />
        </g>
      )}
    </svg>
  );
}
