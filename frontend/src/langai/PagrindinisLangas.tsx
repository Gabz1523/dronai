// «boundary» Pagrindinis langas – sistemos pradžia: bendruomenės naujienos, artimiausios lenktynės, reitingo lyderiai,
// naujienlaiškis ir su prisijungusio naudotojo vaidmenimis susiję pranešimai. Iš čia pasiekiami posistemių meniu.
import { Link } from "react-router-dom";
import { Bell, Mail, PenLine, Plus } from "lucide-react";
import { eurai, datosTekstas, useUzklausa } from "../api";
import { Avatar, Badge, HomeFrame, Progress, busenosTonas } from "../components/ui";
import { useNaudotojas } from "../naudotojas";
import { Naujiena } from "./bendruomene";
import { LenktyniuSantrauka } from "./lenktynes";
import { kelias } from "./navigacija";

const MEN = ["saus.", "vas.", "kov.", "bal.", "geg.", "birž.", "liep.", "rugp.", "rugs.", "spal.", "lapkr.", "gruod."];
const trumpaData = (iso: string) => { const d = new Date(iso + "T12:00:00"); return `${d.getDate()} ${MEN[d.getMonth()]}`; };

type Lyderiai = { sezonas: { pavadinimas: string }; reitingas: { pilotoId: number; slapyvardis: string; taskai: number; vieta: number }[] };

function Pranesimai() {
  const { turi } = useNaudotojas();
  const pilotui = useUzklausa<{ id: number; turinys: string; laikas: string; lenktyniuId: number }[]>(turi("Pilotas") ? "priminimai/pranesimai" : null);
  const pasiulymai = useUzklausa<{ id: number; pavadinimas: string; remejas: string; verte: number }[]>(turi("Organizatorius") ? "remejo-prizai/pasiulymai" : null);
  const perskaiciuoti = useUzklausa<{ id: number; pavadinimas: string }[]>(turi("Organizatorius") ? "reitingas/perskaiciavimas" : null);
  const remejui = useUzklausa<{ id: number; pavadinimas: string; busena: string; pranesimas: string }[]>(turi("Rėmėjas") ? "remejo-prizai/mano" : null);
  const irasai = useUzklausa<{ id: number; pilotas: string; busena: string }[]>(turi("Savanoris") ? "vaizdo-irasu-vertinimas" : null);
  const eilutes: JSX.Element[] = [];
  pilotui.duomenys?.forEach((p) => eilutes.push(<li key={`p${p.id}`}>{p.turinys} <Link to={kelias("lenktyniu-informacija", { l: p.lenktyniuId })}>Lenktynės</Link></li>));
  pasiulymai.duomenys?.forEach((x) => eilutes.push(<li key={`o${x.id}`}>Naujas prizo pasiūlymas: <b>{x.pavadinimas}</b> ({x.remejas}, {eurai(x.verte)}) – <Link to={kelias("prizo-pasiulymai")}>peržiūrėti</Link></li>));
  perskaiciuoti.duomenys?.forEach((x) => eilutes.push(<li key={`r${x.id}`}>Įrašyti lenktynių „{x.pavadinimas}“ rezultatai – <Link to={kelias("reitingo-perskaiciavimas")}>perskaičiuoti reitingą</Link></li>));
  remejui.duomenys?.slice(0, 4).forEach((x) => eilutes.push(<li key={`m${x.id}`}><b>{x.pavadinimas}</b>: {x.pranesimas} <Badge tone={busenosTonas(x.busena)}>{x.busena}</Badge></li>));
  const laukia = irasai.duomenys?.filter((x) => x.busena === "Laukia patvirtinimo").length ?? 0;
  if (laukia) eilutes.push(<li key="s">Vertinimo laukia vaizdo įrašų: <b>{laukia}</b> – <Link to={kelias("vaizdo-vertinimas")}>vertinti</Link></li>);
  if (!eilutes.length) return null;
  return (
    <section className="side-block">
      <h2><Bell size={16} aria-hidden /> Pranešimai</h2>
      <ul className="notice-list">{eilutes}</ul>
    </section>
  );
}

export function PagrindinisLangas() {
  const { naudotojas, turi } = useNaudotojas();
  const naujienos = useUzklausa<Naujiena[]>("naujienos");
  const lenktynes = useUzklausa<LenktyniuSantrauka[]>("registracijos/lenktynes");
  const lyderiai = useUzklausa<Lyderiai>("reitingas/perziura");
  const [pirma, ...kitos] = naujienos.duomenys ?? [];
  return (
    <HomeFrame>
      <div className="home-grid">
        <div className="feed">
          <div className="feed-head">
            <h1>Naujienos</h1>
            {turi("Organizatorius") && <Link className="btn btn-ghost" to={kelias("naujienos-kurimas")}><PenLine size={16} aria-hidden /> Rašyti naujieną</Link>}
          </div>
          {pirma && (
            <article className="lead-story">
              <p className="story-meta">{datosTekstas(pirma.paskelbimoData)}, {pirma.autorius} {!pirma.paskelbta && <Badge tone="warn">Juodraštis</Badge>}</p>
              <h2>{pirma.pavadinimas}</h2>
              <p className="story-text">{pirma.turinys}</p>
              <Link className="btn btn-text" to={kelias("naujiena", { n: pirma.id })}>Skaityti visą naujieną</Link>
            </article>
          )}
          <ul className="story-list">
            {kitos.map((n) => (
              <li key={n.id}>
                <Link className="row" to={kelias("naujiena", { n: n.id })}>
                  <span className="story-date">{trumpaData(n.paskelbimoData)}</span>
                  <span className="story-body"><b>{n.pavadinimas} {!n.paskelbta && <Badge tone="warn">Juodraštis</Badge>}</b><span>{n.turinys}</span></span>
                </Link>
              </li>
            ))}
          </ul>
        </div>

        <aside className="sidebar">
          {naudotojas && <Pranesimai />}
          <section className="side-block">
            <h2>Registracija į lenktynes</h2>
            <ul className="side-races">
              {lenktynes.duomenys?.slice(0, 4).map((l) => (
                <li key={l.id}>
                  <span className="side-date">{trumpaData(l.data)}<small>{l.laikas}</small></span>
                  <span className="side-main"><Link to={kelias("lenktyniu-informacija", { l: l.id, is: "registracija" })}><b>{l.pavadinimas}</b></Link><span>{l.trasa}</span></span>
                  <Progress value={l.uzimta} max={l.maks} label={`Užimta ${l.uzimta} iš ${l.maks} vietų`} />
                </li>
              ))}
            </ul>
            <p className="side-note">Visos lenktynės – „Lenktynių meniu“.</p>
          </section>
          <section className="side-block">
            <h2>Reitingo lyderiai</h2>
            <p className="muted small">{lyderiai.duomenys?.sezonas.pavadinimas}</p>
            <ol className="side-rank">
              {lyderiai.duomenys?.reitingas.slice(0, 5).map((p) => (
                <li key={p.pilotoId}><span className="pos">{p.vieta}</span><Avatar slapyvardis={p.slapyvardis} size={24} />
                  <Link to={kelias("piloto-profilis", { p: p.pilotoId })}><b>{p.slapyvardis}</b></Link><span className="num">{p.taskai}</span></li>
              ))}
            </ol>
          </section>
          <section className="side-block newsletter">
            <h2><Mail size={16} aria-hidden /> Naujienlaiškis</h2>
            <p>Lenktynių kalendorius, rezultatai ir naujienos el. paštu.</p>
            <Link className="btn btn-primary" to={kelias("naujienlaiskio-prenumerata")}>{naudotojas?.naujienlaiskioPrenumerata ? "Prenumeratos nustatymai" : "Prenumeruoti"}</Link>
            {turi("Organizatorius") && <Link className="btn btn-text small" to={kelias("naujienlaiskio-kurimas")}><Plus size={14} aria-hidden /> Rašyti naujienlaiškį</Link>}
          </section>
        </aside>
      </div>
    </HomeFrame>
  );
}
