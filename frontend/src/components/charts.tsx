// Paprasti SVG grafikai be papildomų bibliotekų.
import { ReactNode } from "react";

/** Reitingo kitimo linija. */
export function LineChart({ values, labels, color = "#4b4bc0", label }: { values: number[]; labels: string[]; color?: string; label: string }) {
  const W = 520, H = 180, P = { l: 44, r: 16, t: 16, b: 28 };
  const min = Math.floor((Math.min(...values) - 20) / 50) * 50, max = Math.ceil((Math.max(...values) + 20) / 50) * 50;
  const x = (i: number) => P.l + (i * (W - P.l - P.r)) / (values.length - 1);
  const y = (v: number) => P.t + ((max - v) * (H - P.t - P.b)) / (max - min);
  const d = values.map((v, i) => `${i ? "L" : "M"}${x(i).toFixed(1)} ${y(v).toFixed(1)}`).join(" ");
  const ticks = [min, (min + max) / 2, max];
  const last = values.length - 1;
  return (
    <svg className="chart" viewBox={`0 0 ${W} ${H}`} role="img" aria-label={label}>
      {ticks.map((t) => (
        <g key={t}>
          <line x1={P.l} x2={W - P.r} y1={y(t)} y2={y(t)} className="grid" />
          <text x={P.l - 8} y={y(t) + 4} textAnchor="end" className="axis">{t}</text>
        </g>
      ))}
      <path d={`${d} L${x(last)} ${H - P.b} L${x(0)} ${H - P.b}Z`} fill={color} opacity=".1" />
      <path d={d} fill="none" stroke={color} strokeWidth="2.5" strokeLinejoin="round" />
      {values.map((v, i) => <circle key={i} cx={x(i)} cy={y(v)} r={i === last ? 5 : 3} fill={i === last ? color : "#fff"} stroke={color} strokeWidth="2" />)}
      {labels.map((l, i) => <text key={i} x={x(i)} y={H - 8} textAnchor="middle" className="axis">{l}</text>)}
      <text x={x(last) - 8} y={y(values[last]) - 10} textAnchor="end" className="value">{values[last]}</text>
    </svg>
  );
}

/** Horizontalios juostos (pvz., pilotų reitingai). */
export function Bars({ rows, max, format = (v) => String(v) }: {
  rows: { label: ReactNode; value: number; color: string }[]; max?: number; format?: (v: number) => string;
}) {
  const m = max ?? Math.max(...rows.map((r) => r.value));
  return (
    <div className="bars">
      {rows.map((r, i) => (
        <div className="bar-row" key={i}>
          <span className="bar-label">{r.label}</span>
          <span className="bar-track"><span className="bar-fill" style={{ width: `${(r.value / m) * 100}%`, background: r.color }} /></span>
          <span className="bar-value">{format(r.value)}</span>
        </div>
      ))}
    </div>
  );
}

/** Vėjo greičio skalė su leistina riba. */
export function WindGauge({ value, limit, max = 16 }: { value: number; limit: number; max?: number }) {
  const cx = 110, cy = 110, r = 84;
  const ang = (v: number) => Math.PI * (1 - v / max);
  const pt = (v: number, rr = r) => [cx + rr * Math.cos(ang(v)), cy - rr * Math.sin(ang(v))];
  const arc = (a: number, b: number) => { const [x1, y1] = pt(a), [x2, y2] = pt(b); return `M${x1} ${y1} A${r} ${r} 0 0 1 ${x2} ${y2}`; };
  const [nx, ny] = pt(value, r - 18);
  const over = value > limit;
  return (
    <svg className="gauge" viewBox="0 0 220 132" role="img" aria-label={`Vėjo greitis ${value} m/s, leistina riba ${limit} m/s`}>
      <path d={arc(0, limit)} stroke="#1d8148" strokeWidth="14" fill="none" />
      <path d={arc(limit, max)} stroke="#c2362f" strokeWidth="14" fill="none" />
      {[0, 4, 8, 12, 16].map((t) => { const [x, y] = pt(t, r + 16); return <text key={t} x={x} y={y + 4} textAnchor="middle" className="axis">{t}</text>; })}
      <line x1={cx} y1={cy} x2={nx} y2={ny} stroke="#191c2e" strokeWidth="4" strokeLinecap="round" />
      <circle cx={cx} cy={cy} r="8" fill="#191c2e" />
      <text x={cx} y={cy + 22} textAnchor="middle" className={`gauge-value ${over ? "over" : ""}`}>{value} m/s</text>
    </svg>
  );
}

/** Dalių juosta (pvz., prizų fondo paskirstymas). */
export function SplitBar({ parts }: { parts: { label: string; value: number; color: string }[] }) {
  const total = parts.reduce((s, p) => s + p.value, 0);
  return (
    <div className="split">
      <div className="split-bar">
        {parts.map((p) => <span key={p.label} style={{ width: `${(p.value / total) * 100}%`, background: p.color }} title={`${p.label}: ${p.value}`} />)}
      </div>
      <div className="split-legend">
        {parts.map((p) => <span key={p.label}><i style={{ background: p.color }} />{p.label}</span>)}
      </div>
    </div>
  );
}

/** Nugalėtojų pakyla. */
export function Podium({ places }: { places: { name: string; detail: string; color: string }[] }) {
  const order = [1, 0, 2];
  return (
    <div className="podium" role="list" aria-label="Nugalėtojų pakyla">
      {order.map((i) => places[i] && (
        <div key={i} className={`podium-step step-${i + 1}`} role="listitem">
          <span className="podium-avatar" style={{ background: places[i].color }}>{places[i].name.slice(0, 2).toUpperCase()}</span>
          <b>{places[i].name}</b>
          <span className="podium-detail">{places[i].detail}</span>
          <span className="podium-block">{i + 1}</span>
        </div>
      ))}
    </div>
  );
}
