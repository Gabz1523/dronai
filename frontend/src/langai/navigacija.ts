// Langai («boundary» klasės) ir perėjimai pagal naudotojo sąsajos navigavimo planą (3.27 pav.).
// Kiekvienas langas turi «boundary» pavadinimą (kaip analizės diagramose), posistemę ir maršrutą.

export type Posisteme = "K" | "G" | "D" | "M" | "A";

export const POSISTEMES: Record<Posisteme, { pavadinimas: string; narys: string; spalva: string }> = {
  K: { pavadinimas: "Piloto profilio valdymo posistemė", narys: "Arnas Kelpša", spalva: "#FFAAAA" },
  G: { pavadinimas: "Lenktynių organizavimo posistemė", narys: "Gabrielius Paulikas", spalva: "#CCFFCC" },
  D: { pavadinimas: "Rezultatų ir vertinimo posistemė", narys: "Darius Čipkus", spalva: "#66FFFF" },
  M: { pavadinimas: "Bendruomenės turinio posistemė", narys: "Arnas Manionis", spalva: "#FFCC33" },
  A: { pavadinimas: "Trasos ir rėmėjų valdymo posistemė", narys: "Andrius Skamarakas", spalva: "#CCCCFF" },
};

export type LangoId =
  | "pagrindinis" | "prisijungimas"
  // Piloto profilio valdymo posistemė
  | "pilotu-paieska" | "piloto-profilis" | "profilio-redagavimas" | "priminimo-kurimas"
  // Lenktynių organizavimo posistemė
  | "kalendorius" | "lenktyniu-informacija" | "lenktyniu-sarasas" | "lenktyniu-kurimas"
  | "organizuojamos" | "lenktyniu-redagavimas" | "artejancios" | "oro-salygos"
  // Rezultatų ir vertinimo posistemė
  | "statistika" | "video-ikelimas" | "reitingo-perskaiciavimas" | "turnyrine-lentele" | "reitingo-perziura" | "vaizdo-vertinimas"
  // Bendruomenės turinio posistemė
  | "naujiena" | "naujienos-kurimas" | "naujienos-redagavimas" | "naujienlaiskio-kurimas" | "naujienlaiskio-prenumerata"
  // Trasos ir rėmėjų valdymo posistemė
  | "uzimtumas" | "rezervavimas" | "prizo-registravimas" | "prizo-pasiulymai" | "prizu-fondas" | "sezonai" | "sezono-suvestine";

export type Langas = { kelias: string; boundary: string; pavadinimas: string; aprasas: string; posisteme: Posisteme; kam?: string };

export const LANGAI: Record<LangoId, Langas> = {
  pagrindinis: { kelias: "/", boundary: "Pagrindinis langas", pavadinimas: "Pagrindinis", aprasas: "", posisteme: "K" },
  prisijungimas: {
    kelias: "/prisijungimas", boundary: "Prisijungimo langas", pavadinimas: "Prisijungimas", posisteme: "K",
    aprasas: "Prisijunkite el. paštu ir slaptažodžiu.",
  },

  "pilotu-paieska": {
    kelias: "/pilotu-paieska", boundary: "Pilotų paieškos langas", pavadinimas: "Pilotų paieška", posisteme: "K",
    aprasas: "Ieškokite pilotų pagal slapyvardį, regioną, lygį ir sezono taškus.",
  },
  "piloto-profilis": {
    kelias: "/piloto-profilis", boundary: "Piloto profilis", pavadinimas: "Piloto profilis", posisteme: "K", kam: "Pilotui",
    aprasas: "Piloto duomenys, sezono reitingas, pasiekimai ir rezultatai.",
  },
  "profilio-redagavimas": {
    kelias: "/profilio-redagavimas", boundary: "Profilio redagavimo langas", pavadinimas: "Profilio redagavimas", posisteme: "K", kam: "Pilotui",
    aprasas: "Pakeiskite savo profilio duomenis ir matomumą.",
  },
  "priminimo-kurimas": {
    kelias: "/priminimo-kurimas", boundary: "Priminimo kūrimo langas", pavadinimas: "Priminimo kūrimas", posisteme: "K", kam: "Pilotui",
    aprasas: "Priminimas apie lenktynių registracijos terminą.",
  },

  kalendorius: {
    kelias: "/lenktyniu-kalendorius", boundary: "Lenktynių kalendoriaus langas", pavadinimas: "Lenktynių kalendorius", posisteme: "G",
    kam: "Prisijungusiam", aprasas: "Mėnesio lenktynės su filtrais pagal trasą ir būseną.",
  },
  "lenktyniu-informacija": {
    kelias: "/lenktyniu-informacija", boundary: "Lenktynių informacijos langas", pavadinimas: "Lenktynių informacija", posisteme: "G",
    aprasas: "Lenktynių duomenys, užsiregistravę pilotai, registracija ir priminimas.",
  },
  "lenktyniu-sarasas": {
    kelias: "/lenktyniu-sarasas", boundary: "Lenktynių sąrašo langas", pavadinimas: "Lenktynių sąrašas", posisteme: "G",
    aprasas: "Lenktynės su atvira registracija ir įvykusios lenktynės.",
  },
  "lenktyniu-kurimas": {
    kelias: "/lenktyniu-kurimas", boundary: "Lenktynių kūrimo langas", pavadinimas: "Lenktynių kūrimas", posisteme: "G", kam: "Organizatoriui",
    aprasas: "Naujos lenktynės aktyvioje trasoje.",
  },
  organizuojamos: {
    kelias: "/organizuojamos-lenktynes", boundary: "Organizuojamų lenktynių sąrašo langas", pavadinimas: "Organizuojamos lenktynės",
    posisteme: "G", kam: "Organizatoriui", aprasas: "Jūsų organizuojamos lenktynės ir jų redagavimas.",
  },
  "lenktyniu-redagavimas": {
    kelias: "/lenktyniu-redagavimas", boundary: "Lenktynių redagavimo langas", pavadinimas: "Lenktynių redagavimas", posisteme: "G",
    kam: "Organizatoriui", aprasas: "Pakeiskite datą, laiką, trasą, dalyvių skaičių ar aprašymą.",
  },
  artejancios: {
    kelias: "/artejancios-lenktynes", boundary: "Artėjančių lenktynių sąrašo langas", pavadinimas: "Artėjančios lenktynės",
    posisteme: "G", kam: "Organizatoriui", aprasas: "Artimiausių 7 dienų lenktynės oro sąlygų patikrinimui.",
  },
  "oro-salygos": {
    kelias: "/oro-salygu-ivertinimas", boundary: "Oro sąlygų įvertinimo langas", pavadinimas: "Oro sąlygų įvertinimas", posisteme: "G",
    kam: "Organizatoriui", aprasas: "Orų prognozė lenktynių vietai ir laikui bei lenktynių būsenos sprendimas.",
  },

  statistika: {
    kelias: "/bendra-statistika", boundary: "Bendros statistikos langas", pavadinimas: "Bendra statistika", posisteme: "D",
    aprasas: "Sezono pilotų statistika su rikiavimu ir filtrais.",
  },
  "video-ikelimas": {
    kelias: "/video-ikelimas", boundary: "Video įkėlimo langas", pavadinimas: "Vaizdo įrašo įkėlimas", posisteme: "D", kam: "Pilotui",
    aprasas: "Įkelkite savaitinių lenktynių „YouTube“ vaizdo įrašą atrankai.",
  },
  "reitingo-perskaiciavimas": {
    kelias: "/reitingo-perskaiciavimas", boundary: "Reitingo perskaičiavimo langas", pavadinimas: "Reitingo perskaičiavimas",
    posisteme: "D", kam: "Organizatoriui", aprasas: "Įrašytų rezultatų patvirtinimas ir sezono reitingo perskaičiavimas.",
  },
  "turnyrine-lentele": {
    kelias: "/turnyrine-lentele", boundary: "Lenktynių turnyrinės lentelės langas", pavadinimas: "Turnyrinė lentelė", posisteme: "D",
    aprasas: "Įvykusių lenktynių trasos laikai; savanoriams – rezultatų įrašymas.",
  },
  "reitingo-perziura": {
    kelias: "/reitingo-perziura", boundary: "Reitingo peržiūros langas", pavadinimas: "Reitingo peržiūra", posisteme: "D",
    aprasas: "Sezono reitingas su vietos pokyčiais.",
  },
  "vaizdo-vertinimas": {
    kelias: "/vaizdo-iraso-vertinimas", boundary: "Vaizdo įrašo vertinimo langas", pavadinimas: "Vaizdo įrašų vertinimas",
    posisteme: "D", kam: "Savanoriui", aprasas: "Pilotų įkeltų vaizdo įrašų vertinimas.",
  },

  naujiena: {
    kelias: "/naujiena", boundary: "Naujienos langas", pavadinimas: "Naujiena", posisteme: "M", aprasas: "",
  },
  "naujienos-kurimas": {
    kelias: "/naujienos-kurimas", boundary: "Naujienos kūrimo langas", pavadinimas: "Naujienos kūrimas", posisteme: "M", kam: "Organizatoriui",
    aprasas: "Parašykite ir paskelbkite naujieną.",
  },
  "naujienos-redagavimas": {
    kelias: "/naujienos-redagavimas", boundary: "Naujienos redagavimo langas", pavadinimas: "Naujienos redagavimas", posisteme: "M",
    kam: "Organizatoriui", aprasas: "Pakeiskite naujieną arba atšaukite redagavimą.",
  },
  "naujienlaiskio-kurimas": {
    kelias: "/naujienlaiskio-kurimas", boundary: "Naujienlaiškio kūrimo langas", pavadinimas: "Naujienlaiškio kūrimas", posisteme: "M",
    kam: "Organizatoriui", aprasas: "Naujienlaiškis visiems prenumeratoriams el. paštu.",
  },
  "naujienlaiskio-prenumerata": {
    kelias: "/naujienlaiskio-prenumerata", boundary: "Naujienlaiškio prenumeratos langas", pavadinimas: "Naujienlaiškio prenumerata",
    posisteme: "M", kam: "Prisijungusiam", aprasas: "Įjunkite arba išjunkite naujienlaiškio prenumeratą.",
  },

  uzimtumas: {
    kelias: "/treniruotes-uzimtumas", boundary: "Treniruotės užimtumo langas", pavadinimas: "Trasos užimtumas", posisteme: "A",
    aprasas: "Pasirinkite trasą ir laikotarpį – matysite užimtus ir laisvus laiko tarpsnius.",
  },
  rezervavimas: {
    kelias: "/treniruociu-rezervavimas", boundary: "Treniruočių rezervavimo langas", pavadinimas: "Treniruočių rezervavimas",
    posisteme: "A", kam: "Pilotui", aprasas: "Rezervuokite treniruočių laiką aktyvioje trasoje.",
  },
  "prizo-registravimas": {
    kelias: "/prizo-registravimas", boundary: "Prizo registravimo langas", pavadinimas: "Prizo registravimas", posisteme: "A",
    kam: "Rėmėjui", aprasas: "Rėmėjas siūlo prizą aktyviam sezonui. Prizą patvirtina organizatorius.",
  },
  "prizo-pasiulymai": {
    kelias: "/prizo-pasiulymai", boundary: "Prizo pasiūlymo peržiūros langas", pavadinimas: "Prizų pasiūlymai", posisteme: "A",
    kam: "Organizatoriui", aprasas: "Organizatorius peržiūri rėmėjų prizų pasiūlymus ir juos patvirtina arba atmeta.",
  },
  "prizu-fondas": {
    kelias: "/prizu-fondas", boundary: "Prizų fondo langas", pavadinimas: "Prizų fondas", posisteme: "A", kam: "Organizatoriui",
    aprasas: "Pasibaigusio sezono prizų fondo apskaičiavimas ir paskirstymas pagal galutinį reitingą.",
  },
  sezonai: {
    kelias: "/sezonai", boundary: "Sezonų sąrašo langas", pavadinimas: "Sezonų sąrašas", posisteme: "A", kam: "Organizatoriui",
    aprasas: "Sezonai su būsenomis. Pasibaigusį sezoną, kurio prizai paskirstyti, galima archyvuoti.",
  },
  "sezono-suvestine": {
    kelias: "/sezono-suvestine", boundary: "Sezono suvestinės langas", pavadinimas: "Sezono suvestinė", posisteme: "A", kam: "Organizatoriui",
    aprasas: "Sezono rezultatai, prizai ir trasos.",
  },
};

export const TRASU_IR_REMEJU_MENIU: LangoId[] = ["uzimtumas", "rezervavimas", "prizo-registravimas", "prizo-pasiulymai", "prizu-fondas", "sezonai"];

/** Antraštės meniu («boundary» … meniu) pagal navigavimo planą. */
export const MENIU: { pavadinimas: string; posisteme: Posisteme; elementai: LangoId[] }[] = [
  { pavadinimas: "Pilotų meniu", posisteme: "K", elementai: ["pilotu-paieska", "piloto-profilis"] },
  { pavadinimas: "Lenktynių meniu", posisteme: "G", elementai: ["kalendorius", "lenktyniu-sarasas", "organizuojamos", "artejancios"] },
  { pavadinimas: "Rezultatų meniu", posisteme: "D", elementai: ["statistika", "video-ikelimas", "reitingo-perskaiciavimas", "turnyrine-lentele", "vaizdo-vertinimas"] },
  { pavadinimas: "Trasų ir rėmėjų meniu", posisteme: "A", elementai: TRASU_IR_REMEJU_MENIU },
];

/** Meniu, per kurį pasiekiamas langas (Bendruomenės langai pasiekiami tiesiai iš Pagrindinio lango). */
export const MENIU_PAVADINIMAS: Record<Posisteme, string | null> = {
  K: "Pilotų meniu", G: "Lenktynių meniu", D: "Rezultatų meniu", M: null, A: "Trasų ir rėmėjų meniu",
};

/** Kelias su užklausos parametrais, pvz. kelias("piloto-profilis", { p: 3 }). */
export const kelias = (id: LangoId, parametrai?: Record<string, string | number | undefined | null>) => {
  const q = Object.entries(parametrai ?? {}).filter(([, v]) => v !== undefined && v !== null && v !== "")
    .map(([k, v]) => `${k}=${encodeURIComponent(String(v))}`).join("&");
  return LANGAI[id].kelias + (q ? `?${q}` : "");
};
