// Lenktynių organizavimo posistemė (Gabrielius Paulikas): PA „Sukurti lenktynes“, „Redaguoti lenktynių duomenis“,
// „Registruotis į lenktynes“, „Peržiūrėti lenktynių kalendorių“, „Patikrinti oro sąlygas ir atnaujinti lenktynių statusą“.
import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { Bell, CloudRain, MapPin, Plus, Thermometer, Wind } from "lucide-react";
import { ApiKlaida, Atsakymas, api, datosTekstas, laikoTekstas, siandien, useUzklausa, veiksmas } from "../api";
import { WindGauge } from "../components/charts";
import { Avatar, Badge, DateBlock, Field, Klaida, Panel, Progress, Reikalauja, Segmented, Stat, WindowFrame, busenosTonas, useNotice } from "../components/ui";
import { useNaudotojas } from "../naudotojas";
import { kelias } from "./navigacija";

export type LenktyniuSantrauka = {
  id: number; pavadinimas: string; data: string; laikas: string; trasa: string; trasosVieta: string; busena: string; kategorija: string;
  reitingines: boolean; aprasymas: string | null; registracijosPabaiga: string; maks: number; uzimta: number; laisvu: number;
  uzsiregistraves: boolean; startoNumeris: number | null;
};

const MENESIAI = ["Sausis", "Vasaris", "Kovas", "Balandis", "Gegužė", "Birželis", "Liepa", "Rugpjūtis", "Rugsėjis", "Spalis", "Lapkritis", "Gruodis"];

function LenktyniuEilute({ l, children }: { l: LenktyniuSantrauka; children?: React.ReactNode }) {
  return (
    <li>
      <DateBlock iso={l.data} time={l.laikas} />
      <div className="race-main"><b>{l.pavadinimas}</b><span className="muted"><MapPin size={14} aria-hidden /> {l.trasa}, {l.kategorija}{l.reitingines ? "" : " · nereitinginės"}</span></div>
      <Progress value={l.uzimta} max={l.maks} label={`Užimta ${l.uzimta} iš ${l.maks} vietų`} />
      <Badge tone={busenosTonas(l.busena)}>{l.busena}</Badge>
      {children}
    </li>
  );
}

// ------------------------------------------------------------------ PA „Peržiūrėti lenktynių kalendorių“

type Kalendorius = { metai: number; menuo: number; pranesimas: string | null; filtrai: { trasos: { id: number; pavadinimas: string }[]; busenos: string[] }; lenktynes: LenktyniuSantrauka[] };

/** «boundary» Lenktynių kalendoriaus langas */
export function LenktyniuKalendoriausLangas() {
  return <WindowFrame id="kalendorius"><Reikalauja><Kalendorius /></Reikalauja></WindowFrame>;
}

function Kalendorius() {
  const sianDien = new Date();
  const [metai, setMetai] = useState(sianDien.getFullYear());
  const [menuo, setMenuo] = useState(sianDien.getMonth() + 1);
  const [trasaId, setTrasaId] = useState("");
  const [busena, setBusena] = useState("");
  // 1–3. Atidaryti kalendorių → Gauti mėnesio lenktynes; opt 4–6. Filtrai → Atrinkti → Atnaujintas kalendorius
  const k = useUzklausa<Kalendorius>(`kalendorius?metai=${metai}&menuo=${menuo}&trasaId=${trasaId}&busena=${encodeURIComponent(busena)}`);
  const keisti = (d: number) => { const m = menuo + d; setMetai(metai + Math.floor((m - 1) / 12)); setMenuo(((m - 1) % 12 + 12) % 12 + 1); };
  const pirmas = new Date(metai, menuo - 1, 1);
  const dienu = new Date(metai, menuo, 0).getDate();
  const poslinkis = (pirmas.getDay() + 6) % 7;
  const langeliai = [...Array(poslinkis).fill(null), ...Array.from({ length: dienu }, (_, i) => i + 1)];
  const iso = (d: number) => `${metai}-${String(menuo).padStart(2, "0")}-${String(d).padStart(2, "0")}`;
  return (
    <>
      <Panel>
        <div className="toolbar">
          <div className="month-nav">
            <button className="btn btn-secondary" onClick={() => keisti(-1)} aria-label="Ankstesnis mėnuo">‹</button>
            <b>{metai} m. {MENESIAI[menuo - 1].toLowerCase()}</b>
            <button className="btn btn-secondary" onClick={() => keisti(1)} aria-label="Kitas mėnuo">›</button>
          </div>
          <Field label="Trasa">
            <select value={trasaId} onChange={(e) => setTrasaId(e.target.value)}><option value="">Visos</option>{k.duomenys?.filtrai.trasos.map((t) => <option key={t.id} value={t.id}>{t.pavadinimas}</option>)}</select>
          </Field>
          <Field label="Būsena">
            <select value={busena} onChange={(e) => setBusena(e.target.value)}><option value="">Visos</option>{k.duomenys?.filtrai.busenos.map((b) => <option key={b}>{b}</option>)}</select>
          </Field>
        </div>
        <div className="month" role="grid" aria-label="Mėnesio kalendorius">
          {["Pr", "An", "Tr", "Kt", "Pn", "Št", "Sk"].map((d) => <div key={d} className="month-dow" role="columnheader">{d}</div>)}
          {langeliai.map((d, i) => (
            <div key={i} className={`month-day ${d ? "" : "blank"} ${d && iso(d) === siandien() ? "today" : ""}`} role="gridcell">
              {d && <span className="day-num">{d}</span>}
              {d && k.duomenys?.lenktynes.filter((l) => l.data === iso(d)).map((l) => (
                <Link key={l.id} to={kelias("lenktyniu-informacija", { l: l.id })} className={`race-chip tone-${busenosTonas(l.busena)}`}>{l.pavadinimas}</Link>
              ))}
            </div>
          ))}
        </div>
      </Panel>
      <Panel title="Mėnesio lenktynės">
        {k.klaida && <Klaida tekstas={k.klaida.message} />}
        {k.duomenys?.pranesimas && <p className="empty">{k.duomenys.pranesimas}</p>}
        <ul className="race-list">
          {k.duomenys?.lenktynes.map((l) => (
            <LenktyniuEilute key={l.id} l={l}>
              <Link className="btn btn-secondary" to={kelias("lenktyniu-informacija", { l: l.id })}>Informacija</Link>
            </LenktyniuEilute>
          ))}
        </ul>
      </Panel>
    </>
  );
}

// ------------------------------------------------------------------ Lenktynių informacijos langas (kalendorius, registracija, priminimas)

type Informacija = {
  lenktynes: LenktyniuSantrauka; organizatorius?: string; taisykles: string; galimaRegistruotis: boolean; galimaKurtiPriminima?: boolean; turiPriminima?: boolean;
  pilotai?: { pilotoId: number; slapyvardis: string; regionas: string; lygis: string; startoNumeris: number }[];
  oruPatikrinimas?: { laikas: string; temperatura: number; vejoGreitis: number; krituliuKiekis: number; tinkamosSalygos: boolean } | null;
};

/** «boundary» Lenktynių informacijos langas */
export function LenktyniuInformacijosLangas() {
  const [sp] = useSearchParams();
  const { naudotojas, turi } = useNaudotojas();
  const n = useNotice();
  const id = sp.get("l");
  const registracija = sp.get("is") === "registracija";
  // Kalendorius: 7–9 Gauti lenktynių informaciją ir užsiregistravusius pilotus; registracija: 4–5 Pateikti informaciją ir formą
  const info = useUzklausa<Informacija>(id ? (registracija ? `registracijos/lenktynes/${id}` : `kalendorius/lenktynes/${id}`) : null);
  const [sutinka, setSutinka] = useState(false);
  if (!naudotojas && !registracija) return <WindowFrame id="lenktyniu-informacija"><Reikalauja>{null}</Reikalauja></WindowFrame>;
  if (info.klaida) return <WindowFrame id="lenktyniu-informacija"><Klaida tekstas={info.klaida.message} /></WindowFrame>;
  const d = info.duomenys;
  if (!d) return <WindowFrame id="lenktyniu-informacija"><p className="muted">Įkeliama…</p></WindowFrame>;
  const l = d.lenktynes;
  // 6. Patvirtinti registraciją → 7. Tikrinti vietas ir registraciją → alt 8–9 | 10 | 11
  const registruotis = async () => {
    if (await veiksmas("registracijos", "POST", { lenktyniuId: l.id, sutinkaSuTaisyklemis: sutinka }, n)) await info.atnaujinti();
  };
  return (
    <WindowFrame id="lenktyniu-informacija" title={l.pavadinimas} lead={`${datosTekstas(l.data)} ${l.laikas} · ${l.trasa}`}>
      <div className="two-col wide-left">
        <div>
          <div className="stats compact">
            <Stat label="Būsena" value={<Badge tone={busenosTonas(l.busena)}>{l.busena}</Badge>} />
            <Stat label="Laisvos vietos" value={`${l.laisvu} / ${l.maks}`} />
            <Stat label="Registracija iki" value={datosTekstas(l.registracijosPabaiga)} />
            <Stat label="Kategorija" value={l.kategorija} note={l.reitingines ? "reitinginės" : "nereitinginės"} />
          </div>
          <Panel title="Apie lenktynes">
            <p>{l.aprasymas ?? "Aprašymo nėra."}</p>
            <p className="muted"><MapPin size={14} aria-hidden /> {l.trasa}, {l.trasosVieta}{d.organizatorius && ` · organizatorius ${d.organizatorius}`}</p>
            {d.oruPatikrinimas && (
              <p className="muted small">Paskutinis orų patikrinimas {laikoTekstas(d.oruPatikrinimas.laikas)}: {d.oruPatikrinimas.temperatura} °C, vėjas {d.oruPatikrinimas.vejoGreitis} m/s, krituliai {d.oruPatikrinimas.krituliuKiekis} mm – {d.oruPatikrinimas.tinkamosSalygos ? "tinkamos" : "netinkamos"} sąlygos.</p>
            )}
          </Panel>
          {d.pilotai && (
            <Panel title={`Užsiregistravę pilotai (${d.pilotai.length})`}>
              {d.pilotai.length === 0 ? <p className="empty">Dar niekas neužsiregistravo.</p> : (
                <ul className="people">
                  {d.pilotai.map((p) => (
                    <li key={p.pilotoId}><span className="start-no">{p.startoNumeris}</span><Avatar slapyvardis={p.slapyvardis} size={32} />
                      <Link to={kelias("piloto-profilis", { p: p.pilotoId })}><b>{p.slapyvardis}</b></Link><span className="muted">{p.regionas}, {p.lygis.toLowerCase()}</span></li>
                  ))}
                </ul>
              )}
            </Panel>
          )}
        </div>
        <Panel title="Registracija" className="summary">
          {l.uzsiregistraves ? <p><Badge tone="ok">Užsiregistravote</Badge> starto Nr. {l.startoNumeris}</p> : null}
          {d.galimaRegistruotis && !l.uzsiregistraves && turi("Pilotas") && (
            <>
              <p className="field-label">Lenktynių taisyklės</p>
              <p className="rules small">{d.taisykles}</p>
              <label className="check"><input type="checkbox" checked={sutinka} onChange={(e) => setSutinka(e.target.checked)} /> Sutinku su lenktynių taisyklėmis</label>
              <div className="actions"><button className="btn btn-primary" onClick={registruotis}>Patvirtinti registraciją</button></div>
            </>
          )}
          {!d.galimaRegistruotis && !l.uzsiregistraves && <p className="muted">{turi("Pilotas") ? "Registracija į šias lenktynes nevyksta." : "Registruotis gali tik prisijungę pilotai."}</p>}
          {!naudotojas && <Link className="btn btn-secondary" to={kelias("prisijungimas")}>Prisijungti</Link>}
          {n.view}
          {turi("Pilotas") && (d.galimaKurtiPriminima ?? d.galimaRegistruotis) && (
            <div className="actions">
              <Link className="btn btn-secondary" to={kelias("priminimo-kurimas", { l: l.id })}><Bell size={16} aria-hidden /> {d.turiPriminima ? "Priminimas jau sukurtas" : "Sukurti priminimą"}</Link>
            </div>
          )}
        </Panel>
      </div>
    </WindowFrame>
  );
}

// ------------------------------------------------------------------ PA „Registruotis į lenktynes“

type Ivykusios = { id: number; pavadinimas: string; data: string; trasa: string; sezonas: string; kategorija: string; rezultatu: number; greiciausias: number | null };

/** «boundary» Lenktynių sąrašo langas */
export function LenktyniuSarasoLangas() {
  const { turi } = useNaudotojas();
  const [rodyti, setRodyti] = useState<"atviros" | "ivykusios">("atviros");
  // 1. Atidaryti lenktynių sąrašą → 2. Gauti lenktynes su atvira registracija → 3. Pateikti lenktynių sąrašą
  const atviros = useUzklausa<LenktyniuSantrauka[]>("registracijos/lenktynes");
  const ivykusios = useUzklausa<Ivykusios[]>(rodyti === "ivykusios" ? "lenktyniu-lentele/ivykusios" : null);
  return (
    <WindowFrame id="lenktyniu-sarasas" actions={turi("Organizatorius") ? <Link className="btn btn-primary" to={kelias("lenktyniu-kurimas")}><Plus size={16} aria-hidden /> Sukurti lenktynes</Link> : undefined}>
      <Panel>
        <Segmented label="Rodyti" value={rodyti} onChange={setRodyti} options={[{ value: "atviros", label: "Atvira registracija" }, { value: "ivykusios", label: "Įvykusios" }]} />
        {rodyti === "atviros" ? (
          <ul className="race-list">
            {atviros.duomenys?.length === 0 && <p className="empty">Lenktynių su atvira registracija nėra.</p>}
            {atviros.duomenys?.map((l) => (
              <LenktyniuEilute key={l.id} l={l}>
                {l.uzsiregistraves ? <Badge tone="ok">Užsiregistravote</Badge> : null}
                <Link className="btn btn-secondary" to={kelias("lenktyniu-informacija", { l: l.id, is: "registracija" })}>{turi("Pilotas") && !l.uzsiregistraves ? "Registruotis" : "Informacija"}</Link>
              </LenktyniuEilute>
            ))}
          </ul>
        ) : (
          <ul className="race-list">
            {ivykusios.duomenys?.map((l) => (
              <li key={l.id}>
                <DateBlock iso={l.data} />
                <div className="race-main"><b>{l.pavadinimas}</b><span className="muted">{l.trasa} · {l.sezonas} · {l.rezultatu} rezultatai</span></div>
                <Link className="btn btn-secondary" to={kelias("turnyrine-lentele", { l: l.id })}>Turnyrinė lentelė</Link>
              </li>
            ))}
          </ul>
        )}
      </Panel>
    </WindowFrame>
  );
}

// ------------------------------------------------------------------ PA „Sukurti lenktynes“

type KurimoForma = { trasos: { id: number; pavadinimas: string; vieta: string; darboPradzia: string; darboPabaiga: string }[]; kategorijos: string[]; sezonas: { pavadinimas: string; nuo: string; iki: string } | null };

/** «boundary» Lenktynių kūrimo langas */
export function LenktyniuKurimoLangas() {
  return <WindowFrame id="lenktyniu-kurimas"><Reikalauja vaidmuo="Organizatorius"><LenktyniuKurimas /></Reikalauja></WindowFrame>;
}

function LenktyniuKurimas() {
  const n = useNotice();
  const navigate = useNavigate();
  // 1. Atidaryti kūrimo langą → 2. Gauti aktyvių trasų sąrašą → 3. Pateikti kūrimo formą su trasų sąrašu
  const forma = useUzklausa<KurimoForma>("lenktynes/kurimas");
  const [f, setF] = useState({ pavadinimas: "", data: siandien(14), pradziosLaikas: "12:00", trasaId: 0, maksDalyviuSkaicius: 16, registracijosPabaiga: siandien(12), aprasymas: "", reitingines: true, dronoKategorija: "5 colių dronas" });
  const [suAprasymu, setSuAprasymu] = useState(false);
  useEffect(() => { if (forma.duomenys?.trasos.length && !f.trasaId) setF((x) => ({ ...x, trasaId: forma.duomenys!.trasos[0].id })); }, [forma.duomenys, f.trasaId]);
  if (forma.klaida) return <Klaida tekstas={forma.klaida.message} />;
  const trasa = forma.duomenys?.trasos.find((t) => t.id === f.trasaId);
  // 4–6. Pateikti duomenis (opt aprašymas) → 7. Tikrinti, ar trasa laisva → alt 8–9 sukurtos | 10 trasa užimta
  const pateikti = async () => {
    const a = await veiksmas<{ id: number }>("lenktynes", "POST", { ...f, aprasymas: suAprasymu ? f.aprasymas : null }, n);
    if (a) setTimeout(() => navigate(kelias("lenktyniu-informacija", { l: a.duomenys.id })), 1200);
  };
  const set = (k: string) => (e: { target: { value: string } }) => setF({ ...f, [k]: k === "trasaId" || k === "maksDalyviuSkaicius" ? Number(e.target.value) : e.target.value });
  return (
    <div className="split-layout reverse">
      <Panel title="Lenktynių duomenys">
        <div className="form grid2">
          <Field label="Pavadinimas"><input value={f.pavadinimas} onChange={set("pavadinimas")} placeholder="pvz., Žiemos taurė #4" /></Field>
          <Field label="Trasa"><select value={f.trasaId} onChange={set("trasaId")}>{forma.duomenys?.trasos.map((t) => <option key={t.id} value={t.id}>{t.pavadinimas}</option>)}</select></Field>
          <Field label="Data"><input type="date" value={f.data} onChange={set("data")} /></Field>
          <Field label="Pradžios laikas" hint={trasa ? `Trasa dirba ${trasa.darboPradzia}–${trasa.darboPabaiga}` : undefined}><input type="time" value={f.pradziosLaikas} onChange={set("pradziosLaikas")} /></Field>
          <Field label="Maks. dalyvių skaičius"><input type="number" min={2} max={64} value={f.maksDalyviuSkaicius} onChange={set("maksDalyviuSkaicius")} /></Field>
          <Field label="Registracijos pabaiga"><input type="date" value={f.registracijosPabaiga} onChange={set("registracijosPabaiga")} /></Field>
          <Field label="Drono kategorija"><select value={f.dronoKategorija} onChange={set("dronoKategorija")}>{forma.duomenys?.kategorijos.map((k) => <option key={k}>{k}</option>)}</select></Field>
          <label className="check"><input type="checkbox" checked={f.reitingines} onChange={(e) => setF({ ...f, reitingines: e.target.checked })} /> Reitinginės lenktynės</label>
        </div>
        <label className="check"><input type="checkbox" checked={suAprasymu} onChange={(e) => setSuAprasymu(e.target.checked)} /> Pridėti aprašymą</label>
        {suAprasymu && <Field label="Aprašymas"><textarea rows={3} value={f.aprasymas} onChange={set("aprasymas")} /></Field>}
        <div className="actions"><button className="btn btn-primary" onClick={pateikti}>Sukurti lenktynes</button></div>
        {n.view}
      </Panel>
      <Panel title="Sezonas" className="summary">
        {forma.duomenys?.sezonas ? <p>Lenktynės bus priskirtos aktyviam sezonui <b>{forma.duomenys.sezonas.pavadinimas}</b> ({datosTekstas(forma.duomenys.sezonas.nuo)} – {datosTekstas(forma.duomenys.sezonas.iki)}).</p> : <p className="muted">Aktyvaus sezono nėra.</p>}
        <p className="muted small">Lenktynės užima trasą nuo pradžios iki trasos darbo pabaigos, todėl tą dieną trasoje neturi būti kitų lenktynių ir vėliau pasibaigiančių treniruočių rezervacijų.</p>
      </Panel>
    </div>
  );
}

// ------------------------------------------------------------------ PA „Redaguoti lenktynių duomenis“

type Organizuojama = { id: number; pavadinimas: string; data: string; laikas: string; trasa: string; busena: string; dalyviu: number; maks: number; redaguojamos: boolean };

/** «boundary» Organizuojamų lenktynių sąrašo langas */
export function OrganizuojamuLenktyniuSarasoLangas() {
  return <WindowFrame id="organizuojamos"><Reikalauja vaidmuo="Organizatorius"><Organizuojamos /></Reikalauja></WindowFrame>;
}

function Organizuojamos() {
  const navigate = useNavigate();
  const n = useNotice();
  // 1. Atidaryti organizuojamų lenktynių sąrašą → 2. Gauti organizatoriaus lenktynes → 3. Pateikti lenktynių sąrašą
  const sarasas = useUzklausa<Organizuojama[]>("lenktynes/organizuojamos");
  // 4. Pasirinkti lenktynes → 5. Tikrinti būseną → alt 6. Redagavimo forma | 13. Klaida
  const pasirinkti = async (id: number) => {
    try {
      await api(`lenktynes/${id}/redagavimas`);
      navigate(kelias("lenktyniu-redagavimas", { l: id }));
    } catch (e) { n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko susisiekti su serveriu"); }
  };
  return (
    <Panel>
      {n.view}
      {sarasas.klaida && <Klaida tekstas={sarasas.klaida.message} />}
      <ul className="race-list">
        {sarasas.duomenys?.map((l) => (
          <li key={l.id}>
            <DateBlock iso={l.data} time={l.laikas} />
            <div className="race-main"><b>{l.pavadinimas}</b><span className="muted">{l.trasa}</span></div>
            <Progress value={l.dalyviu} max={l.maks} />
            <Badge tone={busenosTonas(l.busena)}>{l.busena}</Badge>
            <button className="btn btn-secondary" onClick={() => pasirinkti(l.id)}>Redaguoti</button>
          </li>
        ))}
      </ul>
    </Panel>
  );
}

type RedagavimoForma = { id: number; pavadinimas: string; busena: string; data: string; pradziosLaikas: string; trasaId: number; maksDalyviuSkaicius: number; aprasymas: string | null; dalyviu: number; trasos: { id: number; pavadinimas: string; darboPradzia: string; darboPabaiga: string }[] };

/** «boundary» Lenktynių redagavimo langas */
export function LenktyniuRedagavimoLangas() {
  return <WindowFrame id="lenktyniu-redagavimas"><Reikalauja vaidmuo="Organizatorius"><LenktyniuRedagavimas /></Reikalauja></WindowFrame>;
}

function LenktyniuRedagavimas() {
  const [sp] = useSearchParams();
  const n = useNotice();
  const forma = useUzklausa<RedagavimoForma>(`lenktynes/${sp.get("l") ?? 0}/redagavimas`);
  const [f, setF] = useState<RedagavimoForma | null>(null);
  useEffect(() => { if (forma.duomenys) setF(forma.duomenys); }, [forma.duomenys]);
  if (forma.klaida) return <Klaida tekstas={forma.klaida.message} />;
  if (!f) return <p className="muted">Įkeliama…</p>;
  const set = (k: keyof RedagavimoForma) => (e: { target: { value: string } }) => setF({ ...f, [k]: k === "trasaId" || k === "maksDalyviuSkaicius" ? Number(e.target.value) : e.target.value });
  // 7. Pateikti pakeistus duomenis → 8. Tikrinti, ar trasa laisva → alt 9–11 atnaujinti | 12 užimta
  const issaugoti = () => veiksmas(`lenktynes/${f.id}`, "PUT", { data: f.data, pradziosLaikas: f.pradziosLaikas, trasaId: f.trasaId, maksDalyviuSkaicius: f.maksDalyviuSkaicius, aprasymas: f.aprasymas }, n);
  return (
    <div className="split-layout reverse">
      <Panel title={f.pavadinimas} aside={<Badge tone={busenosTonas(f.busena)}>{f.busena}</Badge>}>
        <div className="form grid2">
          <Field label="Data"><input type="date" value={f.data} onChange={set("data")} /></Field>
          <Field label="Pradžios laikas"><input type="time" value={f.pradziosLaikas} onChange={set("pradziosLaikas")} /></Field>
          <Field label="Trasa"><select value={f.trasaId} onChange={set("trasaId")}>{f.trasos.map((t) => <option key={t.id} value={t.id}>{t.pavadinimas} ({t.darboPradzia}–{t.darboPabaiga})</option>)}</select></Field>
          <Field label="Maks. dalyvių skaičius" hint={`Užsiregistravo ${f.dalyviu}`}><input type="number" min={Math.max(2, f.dalyviu)} max={64} value={f.maksDalyviuSkaicius} onChange={set("maksDalyviuSkaicius")} /></Field>
        </div>
        <Field label="Aprašymas"><textarea rows={3} value={f.aprasymas ?? ""} onChange={set("aprasymas")} /></Field>
        <div className="actions"><button className="btn btn-primary" onClick={issaugoti}>Išsaugoti pakeitimus</button></div>
        {n.view}
      </Panel>
      <Panel title="Pranešimas pilotams" className="summary">
        <p className="muted">Išsaugojus pakeitimus, {f.dalyviu} užsiregistravę pilotai pagrindiniame lange gaus pranešimą apie pasikeitusius lenktynių duomenis.</p>
      </Panel>
    </div>
  );
}

// ------------------------------------------------------------------ PA „Patikrinti oro sąlygas ir atnaujinti lenktynių statusą“

type Artejancios = { id: number; pavadinimas: string; data: string; laikas: string; trasa: string; vieta: string; busena: string; paskutinisPatikrinimas: { laikas: string; tinkamosSalygos: boolean } | null };

/** «boundary» Artėjančių lenktynių sąrašo langas */
export function ArtejanciuLenktyniuSarasoLangas() {
  return <WindowFrame id="artejancios"><Reikalauja vaidmuo="Organizatorius"><Artejancios /></Reikalauja></WindowFrame>;
}

function Artejancios() {
  // 1. Atidaryti artėjančių lenktynių sąrašą → 2. Gauti artimiausių 7 dienų lenktynes → 3. Pateikti sąrašą
  const sarasas = useUzklausa<Artejancios[]>("oro-salygos/artejancios");
  return (
    <Panel>
      {sarasas.klaida && <Klaida tekstas={sarasas.klaida.message} />}
      {sarasas.duomenys?.length === 0 && <p className="empty">Artimiausias 7 dienas lenktynių nėra.</p>}
      <ul className="race-list">
        {sarasas.duomenys?.map((l) => (
          <li key={l.id}>
            <DateBlock iso={l.data} time={l.laikas} />
            <div className="race-main"><b>{l.pavadinimas}</b><span className="muted"><MapPin size={14} aria-hidden /> {l.vieta}</span></div>
            <Badge tone={busenosTonas(l.busena)}>{l.busena}</Badge>
            {l.paskutinisPatikrinimas && <span className="muted small">{laikoTekstas(l.paskutinisPatikrinimas.laikas)}: {l.paskutinisPatikrinimas.tinkamosSalygos ? "tinka" : "netinka"}</span>}
            <Link className="btn btn-secondary" to={kelias("oro-salygos", { l: l.id })}>Tikrinti orus</Link>
          </li>
        ))}
      </ul>
    </Panel>
  );
}

type Patikrinimas = {
  lenktynes: { id: number; pavadinimas: string; data: string; laikas: string; trasa: string; vieta: string; busena: string };
  prognoze: { temperatura: number; vejoGreitis: number; krituliai: number; saltinis: string }; ribos: { vejoGreitis: number; krituliai: number };
  tinkamos: boolean; vejasTinka: boolean; krituliaiTinka: boolean;
};

/** «boundary» Oro sąlygų įvertinimo langas */
export function OroSalyguIvertinimoLangas() {
  return <WindowFrame id="oro-salygos"><Reikalauja vaidmuo="Organizatorius"><OroSalygos /></Reikalauja></WindowFrame>;
}

function OroSalygos() {
  const [sp] = useSearchParams();
  const n = useNotice();
  const id = sp.get("l");
  const [p, setP] = useState<Atsakymas<Patikrinimas> | null>(null);
  const [klaida, setKlaida] = useState<string | null>(null);
  const [busena, setBusena] = useState<string | null>(null);
  // 4. Pasirinkti lenktynes → 5–6. Užklausti / grąžinti prognozę → 7. Įvertinti → 8. Išsaugoti → 9. Pateikti prognozę ir įvertinimą
  const pradeta = useRef<string | null>(null);
  useEffect(() => {
    if (!id || pradeta.current === id) return;
    pradeta.current = id;
    setP(null); setKlaida(null); n.clear();
    api<Atsakymas<Patikrinimas>>(`oro-salygos/${id}/patikrinimas`, { method: "POST" })
      .then((a) => { setP(a); setBusena(a.duomenys.lenktynes.busena); })
      .catch((e) => setKlaida(e instanceof ApiKlaida ? e.message : "Nepavyko susisiekti su serveriu"));
  }, [id]); // eslint-disable-line react-hooks/exhaustive-deps
  if (klaida) return <Klaida tekstas={klaida} />;
  if (!p) return <p className="muted">Užklausiama orų prognozė…</p>;
  const d = p.duomenys;
  // alt [tinkamos] 10–12 | [netinkamos] 13–16
  const patvirtinti = async () => { const a = await veiksmas<{ busena: string }>(`oro-salygos/${d.lenktynes.id}/patvirtinti`, "POST", {}, n); if (a) setBusena(a.duomenys.busena); };
  const veiksmasNetinkamoms = async (v: "atideti" | "atsaukti") => { const a = await veiksmas<{ busena: string }>(`oro-salygos/${d.lenktynes.id}/veiksmas`, "POST", { veiksmas: v }, n); if (a) setBusena(a.duomenys.busena); };
  const baigta = busena !== d.lenktynes.busena;
  return (
    <>
      <p className="lead">{d.lenktynes.pavadinimas}, {datosTekstas(d.lenktynes.data)} {d.lenktynes.laikas}, {d.lenktynes.vieta} · prognozė: {d.prognoze.saltinis}</p>
      <div className="weather">
        <Panel title="Vėjas" aside={<Wind size={20} aria-hidden />}>
          <WindGauge value={d.prognoze.vejoGreitis} limit={d.ribos.vejoGreitis} />
          <p className="muted small center">Leistina riba {d.ribos.vejoGreitis} m/s</p>
        </Panel>
        <Panel title="Temperatūra" aside={<Thermometer size={20} aria-hidden />}>
          <p className="big-reading">{d.prognoze.temperatura}<small> °C</small></p>
        </Panel>
        <Panel title="Krituliai" aside={<CloudRain size={20} aria-hidden />}>
          <p className="big-reading">{String(d.prognoze.krituliai).replace(".", ",")}<small> mm</small></p>
          <Badge tone={d.krituliaiTinka ? "ok" : "bad"}>Riba {d.ribos.krituliai} mm</Badge>
        </Panel>
      </div>
      <div className={`verdict ${d.tinkamos ? "ok" : "bad"}`}>
        <b>{d.tinkamos ? "Sąlygos tinkamos" : "Sąlygos netinkamos"}</b>
        <span>{p.pranesimas}</span>
      </div>
      <div className="actions">
        {d.tinkamos ? (
          <button className="btn btn-primary" disabled={baigta} onClick={patvirtinti}>Patvirtinti lenktynes</button>
        ) : (
          <>
            <button className="btn btn-secondary" disabled={baigta} onClick={() => veiksmasNetinkamoms("atideti")}>Atidėti (vėliau redaguoti datą)</button>
            <button className="btn btn-danger" disabled={baigta} onClick={() => veiksmasNetinkamoms("atsaukti")}>Atšaukti lenktynes</button>
          </>
        )}
        {baigta && busena === "Atidėtos" && <Link className="btn btn-text" to={kelias("lenktyniu-redagavimas", { l: d.lenktynes.id })}>Redaguoti lenktynių datą</Link>}
      </div>
      {n.view}
    </>
  );
}
