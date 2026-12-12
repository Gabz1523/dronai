// Užklausos į ASP.NET Core «control» klases. Kiekvienas sistemos pranešimas grąžinamas lauke „pranesimas“.
import { useCallback, useEffect, useState } from "react";

export class ApiKlaida extends Error {
  constructor(public kodas: number, message: string) {
    super(message);
  }
}

/** Užklausa į «control» klasę. Prisijungimo slapukas siunčiamas automatiškai (tas pats adresas). */
export async function api<T>(kelias: string, init?: { method?: "GET" | "POST" | "PUT"; body?: unknown }): Promise<T> {
  const res = await fetch(`/api/${kelias}`, {
    method: init?.method ?? "GET",
    headers: { "Content-Type": "application/json" },
    credentials: "same-origin",
    body: init?.body !== undefined ? JSON.stringify(init.body) : undefined,
  });
  const text = await res.text();
  let data: unknown = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = null;
  }
  if (!res.ok) {
    const pranesimas = (data as { pranesimas?: string } | null)?.pranesimas;
    throw new ApiKlaida(res.status, pranesimas ?? `Serverio klaida (${res.status})`);
  }
  return data as T;
}

/** Veiksmo vykdymas su pranešimu: grąžina atsakymą arba parodo klaidos pranešimą. */
export async function veiksmas<T = unknown>(kelias: string, metodas: "POST" | "PUT", body: unknown,
  pranesti: { ok: (t: string) => void; bad: (t: string) => void }): Promise<Atsakymas<T> | null> {
  try {
    const a = await api<Atsakymas<T>>(kelias, { method: metodas, body });
    pranesti.ok(a.pranesimas);
    return a;
  } catch (e) {
    pranesti.bad(e instanceof ApiKlaida ? e.message : "Nepavyko susisiekti su serveriu");
    return null;
  }
}

export type Atsakymas<T = unknown> = { pranesimas: string; duomenys: T };

/** Duomenų įkėlimas lange: grąžina duomenis, klaidą ir funkciją atnaujinti. */
export function useUzklausa<T>(kelias: string | null) {
  const [duomenys, setDuomenys] = useState<T | null>(null);
  const [klaida, setKlaida] = useState<ApiKlaida | null>(null);
  const [kraunama, setKraunama] = useState(false);

  const atnaujinti = useCallback(async () => {
    if (!kelias) return;
    setKraunama(true);
    try {
      setDuomenys(await api<T>(kelias));
      setKlaida(null);
    } catch (e) {
      setDuomenys(null);
      setKlaida(e instanceof ApiKlaida ? e : new ApiKlaida(0, "Nepavyko susisiekti su serveriu"));
    } finally {
      setKraunama(false);
    }
  }, [kelias]);

  useEffect(() => {
    void atnaujinti();
  }, [atnaujinti]);

  return { duomenys, klaida, kraunama, atnaujinti };
}

export const eurai = (v: number) =>
  v.toLocaleString("lt-LT", { minimumFractionDigits: v % 1 ? 2 : 0, maximumFractionDigits: 2 }) + " €";

export const datosTekstas = (iso: string) =>
  new Date(iso + "T12:00:00").toLocaleDateString("lt-LT", { month: "long", day: "numeric" });

export const savaitesDiena = (iso: string) => {
  const d = new Date(iso + "T12:00:00").toLocaleDateString("lt-LT", { weekday: "short" });
  return d.charAt(0).toUpperCase() + d.slice(1);
};

export const sekundes = (v: number | null | undefined) => (v == null ? "–" : v.toFixed(2).replace(".", ",") + " s");

/** 134.1 → „2:14,10“ */
export const minutes = (v: number | null | undefined) => {
  if (v == null) return "–";
  if (v < 60) return sekundes(v);
  const m = Math.floor(v / 60);
  return `${m}:${(v - m * 60).toFixed(2).padStart(5, "0").replace(".", ",")}`;
};

/** „2026-12-11 10:40“ → „gruodžio 11 d. 10:40“ */
export const laikoTekstas = (s: string) => `${datosTekstas(s.slice(0, 10))} ${s.slice(11, 16)}`.trim();

/** Šiandienos data „yyyy-MM-dd“ formatu (naršyklės laiku). */
export const siandien = (pridetiDienu = 0) => {
  const d = new Date();
  d.setDate(d.getDate() + pridetiDienu);
  const p = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
};
