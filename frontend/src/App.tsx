import { useEffect } from "react";
import { Route, Routes, useLocation } from "react-router-dom";
import { NaudotojoTiekejas, useNaudotojas } from "./naudotojas";
import { LANGAI, LangoId } from "./langai/navigacija";
import { PagrindinisLangas } from "./langai/PagrindinisLangas";
import { PilotoProfilis, PilotuPaieskosLangas, PriminimoKurimoLangas, PrisijungimoLangas, ProfilioRedagavimoLangas } from "./langai/pilotai";
import {
  ArtejanciuLenktyniuSarasoLangas, LenktyniuInformacijosLangas, LenktyniuKalendoriausLangas, LenktyniuKurimoLangas,
  LenktyniuRedagavimoLangas, LenktyniuSarasoLangas, OrganizuojamuLenktyniuSarasoLangas, OroSalyguIvertinimoLangas,
} from "./langai/lenktynes";
import {
  BendrosStatistikosLangas, LenktyniuTurnyrinesLentelesLangas, ReitingoPerskaiciavimoLangas, ReitingoPerziurosLangas,
  VaizdoIrasoVertinimoLangas, VideoIkelimoLangas,
} from "./langai/rezultatai";
import { NaujienlaiskioKurimoLangas, NaujienlaiskioPrenumeratosLangas, NaujienosKurimoLangas, NaujienosLangas, NaujienosRedagavimoLangas } from "./langai/bendruomene";
import { TreniruociuRezervavimoLangas, TreniruotesUzimtumoLangas } from "./langai/treniruotes";
import { PrizoPasiulymoPerziurosLangas, PrizoRegistravimoLangas, PrizuFondoLangas } from "./langai/prizai";
import { SezonoSuvestinesLangas, SezonuSarasoLangas } from "./langai/sezonai";

/** Kiekvienas «boundary» langas – savo maršrutu (navigavimo planas, 3.27 pav.). */
const MARSRUTAI: Record<LangoId, () => JSX.Element> = {
  pagrindinis: PagrindinisLangas, prisijungimas: PrisijungimoLangas,
  "pilotu-paieska": PilotuPaieskosLangas, "piloto-profilis": PilotoProfilis, "profilio-redagavimas": ProfilioRedagavimoLangas,
  "priminimo-kurimas": PriminimoKurimoLangas,
  kalendorius: LenktyniuKalendoriausLangas, "lenktyniu-informacija": LenktyniuInformacijosLangas, "lenktyniu-sarasas": LenktyniuSarasoLangas,
  "lenktyniu-kurimas": LenktyniuKurimoLangas, organizuojamos: OrganizuojamuLenktyniuSarasoLangas, "lenktyniu-redagavimas": LenktyniuRedagavimoLangas,
  artejancios: ArtejanciuLenktyniuSarasoLangas, "oro-salygos": OroSalyguIvertinimoLangas,
  statistika: BendrosStatistikosLangas, "video-ikelimas": VideoIkelimoLangas, "reitingo-perskaiciavimas": ReitingoPerskaiciavimoLangas,
  "turnyrine-lentele": LenktyniuTurnyrinesLentelesLangas, "reitingo-perziura": ReitingoPerziurosLangas, "vaizdo-vertinimas": VaizdoIrasoVertinimoLangas,
  naujiena: NaujienosLangas, "naujienos-kurimas": NaujienosKurimoLangas, "naujienos-redagavimas": NaujienosRedagavimoLangas,
  "naujienlaiskio-kurimas": NaujienlaiskioKurimoLangas, "naujienlaiskio-prenumerata": NaujienlaiskioPrenumeratosLangas,
  uzimtumas: TreniruotesUzimtumoLangas, rezervavimas: TreniruociuRezervavimoLangas, "prizo-registravimas": PrizoRegistravimoLangas,
  "prizo-pasiulymai": PrizoPasiulymoPerziurosLangas, "prizu-fondas": PrizuFondoLangas, sezonai: SezonuSarasoLangas,
  "sezono-suvestine": SezonoSuvestinesLangas,
};

function ScrollTop() {
  const { pathname } = useLocation();
  useEffect(() => { window.scrollTo(0, 0); }, [pathname]);
  return null;
}

function Langai() {
  const { naudotojas, ikelta } = useNaudotojas();
  if (!ikelta) return null;   // langai rodomi, kai jau žinoma, ar naudotojas prisijungęs
  // Prisijungus ar atsijungus langai įkeliami iš naujo su naudotojo teisėmis
  return (
    <Routes key={naudotojas?.id ?? 0}>
      {(Object.keys(MARSRUTAI) as LangoId[]).map((id) => {
        const Langas = MARSRUTAI[id];
        return <Route key={id} path={LANGAI[id].kelias} element={<Langas />} />;
      })}
      <Route path="*" element={<PagrindinisLangas />} />
    </Routes>
  );
}

export default function App() {
  return (
    <NaudotojoTiekejas>
      <ScrollTop />
      <Langai />
    </NaudotojoTiekejas>
  );
}
