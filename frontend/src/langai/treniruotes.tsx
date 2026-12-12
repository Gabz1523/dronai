// PA „Rezervuoti treniruočių laiką trasoje“ ir PA „Peržiūrėti trasos užimtumą“ (išplečiamas rezervavimu, «extend»).
import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { CalendarClock, CalendarSearch, Wrench } from "lucide-react";
import { Atsakymas, ApiKlaida, api, datosTekstas, savaitesDiena, siandien, useUzklausa } from "../api";
import { TrackMini } from "../components/art";
import { Badge, Field, Klaida, Panel, Segmented, Stat, WindowFrame, busenosTonas, useNotice } from "../components/ui";
import { LANGAI } from "./navigacija";

type AktyviTrasa = { id: number; pavadinimas: string; vieta: string; darboPradzia: string; darboPabaiga: string };
type Intervalas = { nuo: string; iki: string };
type LaisviTarpsniai = { trasa: AktyviTrasa; data: string; laisvi: Intervalas[]; uzimti: (Intervalas & { priezastis: string })[] };

const min = (t: string) => Number(t.slice(0, 2)) * 60 + Number(t.slice(3, 5));
const laikas = (m: number) => `${String(Math.floor(m / 60)).padStart(2, "0")}:${String(m % 60).padStart(2, "0")}`;

/** «boundary» Treniruočių rezervavimo langas */
export function TreniruociuRezervavimoLangas() {
  const [sp] = useSearchParams();
  const n = useNotice();
  // 1–3. Atidaryti treniruočių rezervavimo langą → Pateikti aktyvių trasų sąrašą
  const trasos = useUzklausa<AktyviTrasa[]>("rezervacijos/trasos");
  const [trasaId, setTrasaId] = useState<number | null>(sp.get("trasa") ? Number(sp.get("trasa")) : null);
  const [data, setData] = useState(sp.get("data") ?? siandien(1));
  const [pradzia, setPradzia] = useState(sp.get("laikas") ?? "");
  const [trukme, setTrukme] = useState<"60" | "90" | "120">("60");
  const [pastaba, setPastaba] = useState("");
  const [siunciama, setSiunciama] = useState(false);

  useEffect(() => {
    if (trasaId === null && trasos.duomenys?.length) setTrasaId(trasos.duomenys[0].id);
  }, [trasos.duomenys, trasaId]);

  // 4–5. Pasirinkti trasą ir datą → Pateikti laisvus trasos laiko tarpsnius
  const tarpsniai = useUzklausa<LaisviTarpsniai>(trasaId ? `rezervacijos/laisvi-tarpsniai?trasaId=${trasaId}&data=${data}` : null);
  const trasa = trasos.duomenys?.find((t) => t.id === trasaId);

  const pradzios = useMemo(() => {
    if (!tarpsniai.duomenys) return [];
    const t = tarpsniai.duomenys.trasa;
    const d = Number(trukme);
    const res: { laikas: string; laisvas: boolean }[] = [];
    for (let m = min(t.darboPradzia); m + d <= min(t.darboPabaiga); m += 30) {
      const laisvas = tarpsniai.duomenys.laisvi.some((l) => min(l.nuo) <= m && m + d <= min(l.iki));
      res.push({ laikas: laikas(m), laisvas });
    }
    return res;
  }, [tarpsniai.duomenys, trukme]);

  // 6–7. Pateikti rezervacijos duomenis (ir pastabą) → 8–11. sistema tikrina ir praneša rezultatą
  const rezervuoti = async () => {
    if (!trasaId || !pradzia) return n.bad("Pasirinkite trasą, datą ir pradžios laiką");
    setSiunciama(true);
    try {
      const r = await api<Atsakymas<{ trasa: string; data: string; nuo: string; iki: string; busena: string }>>("rezervacijos", {
        method: "POST",
        body: { trasaId, data, pradziosLaikas: pradzia, trukmeMinutemis: Number(trukme), pastaba: pastaba || null },
      });
      const d = r.duomenys;
      n.ok(`${r.pranesimas}: ${d.trasa}, ${datosTekstas(d.data)} ${d.nuo}–${d.iki}. Būsena – „${d.busena}“.`);
      setPradzia("");
      setPastaba("");
      void tarpsniai.atnaujinti();
    } catch (e) {
      n.bad(e instanceof ApiKlaida ? e.message : "Nepavyko išsaugoti rezervacijos");
      void tarpsniai.atnaujinti();
    } finally {
      setSiunciama(false);
    }
  };

  return (
    <WindowFrame id="rezervavimas">
      <Panel title="Aktyvios trasos">
        {trasos.klaida ? <Klaida tekstas={trasos.klaida.message} /> : (
          <div className="track-picker" role="radiogroup" aria-label="Trasa">
            {(trasos.duomenys ?? []).map((t, i) => (
              <button key={t.id} role="radio" aria-checked={trasaId === t.id} className={`track-option ${trasaId === t.id ? "on" : ""}`}
                onClick={() => { setTrasaId(t.id); setPradzia(""); }}>
                <TrackMini gates={10 + i * 2} variant={i % 3} />
                <b>{t.pavadinimas}</b>
                <span className="muted small">{t.vieta}</span>
                <span className="muted small">Darbo valandos {t.darboPradzia}–{t.darboPabaiga}</span>
              </button>
            ))}
          </div>
        )}
      </Panel>
      <div className="split-layout reverse">
        <Panel title="Laisvi trasos laiko tarpsniai">
          <div className="toolbar">
            <Field label="Data"><input type="date" value={data} min={siandien()} onChange={(e) => { setData(e.target.value); setPradzia(""); }} /></Field>
            <Segmented label="Trukmė, min" value={trukme} onChange={(v) => { setTrukme(v); }}
              options={[{ value: "60", label: "60" }, { value: "90", label: "90" }, { value: "120", label: "120" }]} />
          </div>
          {tarpsniai.klaida ? <Klaida tekstas={tarpsniai.klaida.message} /> : (
            <>
              <div className="slots dense" aria-label="Pradžios laikas">
                {pradzios.map((p) => (
                  <button key={p.laikas} className={`slot ${pradzia === p.laikas ? "on" : ""} ${p.laisvas ? "" : "busy"}`}
                    aria-pressed={pradzia === p.laikas} onClick={() => setPradzia(p.laikas)}>
                    <b>{p.laikas}</b><span>{p.laisvas ? "laisva" : "užimta"}</span>
                  </button>
                ))}
              </div>
              {tarpsniai.duomenys && tarpsniai.duomenys.uzimti.length > 0 && (
                <p className="muted small">
                  Užimta: {tarpsniai.duomenys.uzimti.map((u) => `${u.nuo}–${u.iki} (${u.priezastis})`).join(", ")}
                </p>
              )}
              {tarpsniai.duomenys && tarpsniai.duomenys.laisvi.length === 0 && <p className="empty">Šią dieną laisvų laiko tarpsnių nėra.</p>}
            </>
          )}
          <Field label="Pastaba treniruotei (neprivaloma)">
            <textarea rows={2} maxLength={500} value={pastaba} onChange={(e) => setPastaba(e.target.value)} placeholder="Pvz., treniruosiu startus" />
          </Field>
        </Panel>
        <Panel title="Rezervacijos duomenys" className="summary">
          <dl className="facts">
            <dt>Trasa</dt><dd>{trasa?.pavadinimas ?? "nepasirinkta"}</dd>
            <dt>Data</dt><dd>{datosTekstas(data)}</dd>
            <dt>Pradžios laikas</dt><dd>{pradzia || "nepasirinktas"}</dd>
            <dt>Trukmė</dt><dd>{trukme} min</dd>
          </dl>
          <button className="btn btn-primary btn-block" onClick={rezervuoti} disabled={siunciama}>
            <CalendarClock size={18} aria-hidden /> Rezervuoti
          </button>
          {n.view}
        </Panel>
      </div>
    </WindowFrame>
  );
}

type Trasa = AktyviTrasa & { busena: string };
type Kalendorius = {
  trasa: AktyviTrasa; nuo: string; iki: string;
  dienos: { data: string; tarpsniai: { nuo: string; iki: string; busena: "laisvas" | "užimtas" | "praėjęs" }[] }[];
};

/** «boundary» Treniruotės užimtumo langas */
export function TreniruotesUzimtumoLangas() {
  // 1–3. Atidaryti trasos užimtumo langą → Pateikti trasų sąrašą
  const trasos = useUzklausa<Trasa[]>("trasos-uzimtumas/trasos");
  const [trasaId, setTrasaId] = useState<string>("");
  const [nuo, setNuo] = useState(siandien());
  const [iki, setIki] = useState(siandien(6));
  const [uzklausa, setUzklausa] = useState<string | null>(null);

  useEffect(() => {
    if (!trasaId && trasos.duomenys?.length) setTrasaId(String(trasos.duomenys[0].id));
  }, [trasos.duomenys, trasaId]);
  useEffect(() => {
    if (trasaId) setUzklausa(`trasos-uzimtumas?trasaId=${trasaId}&nuo=${nuo}&iki=${iki}`);
  }, [trasaId]); // eslint-disable-line react-hooks/exhaustive-deps

  // 4. Pasirinkti trasą ir laikotarpį → 5–8. kalendorius arba 11. „Trasa pasirinktu laikotarpiu neprieinama“
  const kalendorius = useUzklausa<Kalendorius>(uzklausa);
  const k = kalendorius.duomenys;
  const visi = k?.dienos.flatMap((d) => d.tarpsniai) ?? [];
  const laisvu = visi.filter((t) => t.busena === "laisvas").length;
  const valandos = k?.dienos[0]?.tarpsniai.map((t) => t.nuo) ?? [];
  const pasirinkta = trasos.duomenys?.find((t) => String(t.id) === trasaId);

  return (
    <WindowFrame id="uzimtumas">
      <Panel>
        {trasos.klaida ? <Klaida tekstas={trasos.klaida.message} /> : (
          <div className="toolbar">
            <Segmented label="Trasa" value={trasaId} onChange={(v) => setTrasaId(v)}
              options={(trasos.duomenys ?? []).map((t) => ({ value: String(t.id), label: t.pavadinimas }))} />
            <Field label="Data nuo"><input type="date" value={nuo} onChange={(e) => setNuo(e.target.value)} /></Field>
            <Field label="Data iki"><input type="date" value={iki} onChange={(e) => setIki(e.target.value)} /></Field>
            <button className="btn btn-secondary" onClick={() => setUzklausa(`trasos-uzimtumas?trasaId=${trasaId}&nuo=${nuo}&iki=${iki}`)}>
              <CalendarSearch size={18} aria-hidden /> Rodyti užimtumą
            </button>
          </div>
        )}
        {pasirinkta && pasirinkta.busena !== "Aktyvi" && <Badge tone={busenosTonas(pasirinkta.busena)}><Wrench size={12} aria-hidden /> {pasirinkta.busena}</Badge>}
        {kalendorius.klaida ? <Klaida tekstas={kalendorius.klaida.message} /> : k && (
          <>
            <div className="stats compact">
              <Stat label="Laisva" value={laisvu} unit={` iš ${visi.length} val.`} />
              <Stat label="Trasos darbo valandos" value={`${k.trasa.darboPradzia}–${k.trasa.darboPabaiga}`} />
            </div>
            <p className="muted small">
              Užimtumo kalendorius. Pasirinkus laisvą laiko tarpsnį atveriamas treniruočių rezervavimo langas su šiuo laiku.
            </p>
            <div className="heat" role="table" aria-label={`${k.trasa.pavadinimas} užimtumas`}
              style={{ gridTemplateColumns: undefined }}>
              <div className="heat-row heat-head" role="row" style={{ gridTemplateColumns: `64px repeat(${k.dienos.length}, minmax(72px, 1fr))` }}>
                <span role="columnheader" />
                {k.dienos.map((d) => <span key={d.data} role="columnheader">{savaitesDiena(d.data)} {Number(d.data.slice(8))}</span>)}
              </div>
              {valandos.map((h, i) => (
                <div className="heat-row" role="row" key={h} style={{ gridTemplateColumns: `64px repeat(${k.dienos.length}, minmax(72px, 1fr))` }}>
                  <span className="heat-time" role="rowheader">{h}</span>
                  {k.dienos.map((d) => {
                    const t = d.tarpsniai[i];
                    if (t.busena === "užimtas") return <span key={d.data} role="cell" className="heat-cell busy">Užimta</span>;
                    if (t.busena === "praėjęs") return <span key={d.data} role="cell" className="heat-cell past">–</span>;
                    // 9–10. Pasirinkti laisvą laiko tarpsnį → atidaryti treniruočių rezervavimo langą su pasirinktu laiku
                    return (
                      <Link key={d.data} role="cell" className="heat-cell free" aria-label={`Rezervuoti ${datosTekstas(d.data)} ${t.nuo}`}
                        to={`${LANGAI.rezervavimas.kelias}?trasa=${k.trasa.id}&data=${d.data}&laikas=${t.nuo}`}>Laisva</Link>
                    );
                  })}
                </div>
              ))}
            </div>
            <div className="legend-row"><span className="lg free">Laisva</span><span className="lg busy">Užimta</span></div>
          </>
        )}
      </Panel>
    </WindowFrame>
  );
}
