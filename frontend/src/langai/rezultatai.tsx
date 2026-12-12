// Rezultatų ir vertinimo posistemė (Darius Čipkus): PA „Įrašyti lenktynių rezultatą“, „Įkelti savaitinį lenktynių vaizdo
// įrašą atrankai“, „Įvertinti savaitinį lenktynių vaizdo įrašą“, „Peržiūrėti bendrą statistiką“,
// „Peržiūrėti geriausio trasos laiko turnyrinę lentelę“, „Suskaičiuoti reitingą“.
import { useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { ArrowDownUp, Check, ExternalLink, Sparkles, TrendingDown, TrendingUp, Video } from "lucide-react";
import { ApiKlaida, Atsakymas, api, datosTekstas, laikoTekstas, minutes, sekundes, useUzklausa, veiksmas } from "../api";
import { Podium } from "../components/charts";
import { Avatar, Badge, DateBlock, Field, Klaida, Panel, Reikalauja, Segmented, Stat, Table, WindowFrame, busenosTonas, pilotoSpalva, useNotice } from "../components/ui";
import { useNaudotojas } from "../naudotojas";
import { kelias } from "./navigacija";

// ------------------------------------------------------------------ PA „Peržiūrėti bendrą statistiką“

type StatEilute = { vieta: number; pilotoId: number; slapyvardis: string; regionas: string; taskai: number; pokytis: number; dalyvauta: number; laimeta: number; podiumai: number; vidutineVieta: number | null; geriausiasRatas: number | null };
type Statistika = {
  sezonas: { id: number; pavadinimas: string }; sezonai: { id: number; pavadinimas: string }[]; kategorijos: string[];
  suvestine: { lenktyniu: number; pilotu: number; greiciausiasRatas: { slapyvardis: string; geriausiasRatas: number } | null; daugiausiaPergaliu: { slapyvardis: string; laimeta: number } | null };
  lentele: StatEilute[];
};

const STULPELIAI: [string, string][] = [["vieta", "Vieta"], ["pilotas", "Pilotas"], ["taskai", "Taškai"], ["dalyvauta", "Starai"], ["laimeta", "Pergalės"], ["podiumai", "Podiumai"], ["vidutineVieta", "Vid. vieta"], ["ratas", "Geriausias ratas"]];

/** «boundary» Bendros statistikos langas */
export function BendrosStatistikosLangas() {
  const [sezonoId, setSezonoId] = useState("");
  const [kategorija, setKategorija] = useState("");
  const [daugiauNei, setDaugiauNei] = useState("");
  const [rikiuoti, setRikiuoti] = useState("vieta");
  const [atvirksciai, setAtvirksciai] = useState(false);
  // 1–3. Atidaryti statistikos lentelę → Paimti duomenis → Grąžinti; opt 4–6 rikiavimas; opt 7–9 filtrai
  const st = useUzklausa<Statistika>(`statistika?sezonoId=${sezonoId}&kategorija=${encodeURIComponent(kategorija)}&reitingasDaugiauNei=${daugiauNei}&rikiuoti=${rikiuoti}&atvirksciai=${atvirksciai}`);
  const d = st.duomenys;
  const rikiuotiPagal = (k: string) => { if (k === rikiuoti) setAtvirksciai(!atvirksciai); else { setRikiuoti(k); setAtvirksciai(false); } };
  return (
    <WindowFrame id="statistika" lead={d ? `${d.sezonas.pavadinimas} sezono pilotų statistika` : undefined}>
      {d && (
        <div className="stats">
          <Stat label="Įvykusios lenktynės" value={d.suvestine.lenktyniu} />
          <Stat label="Pilotai reitinge" value={d.suvestine.pilotu} />
          <Stat label="Greičiausias ratas" value={sekundes(d.suvestine.greiciausiasRatas?.geriausiasRatas)} note={d.suvestine.greiciausiasRatas?.slapyvardis} />
          <Stat label="Daugiausia pergalių" value={d.suvestine.daugiausiaPergaliu?.laimeta ?? 0} note={d.suvestine.daugiausiaPergaliu?.slapyvardis} />
        </div>
      )}
      <Panel>
        <div className="toolbar">
          <Field label="Sezonas"><select value={sezonoId || d?.sezonas.id || ""} onChange={(e) => setSezonoId(e.target.value)}>{d?.sezonai.map((s) => <option key={s.id} value={s.id}>{s.pavadinimas}</option>)}</select></Field>
          <Field label="Kategorija"><select value={kategorija} onChange={(e) => setKategorija(e.target.value)}><option value="">Visos</option>{d?.kategorijos.map((k) => <option key={k}>{k}</option>)}</select></Field>
          <Field label="Taškų daugiau nei"><input type="number" min={0} value={daugiauNei} onChange={(e) => setDaugiauNei(e.target.value)} placeholder="0" /></Field>
        </div>
        {st.klaida && <Klaida tekstas={st.klaida.message} />}
        {d && (d.lentele.length === 0 ? <p className="empty">Pagal pasirinktus filtrus pilotų nėra.</p> : (
          <Table className="sortable" head={STULPELIAI.map(([k, t]) => (
            <button key={k} className={`th-sort ${rikiuoti === k ? "on" : ""}`} onClick={() => rikiuotiPagal(k)}>{t} {rikiuoti === k && <ArrowDownUp size={12} aria-hidden />}</button>
          ))} rows={d.lentele.map((e) => [
            e.vieta, <Link key="p" to={kelias("piloto-profilis", { p: e.pilotoId })} className="cell-pilot"><Avatar slapyvardis={e.slapyvardis} size={24} /> {e.slapyvardis}</Link>,
            <b key="t">{e.taskai}</b>, e.dalyvauta, e.laimeta, e.podiumai, e.vidutineVieta?.toString().replace(".", ",") ?? "–", sekundes(e.geriausiasRatas),
          ])} />
        ))}
      </Panel>
    </WindowFrame>
  );
}

// ------------------------------------------------------------------ Turnyrinė lentelė ir rezultatų įrašymas

type Ivykusios = { id: number; pavadinimas: string; data: string; trasa: string; sezonas: string; kategorija: string; reitingines: boolean; rezultatu: number; greiciausias: number | null };
type TurnyrineLentele = {
  lenktynes: { id: number; pavadinimas: string; data: string; trasa: string; ilgis: number; busena: string; sezonoId: number; kategorija: string };
  rikiuota: string; atvirksciai: boolean;
  eilutes: { pilotoId: number; pilotas: string; startoNumeris: number; vieta: number | null; geriausiasRatas: number; bendrasLaikas: number; taskai: number | null; busena: string; paneigimoPriezastis: string | null }[];
};
type Pasirinkimas = { id: number; pavadinimas: string; data: string; trasa: string; busena: string; dalyviu: number; irasyta: number; patvirtinta: boolean };

/** «boundary» Lenktynių turnyrinės lentelės langas (su įvykusių lenktynių sąrašu; savanoriams – rezultatų įrašymas) */
export function LenktyniuTurnyrinesLentelesLangas() {
  const { turi } = useNaudotojas();
  const [sp, setSp] = useSearchParams();
  const [rezimas, setRezimas] = useState<"lentele" | "irasymas">(sp.get("irasyti") ? "irasymas" : "lentele");
  const id = sp.get("l");
  return (
    <WindowFrame id="turnyrine-lentele">
      {turi("Savanoris") && (
        <div className="proto-strip">
          <Segmented label="Veiksmas" value={rezimas} onChange={(v) => { setRezimas(v); setSp({}); }}
            options={[{ value: "lentele", label: "Turnyrinė lentelė" }, { value: "irasymas", label: "Įrašyti lenktynių rezultatą" }]} />
        </div>
      )}
      {rezimas === "irasymas" && turi("Savanoris") ? <RezultatuIrasymas id={id} pasirinkti={(l) => setSp({ l: String(l), irasyti: "1" })} />
        : <TurnyrineLentele id={id} pasirinkti={(l) => setSp({ l: String(l) })} />}
    </WindowFrame>
  );
}

function TurnyrineLentele({ id, pasirinkti }: { id: string | null; pasirinkti: (id: number) => void }) {
  // 1. Atidaryti įvykusių lenktynių sąrašą → 2. Perduoti įvykusių lenktynių sąrašą
  const ivykusios = useUzklausa<Ivykusios[]>("lenktyniu-lentele/ivykusios");
  const [rikiuoti, setRikiuoti] = useState("ratas");
  const [atvirksciai, setAtvirksciai] = useState(false);
  const pasirinkta = id ?? (ivykusios.duomenys?.[0] ? String(ivykusios.duomenys[0].id) : null);
  // 3. Pasirinkti lenktynes → 4. Laikai pagal greičiausią; opt 5–7 kitas rikiavimas
  const lentele = useUzklausa<TurnyrineLentele>(pasirinkta ? `lenktyniu-lentele/${pasirinkta}/turnyrine-lentele?rikiuoti=${rikiuoti}&atvirksciai=${atvirksciai}` : null);
  const d = lentele.duomenys;
  const geriausias = d ? Math.min(...d.eilutes.filter((e) => e.busena !== "Paneigtas").map((e) => e.geriausiasRatas)) : 0;
  const podiumas = d ? [...d.eilutes].filter((e) => e.vieta != null).sort((a, b) => a.vieta! - b.vieta!).slice(0, 3) : [];
  return (
    <div className="split-layout">
      <Panel title="Įvykusios lenktynės" className="filters">
        <ul className="race-list compact">
          {ivykusios.duomenys?.map((l) => (
            <li key={l.id} className={String(l.id) === pasirinkta ? "selected" : ""}>
              <button className="row-btn" onClick={() => pasirinkti(l.id)}>
                <DateBlock iso={l.data} />
                <span className="race-main"><b>{l.pavadinimas}</b><span className="muted small">{l.trasa} · {l.rezultatu} rez.</span></span>
              </button>
            </li>
          ))}
        </ul>
      </Panel>
      <div>
        {lentele.klaida && <Klaida tekstas={lentele.klaida.message} />}
        {d && (
          <>
            <p className="lead">{d.lenktynes.pavadinimas}, {d.lenktynes.trasa} ({d.lenktynes.ilgis} m), {datosTekstas(d.lenktynes.data)} · {d.lenktynes.kategorija}</p>
            {podiumas.length >= 3 && <Panel><Podium places={podiumas.map((e) => ({ name: e.pilotas, detail: minutes(e.bendrasLaikas), color: pilotoSpalva(e.pilotas) }))} /></Panel>}
            <Panel title="Trasos laikai" aside={
              <div className="toolbar">
                <Field label="Rikiuoti pagal">
                  <select value={rikiuoti} onChange={(e) => setRikiuoti(e.target.value)}>
                    <option value="ratas">Greičiausią ratą</option><option value="bendras">Bendrą laiką</option><option value="vieta">Užimtą vietą</option><option value="pilotas">Pilotą</option>
                  </select>
                </Field>
                <label className="check"><input type="checkbox" checked={atvirksciai} onChange={(e) => setAtvirksciai(e.target.checked)} /> Atvirkščiai</label>
              </div>
            }>
              <ol className="tower">
                {d.eilutes.map((e) => (
                  <li key={e.pilotoId} style={{ borderLeftColor: pilotoSpalva(e.pilotas) }}>
                    <span className="pos">{e.vieta ?? "–"}</span>
                    <Avatar slapyvardis={e.pilotas} size={30} />
                    <Link to={kelias("piloto-profilis", { p: e.pilotoId })} className="callsign">{e.pilotas}</Link>
                    <span className="time">{sekundes(e.geriausiasRatas)}</span>
                    <span className="gap">{e.busena === "Paneigtas" ? <Badge tone="bad">Paneigtas</Badge> : e.geriausiasRatas === geriausias ? "greičiausias" : `+${(e.geriausiasRatas - geriausias).toFixed(2).replace(".", ",")} s`}</span>
                    <span className="muted small">viso {minutes(e.bendrasLaikas)}{e.taskai != null ? ` · ${e.taskai} tšk.` : e.busena === "Laukia patvirtinimo" ? " · laukia patvirtinimo" : ""}</span>
                  </li>
                ))}
              </ol>
              <Link className="btn btn-text" to={kelias("reitingo-perziura", { sezonas: d.lenktynes.sezonoId, kategorija: d.lenktynes.kategorija })}>Sezono reitingo peržiūra →</Link>
            </Panel>
          </>
        )}
      </div>
    </div>
  );
}

type RezultatuForma = {
  lenktynes: { id: number; pavadinimas: string; data: string; trasa: string; busena: string }; redaguojama: boolean; formatas: string;
  eilutes: { registracijosId: number; startoNumeris: number; pilotas: string; geriausiasRatas: string; bendrasLaikas: string; busena: string | null }[];
};

function RezultatuIrasymas({ id, pasirinkti }: { id: string | null; pasirinkti: (id: number) => void }) {
  const n = useNotice();
  // 1. Atidaryti lenktynių pasirinkimo langą → 2. Pateikti lenktynių pasirinkimo lentelę
  const sarasas = useUzklausa<Pasirinkimas[]>("lenktyniu-lentele/pasirinkimas");
  // 3. Pasirinkti lenktynes → 4. Pateikti rezultatų įrašymo formą
  const forma = useUzklausa<RezultatuForma>(id ? `lenktyniu-lentele/${id}/rezultatu-forma` : null);
  const [eilutes, setEilutes] = useState<RezultatuForma["eilutes"]>([]);
  const [sekme, setSekme] = useState(false);
  useEffect(() => { if (forma.duomenys) { setEilutes(forma.duomenys.eilutes); setSekme(false); } }, [forma.duomenys]);
  const keisti = (i: number, k: "geriausiasRatas" | "bendrasLaikas", v: string) => setEilutes(eilutes.map((e, j) => (j === i ? { ...e, [k]: v } : e)));
  // 5. Pateikti laikų duomenis → 6. Tikrinti formatą → alt 7–9 išsaugoti, užklausa organizatoriui, sėkmės langas | 10 klaida
  const pateikti = async () => {
    const a = await veiksmas(`lenktyniu-lentele/${id}/rezultatai`, "POST", { eilutes: eilutes.map(({ registracijosId, geriausiasRatas, bendrasLaikas }) => ({ registracijosId, geriausiasRatas, bendrasLaikas })) }, n);
    if (a) { setSekme(true); await sarasas.atnaujinti(); }
  };
  return (
    <div className="split-layout">
      <Panel title="Lenktynių pasirinkimas" className="filters">
        {sarasas.klaida && <Klaida tekstas={sarasas.klaida.message} />}
        <ul className="race-list compact">
          {sarasas.duomenys?.map((l) => (
            <li key={l.id} className={String(l.id) === id ? "selected" : ""}>
              <button className="row-btn" onClick={() => pasirinkti(l.id)}>
                <DateBlock iso={l.data} />
                <span className="race-main"><b>{l.pavadinimas}</b><span className="muted small">{l.busena} · įrašyta {l.irasyta}/{l.dalyviu}{l.patvirtinta ? " · patvirtinta" : ""}</span></span>
              </button>
            </li>
          ))}
        </ul>
      </Panel>
      <Panel title={forma.duomenys ? `${forma.duomenys.lenktynes.pavadinimas} – rezultatų įrašymas` : "Rezultatų įrašymas"}>
        {!id && <p className="placeholder">Pasirinkite lenktynes kairėje.</p>}
        {forma.klaida && <Klaida tekstas={forma.klaida.message} />}
        {forma.duomenys && (sekme ? (
          <div className="verdict ok"><b>Rezultatai išsaugoti</b><span>Organizatoriui el. paštu išsiųsta užklausa perskaičiuoti reitingą.</span>
            <button className="btn btn-secondary" onClick={() => setSekme(false)}>Grįžti į formą</button></div>
        ) : (
          <>
            <p className="muted small">Laiko formatas: {forma.duomenys.formatas}. Nestartavusio piloto laukus palikite tuščius.</p>
            <div className="entry">
              <div className="entry-row entry-head"><span>Nr.</span><span>Pilotas</span><span>Geriausias ratas</span><span>Bendras laikas</span></div>
              {eilutes.map((e, i) => (
                <div className="entry-row" key={e.registracijosId} style={{ borderLeftColor: pilotoSpalva(e.pilotas) }}>
                  <span className="start-no">{e.startoNumeris}</span>
                  <span className="entry-pilot"><Avatar slapyvardis={e.pilotas} size={28} /> <b>{e.pilotas}</b> {e.busena && <Badge tone={busenosTonas(e.busena)}>{e.busena}</Badge>}</span>
                  <input aria-label={`${e.pilotas} geriausias ratas`} value={e.geriausiasRatas} disabled={!forma.duomenys!.redaguojama} onChange={(x) => keisti(i, "geriausiasRatas", x.target.value)} placeholder="22,31" />
                  <input aria-label={`${e.pilotas} bendras laikas`} value={e.bendrasLaikas} disabled={!forma.duomenys!.redaguojama} onChange={(x) => keisti(i, "bendrasLaikas", x.target.value)} placeholder="2:14,10" />
                </div>
              ))}
            </div>
            <div className="actions">
              <button className="btn btn-primary" disabled={!forma.duomenys.redaguojama} onClick={pateikti}>Pateikti lenktynių laikus</button>
              {!forma.duomenys.redaguojama && <span className="muted small">Rezultatai jau patvirtinti – keisti negalima.</span>}
            </div>
          </>
        ))}
        {n.view}
      </Panel>
    </div>
  );
}

// ------------------------------------------------------------------ PA „Suskaičiuoti reitingą“

type Laukiancios = { id: number; pavadinimas: string; data: string; trasa: string; sezonas: string; reitingines: boolean; kategorija: string; rezultatai: { pilotas: string; vieta: number | null; geriausiasRatas: number; bendrasLaikas: number; taskai: number }[] };
type Pokyciai = { sezonoId: number; sezonas: string; kategorija: string; lenktynes: string; pokyciai: { vieta: number; pilotas: string; taskaiPries: number; gauta: number; taskaiPo: number; vietaPries: number | null; pokytis: number }[]; pasiekimai: { pilotas: string; pasiekimas: string; aprasymas: string }[] };

/** «boundary» Reitingo perskaičiavimo langas */
export function ReitingoPerskaiciavimoLangas() {
  return <WindowFrame id="reitingo-perskaiciavimas"><Reikalauja vaidmuo="Organizatorius"><ReitingoPerskaiciavimas /></Reikalauja></WindowFrame>;
}

function ReitingoPerskaiciavimas() {
  const n = useNotice();
  const navigate = useNavigate();
  // 1. Atidaro reitingo perskaičiavimo langą → 2. Siunčia pasirinkimą perskaičiuoti reitingą
  const sarasas = useUzklausa<Laukiancios[]>("reitingas/perskaiciavimas");
  const [pasirinkta, setPasirinkta] = useState<number | null>(null);
  useEffect(() => { if (sarasas.duomenys?.length && !sarasas.duomenys.some((l) => l.id === pasirinkta)) setPasirinkta(sarasas.duomenys[0].id); }, [sarasas.duomenys, pasirinkta]);
  if (sarasas.klaida) return <Klaida tekstas={sarasas.klaida.message} />;
  const l = sarasas.duomenys?.find((x) => x.id === pasirinkta);
  // alt [reitinginės] 3–7 patvirtinti → reitingo peržiūros langas | [nereitinginės] 8–9 atšaukti
  const sprendimas = async (patvirtinti: boolean) => {
    if (!l) return;
    try {
      const a = await api<Atsakymas<Pokyciai | null>>(`reitingas/${l.id}/perskaiciavimas`, { method: "POST", body: { patvirtinti } });
      if (a.duomenys) {
        sessionStorageSafe(a.duomenys);
        navigate(kelias("reitingo-perziura", { sezonas: a.duomenys.sezonoId, kategorija: a.duomenys.kategorija, pokyciai: 1 }));
      } else { n.warn(a.pranesimas); await sarasas.atnaujinti(); }
    } catch (e) { n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko susisiekti su serveriu"); }
  };
  return (
    <div className="split-layout">
      <Panel title="Lenktynės, laukiančios perskaičiavimo" className="filters">
        {sarasas.duomenys?.length === 0 && <p className="empty">Visi įrašyti rezultatai jau apdoroti.</p>}
        <ul className="race-list compact">
          {sarasas.duomenys?.map((x) => (
            <li key={x.id} className={x.id === pasirinkta ? "selected" : ""}>
              <button className="row-btn" onClick={() => { setPasirinkta(x.id); n.clear(); }}>
                <DateBlock iso={x.data} />
                <span className="race-main"><b>{x.pavadinimas}</b><span className="muted small">{x.reitingines ? "reitinginės" : "nereitinginės"} · {x.rezultatai.length} rez.</span></span>
              </button>
            </li>
          ))}
        </ul>
      </Panel>
      <Panel title={l ? l.pavadinimas : "Perskaičiavimas"}>
        {l && (
          <>
            <ul className="checklist">
              <li><Check size={16} aria-hidden /> {l.sezonas}, {l.kategorija}, {l.trasa}</li>
              <li>{l.reitingines ? <Check size={16} aria-hidden /> : "✕"} Varžybos {l.reitingines ? "reitinginės – taškai bus pridėti prie sezono reitingo" : "nereitinginės – reitingas nekeičiamas"}</li>
            </ul>
            <Table head={["Vieta", "Pilotas", "Geriausias ratas", "Bendras laikas", "Taškai"]} rows={l.rezultatai.map((r) => [r.vieta ?? "–", r.pilotas, sekundes(r.geriausiasRatas), minutes(r.bendrasLaikas), l.reitingines ? `+${r.taskai}` : "–"])} />
            <div className="actions">
              <button className="btn btn-primary" disabled={!l.reitingines} onClick={() => sprendimas(true)}>Patvirtinti reitingo perskaičiavimą</button>
              <button className="btn btn-secondary" onClick={() => sprendimas(false)}>Atšaukti perskaičiavimą</button>
            </div>
          </>
        )}
        {n.view}
      </Panel>
    </div>
  );
}

const sessionStorageSafe = (p: Pokyciai) => { try { sessionStorage.setItem("dronai-pokyciai", JSON.stringify(p)); } catch { /* neprieinama */ } };
const skaitytiPokycius = (): Pokyciai | null => { try { const s = sessionStorage.getItem("dronai-pokyciai"); return s ? JSON.parse(s) : null; } catch { return null; } };

type Perziura = { sezonas: { id: number; pavadinimas: string; busena: string }; kategorija: string; sezonai: { id: number; pavadinimas: string }[]; kategorijos: string[]; reitingas: { vieta: number; pilotoId: number; slapyvardis: string; regionas: string; taskai: number; pokytis: number; dalyvauta: number; laimeta: number; geriausiasRatas: number | null }[] };

/** «boundary» Reitingo peržiūros langas */
export function ReitingoPerziurosLangas() {
  const [sp, setSp] = useSearchParams();
  const p = useUzklausa<Perziura>(`reitingas/perziura?sezonoId=${sp.get("sezonas") ?? ""}&kategorija=${encodeURIComponent(sp.get("kategorija") ?? "")}`);
  const pokyciai = sp.get("pokyciai") ? skaitytiPokycius() : null;
  const d = p.duomenys;
  return (
    <WindowFrame id="reitingo-perziura" lead={d ? `${d.sezonas.pavadinimas} · ${d.kategorija}` : undefined}>
      {pokyciai && (
        <Panel title={`Reitingai perskaičiuoti: ${pokyciai.lenktynes}`}>
          <ul className="deltas">
            {pokyciai.pokyciai.map((x) => (
              <li key={x.pilotas}>
                <Avatar slapyvardis={x.pilotas} size={30} /><b>{x.pilotas}</b>
                <span className="muted">{x.taskaiPries} tšk. → <b>{x.taskaiPo}</b> (+{x.gauta})</span>
                <span className={x.pokytis >= 0 ? "up" : "down"}>{x.pokytis >= 0 ? <TrendingUp size={16} aria-hidden /> : <TrendingDown size={16} aria-hidden />} {x.vietaPries ?? "nauja"} → {x.vieta} vieta</span>
              </li>
            ))}
          </ul>
          {pokyciai.pasiekimai.map((a) => <div key={a.pilotas + a.pasiekimas} className="unlock"><Sparkles size={18} aria-hidden /> Pasiekimas „{a.pasiekimas}“ suteiktas pilotui {a.pilotas}</div>)}
        </Panel>
      )}
      <Panel>
        <div className="toolbar">
          <Field label="Sezonas"><select value={d?.sezonas.id ?? ""} onChange={(e) => setSp({ sezonas: e.target.value, kategorija: d?.kategorija ?? "" })}>{d?.sezonai.map((s) => <option key={s.id} value={s.id}>{s.pavadinimas}</option>)}</select></Field>
          <Field label="Kategorija"><select value={d?.kategorija ?? ""} onChange={(e) => setSp({ sezonas: String(d?.sezonas.id ?? ""), kategorija: e.target.value })}>{d?.kategorijos.map((k) => <option key={k}>{k}</option>)}</select></Field>
        </div>
        {p.klaida && <Klaida tekstas={p.klaida.message} />}
        {d && (d.reitingas.length === 0 ? <p className="empty">Šioje kategorijoje reitingo dar nėra.</p> : (
          <Table head={["Vieta", "Pilotas", "Taškai", "Pokytis", "Starai", "Pergalės", "Geriausias ratas"]} rows={d.reitingas.map((r) => [
            r.vieta, <Link key="p" to={kelias("piloto-profilis", { p: r.pilotoId })} className="cell-pilot"><Avatar slapyvardis={r.slapyvardis} size={24} /> {r.slapyvardis}</Link>,
            <b key="t">{r.taskai}</b>, <span key="d" className={r.pokytis > 0 ? "up" : r.pokytis < 0 ? "down" : "muted"}>{r.pokytis > 0 ? `▲ ${r.pokytis}` : r.pokytis < 0 ? `▼ ${-r.pokytis}` : "–"}</span>,
            r.dalyvauta, r.laimeta, sekundes(r.geriausiasRatas),
          ])} />
        ))}
      </Panel>
    </WindowFrame>
  );
}

// ------------------------------------------------------------------ PA „Įkelti savaitinį lenktynių vaizdo įrašą atrankai“

type IkelimoForma = { lenktynes: { id: number; pavadinimas: string; data: string; trasa: string; busena: string }[]; irasai: { id: number; lenktynes: string; nuoroda: string; ikelta: string; busena: string; ivertintasLaikas: number | null; atmetimoPriezastis: string | null }[] };

/** «boundary» Video įkėlimo langas */
export function VideoIkelimoLangas() {
  return <WindowFrame id="video-ikelimas"><Reikalauja vaidmuo="Pilotas"><VideoIkelimas /></Reikalauja></WindowFrame>;
}

function VideoIkelimas() {
  const n = useNotice();
  // 1. Atidaryti vykstamų lenktynių įkėlimo puslapį → 2. Atidaryti formą su teksto lauku nuorodai
  const forma = useUzklausa<IkelimoForma>("vaizdo-iraso-ikelimas");
  const [lenktyniuId, setLenktyniuId] = useState(0);
  const [nuoroda, setNuoroda] = useState("");
  const [laukia, setLaukia] = useState(false);
  useEffect(() => { if (forma.duomenys?.lenktynes.length && !lenktyniuId) setLenktyniuId(forma.duomenys.lenktynes[0].id); }, [forma.duomenys, lenktyniuId]);
  if (forma.klaida) return <Klaida tekstas={forma.klaida.message} />;
  // 3. Įveda nuorodą → 4. Patikrina, ar „YouTube“ → alt 5–7 išsaugoma, siunčiama savanoriui, „laukia patvirtinimo“ | 8 klaida
  const ikelti = async () => {
    if (await veiksmas("vaizdo-iraso-ikelimas", "POST", { lenktyniuId, nuoroda }, n)) { setLaukia(true); setNuoroda(""); await forma.atnaujinti(); }
  };
  return (
    <div className="split-layout reverse">
      <Panel title="Vaizdo įrašo nuoroda">
        {forma.duomenys?.lenktynes.length === 0 ? <p className="empty">Nėra vykstančių lenktynių, į kurias būtumėte užsiregistravę.</p> : (
          <>
            <Field label="Lenktynės"><select value={lenktyniuId} onChange={(e) => setLenktyniuId(Number(e.target.value))}>{forma.duomenys?.lenktynes.map((l) => <option key={l.id} value={l.id}>{l.pavadinimas} ({datosTekstas(l.data)}, {l.busena.toLowerCase()})</option>)}</select></Field>
            <Field label="„YouTube“ nuoroda" hint="pvz., https://youtu.be/… arba https://www.youtube.com/watch?v=…"><input value={nuoroda} onChange={(e) => { setNuoroda(e.target.value); setLaukia(false); }} placeholder="https://youtu.be/" /></Field>
            <div className="actions"><button className="btn btn-primary" onClick={ikelti}><Video size={16} aria-hidden /> Įkelti vaizdo įrašą</button></div>
          </>
        )}
        {n.view}
        {laukia && <div className="verdict ok"><b>Vaizdo įrašas laukia patvirtinimo</b><span>Savanoriai gavo nuorodą el. paštu ir jį įvertins.</span></div>}
      </Panel>
      <Panel title="Mano įkelti įrašai">
        {forma.duomenys?.irasai.length === 0 && <p className="empty">Įkeltų įrašų dar nėra.</p>}
        <ul className="notice-list">
          {forma.duomenys?.irasai.map((v) => (
            <li key={v.id}><b>{v.lenktynes}</b> <Badge tone={busenosTonas(v.busena)}>{v.busena}</Badge><br />
              <span className="muted small">{laikoTekstas(v.ikelta)} · {v.ivertintasLaikas ? `įvertinta ${sekundes(v.ivertintasLaikas)}` : v.atmetimoPriezastis ?? "laukia savanorio"}</span></li>
          ))}
        </ul>
      </Panel>
    </div>
  );
}

// ------------------------------------------------------------------ PA „Įvertinti savaitinį lenktynių vaizdo įrašą“

type IrasuSarasas = { id: number; pilotas: string; lenktynes: string; nuoroda: string; ikelta: string; busena: string; ivertintasLaikas: number | null }[];
type Irasas = { id: number; pilotas: string; lenktynes: string; trasa: string; data: string; nuoroda: string; youtubeId: string | null; ikelta: string; busena: string; ivertintasLaikas: number | null; atmetimoPriezastis: string | null; vertinimoData: string | null; vertino: string | null };

/** «boundary» Vaizdo įrašo vertinimo langas */
export function VaizdoIrasoVertinimoLangas() {
  return <WindowFrame id="vaizdo-vertinimas"><Reikalauja vaidmuo="Savanoris"><VaizdoVertinimas /></Reikalauja></WindowFrame>;
}

function VaizdoVertinimas() {
  const [sp, setSp] = useSearchParams();
  const n = useNotice();
  // 1. Atidaro vertinimo langą → 2. Atsiunčia vaizdo įrašų sąrašą
  const sarasas = useUzklausa<IrasuSarasas>("vaizdo-irasu-vertinimas");
  const id = sp.get("v");
  // 3. Pasirenka įrašą → 4. Grąžina įrašą ir formą
  const irasas = useUzklausa<Irasas>(id ? `vaizdo-irasu-vertinimas/${id}` : null);
  const [priimti, setPriimti] = useState<"priimti" | "atmesti">("priimti");
  const [laikas, setLaikas] = useState("");
  const [priezastis, setPriezastis] = useState("");
  const [pabaiga, setPabaiga] = useState(false);
  useEffect(() => { setPabaiga(false); setLaikas(""); setPriezastis(""); n.clear(); }, [id]); // eslint-disable-line react-hooks/exhaustive-deps
  // 5. Siunčia nuosprendį → 6. Išsaugomas → 7. Siunčiamas pilotui → 8. Pabaigos langas
  const siusti = async () => {
    if (await veiksmas(`vaizdo-irasu-vertinimas/${id}/nuosprendis`, "POST", { priimti: priimti === "priimti", ivertintasLaikas: laikas, atmetimoPriezastis: priezastis }, n)) {
      setPabaiga(true); await sarasas.atnaujinti(); await irasas.atnaujinti();
    }
  };
  const v = irasas.duomenys;
  return (
    <div className="split-layout">
      <Panel title="Vaizdo įrašai" className="filters">
        {sarasas.klaida && <Klaida tekstas={sarasas.klaida.message} />}
        <ul className="race-list compact">
          {sarasas.duomenys?.map((x) => (
            <li key={x.id} className={String(x.id) === id ? "selected" : ""}>
              <button className="row-btn" onClick={() => setSp({ v: String(x.id) })}>
                <Avatar slapyvardis={x.pilotas} size={28} />
                <span className="race-main"><b>{x.pilotas}</b><span className="muted small">{x.lenktynes}</span><span className={`small tone-text-${busenosTonas(x.busena)}`}>{x.busena}</span></span>
              </button>
            </li>
          ))}
        </ul>
      </Panel>
      <div>
        {!id && <Panel><p className="placeholder">Pasirinkite vaizdo įrašą kairėje.</p></Panel>}
        {v && (
          <div className="stack">
            <Panel className="player">
              {v.youtubeId ? (
                <iframe className="yt" src={`https://www.youtube-nocookie.com/embed/${v.youtubeId}`} title={`${v.pilotas} vaizdo įrašas`} allowFullScreen />
              ) : <p className="placeholder">Peržiūra neprieinama.</p>}
              <a className="btn btn-text" href={v.nuoroda} target="_blank" rel="noreferrer"><ExternalLink size={14} aria-hidden /> Atidaryti „YouTube“</a>
            </Panel>
            <Panel title="Įvertinimas">
              <dl className="facts"><dt>Pilotas</dt><dd>{v.pilotas}</dd><dt>Lenktynės</dt><dd>{v.lenktynes}</dd><dt>Trasa</dt><dd>{v.trasa}</dd><dt>Įkelta</dt><dd>{laikoTekstas(v.ikelta)}</dd></dl>
              {v.busena !== "Laukia patvirtinimo" || pabaiga ? (
                <div className={`verdict ${v.busena === "Priimtas" ? "ok" : "bad"}`}><b>{v.busena}</b>
                  <span>{v.busena === "Priimtas" ? `Įvertintas ratas ${sekundes(v.ivertintasLaikas)}` : v.atmetimoPriezastis}{v.vertino ? ` · vertino ${v.vertino}` : ""}</span></div>
              ) : (
                <>
                  <Segmented label="Nuosprendis" value={priimti} onChange={setPriimti} options={[{ value: "priimti", label: "Priimti" }, { value: "atmesti", label: "Atmesti" }]} />
                  {priimti === "priimti"
                    ? <Field label="Įvertintas rato laikas" hint="ss,SS"><input value={laikas} onChange={(e) => setLaikas(e.target.value)} placeholder="22,40" /></Field>
                    : <Field label="Atmetimo priežastis"><textarea rows={3} value={priezastis} onChange={(e) => setPriezastis(e.target.value)} /></Field>}
                  <div className="actions"><button className="btn btn-primary" onClick={siusti}>Siųsti nuosprendį</button></div>
                </>
              )}
              {n.view}
            </Panel>
          </div>
        )}
      </div>
    </div>
  );
}
