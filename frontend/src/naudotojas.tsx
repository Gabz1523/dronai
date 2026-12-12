// Prisijungusio naudotojo kontekstas (PA „Prisijungti prie paskyros“): duomenys gaunami iš Autentifikacijos valdiklio.
import { ReactNode, createContext, useCallback, useContext, useEffect, useState } from "react";
import { api } from "./api";

export type Vaidmuo = "Pilotas" | "Organizatorius" | "Savanoris" | "Rėmėjas";

export type Naudotojas = {
  id: number; vardas: string; pavarde: string; elPastas: string; naujienlaiskioPrenumerata: boolean; vaidmenys: Vaidmuo[];
  pilotoId: number | null; slapyvardis: string | null; organizatoriausId: number | null; savanorioId: number | null;
  remejoId: number | null; imone: string | null;
};

type Kontekstas = {
  naudotojas: Naudotojas | null;
  ikelta: boolean;
  nustatyti: (n: Naudotojas | null) => void;
  atnaujinti: () => Promise<void>;
  atsijungti: () => Promise<void>;
  turi: (v: Vaidmuo) => boolean;
};

const NaudotojoKontekstas = createContext<Kontekstas>({
  naudotojas: null, ikelta: false, nustatyti: () => {}, atnaujinti: async () => {}, atsijungti: async () => {}, turi: () => false,
});

export function NaudotojoTiekejas({ children }: { children: ReactNode }) {
  const [naudotojas, setNaudotojas] = useState<Naudotojas | null>(null);
  const [ikelta, setIkelta] = useState(false);

  const atnaujinti = useCallback(async () => {
    try {
      setNaudotojas(await api<Naudotojas | null>("autentifikacija/naudotojas"));
    } catch {
      setNaudotojas(null);
    } finally {
      setIkelta(true);
    }
  }, []);

  useEffect(() => { void atnaujinti(); }, [atnaujinti]);

  const atsijungti = async () => {
    try { await api("autentifikacija/atsijungti", { method: "POST" }); } finally { setNaudotojas(null); }
  };

  const turi = (v: Vaidmuo) => !!naudotojas?.vaidmenys.includes(v);
  return (
    <NaudotojoKontekstas.Provider value={{ naudotojas, ikelta, nustatyti: setNaudotojas, atnaujinti, atsijungti, turi }}>
      {children}
    </NaudotojoKontekstas.Provider>
  );
}

export const useNaudotojas = () => useContext(NaudotojoKontekstas);
