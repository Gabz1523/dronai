// PA „Archyvuoti praėjusį sezoną“.
import { useState } from "react";
import { Link, useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { Archive, FileText } from "lucide-react";
import { Atsakymas, ApiKlaida, api, datosTekstas, eurai, sekundes, useUzklausa } from "../api";
import { Podium } from "../components/charts";
import { Badge, Klaida, Panel, Stat, Table, WindowFrame, busenosTonas, useNotice } from "../components/ui";
import { LANGAI } from "./navigacija";

type SezonoEilute = {
  id: number; pavadinimas: string; busena: string; prizuFondoSuma: number;
  pradziosData: string; pabaigosData: string; archyvavimoData: string | null; prizuPaskirstymas: string;
};

/** «boundary» Sezonų sąrašo langas (Organizatorius) */
export function SezonuSarasoLangas() {
  const n = useNotice();
  const navigate = useNavigate();
  // 1. Atidaryti sezonų sąrašą → 2. Pateikti sezonų sąrašą su būsenomis
  const sezonai = useUzklausa<SezonoEilute[]>("sezonai");
  const [prasoma, setPrasoma] = useState<{ id: number; klausimas: string } | null>(null);
  const [suvestine, setSuvestine] = useState(true);

  // 3. Pasirinkti sezoną ir paspausti „Archyvuoti“ → 4. tikrinimas → 5. Prašyti patvirtinti arba 12. klaida su priežastimi
  const archyvuoti = async (id: number) => {
    n.clear();
    try {
      const r = await api<Atsakymas>(`sezonai/${id}/archyvavimo-patikra`);
      setPrasoma({ id, klausimas: r.pranesimas });
    } catch (e) {
      setPrasoma(null);
      n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko patikrinti sezono");
    }
  };

  // 6. Priima archyvavimo sprendimą → opt 7–8 suvestinė, 9–10 arba 11
  const spresti = async (patvirtina: boolean) => {
    if (!prasoma) return;
    try {
      const r = await api<Atsakymas>(`sezonai/${prasoma.id}/archyvavimas`, {
        method: "POST", body: { patvirtina, generuotiSuvestine: patvirtina && suvestine },
      });
      const id = prasoma.id;
      setPrasoma(null);
      if (patvirtina && suvestine) {
        navigate(`${LANGAI["sezono-suvestine"].kelias}?sezonas=${id}`, { state: { pranesimas: r.pranesimas } });
        return;
      }
      (patvirtina ? n.ok : n.warn)(r.pranesimas);
      void sezonai.atnaujinti();
    } catch (e) {
      n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko archyvuoti sezono");
    }
  };

  if (sezonai.klaida) {
    return <WindowFrame id="sezonai"><Klaida tekstas={`${sezonai.klaida.message}. Prisijunkite kaip organizatorius.`} /></WindowFrame>;
  }

  return (
    <WindowFrame id="sezonai">
      <Panel>
        <ol className="timeline">
          {(sezonai.duomenys ?? []).map((s) => (
            <li key={s.id} className={`tl-${busenosTonas(s.busena)}`}>
              <span className="tl-dot" aria-hidden />
              <div className="tl-main">
                <b>{s.pavadinimas}</b>
                <span className="muted small">
                  {datosTekstas(s.pradziosData)} – {datosTekstas(s.pabaigosData)} · prizų fondas {eurai(s.prizuFondoSuma)} · prizai: {s.prizuPaskirstymas.toLowerCase()}
                  {s.archyvavimoData && ` · archyvuotas ${datosTekstas(s.archyvavimoData)}`}
                </span>
              </div>
              <Badge tone={busenosTonas(s.busena)}>{s.busena}</Badge>
              <div className="tl-actions">
                {s.busena !== "Archyvuotas" && (
                  <button className="btn btn-ghost" onClick={() => archyvuoti(s.id)}><Archive size={16} aria-hidden /> Archyvuoti</button>
                )}
                {s.busena !== "Aktyvus" && (
                  <Link className="btn btn-secondary" to={`${LANGAI["sezono-suvestine"].kelias}?sezonas=${s.id}`}>
                    <FileText size={16} aria-hidden /> Suvestinė
                  </Link>
                )}
              </div>
              {prasoma?.id === s.id && (
                <div className="confirm" style={{ flexBasis: "100%" }}>
                  <b>{prasoma.klausimas}</b>
                  <label className="check" style={{ marginTop: 0 }}>
                    <input type="checkbox" checked={suvestine} onChange={(e) => setSuvestine(e.target.checked)} /> Generuoti sezono suvestinę
                  </label>
                  <div className="actions" style={{ marginTop: 0 }}>
                    <button className="btn btn-primary" onClick={() => spresti(true)}>Patvirtinti archyvavimą</button>
                    <button className="btn btn-ghost" onClick={() => spresti(false)}>Atmesti</button>
                  </div>
                </div>
              )}
            </li>
          ))}
        </ol>
        {n.view}
      </Panel>
    </WindowFrame>
  );
}

type Suvestine = {
  sezonas: { id: number; pavadinimas: string; busena: string; prizuFondoSuma: number; pradziosData: string; pabaigosData: string };
  lenktyniuSkaicius: number;
  rezultatai: { vieta: number; pilotas: string; taskai: number; geriausiasRatas: number | null }[];
  prizai: { pavadinimas: string; remejas: string; verte: number; uzimamaVieta: number | null; busena: string; laimetojas: string | null }[];
  trasos: { pavadinimas: string; vieta: string; lenktyniuSkaicius: number }[];
};
const SPALVOS = ["#ff5a1f", "#6c5ce7", "#00b894"];

/** «boundary» Sezono suvestinės langas (Organizatorius) */
export function SezonoSuvestinesLangas() {
  const [sp] = useSearchParams();
  const location = useLocation();
  const pranesimas = (location.state as { pranesimas?: string } | null)?.pranesimas;
  // 8. Pateikti sezono suvestinę (rezultatai, prizai, trasos)
  const suvestine = useUzklausa<Suvestine>(`sezonai/${sp.get("sezonas") ?? 0}/suvestine`);
  const s = suvestine.duomenys;

  return (
    <WindowFrame id="sezono-suvestine" lead={s ? `${s.sezonas.pavadinimas}, ${datosTekstas(s.sezonas.pradziosData)} – ${datosTekstas(s.sezonas.pabaigosData)}. Rezultatai, prizai ir trasos.` : undefined}>
      {pranesimas && <p className="notice notice-ok" role="status">{pranesimas}</p>}
      {suvestine.klaida ? <Klaida tekstas={suvestine.klaida.message} /> : s && (
        <>
          <div className="stats">
            <Stat label="Lenktynių" value={s.lenktyniuSkaicius} />
            <Stat label="Pilotų reitinge" value={s.rezultatai.length} />
            <Stat label="Prizų fondas" value={eurai(s.sezonas.prizuFondoSuma)} />
            <Stat label="Būsena" value={s.sezonas.busena} />
          </div>
          <div className="two-col wide-left">
            <Panel title="Rezultatai">
              {s.rezultatai.length >= 3 && (
                <Podium places={s.rezultatai.slice(0, 3).map((r, i) => ({ name: r.pilotas, detail: `${r.taskai} tšk.`, color: SPALVOS[i] }))} />
              )}
              <Table head={["Vieta", "Pilotas", "Taškai", "Geriausias ratas"]}
                rows={s.rezultatai.map((r) => [r.vieta, r.pilotas, r.taskai, sekundes(r.geriausiasRatas)])} />
            </Panel>
            <Panel title="Trasos">
              <ul className="sponsors">
                {s.trasos.map((t) => (
                  <li key={t.pavadinimas}>{t.pavadinimas}<span className="muted small" style={{ marginLeft: "auto" }}>{t.lenktyniuSkaicius} lenkt.</span></li>
                ))}
              </ul>
            </Panel>
          </div>
          <Panel title="Prizai">
            <Table head={["Prizas", "Rėmėjas", "Vertė", "Vieta", "Laimėtojas", "Būsena"]}
              rows={s.prizai.map((p) => [p.pavadinimas, p.remejas, eurai(p.verte), p.uzimamaVieta ?? "–", p.laimetojas ?? "–",
                <Badge tone={busenosTonas(p.busena)}>{p.busena}</Badge>])} />
          </Panel>
        </>
      )}
    </WindowFrame>
  );
}
