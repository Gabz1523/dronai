using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Rėmėjo prizų valdiklis – PA „Registruoti rėmėjo prizą“ (2.25 pav. sekų diagrama).
/// Naudoja esybes Rėmėjo prizas, Sezonas, Rėmėjas, Organizatorius.
/// </summary>
[Route("api/remejo-prizai")]
public class RemejoPrizuValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    public record RegistruotiPrizaUzklausa(string Pavadinimas, string Aprasymas, decimal Verte, int SezonoId, int? UzimamaVieta);
    public record AtmestiPrizaUzklausa(string? Priezastis);

    // 1–2. Atidaryti prizo registravimo formą → Pateikti aktyvių sezonų sąrašą
    [HttpGet("sezonai")]
    public async Task<IActionResult> GautiAktyviuSezonuSarasa()
    {
        var sezonai = await db.Sezonai.Where(s => s.Busena == SezonoBusena.Aktyvus).OrderBy(s => s.PradziosData).ToListAsync();
        return Ok(sezonai.Select(s => new { s.Id, s.Pavadinimas, pradziosData = Laikas.Tekstu(s.PradziosData), pabaigosData = Laikas.Tekstu(s.PabaigosData) }));
    }

    // 3. Įvesti prizo duomenis (pavadinimas, aprašymas, vertė, sezonas); opt 4. Pasirinkti užimamą vietą (1–3)
    // 5. Išsaugoti prizą (būsena „Laukia patvirtinimo“) → 6. Pranešimas organizatoriui apie naują prizo pasiūlymą
    [HttpPost]
    public async Task<IActionResult> RegistruotiPriza([FromBody] RegistruotiPrizaUzklausa u)
    {
        var remejoId = await naudotojas.RemejoIdAsync();
        if (remejoId is null) return NeraTeisiu("Prizą registruoti gali tik rėmėjas");

        var pavadinimas = u.Pavadinimas?.Trim() ?? "";
        var aprasymas = u.Aprasymas?.Trim() ?? "";
        if (pavadinimas.Length is 0 or > 150) return Klaida(400, "Įveskite prizo pavadinimą (iki 150 simbolių)");
        if (aprasymas.Length is 0 or > 1000) return Klaida(400, "Įveskite prizo aprašymą (iki 1000 simbolių)");
        if (u.Verte <= 0 || u.Verte > 99_999_999m) return Klaida(400, "Prizo vertė turi būti teigiamas skaičius");
        if (u.UzimamaVieta is < 1 or > 3) return Klaida(400, "Užimama vieta turi būti nuo 1 iki 3");
        var sezonas = await db.Sezonai.FirstOrDefaultAsync(s => s.Id == u.SezonoId && s.Busena == SezonoBusena.Aktyvus);
        if (sezonas is null) return Klaida(400, "Pasirinktas sezonas nėra aktyvus");

        var prizas = new RemejoPrizas
        {
            RemejoId = remejoId.Value,
            SezonoId = sezonas.Id,
            Pavadinimas = pavadinimas,
            Aprasymas = aprasymas,
            Verte = decimal.Round(u.Verte, 2),
            UzimamaVieta = u.UzimamaVieta,
            Busena = PrizoBusena.LaukiaPatvirtinimo,
            RegistravimoData = Laikas.Siandien,
        };
        db.RemejoPrizai.Add(prizas);
        await db.SaveChangesAsync();

        return Pranesimas("Prizas užregistruotas ir perduotas organizatoriui patvirtinti",
            new { prizas.Id, prizas.Busena }, StatusCodes.Status201Created);
    }

    // Rėmėjo pranešimai: 11. „Prizas patvirtintas“ / 14. Pranešimas apie atmetimą su priežastimi
    [HttpGet("mano")]
    public async Task<IActionResult> GautiRemejoPrizus()
    {
        var remejoId = await naudotojas.RemejoIdAsync();
        if (remejoId is null) return NeraTeisiu("Prizus mato tik rėmėjas");

        var prizai = await db.RemejoPrizai.Include(p => p.Sezonas).Include(p => p.Laimetojas)
            .Where(p => p.RemejoId == remejoId).OrderByDescending(p => p.RegistravimoData).ThenByDescending(p => p.Id).ToListAsync();
        return Ok(prizai.Select(p => new
        {
            p.Id, p.Pavadinimas, p.Verte, p.UzimamaVieta, p.Busena, p.AtmetimoPriezastis,
            sezonas = p.Sezonas!.Pavadinimas,
            registravimoData = Laikas.Tekstu(p.RegistravimoData),
            pranesimas = p.Busena switch
            {
                PrizoBusena.Patvirtintas => "Prizas patvirtintas",
                PrizoBusena.Atmestas => $"Prizas atmestas. Priežastis: {p.AtmetimoPriezastis}",
                PrizoBusena.Iteiktas => $"Prizas įteiktas pilotui {p.Laimetojas?.Slapyvardis}",
                _ => "Laukiama organizatoriaus sprendimo",
            },
        }));
    }

    // 6. Pranešimas apie naują prizo pasiūlymą (organizatoriaus naujų pasiūlymų sąrašas)
    [HttpGet("pasiulymai")]
    public async Task<IActionResult> GautiNaujusPasiulymus()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Prizų pasiūlymus mato tik organizatorius");
        var prizai = await db.RemejoPrizai.Include(p => p.Remejas).Include(p => p.Sezonas)
            .Where(p => p.Busena == PrizoBusena.LaukiaPatvirtinimo).OrderBy(p => p.RegistravimoData).ToListAsync();
        return Ok(prizai.Select(p => new
        {
            p.Id, p.Pavadinimas, p.Verte, p.UzimamaVieta,
            remejas = p.Remejas!.ImonesPavadinimas,
            sezonas = p.Sezonas!.Pavadinimas,
            registravimoData = Laikas.Tekstu(p.RegistravimoData),
        }));
    }

    // 7. Atidaryti prizo pasiūlymą → 8. Pateikti prizo ir rėmėjo duomenis
    [HttpGet("{id:int}")]
    public async Task<IActionResult> AtidarytiPrizoPasiulyma(int id)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Prizų pasiūlymus mato tik organizatorius");
        var p = await db.RemejoPrizai.Include(x => x.Remejas!).ThenInclude(r => r.Naudotojas).Include(x => x.Sezonas)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return Klaida(404, "Prizo pasiūlymas nerastas");

        var r = p.Remejas!;
        return Ok(new
        {
            prizas = new
            {
                p.Id, p.Pavadinimas, p.Aprasymas, p.Verte, p.UzimamaVieta, p.Busena, p.AtmetimoPriezastis,
                sezonas = p.Sezonas!.Pavadinimas,
                registravimoData = Laikas.Tekstu(p.RegistravimoData),
            },
            remejas = new
            {
                r.ImonesPavadinimas, r.KontaktinisAsmuo, r.Svetaine,
                elPastas = r.Naudotojas!.ElPastas,
                ankstesniuPrizuSkaicius = await db.RemejoPrizai.CountAsync(x => x.RemejoId == r.Id && x.Id != p.Id),
            },
        });
    }

    // alt [organizatorius patvirtina prizą] 9. Patvirtina prizą → 10. Pakeisti būseną į „Patvirtintas“
    //     ir pridėti vertę prie sezono prizų fondo → 11. Pranešimas „Prizas patvirtintas“
    [HttpPost("{id:int}/patvirtinti")]
    public async Task<IActionResult> PatvirtintiPriza(int id)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Prizą patvirtinti gali tik organizatorius");
        var p = await db.RemejoPrizai.Include(x => x.Sezonas).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return Klaida(404, "Prizo pasiūlymas nerastas");
        if (p.Busena != PrizoBusena.LaukiaPatvirtinimo) return Klaida(409, "Šis prizo pasiūlymas jau išnagrinėtas");

        p.Busena = PrizoBusena.Patvirtintas;
        p.PatvirtinusioOrganizatoriausId = organizatoriausId;
        p.Sezonas!.PrizuFondoSuma += p.Verte;
        await db.SaveChangesAsync();
        return Pranesimas("Prizas patvirtintas", new { p.Id, p.Busena, sezonoPrizuFondas = p.Sezonas.PrizuFondoSuma });
    }

    //     [organizatorius atmeta prizą] 12. Atmesti prizą (atmetimo priežastis) → 13. Pakeisti būseną į „Atmestas“
    //     → 14. Pranešimas apie atmetimą su priežastimi
    [HttpPost("{id:int}/atmesti")]
    public async Task<IActionResult> AtmestiPriza(int id, [FromBody] AtmestiPrizaUzklausa u)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Prizą atmesti gali tik organizatorius");
        var priezastis = u.Priezastis?.Trim() ?? "";
        if (priezastis.Length is 0 or > 500) return Klaida(400, "Nurodykite atmetimo priežastį (iki 500 simbolių)");
        var p = await db.RemejoPrizai.FindAsync(id);
        if (p is null) return Klaida(404, "Prizo pasiūlymas nerastas");
        if (p.Busena != PrizoBusena.LaukiaPatvirtinimo) return Klaida(409, "Šis prizo pasiūlymas jau išnagrinėtas");

        p.Busena = PrizoBusena.Atmestas;
        p.AtmetimoPriezastis = priezastis;
        p.PatvirtinusioOrganizatoriausId = organizatoriausId;
        await db.SaveChangesAsync();
        return Pranesimas("Prizas atmestas", new { p.Id, p.Busena, p.AtmetimoPriezastis });
    }
}
