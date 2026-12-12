using System.Globalization;
using System.Text.RegularExpressions;
using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Lenktynių lentelės valdiklis – PA „Įrašyti lenktynių rezultatą“ (2.12 pav., 3.11 pav.) ir
/// „Peržiūrėti geriausio trasos laiko turnyrinę lentelę“ (2.16 pav., 3.15 pav.). Naudoja esybes Lenktynės, Rezultatas
/// ir «control» Rezultatų siuntimo valdiklį. Langai: Lenktynių sąrašo langas, Lenktynių turnyrinės lentelės langas.
/// </summary>
[Route("api/lenktyniu-lentele")]
public partial class LenktyniuLentelesValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, RezultatuSiuntimoValdiklis siuntimas)
    : ValdiklioPagrindas
{
    public record LaikoEilute(int RegistracijosId, string? GeriausiasRatas, string? BendrasLaikas);
    public record LaikuDuomenys(List<LaikoEilute> Eilutes);

    // ------------------------------------------------------------------ PA „Įrašyti lenktynių rezultatą“

    // 1. Atidaryti lenktynių pasirinkimo langą → 2. Pateikti lenktynių pasirinkimo lentelę
    [HttpGet("pasirinkimas")]
    public async Task<IActionResult> PateiktiLenktyniuPasirinkimoLentele()
    {
        if (await naudotojas.SavanorioIdAsync() is null) return NeraTeisiu("Rezultatus įrašo tik savanoriai");
        var siandien = Laikas.Siandien;
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.Registracijos).ThenInclude(r => r.Rezultatas)
            .Where(l => l.Data <= siandien && (l.Busena == LenktyniuBusena.Patvirtintos || l.Busena == LenktyniuBusena.Vyksta || l.Busena == LenktyniuBusena.Ivykusios))
            .OrderByDescending(l => l.Data).Take(12).ToListAsync();
        return Ok(lenktynes.Select(l =>
        {
            var regs = l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota).ToList();
            return new
            {
                l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), trasa = l.Trasa!.Pavadinimas, l.Busena, l.Reitingines,
                dalyviu = regs.Count, irasyta = regs.Count(r => r.Rezultatas != null),
                patvirtinta = regs.Any(r => r.Rezultatas?.Busena == RezultatoBusena.Patvirtintas),
            };
        }));
    }

    // 3. Pasirinkti lenktynes → 4. Pateikti lenktynių laikų rezultatų įrašymo formą
    [HttpGet("{id:int}/rezultatu-forma")]
    public async Task<IActionResult> PateiktiRezultatuIrasymoForma(int id)
    {
        if (await naudotojas.SavanorioIdAsync() is null) return NeraTeisiu("Rezultatus įrašo tik savanoriai");
        var l = await db.Lenktynes.Include(x => x.Trasa).Include(x => x.Registracijos).ThenInclude(r => r.Pilotas)
            .Include(x => x.Registracijos).ThenInclude(r => r.Rezultatas).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        return Ok(new
        {
            lenktynes = new { l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), trasa = l.Trasa!.Pavadinimas, l.Busena },
            redaguojama = !l.Registracijos.Any(r => r.Rezultatas?.Busena == RezultatoBusena.Patvirtintas),
            formatas = "ss,SS arba m:ss,SS (pvz., 22,31 ir 2:14,10)",
            eilutes = l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota).OrderBy(r => r.StartoNumeris).Select(r => new
            {
                registracijosId = r.Id, r.StartoNumeris, pilotas = r.Pilotas!.Slapyvardis,
                geriausiasRatas = r.Rezultatas is null ? "" : Laikas.Sekundes(r.Rezultatas.GeriausiasRatoLaikas),
                bendrasLaikas = r.Rezultatas is null ? "" : Laikas.Sekundes(r.Rezultatas.BendrasLaikas, true),
                busena = r.Rezultatas?.Busena,
            }),
        });
    }

    // 5. Pateikti lenktynių laikų duomenis → 6. Tikrinti gautų varžybų laikų formatą
    // alt [duomenys suvesti teisingai] 7. Išsaugoti duomenis → 8. Išsiųsti užklausą organizatoriui reitingo perskaičiavimui
    //                                  (El. pašto serveris) → 9. Pateikti sėkmės langą
    //     [else] 10. Sugrąžinti naudotoją į praeitą langą ir pateikti klaidos pranešimą
    [HttpPost("{id:int}/rezultatai")]
    public async Task<IActionResult> PateiktiLenktyniuLaikuDuomenis(int id, [FromBody] LaikuDuomenys u)
    {
        var savanorioId = await naudotojas.SavanorioIdAsync();
        if (savanorioId is null) return NeraTeisiu("Rezultatus įrašo tik savanoriai");
        var l = await db.Lenktynes.Include(x => x.Registracijos).ThenInclude(r => r.Rezultatas)
            .Include(x => x.Registracijos).ThenInclude(r => r.Pilotas).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        if (l.Registracijos.Any(r => r.Rezultatas?.Busena == RezultatoBusena.Patvirtintas))
            return Klaida(409, "Šių lenktynių rezultatai jau patvirtinti – jų keisti negalima");

        // 6. Tikrinti gautų varžybų laikų formatą
        var klaidos = new List<string>();
        var laikai = new List<(Registracija Reg, double Ratas, double Bendras)>();
        foreach (var e in u.Eilutes ?? new())
        {
            if (string.IsNullOrWhiteSpace(e.GeriausiasRatas) && string.IsNullOrWhiteSpace(e.BendrasLaikas)) continue;   // pilotas nestartavo
            var reg = l.Registracijos.FirstOrDefault(r => r.Id == e.RegistracijosId && r.Busena == RegistracijosBusena.Uzregistruota);
            if (reg is null) { klaidos.Add($"registracija {e.RegistracijosId} nepriklauso šioms lenktynėms"); continue; }
            var ratas = Skaityti(e.GeriausiasRatas);
            var bendras = Skaityti(e.BendrasLaikas);
            if (ratas is null || bendras is null) klaidos.Add($"{reg.Pilotas!.Slapyvardis}: neteisingas laiko formatas");
            else if (ratas > bendras) klaidos.Add($"{reg.Pilotas!.Slapyvardis}: geriausias ratas negali būti ilgesnis už bendrą laiką");
            else laikai.Add((reg, ratas.Value, bendras.Value));
        }
        if (klaidos.Count == 0 && laikai.Count == 0) klaidos.Add("neįvestas nė vienas rezultatas");
        if (klaidos.Count > 0)
            return Klaida(400, "Rezultatai neišsaugoti – " + string.Join("; ", klaidos) + ". Laiką įveskite formatu ss,SS arba m:ss,SS.");

        // 7. Išsaugoti duomenis (užimta vieta – pagal bendrą laiką)
        foreach (var (reg, ratas, bendras) in laikai)
        {
            reg.Rezultatas ??= new Rezultatas { RegistracijosId = reg.Id };
            if (reg.Rezultatas.Id == 0) db.Rezultatai.Add(reg.Rezultatas);
            reg.Rezultatas.SavanorioId = savanorioId.Value;
            reg.Rezultatas.GeriausiasRatoLaikas = ratas;
            reg.Rezultatas.BendrasLaikas = bendras;
            reg.Rezultatas.Busena = RezultatoBusena.LaukiaPatvirtinimo;
            reg.Rezultatas.Taskai = null;
            reg.Rezultatas.IrasymoData = Laikas.Siandien;
        }
        var vieta = 1;
        foreach (var r in l.Registracijos.Where(r => r.Rezultatas != null && r.Rezultatas.Busena != RezultatoBusena.Paneigtas)
                     .OrderBy(r => r.Rezultatas!.BendrasLaikas).ThenBy(r => r.Rezultatas!.GeriausiasRatoLaikas))
            r.Rezultatas!.UzimtaVieta = vieta++;
        l.Busena = LenktyniuBusena.Ivykusios;
        await db.SaveChangesAsync();

        // 8. Išsiųsti užklausą organizatoriui reitingo perskaičiavimui
        await siuntimas.SiustiReitingoPerskaiciavimoUzklausaAsync(l, laikai.Count);

        // 9. Pateikti sėkmės langą
        return Pranesimas($"Rezultatai išsaugoti ({laikai.Count}). Organizatoriui išsiųsta užklausa perskaičiuoti reitingą.", new { lenktyniuId = l.Id });
    }

    // ------------------------------------------------------------------ PA „Peržiūrėti geriausio trasos laiko turnyrinę lentelę“

    // 1. Atidaryti įvykusių lenktynių sąrašą → 2. Perduoti įvykusių lenktynių sąrašą
    [HttpGet("ivykusios")]
    public async Task<IActionResult> PerduotiIvykusiuLenktyniuSarasa()
    {
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.Sezonas).Include(l => l.Registracijos).ThenInclude(r => r.Rezultatas)
            .Where(l => l.Busena == LenktyniuBusena.Ivykusios).OrderByDescending(l => l.Data).ToListAsync();
        return Ok(lenktynes.Select(l => new
        {
            l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), trasa = l.Trasa!.Pavadinimas, sezonas = l.Sezonas!.Pavadinimas,
            kategorija = l.DronoKategorija, l.Reitingines,
            rezultatu = l.Registracijos.Count(r => r.Rezultatas != null),
            greiciausias = l.Registracijos.Where(r => r.Rezultatas != null && r.Rezultatas.Busena != RezultatoBusena.Paneigtas)
                .Select(r => (double?)r.Rezultatas!.GeriausiasRatoLaikas).Min(),
        }));
    }

    // 3. Pasirinkti vienas lenktynes → 4. Grąžinti lenktynių trasos laikus, išrikiuotus pagal greičiausią laiką
    // opt [naudotojas pasirinko rikiuoti kitaip] 5. Pasirinko rikiuoti pagal ir/arba atvirkščiai → 6. Surikiavo lenteles pagal užklausą →
    //                                            7. Grąžinti naujai surikiuotas lenteles
    [HttpGet("{id:int}/turnyrine-lentele")]
    public async Task<IActionResult> GrazintiLenktyniuTrasosLaikus(int id, [FromQuery] string? rikiuoti, [FromQuery] bool atvirksciai = false)
    {
        var l = await db.Lenktynes.Include(x => x.Trasa).Include(x => x.Registracijos).ThenInclude(r => r.Pilotas)
            .Include(x => x.Registracijos).ThenInclude(r => r.Rezultatas).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        var eilutes = l.Registracijos.Where(r => r.Rezultatas != null).Select(r => new
        {
            pilotoId = r.PilotoId, pilotas = r.Pilotas!.Slapyvardis, r.StartoNumeris, vieta = r.Rezultatas!.UzimtaVieta,
            geriausiasRatas = r.Rezultatas.GeriausiasRatoLaikas, bendrasLaikas = r.Rezultatas.BendrasLaikas,
            taskai = r.Rezultatas.Taskai, busena = r.Rezultatas.Busena, paneigimoPriezastis = r.Rezultatas.PaneigimoPriezastis,
        }).ToList();

        // 6. Surikiavo lenteles pagal užklausą (numatytai – pagal greičiausią ratą)
        rikiuoti ??= "ratas";
        var tvarka = rikiuoti switch
        {
            "bendras" => eilutes.OrderBy(e => e.busena == RezultatoBusena.Paneigtas).ThenBy(e => e.bendrasLaikas),
            "vieta" => eilutes.OrderBy(e => e.vieta ?? int.MaxValue),
            "pilotas" => eilutes.OrderBy(e => e.pilotas, StringComparer.Create(Laikas.Lt, true)),
            _ => eilutes.OrderBy(e => e.busena == RezultatoBusena.Paneigtas).ThenBy(e => e.geriausiasRatas),
        };
        var rezultatas = atvirksciai ? tvarka.Reverse().ToList() : tvarka.ToList();
        return Ok(new
        {
            lenktynes = new { l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), trasa = l.Trasa!.Pavadinimas, ilgis = l.Trasa.IlgisMetrais, l.Busena, l.SezonoId, kategorija = l.DronoKategorija },
            rikiuota = rikiuoti, atvirksciai, eilutes = rezultatas,
        });
    }

    // ------------------------------------------------------------------ Bendros funkcijos

    /// <summary>Sezono patvirtinti rezultatai (naudoja Bendros statistikos skaičiavimo valdiklis).</summary>
    public record PilotoRezultatas(int PilotoId, int LenktyniuId, int? Vieta, double GeriausiasRatas, DateOnly Data);

    public static async Task<List<PilotoRezultatas>> PatvirtintiRezultataiAsync(DronaiDbContext db, int sezonoId, string? kategorija) =>
        await db.Rezultatai
            .Where(r => r.Busena == RezultatoBusena.Patvirtintas && r.Registracija!.Lenktynes!.SezonoId == sezonoId &&
                        r.Registracija.Lenktynes.Reitingines && (kategorija == null || r.Registracija.Lenktynes.DronoKategorija == kategorija))
            .Select(r => new PilotoRezultatas(r.Registracija!.PilotoId, r.Registracija.LenktyniuId, r.UzimtaVieta, r.GeriausiasRatoLaikas, r.Registracija.Lenktynes!.Data))
            .ToListAsync();

    /// <summary>Laiko formatas: „ss,SS“ arba „m:ss,SS“ (galima ir taškas).</summary>
    public static double? Skaityti(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var m = LaikoFormatas().Match(s.Trim());
        if (!m.Success) return null;
        var min = m.Groups[1].Success ? int.Parse(m.Groups[1].Value) : 0;
        var sek = double.Parse(m.Groups[2].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        if (m.Groups[1].Success && sek >= 60) return null;
        var v = min * 60 + sek;
        return v is > 0 and < 3600 ? Math.Round(v, 3) : null;
    }

    [GeneratedRegex(@"^(?:(\d{1,2}):)?(\d{1,4}(?:[.,]\d{1,3})?)$")] private static partial Regex LaikoFormatas();
}
