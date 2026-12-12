// Piloto profilio valdymo posistemė (Arnas Kelpša): PA „Prisijungti prie paskyros“, „Peržiūrėti piloto profilį“,
// „Redaguoti piloto profilį“, „Filtruoti ir ieškoti pilotų profilius“, „Sukurti priminimą apie registracijos terminą“.
import { FormEvent, useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { Award, Bell, Calendar, Lock, Mail, MapPin, Search, Trophy } from "lucide-react";
import { ApiKlaida, Atsakymas, api, datosTekstas, sekundes, useUzklausa, veiksmas } from "../api";
import { Avatar, Badge, Brand, DateBlock, Field, Klaida, Panel, Reikalauja, Stat, Table, WindowFrame, busenosTonas, useNotice } from "../components/ui";
import { Naudotojas, useNaudotojas } from "../naudotojas";
import { kelias } from "./navigacija";

const DEMO = [
  ["lukas@dronai.lt", "Pilotas SkyFox"], ["egle@dronai.lt", "Pilotė Volt"], ["dovydas@dronai.lt", "Naujas pilotas Comet"],
  ["jonas@dronai.lt", "Organizatorius"], ["simona@dronai.lt", "Savanorė"], ["greta@skrydis.lt", "Rėmėja"], ["paulius@dronai.lt", "Be vaidmens"],
];

/** «boundary» Prisijungimo langas – PA „Prisijungti prie paskyros“ */
export function PrisijungimoLangas() {
  const navigate = useNavigate();
  const [sp] = useSearchParams();
  const { nustatyti } = useNaudotojas();
  const n = useNotice();
  const [elPastas, setElPastas] = useState("");
  const [slaptazodis, setSlaptazodis] = useState("");

  // 3. Įvesti prisijungimo duomenis → 4. Tikrinti → alt 5–6. Prijungti ir pateikti pagrindinį langą | 7. Klaidos pranešimas
  const prisijungti = async (e: FormEvent) => {
    e.preventDefault();
    try {
      const a = await api<Atsakymas<Naudotojas>>("autentifikacija/prisijungti", { method: "POST", body: { elPastas, slaptazodis } });
      nustatyti(a.duomenys);
      navigate(sp.get("grizti") ?? "/");
    } catch (er) {
      n.bad(er instanceof ApiKlaida ? er.message : "Nepavyko susisiekti su serveriu");
    }
  };
  return (
    <WindowFrame id="prisijungimas">
      <div className="login">
        <form className="panel login-form" onSubmit={prisijungti} noValidate>
          <Brand />
          <Field label="El. paštas"><input type="email" autoComplete="email" value={elPastas} onChange={(e) => setElPastas(e.target.value)} placeholder="vardas@dronai.lt" /></Field>
          <Field label="Slaptažodis"><input type="password" autoComplete="current-password" value={slaptazodis} onChange={(e) => setSlaptazodis(e.target.value)} /></Field>
          <button className="btn btn-primary btn-block" type="submit">Prisijungti</button>
          {n.view}
        </form>
        <aside className="login-aside">
          <p className="muted small">Demonstracinės paskyros (slaptažodis <b>Dronai2026!</b>)</p>
          <ul className="demo-list">
            {DEMO.map(([e, v]) => (
              <li key={e}><button type="button" className="btn-text" onClick={() => { setElPastas(e); setSlaptazodis("Dronai2026!"); }}>{e}</button> <span className="muted small">{v}</span></li>
            ))}
          </ul>
        </aside>
      </div>
    </WindowFrame>
  );
}

type PaieskosParametrai = { regionai: string[]; lygiai: string[] };
type RastasPilotas = { id: number; slapyvardis: string; regionas: string; lygis: string; profilioMatomumas: string; vardasPavarde: string | null; taskai: number; vieta: number | null };

/** «boundary» Pilotų paieškos langas – PA „Filtruoti ir ieškoti pilotų profilius“ */
export function PilotuPaieskosLangas() {
  // 1–2. Pasirenka pilotų paiešką → Pateikia filtravimo parametrus
  const parametrai = useUzklausa<PaieskosParametrai>("pilotu-paieska/parametrai");
  const [tekstas, setTekstas] = useState("");
  const [regionas, setRegionas] = useState("");
  const [lygis, setLygis] = useState("");
  const [minTaskai, setMinTaskai] = useState(0);
  // 3. Pasirenka filtravimo kriterijus → 4. Filtruoja ir randa → 5. Grąžina rezultatų sąrašą
  const q = new URLSearchParams({ tekstas, regionas, lygis, minTaskai: String(minTaskai) }).toString();
  const rezultatai = useUzklausa<{ sezonas: string | null; rasta: number; pilotai: RastasPilotas[] }>(`pilotu-paieska?${q}`);
  return (
    <WindowFrame id="pilotu-paieska">
      <div className="split-layout">
        <Panel title="Filtravimo kriterijai" className="filters">
          <Field label="Slapyvardis arba vardas"><input value={tekstas} onChange={(e) => setTekstas(e.target.value)} placeholder="pvz., Fox" /></Field>
          <Field label="Regionas">
            <select value={regionas} onChange={(e) => setRegionas(e.target.value)}>
              <option value="">Visi</option>{parametrai.duomenys?.regionai.map((r) => <option key={r}>{r}</option>)}
            </select>
          </Field>
          <Field label="Lygis">
            <select value={lygis} onChange={(e) => setLygis(e.target.value)}>
              <option value="">Visi</option>{parametrai.duomenys?.lygiai.map((r) => <option key={r}>{r}</option>)}
            </select>
          </Field>
          <Field label={`Sezono taškai nuo ${minTaskai}`}>
            <input type="range" min={0} max={60} step={5} value={minTaskai} onChange={(e) => setMinTaskai(+e.target.value)} />
          </Field>
        </Panel>
        <Panel title={`Rasta pilotų: ${rezultatai.duomenys?.rasta ?? "…"}`} aside={<span className="muted small">{rezultatai.duomenys?.sezonas}</span>}>
          {rezultatai.duomenys?.rasta === 0 && <p className="empty"><Search size={16} aria-hidden /> Pagal pasirinktus kriterijus pilotų nerasta.</p>}
          <ul className="pilot-list">
            {rezultatai.duomenys?.pilotai.map((p) => (
              <li key={p.id}>
                <Avatar slapyvardis={p.slapyvardis} size={36} />
                <div className="pilot-main"><b className="callsign">{p.slapyvardis}</b><span className="muted">{p.vardasPavarde ?? "Privatus profilis"}</span></div>
                <span className="pilot-meta"><MapPin size={14} aria-hidden /> {p.regionas}</span>
                <Badge>{p.lygis}</Badge>
                <span className="rating-text"><b>{p.taskai} tšk.</b><span className="muted small">{p.vieta ? `${p.vieta} vieta` : "be reitingo"}</span></span>
                <Link className="btn btn-secondary" to={kelias("piloto-profilis", { p: p.id })}>Peržiūrėti profilį</Link>
              </li>
            ))}
          </ul>
        </Panel>
      </div>
    </WindowFrame>
  );
}

type Profilis = {
  tipas: "savo" | "viešas" | "privatus"; pranesimas?: string;
  profilis: {
    id: number; slapyvardis: string; vardasPavarde?: string; regionas?: string; lygis?: string; profilioMatomumas?: string; narysNuo?: string;
    galimaRedaguoti?: boolean; sezonas?: string; geriausiasRatas?: number | null;
    reitingai?: { kategorija: string; taskai: number; vieta: number | null; pokytis: number; dalyvauta: number; laimeta: number }[];
    pasiekimai?: { pavadinimas: string; aprasymas: string; data: string }[];
    rezultatai?: { lenktyniuId: number; lenktynes: string; data: string; trasa: string; vieta: number | null; geriausiasRatas: number; taskai: number | null; busena: string }[];
    artimiausiosLenktynes?: { id: number; pavadinimas: string; data: string; laikas: string; trasa: string; startoNumeris: number }[];
  };
};

/** «boundary» Piloto profilis – PA „Peržiūrėti piloto profilį“ (ir „Redaguoti piloto profilį“ pradžia) */
export function PilotoProfilis() {
  const [sp] = useSearchParams();
  const { naudotojas, ikelta } = useNaudotojas();
  const id = sp.get("p") ?? (naudotojas?.pilotoId ? String(naudotojas.pilotoId) : null);
  // 1. Atidaryti piloto profilį → 2. Tikrinamas profilio tipas → alt 3 / 4 / 5
  const p = useUzklausa<Profilis>(id ? `piloto-profilis/${id}` : null);
  if (!id) return <WindowFrame id="piloto-profilis">{ikelta && <Reikalauja vaidmuo="Pilotas">{null}</Reikalauja>}</WindowFrame>;
  if (p.klaida) return <WindowFrame id="piloto-profilis"><Klaida tekstas={p.klaida.message} /></WindowFrame>;
  const d = p.duomenys;
  if (!d) return <WindowFrame id="piloto-profilis"><p className="muted">Įkeliama…</p></WindowFrame>;
  if (d.tipas === "privatus") {
    return (
      <WindowFrame id="piloto-profilis" title={d.profilis.slapyvardis} lead="Piloto profilis">
        <Panel className="locked">
          <Lock size={28} aria-hidden />
          <h2>{d.pranesimas}</h2>
          <p className="muted">Pilotas {d.profilis.slapyvardis} pasirinko nerodyti savo duomenų kitiems naudotojams.</p>
        </Panel>
      </WindowFrame>
    );
  }
  const pr = d.profilis;
  const r = pr.reitingai?.[0];
  return (
    <WindowFrame id="piloto-profilis" title={d.tipas === "savo" ? "Mano profilis" : pr.slapyvardis} lead={pr.vardasPavarde}>
      <section className="profile-head panel">
        <Avatar slapyvardis={pr.slapyvardis} size={72} />
        <div className="profile-name">
          <h2 className="callsign-xl">{pr.slapyvardis}</h2>
          <p className="muted">{pr.vardasPavarde} · narys nuo {pr.narysNuo && datosTekstas(pr.narysNuo)}</p>
          <div className="chips">
            <span className="chip"><MapPin size={14} aria-hidden /> {pr.regionas}</span>
            <span className="chip"><Award size={14} aria-hidden /> {pr.lygis}</span>
            <Badge tone={busenosTonas(pr.profilioMatomumas ?? "")}>{pr.profilioMatomumas} profilis</Badge>
          </div>
        </div>
        {pr.galimaRedaguoti && <Link className="btn btn-primary" to={kelias("profilio-redagavimas")}>Redaguoti profilį</Link>}
      </section>
      <div className="stats">
        <Stat label={`Taškai (${pr.sezonas ?? "sezonas"})`} value={r?.taskai ?? 0} note={r?.vieta ? `${r.vieta} vieta` : "dar nėra reitingo"} />
        <Stat label="Dalyvauta lenktynių" value={r?.dalyvauta ?? 0} />
        <Stat label="Pergalės" value={r?.laimeta ?? 0} />
        <Stat label="Geriausias ratas" value={sekundes(pr.geriausiasRatas)} />
      </div>
      <div className="two-col">
        <Panel title="Paskutiniai rezultatai">
          {pr.rezultatai?.length ? (
            <Table head={["Lenktynės", "Data", "Vieta", "Ratas", "Taškai"]} rows={pr.rezultatai.map((x) => [
              <Link key="l" to={kelias("turnyrine-lentele", { l: x.lenktyniuId })}>{x.lenktynes}</Link>, datosTekstas(x.data),
              x.vieta ?? "–", sekundes(x.geriausiasRatas), x.busena === "Patvirtintas" ? x.taskai ?? 0 : <Badge tone="warn">{x.busena}</Badge>,
            ])} />
          ) : <p className="empty">Rezultatų dar nėra.</p>}
        </Panel>
        <Panel title="Pasiekimai">
          {pr.pasiekimai?.length ? (
            <ul className="achievements">
              {pr.pasiekimai.map((a) => <li key={a.pavadinimas}><span className="ach-icon"><Trophy size={18} aria-hidden /></span><div><b>{a.pavadinimas}</b><span className="muted">{a.aprasymas} · {datosTekstas(a.data)}</span></div></li>)}
            </ul>
          ) : <p className="empty">Pasiekimų dar nėra.</p>}
          {!!pr.artimiausiosLenktynes?.length && (
            <>
              <h3 className="sub-title">Artimiausios lenktynės</h3>
              <ul className="race-list">
                {pr.artimiausiosLenktynes.map((l) => (
                  <li key={l.id}><DateBlock iso={l.data} time={l.laikas} /><div className="race-main"><b>{l.pavadinimas}</b><span className="muted">{l.trasa} · starto Nr. {l.startoNumeris}</span></div></li>
                ))}
              </ul>
            </>
          )}
        </Panel>
      </div>
    </WindowFrame>
  );
}

type RedaguojamiDuomenys = { vardas: string; pavarde: string; telefonas: string | null; elPastas: string; slapyvardis: string; regionas: string; lygis: string; profilioMatomumas: string; lygiai: string[]; matomumai: string[] };

/** «boundary» Profilio redagavimo langas – PA „Redaguoti piloto profilį“ */
export function ProfilioRedagavimoLangas() {
  return <WindowFrame id="profilio-redagavimas"><Reikalauja vaidmuo="Pilotas"><ProfilioForma /></Reikalauja></WindowFrame>;
}

function ProfilioForma() {
  const n = useNotice();
  const { atnaujinti } = useNaudotojas();
  // 3. Pasirenka „Redaguoti profilį“ → 4. Pateikia esamo profilio duomenis
  const esami = useUzklausa<RedaguojamiDuomenys>("profilio-redagavimas");
  const [f, setF] = useState<RedaguojamiDuomenys | null>(null);
  useEffect(() => { if (esami.duomenys) setF(esami.duomenys); }, [esami.duomenys]);
  if (esami.klaida) return <Klaida tekstas={esami.klaida.message} />;
  if (!f) return <p className="muted">Įkeliama…</p>;
  const set = (k: keyof RedaguojamiDuomenys) => (e: { target: { value: string } }) => setF({ ...f, [k]: e.target.value });
  // 5. Pateikia atnaujintus duomenis → 6. Patikrinamas → opt 7–8 sėkmė | 9 klaida
  const issaugoti = async () => {
    if (await veiksmas("profilio-redagavimas", "PUT", f, n)) await atnaujinti();
  };
  return (
    <div className="split-layout reverse">
      <Panel title="Profilio duomenys">
        <div className="form grid2">
          <Field label="Vardas"><input value={f.vardas} onChange={set("vardas")} /></Field>
          <Field label="Pavardė"><input value={f.pavarde} onChange={set("pavarde")} /></Field>
          <Field label="Slapyvardis" hint="3–30 raidžių, skaitmenų, „_“ arba „-“"><input value={f.slapyvardis} onChange={set("slapyvardis")} /></Field>
          <Field label="Telefonas"><input value={f.telefonas ?? ""} onChange={set("telefonas")} placeholder="+370…" /></Field>
          <Field label="Regionas"><input value={f.regionas} onChange={set("regionas")} /></Field>
          <Field label="Lygis"><select value={f.lygis} onChange={set("lygis")}>{f.lygiai.map((l) => <option key={l}>{l}</option>)}</select></Field>
          <Field label="Profilio matomumas"><select value={f.profilioMatomumas} onChange={set("profilioMatomumas")}>{f.matomumai.map((l) => <option key={l}>{l}</option>)}</select></Field>
          <Field label="El. paštas"><input value={f.elPastas} disabled /></Field>
        </div>
        <div className="actions"><button className="btn btn-primary" onClick={issaugoti}>Išsaugoti pakeitimus</button></div>
        {n.view}
      </Panel>
      <Panel title="Kaip jus matys kiti" className="preview">
        <div className="preview-card">
          <Avatar slapyvardis={f.slapyvardis || "?"} size={64} />
          <b className="callsign-lg">{f.slapyvardis || "?"}</b>
          <span className="muted">{f.regionas}, {f.lygis.toLowerCase()}</span>
          <Badge tone={f.profilioMatomumas === "Viešas" ? "ok" : "warn"}>{f.profilioMatomumas} profilis</Badge>
        </div>
      </Panel>
    </div>
  );
}

type PriminimoForma = { lenktynes: { id: number; pavadinimas: string; data: string; laikas: string; trasa: string; registracijosPabaiga: string }; metodai: string[]; pazymetas: string | null; siuntimoLaikas: string };

/** «boundary» Priminimo kūrimo langas – PA „Sukurti priminimą apie registracijos terminą“ */
export function PriminimoKurimoLangas() {
  return <WindowFrame id="priminimo-kurimas"><Reikalauja vaidmuo="Pilotas"><PriminimoKurimas /></Reikalauja></WindowFrame>;
}

function PriminimoKurimas() {
  const [sp] = useSearchParams();
  const n = useNotice();
  // 3. Pasirenka sukurti priminimą → 4. Patikrina pasirinktą metodą → 5. Pateikiami metodai su pažymėtu anksčiau naudotu
  const forma = useUzklausa<PriminimoForma>(`priminimai/kurimas/${sp.get("l") ?? 0}`);
  const [budas, setBudas] = useState<string | null>(null);
  const [klausimas, setKlausimas] = useState<{ id: number; tekstas: string } | null>(null);
  const [baigta, setBaigta] = useState(false);
  useEffect(() => { if (forma.duomenys && budas === null) setBudas(forma.duomenys.pazymetas ?? "Elektroniniu paštu"); }, [forma.duomenys, budas]);
  if (forma.klaida) return <Klaida tekstas={forma.klaida.message} />;
  const f = forma.duomenys;
  if (!f) return <p className="muted">Įkeliama…</p>;
  const liko = Math.ceil((new Date(f.lenktynes.registracijosPabaiga + "T23:59:00").getTime() - Date.now()) / 86400000);

  // 6. Pasirenka metodą → 7. Išsaugomas priminimas → 8. Paklausiama, ar išsaugoti metodą
  const sukurti = async () => {
    try {
      const a = await api<Atsakymas<{ priminimoId: number }>>("priminimai", { method: "POST", body: { lenktyniuId: f.lenktynes.id, budas } });
      setKlausimas({ id: a.duomenys.priminimoId, tekstas: a.pranesimas });
      n.clear();
    } catch (e) { n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko susisiekti su serveriu"); }
  };
  // 9. Pasirenkama → opt 10. Išsaugomas pasirinkimas → opt 11. El. laiškas → 12. Sėkmingos registracijos žinutė
  const atsakyti = async (issaugoti: boolean) => {
    if (!klausimas) return;
    if (await veiksmas(`priminimai/${klausimas.id}/metodas`, "POST", { issaugotiMetoda: issaugoti }, n)) { setKlausimas(null); setBaigta(true); }
  };
  return (
    <div className="split-layout">
      <Panel className="deadline">
        <p className="muted">Registracija į „{f.lenktynes.pavadinimas}“ baigiasi</p>
        <p className="deadline-big">{liko > 0 ? `po ${liko} d.` : "šiandien"}</p>
        <p className="muted">{datosTekstas(f.lenktynes.registracijosPabaiga)}. Lenktynės – {datosTekstas(f.lenktynes.data)} {f.lenktynes.laikas}, {f.lenktynes.trasa}.</p>
        <p className="muted small">Priminimas bus išsiųstas {f.siuntimoLaikas}.</p>
      </Panel>
      <Panel title="Kaip priminti?">
        <div className="choice-grid" role="radiogroup" aria-label="Priminimo būdas">
          {f.metodai.map((b) => {
            const Ikona = b === "Elektroniniu paštu" ? Mail : Bell;
            return (
              <button key={b} role="radio" aria-checked={budas === b} disabled={baigta || !!klausimas} className={`choice ${budas === b ? "on" : ""}`} onClick={() => setBudas(b)}>
                <Ikona size={22} aria-hidden /><b>{b}</b>
                <span>{b === f.pazymetas ? "Anksčiau naudotas būdas" : b === "Elektroniniu paštu" ? "Laiškas jūsų el. paštu" : "Pranešimas pagrindiniame lange"}</span>
              </button>
            );
          })}
        </div>
        {!klausimas && !baigta && <div className="actions"><button className="btn btn-primary" onClick={sukurti}>Sukurti priminimą</button></div>}
        {klausimas && (
          <div className="confirm">
            <p><b>{klausimas.tekstas}</b></p>
            <div className="actions">
              <button className="btn btn-primary" onClick={() => atsakyti(true)}>Taip, išsaugoti</button>
              <button className="btn btn-secondary" onClick={() => atsakyti(false)}>Ne</button>
            </div>
          </div>
        )}
        {n.view}
        {baigta && <Link className="btn btn-text" to={kelias("lenktyniu-informacija", { l: f.lenktynes.id })}><Calendar size={16} aria-hidden /> Grįžti į lenktynių informaciją</Link>}
      </Panel>
    </div>
  );
}
