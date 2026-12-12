import { ReactNode, useEffect, useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { AlertTriangle, ArrowLeft, ChevronDown, CircleCheck, CircleX, LogIn, LogOut, UserRound } from "lucide-react";
import { DroneMark } from "./art";
import { LANGAI, LangoId, MENIU, MENIU_PAVADINIMAS, POSISTEMES, kelias } from "../langai/navigacija";
import { Vaidmuo, useNaudotojas } from "../naudotojas";

export function Brand({ small }: { small?: boolean }) {
  return (
    <Link to="/" className={`brand ${small ? "brand-sm" : ""}`} style={{ textDecoration: "none" }}>
      <DroneMark size={small ? 20 : 24} />
      Dronų lenktynės
    </Link>
  );
}

function Footer({ id }: { id: LangoId }) {
  const p = POSISTEMES[LANGAI[id].posisteme];
  return (
    <footer className="site-footer">
      <div className="wrap">
        <span><i className="legend-dot" style={{ background: p.spalva }} aria-hidden /> {p.pavadinimas} ({p.narys})</span>
        <span>Langas: «boundary» {LANGAI[id].boundary}</span>
      </div>
    </footer>
  );
}

/** Prisijungusio naudotojo vardas ir atsijungimas arba nuoroda į „Prisijungimo langą“. */
function NaudotojoBlokas() {
  const { naudotojas, atsijungti } = useNaudotojas();
  const navigate = useNavigate();
  if (!naudotojas) {
    return <Link className="btn btn-secondary" to={LANGAI.prisijungimas.kelias}><LogIn size={16} aria-hidden /> Prisijungti</Link>;
  }
  return (
    <div className="user-box">
      <UserRound size={16} aria-hidden />
      <span>
        <b>{naudotojas.slapyvardis ?? `${naudotojas.vardas} ${naudotojas.pavarde}`}</b>
        <small>{naudotojas.vaidmenys.length ? naudotojas.vaidmenys.join(", ") : "Prisijungęs naudotojas"}</small>
      </span>
      <button className="icon-btn" title="Atsijungti" aria-label="Atsijungti" onClick={async () => { await atsijungti(); navigate("/"); }}>
        <LogOut size={16} aria-hidden />
      </button>
    </div>
  );
}

function Meniu({ pavadinimas, elementai }: { pavadinimas: string; elementai: LangoId[] }) {
  const [atidarytas, setAtidarytas] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  const { naudotojas } = useNaudotojas();
  useEffect(() => {
    if (!atidarytas) return;
    const click = (e: MouseEvent) => { if (!ref.current?.contains(e.target as Node)) setAtidarytas(false); };
    const key = (e: KeyboardEvent) => { if (e.key === "Escape") setAtidarytas(false); };
    document.addEventListener("mousedown", click);
    document.addEventListener("keydown", key);
    return () => { document.removeEventListener("mousedown", click); document.removeEventListener("keydown", key); };
  }, [atidarytas]);
  return (
    <div className="nav-item" ref={ref}>
      <button className="navlink" aria-expanded={atidarytas} aria-haspopup="true" onClick={() => setAtidarytas(!atidarytas)}>
        {pavadinimas} <ChevronDown size={16} aria-hidden className="chev" />
      </button>
      {atidarytas && (
        <div className="dropdown" role="menu" aria-label={pavadinimas}>
          {elementai.map((id) => {
            const l = LANGAI[id];
            const to = id === "piloto-profilis" ? kelias(id, { p: naudotojas?.pilotoId }) : l.kelias;
            return (
              <Link key={id} className="menuitem" to={to} role="menuitem" onClick={() => setAtidarytas(false)}>
                <b>{id === "piloto-profilis" ? "Mano profilis" : l.pavadinimas}{l.kam && <em className="role-tag">{l.kam}</em>}</b>
                <span>{l.aprasas}</span>
              </Link>
            );
          })}
        </div>
      )}
    </div>
  );
}

function Antraste() {
  return (
    <header className="site-header">
      <div className="wrap header-row">
        <Brand />
        <nav className="mainnav" aria-label="Pagrindinė navigacija">
          {MENIU.map((m) => <Meniu key={m.pavadinimas} pavadinimas={m.pavadinimas} elementai={m.elementai} />)}
        </nav>
        <div className="header-end"><NaudotojoBlokas /></div>
      </div>
    </header>
  );
}

/** „Pagrindinis langas“: antraštė su posistemių meniu. */
export function HomeFrame({ children }: { children: ReactNode }) {
  useEffect(() => { document.title = "Dronų lenktynės"; }, []);
  return (
    <div className="site">
      <Antraste />
      <main className="wrap home" data-window="pagrindinis">{children}</main>
      <Footer id="pagrindinis" />
    </div>
  );
}

/** Vidinio lango karkasas: antraštė su meniu, kelias, grįžimas atgal ir lango pavadinimas. */
export function WindowFrame({ id, title, lead, actions, children }: { id: LangoId; title?: string; lead?: string; actions?: ReactNode; children: ReactNode }) {
  const navigate = useNavigate();
  const langas = LANGAI[id];
  const pavadinimas = title ?? langas.pavadinimas;
  useEffect(() => { document.title = `${pavadinimas} – Dronų lenktynės`; }, [pavadinimas]);
  return (
    <div className="site inner">
      <Antraste />
      <main className="wrap page" data-window={id}>
        <div className="crumbs-row">
          <button className="back" onClick={() => navigate(-1)}><ArrowLeft size={18} aria-hidden /> Atgal</button>
          <nav className="crumbs" aria-label="Kelias">
            <Link to="/">Pagrindinis</Link>
            {MENIU_PAVADINIMAS[langas.posisteme] && id !== "prisijungimas" && <><span aria-hidden>/</span><span>{MENIU_PAVADINIMAS[langas.posisteme]}</span></>}
            <span aria-hidden>/</span><span aria-current="page">{pavadinimas}</span>
          </nav>
        </div>
        <div className="page-head">
          <div>
            <h1>{pavadinimas}</h1>
            {(lead ?? langas.aprasas) && <p className="lead">{lead ?? langas.aprasas}</p>}
          </div>
          {actions && <div className="page-actions">{actions}</div>}
        </div>
        {children}
      </main>
      <Footer id={id} />
    </div>
  );
}

/** Lango turinys rodomas tik reikiamą vaidmenį turinčiam naudotojui (kitiems – paaiškinimas ir prisijungimas). */
export function Reikalauja({ vaidmuo, children }: { vaidmuo?: Vaidmuo; children: ReactNode }) {
  const { naudotojas, ikelta, turi } = useNaudotojas();
  const location = useLocation();
  if (!ikelta) return <p className="muted">Įkeliama…</p>;
  if (!naudotojas) {
    return (
      <Panel className="locked">
        <LogIn size={28} aria-hidden />
        <h2>Prisijunkite</h2>
        <p className="muted">Šis langas pasiekiamas tik prisijungusiems naudotojams{vaidmuo ? ` (${vaidmuo.toLowerCase()})` : ""}.</p>
        <Link className="btn btn-primary" to={kelias("prisijungimas", { grizti: location.pathname + location.search })}>Prisijungti</Link>
      </Panel>
    );
  }
  if (vaidmuo && !turi(vaidmuo)) {
    return (
      <Panel className="locked">
        <CircleX size={28} aria-hidden />
        <h2>Šis langas skirtas vaidmeniui „{vaidmuo}“</h2>
        <p className="muted">Jūsų paskyra: {naudotojas.vaidmenys.join(", ") || "prisijungęs naudotojas"}. Prisijunkite kita paskyra.</p>
      </Panel>
    );
  }
  return <>{children}</>;
}

export function Panel({ title, children, aside, className = "" }: { title?: string; children: ReactNode; aside?: ReactNode; className?: string }) {
  return (
    <section className={`panel ${className}`}>
      {(title || aside) && <div className="panel-head">{title && <h2>{title}</h2>}{aside}</div>}
      {children}
    </section>
  );
}

export function Field({ label, children, hint }: { label: string; children: ReactNode; hint?: string }) {
  return (
    <label className="field">
      <span className="field-label">{label}</span>
      {children}
      {hint && <span className="hint">{hint}</span>}
    </label>
  );
}

export function Table({ head, rows, className = "" }: { head: ReactNode[]; rows: ReactNode[][]; className?: string }) {
  return (
    <div className="table-wrap">
      <table className={className}>
        <thead><tr>{head.map((h, i) => <th key={i}>{h}</th>)}</tr></thead>
        <tbody>{rows.map((r, i) => <tr key={i}>{r.map((c, j) => <td key={j}>{c}</td>)}</tr>)}</tbody>
      </table>
    </div>
  );
}

export type Tone = "ok" | "warn" | "bad" | "neutral" | "sub";
export function Badge({ children, tone = "neutral" }: { children: ReactNode; tone?: Tone }) {
  return <span className={`status status-${tone}`}><i aria-hidden />{children}</span>;
}
export const busenosTonas = (b: string): Tone =>
  ["Patvirtinta", "Patvirtintas", "Patvirtintos", "Aktyvi", "Aktyvus", "Įteiktas", "Paskirstyti", "Priimtas", "Užregistruota", "Vyksta", "Viešas"].includes(b) ? "ok"
    : ["Atšaukta", "Atšauktos", "Atmestas", "Remontuojama", "Uždaryta", "Paneigtas"].includes(b) ? "bad"
      : ["Archyvuotas", "Pasibaigęs", "Įvykusi", "Įvykusios", "Prizų nėra"].includes(b) ? "neutral" : "warn";

export function Stat({ label, value, unit, note }: { label: string; value: ReactNode; unit?: string; note?: ReactNode }) {
  return (
    <div className="stat">
      <span className="stat-label">{label}</span>
      <span className="stat-value">{value}{unit && <small>{unit}</small>}</span>
      {note && <span className="stat-note">{note}</span>}
    </div>
  );
}

export function Segmented<T extends string>({ label, options, value, onChange }: {
  label: string; options: { value: T; label: string }[]; value: T; onChange: (v: T) => void;
}) {
  return (
    <div className="segmented" role="radiogroup" aria-label={label}>
      <span className="segmented-label">{label}</span>
      {options.map((o) => (
        <button key={o.value} role="radio" aria-checked={value === o.value} className={value === o.value ? "on" : ""}
          onClick={() => onChange(o.value)}>{o.label}</button>
      ))}
    </div>
  );
}

const SPALVOS = ["#ff7a45", "#6c5ce7", "#00b894", "#e84393", "#0984e3", "#fdcb6e", "#00a8a8", "#d35400"];
export const pilotoSpalva = (s: string) => SPALVOS[[...s].reduce((a, c) => a + c.charCodeAt(0), 0) % SPALVOS.length];

export function Avatar({ slapyvardis, size = 32 }: { slapyvardis: string; size?: number }) {
  return (
    <span className="avatar" style={{ width: size, height: size, background: pilotoSpalva(slapyvardis), fontSize: Math.round(size * 0.38) }} aria-hidden>
      {slapyvardis.slice(0, 2).toUpperCase()}
    </span>
  );
}

export function Progress({ value, max, label }: { value: number; max: number; label?: string }) {
  return (
    <span className="progress" role="img" aria-label={label ?? `${value} iš ${max}`}>
      <span className="progress-track"><span className="progress-fill" style={{ width: `${Math.min(100, Math.round((value / Math.max(1, max)) * 100))}%` }} /></span>
      <span className="progress-text">{value}/{max}</span>
    </span>
  );
}

const MEN = ["saus.", "vas.", "kov.", "bal.", "geg.", "birž.", "liep.", "rugp.", "rugs.", "spal.", "lapkr.", "gruod."];
export function DateBlock({ iso, time }: { iso: string; time?: string }) {
  const d = new Date(iso + "T12:00:00");
  return <div className="date-block light"><b>{d.getDate()}</b><span>{MEN[d.getMonth()]}</span>{time && <small>{time}</small>}</div>;
}

/** Sistemos pranešimas po veiksmo (tekstas – iš serverio atsakymo). */
export function useNotice() {
  const [notice, setNotice] = useState<{ text: string; tone: "ok" | "bad" | "warn"; k: number } | null>(null);
  const Icon = notice?.tone === "ok" ? CircleCheck : notice?.tone === "bad" ? CircleX : AlertTriangle;
  const view = notice ? (
    <div key={notice.k} className={`notice notice-${notice.tone}`} role="status"><Icon size={18} aria-hidden />{notice.text}</div>
  ) : null;
  const set = (tone: "ok" | "bad" | "warn") => (text: string) => setNotice({ text, tone, k: Date.now() });
  return { view, ok: set("ok"), bad: set("bad"), warn: set("warn"), clear: () => setNotice(null) };
}

/** Užklausos klaida rodoma kaip langas be duomenų (pvz., „Sezonas dar nesibaigęs“). */
export function Klaida({ tekstas }: { tekstas: string }) {
  return <p className="empty error-state"><CircleX size={18} aria-hidden /> {tekstas}</p>;
}
