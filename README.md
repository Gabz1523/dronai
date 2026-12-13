# Dronų lenktynės – informacinė sistema

KTU „Informacinių sistemų pagrindai“ (P170B114) komandinis projektas, 4 laboratorinis darbas.
Realizuoti visi 26 panaudojimo atvejai (5 posistemės), 37 «boundary» langai pagal navigavimo planą,
22 «control» valdikliai ir 21 duomenų bazės lentelė. Ataskaitos 4 skyrius aprašo architektūrą, DB schemą ir langus.

| Posistemė | Autorius | Panaudojimo atvejai |
|---|---|---|
| Piloto profilio valdymo | Arnas Kelpša | Prisijungti prie paskyros, Peržiūrėti / Redaguoti piloto profilį, Filtruoti ir ieškoti pilotų profilius, Sukurti priminimą apie registracijos terminą |
| Lenktynių organizavimo | Gabrielius Paulikas | Sukurti lenktynes, Redaguoti lenktynių duomenis, Registruotis į lenktynes, Peržiūrėti lenktynių kalendorių, Patikrinti oro sąlygas ir atnaujinti lenktynių statusą |
| Rezultatų ir vertinimo | Darius Čipkus | Įrašyti lenktynių rezultatą, Įkelti / Įvertinti savaitinį vaizdo įrašą, Peržiūrėti bendrą statistiką, Peržiūrėti geriausio trasos laiko turnyrinę lentelę, Suskaičiuoti reitingą |
| Bendruomenės turinio | Arnas Manionis | Sukurti / Redaguoti / Peržiūrėti naujieną, Prenumeruoti naujienlaiškį, Sukurti naujienlaiškį |
| Trasos ir rėmėjų valdymo | Andrius Skamarakas | Rezervuoti treniruočių laiką trasoje, Peržiūrėti trasos užimtumą («extend»), Registruoti rėmėjo prizą, Apskaičiuoti ir paskirstyti prizų fondą, Archyvuoti praėjusį sezoną |

Technologijos (ataskaitos 1.3 poskyris): C# / .NET 8, ASP.NET Core 8 Web API, ASP.NET Core Identity (PasswordHasher) + slapukai,
EF Core 8 + Npgsql, BackgroundService (priminimai), PostgreSQL 16, React 18 + TypeScript (Vite) + React Router, Open-Meteo API.

## Struktūra (MVC)

```
backend/Dronai.Api/
  Controllers/   «control» klasės – po vieną kiekvienai analizės «control» klasei; metodai pavadinti pagal sekų diagramų žingsnius
  Model/         «Entity» klasės (EF Core), sugrupuotos pagal posistemes; Busenos.cs – išvardijimų reikšmės
  Services/      ElPastoSasaja + LaiskoSablonas («boundary» į el. pašto serverį), OroPrognoziuSasaja («boundary» į Open-Meteo),
                 RezultatuSiuntimoValdiklis, PriminimuSiuntimoDarbas (foninis darbas), DabartinisNaudotojas, Laikas
  Data/          DronaiDbContext (lentelių ir ryšių susiejimas), DbInit (schemos sukūrimas paleidžiant)
  Db/schema.sql  duomenų bazės schema (ataskaitos 4.2 poskyris)
  Db/seed.sql    testiniai duomenys
frontend/src/
  langai/        «boundary» langai (React komponentai); navigacija.ts – visi langai, maršrutai ir meniu pagal navigavimo planą
  components/    bendri sąsajos elementai (antraštė su meniu, lango rėmelis, lentelės, pranešimai)
  naudotojas.tsx prisijungusio naudotojo būsena
```

Kiekvieno lango apačioje parašyta, kuriai posistemei jis priklauso ir koks jo «boundary» pavadinimas.

## Paleidimas

Reikia: .NET 8 SDK, Node.js 20+, PostgreSQL 16 (arba Docker).

1. Duomenų bazė:
   - su Docker: `docker compose up -d`
   - be Docker (psql): `CREATE USER dronai WITH PASSWORD 'dronai'; CREATE DATABASE dronai OWNER dronai;`
2. Naudotojo sąsaja (sukompiliuojama į `backend/Dronai.Api/wwwroot`):
   ```
   cd frontend
   npm install
   npm run build
   ```
3. Serveris:
   ```
   cd backend/Dronai.Api
   dotnet run
   ```
   Atidarykite http://localhost:5080. Pirmą kartą paleidus lentelės sukuriamos pagal `Db/schema.sql` ir užpildomos `Db/seed.sql` duomenimis.

### Komandos darbas per GitHub

1. Pirmą kartą: `git clone https://github.com/Gabz1523/dronai.git`, tada „Paleidimas“ žingsniai. Kiekvieno vietinė duomenų bazė atskira.
2. Naujas darbas: `git switch main`, `git pull`, `git switch -c vardas-ka-daro`.
3. Baigus: `git add .`, `git commit -m "Ką pakeičiau"`, `git push -u origin vardas-ka-daro` ir GitHub puslapyje sukurti „Pull request“ į `main`.

Kad būtų galima įkelti pakeitimus, repozitorijos savininkas turi pakviesti per Settings → Collaborators.

### Svetainė internete (Vercel + Neon)

Vercel iš `main` šakos pagal `Dockerfile.vercel` surenka konteinerį (serveris ir naudotojo sąsaja kartu). Duomenų bazė – Neon,
prijungta per Vercel „Storage“; prisijungimas gaunamas iš aplinkos kintamojo `DATABASE_URL_UNPOOLED` arba `DATABASE_URL`, kode jo nėra.
Lentelės ir testiniai duomenys sukuriami per pirmą paleidimą. Laiškai, jei nenurodytas SMTP serveris, rašomi į Vercel žurnalą („Logs“).
Be lankytojų serveris užmiega: pirmas atidarymas lėtesnis, o priminimai išsiunčiami jam pabudus.

### Kūrimo režimas ir duomenų atkūrimas

Kūrimo režimas: paleidus serverį, `cd frontend && npm run dev` – sąsaja http://localhost:5173, `/api` užklausos persiunčiamos į serverį.

Duomenų atkūrimas prieš demonstraciją (ištrina ir iš naujo sukuria lenteles bei testinius duomenis; datos skaičiuojamos nuo šiandienos):
- bash: `DRONAI_ATKURTI=1 dotnet run`
- PowerShell: `$env:DRONAI_ATKURTI=1; dotnet run` (po to `Remove-Item Env:DRONAI_ATKURTI`)

### Nustatymai (`appsettings.json`)

- `ConnectionStrings:Dronai` – prisijungimas prie PostgreSQL.
- `Smtp` – el. pašto serveris. Jei `Smtp:Host` tuščias, laiškai neišsiunčiami, o įrašomi kaip `.txt` failai į
  `backend/Dronai.Api/SiunciamiLaiskai` (taip galima parodyti, kad sistema „išsiuntė“ laišką).
- `OroPrognozes:Imitacija` – `false`: orų prognozė gaunama iš Open-Meteo pagal trasos miestą;
  `true`: naudojamos `ImitacijosDuomenys` reikšmės (Klaipėdoje – netinkamos sąlygos, kitur – tinkamos), patogu demonstracijai be interneto.
  Ribos: `LeistinasVejoGreitis` (m/s) ir `LeistiniKrituliai` (mm).
  PowerShell: `$env:OroPrognozes__Imitacija="true"; dotnet run`.

## Demonstracinės paskyros

Visų paskyrų slaptažodis: **Dronai2026!**

| El. paštas | Vardas | Vaidmuo |
|---|---|---|
| lukas@motorudumas.lt | Lukas (SkyFox) | pilotas |
| mantas@motorudumas.lt | Mantas (Orbit) | pilotas |
| egle@motorudumas.lt | Eglė (Volt) | pilotas |
| tomas@motorudumas.lt | Tomas (Nitro) | pilotas |
| ruta@motorudumas.lt | Rūta (Pixel, privatus profilis) | pilotas |
| dovydas@motorudumas.lt | Dovydas (Comet, naujas pilotas) | pilotas |
| jonas@motorudumas.lt | Jonas Jonaitis | organizatorius |
| rasa@motorudumas.lt | Rasa Mockutė | organizatorius |
| simona@motorudumas.lt, karolis@motorudumas.lt | Simona, Karolis | savanoriai (teisėja, laiko matuotojas) |
| marius@propeleris.lt, ieva@fpvcentras.lt, tadas@baterija.lt, greta@skrydis.lt | rėmėjai | rėmėjas |
| paulius@motorudumas.lt | Paulius | naudotojas be papildomo vaidmens |

Testiniai duomenys: sezonai „2026 pavasaris“ (archyvuotas), „2026 ruduo“ (pasibaigęs, fondas nepaskirstytas) ir „2026–2027 žiema“ (aktyvus);
trasos „Kauno arena“(remontuojama), „Vilniaus angaras“ ir „Klaipėdos uostas“; 13 lenktynių – įvykusios, vykstanti „Žiemos taurė #1“ ir artėjančios.

## Demonstracija pagal sekų diagramas

**Piloto profilio valdymo posistemė**
- *Prisijungti prie paskyros*: neteisingas slaptažodis → „Neteisingas el. paštas arba slaptažodis“; teisingas → pagrindinis langas.
- *Peržiūrėti piloto profilį*: lukas → Pilotų meniu → Piloto profilis (savas, su „Redaguoti profilį“); kito piloto profilis – viešas; Pixel – „Privatus profilis“.
- *Redaguoti piloto profilį*: pakeisti regioną → „Profilis sėkmingai atnaujintas“; slapyvardis „Orbit“ → klaida (užimtas).
- *Filtruoti ir ieškoti pilotų profilius*: Pilotų paieška → regionas „Vilnius“ arba tekstas „fox“.
- *Sukurti priminimą*: egle → lenktynių informacija → „Sukurti priminimą“ → būdas el. paštu → klausimas „Ar išsaugoti…?“ → laiškas aplanke SiunciamiLaiskai.

**Lenktynių organizavimo posistemė**
- *Sukurti lenktynes*: jonas → Lenktynių kūrimas; to paties laiko ir trasos lenktynės arba rezervacija → „Trasa pasirinktu laiku užimta“.
- *Redaguoti lenktynių duomenis*: Organizuojamos lenktynės → „Žiemos taurė #2“ → pakeisti datą → „Lenktynių duomenys atnaujinti“, pilotai gauna pranešimą; įvykusios lenktynės → „…redaguoti negalima“.
- *Registruotis į lenktynes*: dovydas → Lenktynių sąrašas → „Žiemos taurė #3“ → sutikti su taisyklėmis → „Sėkmingai užsiregistravote“; „Tinywhoop vakaras“ → „nėra laisvų vietų“.
- *Peržiūrėti lenktynių kalendorių*: filtrai (trasa, būsena), lenktynių informacija, tuščias mėnuo → „Šį mėnesį lenktynių nėra“.
- *Patikrinti oro sąlygas*: rasa → Artėjančios lenktynės → „Klaipėdos uosto sprintas“ → netinkamos sąlygos → atidėti / atšaukti; jonas → „Žiemos taurė #2“ → tinkamos → patvirtinti.

**Rezultatų ir vertinimo posistemė**
- *Įrašyti lenktynių rezultatą*: simona → „Žiemos taurė #1“ → laikai (pvz., `22,47`); neteisingas formatas → klaida; išsaugojus → laiškas organizatoriui.
- *Įkelti savaitinį vaizdo įrašą*: lukas → ne „YouTube“ nuoroda → klaida; `https://youtu.be/...` → „Vaizdo įrašas laukia patvirtinimo“.
- *Įvertinti savaitinį vaizdo įrašą*: simona → įrašų sąrašas → priimti su laiku arba atmesti su priežastimi.
- *Peržiūrėti bendrą statistiką*: rikiavimas pagal stulpelius, sezonas, filtras „daugiau nei N tšk.“.
- *Peržiūrėti geriausio trasos laiko turnyrinę lentelę*: įvykusios lenktynės → lentelė, rikiavimas ir atvirkštinė tvarka.
- *Suskaičiuoti reitingą*: jonas → Reitingo perskaičiavimas → „Tinywhoop draugiškos“ (nereitinginės) → „Reitingas neatnaujintas“; „Žiemos atidarymas“ → „Reitingai perskaičiuoti“, pokyčiai ir pasiekimas „Podiumas“.

**Bendruomenės turinio posistemė**
- *Sukurti naujieną*: jonas → per trumpas tekstas → klaida; teisingi duomenys → „Naujiena paskelbta“.
- *Redaguoti naujieną*: išsaugoti arba „Atšaukti redagavimą“.
- *Peržiūrėti naujieną*: pagrindinis langas → naujiena.
- *Prenumeruoti naujienlaiškį*: paulius → Naujienlaiškio prenumerata → įjungti / išjungti.
- *Sukurti naujienlaiškį*: jonas → pasirinkti naujieną, tema, turinys → „Naujienlaiškis išsiųstas N prenumeratoriams“.

**Trasos ir rėmėjų valdymo posistemė**
- *Peržiūrėti trasos užimtumą*: dovydas → Trasos užimtumas → „Kauno arena“ → kalendorius; paspaudus laisvą langelį atveriamas rezervavimo langas (`ref` / «extend»); „Klaipėdos uostas“ → „Trasa pasirinktu laikotarpiu neprieinama“.
- *Rezervuoti treniruočių laiką trasoje*: laisvas laikas → „Rezervacija sėkmingai sukurta“; užimtas → „Pasirinktas laikas jau užimtas“.
- *Registruoti rėmėjo prizą*: greta → Prizo registravimas → „Laukia patvirtinimo“; jonas → Prizų pasiūlymai → patvirtinti arba atmesti su priežastimi.
- *Apskaičiuoti ir paskirstyti prizų fondą*: jonas → Prizų fondas → „2026 ruduo“ (Orbit ir Volt po 66 tšk. – lygiųjų taisyklė) → patvirtinti; „2026–2027 žiema“ → „Sezonas dar nesibaigęs“.
- *Archyvuoti praėjusį sezoną*: kol fondas nepaskirstytas → klaida su priežastimi; po paskirstymo → patvirtinimas, „Generuoti sezono suvestinę“ → „Sezonas archyvuotas“.
