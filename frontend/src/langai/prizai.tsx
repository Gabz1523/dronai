// PA „Registruoti rėmėjo prizą“ ir PA „Apskaičiuoti ir paskirstyti prizų fondą“.
import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { Gift, Medal, Scale } from "lucide-react";
import { Atsakymas, ApiKlaida, api, datosTekstas, eurai, sekundes, useUzklausa } from "../api";
import { Podium } from "../components/charts";
import { Badge, Field, Klaida, Panel, Segmented, Stat, Table, WindowFrame, busenosTonas, useNotice } from "../components/ui";

type Sezonas = { id: number; pavadinimas: string; pradziosData: string; pabaigosData: string };
type ManoPrizas = {
  id: number; pavadinimas: string; verte: number; uzimamaVieta: number | null; busena: string;
  atmetimoPriezastis: string | null; sezonas: string; registravimoData: string; pranesimas: string;
};

/** «boundary» Prizo registravimo langas (Rėmėjas) */
export function PrizoRegistravimoLangas() {
  const n = useNotice();
  // 1–2. Atidaryti prizo registravimo formą → Pateikti aktyvių sezonų sąrašą
  const sezonai = useUzklausa<Sezonas[]>("remejo-prizai/sezonai");
  // 11 / 14. Rėmėjo gauti pranešimai apie organizatoriaus sprendimą
  const mano = useUzklausa<ManoPrizas[]>("remejo-prizai/mano");
  const [f, setF] = useState({ pavadinimas: "", aprasymas: "", verte: "", sezonoId: "", vieta: "" });
  const [siunciama, setSiunciama] = useState(false);

  useEffect(() => {
    if (!f.sezonoId && sezonai.duomenys?.length) setF((x) => ({ ...x, sezonoId: String(sezonai.duomenys![0].id) }));
  }, [sezonai.duomenys, f.sezonoId]);

  // 3. Įvesti prizo duomenis; opt 4. Pasirinkti užimamą vietą → 5. Išsaugoti prizą → 6. Pranešimas organizatoriui
  const registruoti = async () => {
    setSiunciama(true);
    try {
      const r = await api<Atsakymas<{ busena: string }>>("remejo-prizai", {
        method: "POST",
        body: {
          pavadinimas: f.pavadinimas, aprasymas: f.aprasymas, verte: Number(f.verte.replace(",", ".")),
          sezonoId: Number(f.sezonoId), uzimamaVieta: f.vieta ? Number(f.vieta) : null,
        },
      });
      n.ok(`${r.pranesimas}. Prizo būsena – „${r.duomenys.busena}“.`);
      setF((x) => ({ ...x, pavadinimas: "", aprasymas: "", verte: "", vieta: "" }));
      void mano.atnaujinti();
    } catch (e) {
      n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko užregistruoti prizo");
    } finally {
      setSiunciama(false);
    }
  };

  if (mano.klaida?.kodas === 403) {
    return <WindowFrame id="prizo-registravimas"><Klaida tekstas={`${mano.klaida.message}. Prisijunkite kaip rėmėjas.`} /></WindowFrame>;
  }

  return (
    <WindowFrame id="prizo-registravimas">
      <div className="split-layout reverse">
        <Panel title="Prizo duomenys">
          {sezonai.klaida && <Klaida tekstas={sezonai.klaida.message} />}
          <div className="form grid2">
            <Field label="Pavadinimas"><input value={f.pavadinimas} maxLength={150} onChange={(e) => setF({ ...f, pavadinimas: e.target.value })} /></Field>
            <Field label="Vertė, €"><input inputMode="decimal" value={f.verte} onChange={(e) => setF({ ...f, verte: e.target.value })} placeholder="0,00" /></Field>
            <Field label="Sezonas" hint="Rodomi tik aktyvūs sezonai">
              <select value={f.sezonoId} onChange={(e) => setF({ ...f, sezonoId: e.target.value })}>
                {(sezonai.duomenys ?? []).map((s) => <option key={s.id} value={s.id}>{s.pavadinimas}</option>)}
              </select>
            </Field>
            <Field label="Užimama vieta (neprivaloma)">
              <select value={f.vieta} onChange={(e) => setF({ ...f, vieta: e.target.value })}>
                <option value="">Nenurodyta</option><option value="1">1 vieta</option><option value="2">2 vieta</option><option value="3">3 vieta</option>
              </select>
            </Field>
            <Field label="Aprašymas">
              <textarea rows={3} maxLength={1000} value={f.aprasymas} onChange={(e) => setF({ ...f, aprasymas: e.target.value })} />
            </Field>
          </div>
          <div className="actions">
            <button className="btn btn-primary" onClick={registruoti} disabled={siunciama}><Gift size={18} aria-hidden /> Registruoti prizą</button>
          </div>
          {n.view}
        </Panel>
        <Panel title="Mano prizų pasiūlymai" className="preview">
          {mano.duomenys?.length === 0 && <p className="empty">Dar neregistravote prizų.</p>}
          <ul className="prize-list">
            {(mano.duomenys ?? []).map((p) => (
              <li key={p.id}>
                <span className={`medal m${p.uzimamaVieta ?? 3}`}><Medal size={20} aria-hidden /></span>
                <div>
                  <b>{p.pavadinimas}</b> <span className="muted small">{eurai(p.verte)} · {p.sezonas} · {p.uzimamaVieta ? `${p.uzimamaVieta} vieta` : "vieta nenurodyta"}</span>
                  <p className="small">{p.pranesimas}</p>
                </div>
                <Badge tone={busenosTonas(p.busena)}>{p.busena}</Badge>
              </li>
            ))}
          </ul>
        </Panel>
      </div>
    </WindowFrame>
  );
}

type Pasiulymas = { id: number; pavadinimas: string; verte: number; uzimamaVieta: number | null; remejas: string; sezonas: string; registravimoData: string };
type PasiulymoDuomenys = {
  prizas: { id: number; pavadinimas: string; aprasymas: string; verte: number; uzimamaVieta: number | null; busena: string; sezonas: string; registravimoData: string };
  remejas: { imonesPavadinimas: string; kontaktinisAsmuo: string; svetaine: string | null; elPastas: string; ankstesniuPrizuSkaicius: number };
};

/** «boundary» Prizo pasiūlymo peržiūros langas (Organizatorius) */
export function PrizoPasiulymoPerziurosLangas() {
  const n = useNotice();
  const [sp, setSp] = useSearchParams();
  const id = sp.get("id");
  // 6. Pranešimas apie naują prizo pasiūlymą – naujų pasiūlymų sąrašas
  const sarasas = useUzklausa<Pasiulymas[]>("remejo-prizai/pasiulymai");
  // 7. Atidaryti prizo pasiūlymą → 8. Pateikti prizo ir rėmėjo duomenis
  const pasiulymas = useUzklausa<PasiulymoDuomenys>(id ? `remejo-prizai/${id}` : null);
  const [atmetimas, setAtmetimas] = useState(false);
  const [priezastis, setPriezastis] = useState("");

  useEffect(() => { setAtmetimas(false); setPriezastis(""); }, [id]);

  const spresti = async (veiksmas: "patvirtinti" | "atmesti") => {
    try {
      const r = await api<Atsakymas>(`remejo-prizai/${id}/${veiksmas}`, {
        method: "POST", body: veiksmas === "atmesti" ? { priezastis } : {},
      });
      // 9–11 arba 12–14: rėmėjas pranešimą mato savo prizo registravimo lange
      (veiksmas === "patvirtinti" ? n.ok : n.warn)(`${r.pranesimas}. Rėmėjas gavo pranešimą apie sprendimą.`);
      setSp({});
      void sarasas.atnaujinti();
    } catch (e) {
      n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko išsaugoti sprendimo");
    }
  };

  if (sarasas.klaida) {
    return <WindowFrame id="prizo-pasiulymai"><Klaida tekstas={`${sarasas.klaida.message}. Prisijunkite kaip organizatorius.`} /></WindowFrame>;
  }

  const p = pasiulymas.duomenys;
  return (
    <WindowFrame id="prizo-pasiulymai">
      <div className="split-layout">
        <Panel title="Nauji prizų pasiūlymai">
          {sarasas.duomenys?.length === 0 && <p className="empty">Naujų prizų pasiūlymų nėra.</p>}
          <ul className="proposal-list">
            {(sarasas.duomenys ?? []).map((x) => (
              <li key={x.id}>
                <button className={`row-btn ${id === String(x.id) ? "on" : ""}`} onClick={() => setSp({ id: String(x.id) })}>
                  <b>{x.pavadinimas}</b>
                  <span className="muted small">{x.remejas} · {eurai(x.verte)} · {x.sezonas}</span>
                  <span className="muted small">Gautas {datosTekstas(x.registravimoData)}</span>
                </button>
              </li>
            ))}
          </ul>
          {n.view}
        </Panel>
        <Panel title="Prizo ir rėmėjo duomenys">
          {!id && <p className="empty">Pasirinkite pasiūlymą iš sąrašo.</p>}
          {pasiulymas.klaida && <Klaida tekstas={pasiulymas.klaida.message} />}
          {p && (
            <>
              <div className="proposal">
                <span className="sponsor-logo" aria-hidden>{p.remejas.imonesPavadinimas.replace(/UAB |MB |„|“/g, "").slice(0, 2).toUpperCase()}</span>
                <p className="muted">{p.remejas.imonesPavadinimas} siūlo</p>
                <h2>{p.prizas.pavadinimas}</h2>
                <p className="prize-value">{eurai(p.prizas.verte)}</p>
                <Badge tone={busenosTonas(p.prizas.busena)}>{p.prizas.busena}</Badge>
              </div>
              <dl className="facts">
                <dt>Sezonas</dt><dd>{p.prizas.sezonas}</dd>
                <dt>Užimama vieta</dt><dd>{p.prizas.uzimamaVieta ? `${p.prizas.uzimamaVieta} vieta` : "Nenurodyta"}</dd>
                <dt>Aprašymas</dt><dd>{p.prizas.aprasymas}</dd>
                <dt>Kontaktinis asmuo</dt><dd>{p.remejas.kontaktinisAsmuo}, {p.remejas.elPastas}</dd>
                <dt>Svetainė</dt><dd>{p.remejas.svetaine ?? "–"}</dd>
                <dt>Ankstesni prizai</dt><dd>{p.remejas.ankstesniuPrizuSkaicius}</dd>
              </dl>
              {atmetimas && (
                <Field label="Atmetimo priežastis" hint="Ją gaus rėmėjas">
                  <textarea rows={3} maxLength={500} value={priezastis} onChange={(e) => setPriezastis(e.target.value)} />
                </Field>
              )}
              {p.prizas.busena === "Laukia patvirtinimo" && (
                <div className="actions">
                  {!atmetimas ? (
                    <>
                      <button className="btn btn-primary" onClick={() => spresti("patvirtinti")}>Patvirtinti prizą</button>
                      <button className="btn btn-danger" onClick={() => setAtmetimas(true)}>Atmesti prizą</button>
                    </>
                  ) : (
                    <>
                      <button className="btn btn-danger" onClick={() => spresti("atmesti")}>Atmesti prizą</button>
                      <button className="btn btn-ghost" onClick={() => setAtmetimas(false)}>Grįžti</button>
                    </>
                  )}
                </div>
              )}
            </>
          )}
        </Panel>
      </div>
    </WindowFrame>
  );
}

type FondoSezonas = { id: number; pavadinimas: string; busena: string };
type Fondas = {
  sezonas: FondoSezonas; fondoSuma: number; jauPaskirstyta: boolean; lygiujuTaisykle: string[];
  suvestine: {
    vieta: number | null; pilotas: string | null; taskai: number | null; geriausiasRatas: number | null;
    prizas: string; remejas: string; verte: number; skirtaVietai: number | null; busena: string;
  }[];
};
const SPALVOS = ["#ff5a1f", "#6c5ce7", "#00b894"];

/** «boundary» Prizų fondo langas (Organizatorius) */
export function PrizuFondoLangas() {
  const n = useNotice();
  const sezonai = useUzklausa<FondoSezonas[]>("prizu-fondas/sezonai");
  const [sezonoId, setSezonoId] = useState("");
  useEffect(() => {
    if (!sezonoId && sezonai.duomenys?.length) {
      const pasibaiges = sezonai.duomenys.find((s) => s.busena === "Pasibaigęs") ?? sezonai.duomenys[0];
      setSezonoId(String(pasibaiges.id));
    }
  }, [sezonai.duomenys, sezonoId]);

  // 1. Atidaryti sezono prizų fondo langą → 2–8. paskirstymo suvestinė arba 14. „Sezonas dar nesibaigęs“
  const fondas = useUzklausa<Fondas>(sezonoId ? `prizu-fondas/${sezonoId}` : null);
  const f = fondas.duomenys;

  // 9. Organizatorius priima nuosprendį → 10–12 arba 13
  const spresti = async (patvirtina: boolean) => {
    try {
      const r = await api<Atsakymas<{ issiustaPranesimu?: number }>>(`prizu-fondas/${sezonoId}/sprendimas`, { method: "POST", body: { patvirtina } });
      if (patvirtina) n.ok(`${r.pranesimas}. Prizų būsena – „Įteiktas“, laimėtojams išsiųsta el. laiškų: ${r.duomenys.issiustaPranesimu}.`);
      else n.warn(r.pranesimas);
      void fondas.atnaujinti();
    } catch (e) {
      n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko išsaugoti sprendimo");
    }
  };

  if (sezonai.klaida) {
    return <WindowFrame id="prizu-fondas"><Klaida tekstas={`${sezonai.klaida.message}. Prisijunkite kaip organizatorius.`} /></WindowFrame>;
  }

  const podiumas = (f?.suvestine ?? []).filter((x) => x.vieta && x.vieta <= 3).sort((a, b) => a.vieta! - b.vieta!);
  return (
    <WindowFrame id="prizu-fondas">
      <Panel>
        <div className="toolbar">
          <Segmented label="Sezonas" value={sezonoId} onChange={(v) => { setSezonoId(v); n.clear(); }}
            options={(sezonai.duomenys ?? []).map((s) => ({ value: String(s.id), label: `${s.pavadinimas} (${s.busena.toLowerCase()})` }))} />
        </div>
        {fondas.klaida ? <Klaida tekstas={fondas.klaida.message} /> : f && (
          <>
            <div className="stats">
              <Stat label="Bendra prizų fondo suma" value={eurai(f.fondoSuma)} />
              <Stat label="Patvirtinti rėmėjų prizai" value={f.suvestine.length} />
              <Stat label="Būsena" value={f.jauPaskirstyta ? "Paskirstytas" : "Neskirstytas"} />
            </div>
            <h3 className="sub-title">Paskirstymo suvestinė pagal galutinį reitingą</h3>
            {podiumas.length > 0 && (
              <Podium places={podiumas.map((x, i) => ({ name: x.pilotas ?? "–", detail: `${x.taskai} tšk. · ${x.prizas}`, color: SPALVOS[i] }))} />
            )}
            <Table head={["Vieta", "Pilotas", "Taškai", "Geriausias ratas", "Prizas", "Rėmėjas", "Vertė", "Būsena"]}
              rows={f.suvestine.map((x) => [
                x.vieta ?? "–", x.pilotas ?? "Nėra pilotų", x.taskai ?? "–", sekundes(x.geriausiasRatas),
                <span>{x.prizas}{x.skirtaVietai == null && <span className="muted small"> (vieta nenurodyta)</span>}</span>,
                x.remejas, eurai(x.verte), <Badge tone={busenosTonas(x.busena)}>{x.busena}</Badge>,
              ])} />
            {f.lygiujuTaisykle.map((t) => (
              <p key={t} className="notice notice-warn"><Scale size={18} aria-hidden /> Taikyta lygiųjų taisyklė: {t}.</p>
            ))}
            {!f.jauPaskirstyta && (
              <div className="actions">
                <button className="btn btn-primary" onClick={() => spresti(true)}>Patvirtinti paskirstymą</button>
                <button className="btn btn-danger" onClick={() => spresti(false)}>Atmesti</button>
              </div>
            )}
            {f.jauPaskirstyta && (
              <p className="muted small">Šio sezono prizų fondas jau paskirstytas.</p>
            )}
          </>
        )}
        {n.view}
      </Panel>
    </WindowFrame>
  );
}
