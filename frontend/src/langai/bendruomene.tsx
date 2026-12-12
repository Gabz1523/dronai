// Bendruomenės turinio posistemė (Arnas Manionis): PA „Sukurti naujieną“, „Redaguoti naujieną“, „Peržiūrėti naujieną“,
// „Prenumeruoti naujienlaiškį“, „Sukurti naujienlaiškį“.
import { useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { Mail, Pencil } from "lucide-react";
import { ApiKlaida, Atsakymas, api, datosTekstas, laikoTekstas, useUzklausa, veiksmas } from "../api";
import { DroneMark } from "../components/art";
import { Field, Klaida, Panel, Reikalauja, Table, WindowFrame, useNotice } from "../components/ui";
import { useNaudotojas } from "../naudotojas";
import { kelias } from "./navigacija";

export type Naujiena = { id: number; pavadinimas: string; turinys: string; autorius: string; paskelbimoData: string; atnaujinimoData: string | null; nuotraukosNuoroda: string | null; paskelbta: boolean };

function NaujienosStraipsnis({ n }: { n: Pick<Naujiena, "pavadinimas" | "turinys" | "autorius" | "paskelbimoData" | "atnaujinimoData" | "nuotraukosNuoroda"> }) {
  return (
    <article className="article panel">
      {n.nuotraukosNuoroda && <img className="article-img" src={n.nuotraukosNuoroda} alt="" />}
      <div className="article-body">
        <div className="article-head">
          <div>
            <h2 className="article-title">{n.pavadinimas || "Naujienos pavadinimas"}</h2>
            <p className="muted small">{n.autorius}, {n.paskelbimoData && datosTekstas(n.paskelbimoData)}{n.atnaujinimoData && ` · atnaujinta ${datosTekstas(n.atnaujinimoData)}`}</p>
          </div>
        </div>
        {(n.turinys || "Naujienos turinys…").split("\n").map((p, i) => <p key={i}>{p}</p>)}
      </div>
    </article>
  );
}

/** «boundary» Naujienos langas – PA „Peržiūrėti naujieną“ */
export function NaujienosLangas() {
  const [sp] = useSearchParams();
  // 1. Atidaryti naujieną → 2. Gauti naujienos duomenis → 3. Pateikti naujienos informaciją
  const n = useUzklausa<{ naujiena: Naujiena; galimaRedaguoti: boolean }>(`naujienos/${sp.get("n") ?? 0}`);
  const kitos = useUzklausa<Naujiena[]>("naujienos");
  const d = n.duomenys;
  return (
    <WindowFrame id="naujiena" title={d?.naujiena.pavadinimas ?? "Naujiena"} lead={d && !d.naujiena.paskelbta ? "Juodraštis – matomas tik organizatoriams" : undefined}
      actions={d?.galimaRedaguoti ? <Link className="btn btn-secondary" to={kelias("naujienos-redagavimas", { n: d.naujiena.id })}><Pencil size={16} aria-hidden /> Redaguoti naujieną</Link> : undefined}>
      {n.klaida && <Klaida tekstas={n.klaida.message} />}
      {d && (
        <div className="two-col wide-left">
          <NaujienosStraipsnis n={d.naujiena} />
          <Panel title="Kitos naujienos">
            <ul className="news-list">
              {kitos.duomenys?.filter((x) => x.id !== d.naujiena.id).slice(0, 6).map((x) => (
                <li key={x.id}><Link to={kelias("naujiena", { n: x.id })}><b>{x.pavadinimas}</b></Link><span className="muted small">{datosTekstas(x.paskelbimoData)}</span></li>
              ))}
            </ul>
          </Panel>
        </div>
      )}
    </WindowFrame>
  );
}

function NaujienosForma({ pradine, mygtukas, onSubmit, onCancel }: {
  pradine: { pavadinimas: string; turinys: string; nuotraukosNuoroda: string | null; paskelbta: boolean }; mygtukas: string;
  onSubmit: (f: { pavadinimas: string; turinys: string; nuotraukosNuoroda: string | null; paskelbta: boolean }) => void; onCancel?: () => void;
}) {
  const [f, setF] = useState(pradine);
  const { naudotojas } = useNaudotojas();
  return (
    <div className="two-col">
      <Panel title="Naujienos duomenys">
        <Field label="Pavadinimas" hint="5–150 simbolių"><input value={f.pavadinimas} onChange={(e) => setF({ ...f, pavadinimas: e.target.value })} /></Field>
        <Field label="Turinys" hint="20–5000 simbolių"><textarea rows={9} value={f.turinys} onChange={(e) => setF({ ...f, turinys: e.target.value })} /></Field>
        <Field label="Nuotraukos nuoroda (nebūtina)"><input value={f.nuotraukosNuoroda ?? ""} onChange={(e) => setF({ ...f, nuotraukosNuoroda: e.target.value || null })} placeholder="https://…" /></Field>
        <label className="check"><input type="checkbox" checked={f.paskelbta} onChange={(e) => setF({ ...f, paskelbta: e.target.checked })} /> Paskelbti (nepažymėjus – juodraštis)</label>
        <div className="actions">
          <button className="btn btn-primary" onClick={() => onSubmit(f)}>{mygtukas}</button>
          {onCancel && <button className="btn btn-secondary" onClick={onCancel}>Atšaukti redagavimą</button>}
        </div>
      </Panel>
      <div>
        <p className="preview-label">Peržiūra</p>
        <NaujienosStraipsnis n={{ ...f, autorius: naudotojas ? `${naudotojas.vardas} ${naudotojas.pavarde}` : "", paskelbimoData: new Date().toISOString().slice(0, 10), atnaujinimoData: null }} />
      </div>
    </div>
  );
}

/** «boundary» Naujienos kūrimo langas – PA „Sukurti naujieną“ */
export function NaujienosKurimoLangas() {
  const n = useNotice();
  const navigate = useNavigate();
  // 3. Užpildyti duomenis → 4. Patikrinti → alt 5–6 išsaugoti, sėkmė | 7 klaida
  const sukurti = async (f: object) => {
    const a = await veiksmas<{ id: number }>("naujienos", "POST", f, n);
    if (a) setTimeout(() => navigate(kelias("naujiena", { n: a.duomenys.id })), 1000);
  };
  return (
    <WindowFrame id="naujienos-kurimas">
      <Reikalauja vaidmuo="Organizatorius">
        {n.view}
        <NaujienosForma pradine={{ pavadinimas: "", turinys: "", nuotraukosNuoroda: null, paskelbta: true }} mygtukas="Paskelbti naujieną" onSubmit={sukurti} />
      </Reikalauja>
    </WindowFrame>
  );
}

/** «boundary» Naujienos redagavimo langas – PA „Redaguoti naujieną“ */
export function NaujienosRedagavimoLangas() {
  return <WindowFrame id="naujienos-redagavimas"><Reikalauja vaidmuo="Organizatorius"><NaujienosRedagavimas /></Reikalauja></WindowFrame>;
}

function NaujienosRedagavimas() {
  const [sp] = useSearchParams();
  const n = useNotice();
  const navigate = useNavigate();
  const id = sp.get("n") ?? "0";
  // 1. Atidaryti redagavimą → 2. Gauti naujienos duomenis → 3. Pateikti redagavimo langą
  const esama = useUzklausa<Naujiena>(`naujienos/${id}/redagavimas`);
  if (esama.klaida) return <Klaida tekstas={esama.klaida.message} />;
  if (!esama.duomenys) return <p className="muted">Įkeliama…</p>;
  // opt [išsaugoti] 4. Patvirtinti formą → 5. Patikrinti → alt 6–7 išsaugoti | 8 klaida
  const issaugoti = (f: object) => veiksmas(`naujienos/${id}`, "PUT", f, n);
  // opt [palikti originalią] 9. Atšaukti redagavimą → 10. Atšaukimo pranešimas
  const atsaukti = async () => {
    try {
      const a = await api<Atsakymas>(`naujienos/${id}/redagavimo-atsaukimas`, { method: "POST" });
      n.warn(a.pranesimas);
      setTimeout(() => navigate(kelias("naujiena", { n: id })), 1000);
    } catch (e) { n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko susisiekti su serveriu"); }
  };
  return (
    <>
      {n.view}
      <NaujienosForma pradine={esama.duomenys} mygtukas="Išsaugoti pakeitimus" onSubmit={issaugoti} onCancel={atsaukti} />
    </>
  );
}

type Prenumerata = { elPastas: string; prenumeruoja: boolean; paskutinis: { tema: string; issiusta: string } | null };

/** «boundary» Naujienlaiškio prenumeratos langas – PA „Prenumeruoti naujienlaiškį“ */
export function NaujienlaiskioPrenumeratosLangas() {
  return <WindowFrame id="naujienlaiskio-prenumerata"><Reikalauja><PrenumeratosNustatymai /></Reikalauja></WindowFrame>;
}

function PrenumeratosNustatymai() {
  const n = useNotice();
  const { atnaujinti } = useNaudotojas();
  // 1. Paspausti naujienlaiškio mygtuką → 2. Pateikti prenumeratos langą
  const p = useUzklausa<Prenumerata>("naujienlaiskis/prenumerata");
  const [ijungta, setIjungta] = useState(false);
  useEffect(() => { if (p.duomenys) setIjungta(p.duomenys.prenumeruoja); }, [p.duomenys]);
  if (p.klaida) return <Klaida tekstas={p.klaida.message} />;
  // 3. Pasirinkti nustatymus → 4. Išsaugoti → 5. Patvirtinimas
  const issaugoti = async () => { if (await veiksmas("naujienlaiskis/prenumerata", "POST", { prenumeruoti: ijungta }, n)) await atnaujinti(); };
  return (
    <div className="two-col">
      <Panel title="Prenumeratos nustatymai">
        <label className="switch-big">
          <input type="checkbox" checked={ijungta} onChange={(e) => setIjungta(e.target.checked)} />
          <span className="switch-ui" aria-hidden />
          <span><b>Gauti naujienlaiškį</b><span className="muted"> adresu {p.duomenys?.elPastas}</span></span>
        </label>
        <div className="actions"><button className="btn btn-primary" onClick={issaugoti}>Išsaugoti nustatymus</button></div>
        {n.view}
      </Panel>
      <Panel title="Paskutinis naujienlaiškis">
        {p.duomenys?.paskutinis ? <p><Mail size={16} aria-hidden /> <b>{p.duomenys.paskutinis.tema}</b><br /><span className="muted small">{laikoTekstas(p.duomenys.paskutinis.issiusta)}</span></p> : <p className="muted">Naujienlaiškių dar nesiųsta.</p>}
      </Panel>
    </div>
  );
}

type KurimoLangas = { naujienos: { id: number; pavadinimas: string; data: string }[]; prenumeratoriu: number; issiusti: { id: number; tema: string; issiusta: string; gaveju: number }[] };

/** «boundary» Naujienlaiškio kūrimo langas – PA „Sukurti naujienlaiškį“ */
export function NaujienlaiskioKurimoLangas() {
  return <WindowFrame id="naujienlaiskio-kurimas"><Reikalauja vaidmuo="Organizatorius"><NaujienlaiskioKurimas /></Reikalauja></WindowFrame>;
}

function NaujienlaiskioKurimas() {
  const n = useNotice();
  // 1. Atidaryti kūrimo langą → 2. Pateikti kūrimo langą
  const forma = useUzklausa<KurimoLangas>("naujienlaiskis/kurimas");
  const [f, setF] = useState({ naujienosId: 0, tema: "", turinys: "" });
  useEffect(() => { if (forma.duomenys?.naujienos.length && !f.naujienosId) setF((x) => ({ ...x, naujienosId: forma.duomenys!.naujienos[0].id })); }, [forma.duomenys, f.naujienosId]);
  if (forma.klaida) return <Klaida tekstas={forma.klaida.message} />;
  const naujiena = forma.duomenys?.naujienos.find((x) => x.id === f.naujienosId);
  // 3. Užpildyti duomenis → 4. Patikrinti → alt 5–7 išsaugoti, išsiųsti prenumeratoriams, sėkmė | 8 klaida
  const siusti = async () => { if (await veiksmas("naujienlaiskis", "POST", f, n)) await forma.atnaujinti(); };
  return (
    <div className="two-col">
      <Panel title="Naujienlaiškis">
        <Field label="Naujiena, apie kurią rašoma"><select value={f.naujienosId} onChange={(e) => setF({ ...f, naujienosId: Number(e.target.value) })}>{forma.duomenys?.naujienos.map((x) => <option key={x.id} value={x.id}>{x.pavadinimas}</option>)}</select></Field>
        <Field label="Tema"><input value={f.tema} onChange={(e) => setF({ ...f, tema: e.target.value })} placeholder="Savaitės apžvalga" /></Field>
        <Field label="Turinys"><textarea rows={7} value={f.turinys} onChange={(e) => setF({ ...f, turinys: e.target.value })} /></Field>
        <div className="actions"><button className="btn btn-primary" onClick={siusti}><Mail size={16} aria-hidden /> Siųsti {forma.duomenys?.prenumeratoriu ?? 0} prenumeratoriams</button></div>
        {n.view}
        {!!forma.duomenys?.issiusti.length && (
          <>
            <h3 className="sub-title">Išsiųsti naujienlaiškiai</h3>
            <Table head={["Tema", "Išsiųsta", "Gavėjai"]} rows={forma.duomenys.issiusti.map((x) => [x.tema, laikoTekstas(x.issiusta), x.gaveju])} />
          </>
        )}
      </Panel>
      <div>
        <p className="preview-label">Laiško peržiūra</p>
        <div className="email">
          <div className="email-head"><span className="muted small">Tema:</span> <b>{f.tema || "Naujienlaiškio tema"}</b></div>
          <div className="email-body">
            <div className="email-brand"><DroneMark size={22} /> Dronų lenktynės</div>
            {(f.turinys || "Naujienlaiškio turinys…").split("\n").map((p, i) => <p key={i}>{p}</p>)}
            {naujiena && <p className="muted">Skaitykite daugiau: „{naujiena.pavadinimas}“.</p>}
          </div>
        </div>
      </div>
    </div>
  );
}
