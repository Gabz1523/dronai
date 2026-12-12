using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Sezono archyvavimo valdiklis – PA „Archyvuoti praėjusį sezoną“ (2.27 pav. sekų diagrama).
/// Naudoja esybes Sezonas, Rėmėjo prizas, Rezultatas, Trasa, Organizatorius.
/// </summary>
[Route("api/sezonai")]
public class SezonoArchyvavimoValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    public record ArchyvavimoSprendimas(bool Patvirtina, bool GeneruotiSuvestine);

    // 1. Atidaryti sezonų sąrašą → 2. Pateikti sezonų sąrašą su būsenomis
    [HttpGet]
    public async Task<IActionResult> GautiSezonuSarasa()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Sezonus archyvuoja tik organizatorius");
        var sezonai = await db.Sezonai.Include(s => s.Prizai).OrderByDescending(s => s.PradziosData).ToListAsync();
        return Ok(sezonai.Select(s => new
        {
            s.Id, s.Pavadinimas, s.Busena, s.PrizuFondoSuma,
            pradziosData = Laikas.Tekstu(s.PradziosData),
            pabaigosData = Laikas.Tekstu(s.PabaigosData),
            archyvavimoData = s.ArchyvavimoData is DateOnly d ? Laikas.Tekstu(d) : null,
            prizuPaskirstymas = PrizuPaskirstymoBusena(s),
        }));
    }

    // 3. Pasirinkti sezoną ir paspausti „Archyvuoti“ → 4. Tikrinti sezono būseną ir prizų paskirstymą
    // alt [sezonas pasibaigęs ir prizai paskirstyti] 5. Prašyti patvirtinti archyvavimą
    //     [sezonas aktyvus arba prizai nepaskirstyti] 12. Klaidos pranešimas su priežastimi
    [HttpGet("{id:int}/archyvavimo-patikra")]
    public async Task<IActionResult> TikrintiSezonoBusenaIrPrizuPaskirstyma(int id)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Sezonus archyvuoja tik organizatorius");
        var sezonas = await db.Sezonai.Include(s => s.Prizai).FirstOrDefaultAsync(s => s.Id == id);
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");
        var priezastis = KodelNegalimaArchyvuoti(sezonas);
        if (priezastis != null) return Klaida(409, priezastis);
        return Pranesimas($"Ar tikrai norite archyvuoti sezoną „{sezonas.Pavadinimas}“?");
    }

    // 6. Priima archyvavimo sprendimą
    // alt [patvirtina] opt [pageidauja suvestinės] 7. Pažymėti „Generuoti sezono suvestinę“ → 8. Pateikti sezono suvestinę;
    //     9. Pakeisti būseną į „Archyvuotas“ ir nustatyti archyvavimo datą → 10. Pranešimas „Sezonas archyvuotas“
    //     [atmeta] 11. Pranešimas „Sezono archyvavimas atšauktas“
    [HttpPost("{id:int}/archyvavimas")]
    public async Task<IActionResult> PriimtiArchyvavimoSprendima(int id, [FromBody] ArchyvavimoSprendimas u)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Sezonus archyvuoja tik organizatorius");
        var sezonas = await db.Sezonai.Include(s => s.Prizai).FirstOrDefaultAsync(s => s.Id == id);
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");

        if (!u.Patvirtina) return Pranesimas("Sezono archyvavimas atšauktas");

        var priezastis = KodelNegalimaArchyvuoti(sezonas);
        if (priezastis != null) return Klaida(409, priezastis);

        object? suvestine = u.GeneruotiSuvestine ? await SudarytiSezonoSuvestine(sezonas) : null;

        sezonas.Busena = SezonoBusena.Archyvuotas;
        sezonas.ArchyvavimoData = Laikas.Siandien;
        sezonas.ArchyvavusioOrganizatoriausId = organizatoriausId;
        await db.SaveChangesAsync();

        return Pranesimas("Sezonas archyvuotas", new { sezonas.Id, archyvavimoData = Laikas.Tekstu(Laikas.Siandien), suvestine });
    }

    // 8. Pateikti sezono suvestinę (rezultatai, prizai, trasos) – „Sezono suvestinės langas“
    [HttpGet("{id:int}/suvestine")]
    public async Task<IActionResult> PateiktiSezonoSuvestine(int id)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Sezono suvestinę mato tik organizatorius");
        var sezonas = await db.Sezonai.FindAsync(id);
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");
        return Ok(await SudarytiSezonoSuvestine(sezonas));
    }

    private static string? KodelNegalimaArchyvuoti(Sezonas s)
    {
        if (s.Busena == SezonoBusena.Archyvuotas) return "Sezonas jau archyvuotas";
        if (s.Busena == SezonoBusena.Aktyvus) return "Sezonas dar aktyvus – archyvuoti galima tik pasibaigusį sezoną";
        if (s.Prizai.Any(p => p.Busena == PrizoBusena.LaukiaPatvirtinimo))
            return "Prizai nepaskirstyti – yra organizatoriaus dar nepatvirtintų prizų pasiūlymų";
        if (s.Prizai.Any(p => p.Busena == PrizoBusena.Patvirtintas))
            return "Prizai nepaskirstyti – pirmiausia paskirstykite sezono prizų fondą";
        return null;
    }

    private static string PrizuPaskirstymoBusena(Sezonas s)
    {
        var aktualus = s.Prizai.Where(p => p.Busena != PrizoBusena.Atmestas).ToList();
        if (aktualus.Count == 0) return "Prizų nėra";
        return aktualus.All(p => p.Busena == PrizoBusena.Iteiktas) ? "Paskirstyti" : "Nepaskirstyti";
    }

    private async Task<object> SudarytiSezonoSuvestine(Sezonas sezonas)
    {
        // Galutinis sezono reitingas – Reitingo skaičiavimo valdiklio tvarka (visų kategorijų taškai)
        var rezultatai = (await ReitingoSkaiciavimoValdiklis.SezonoReitingasAsync(db, sezonas.Id, null))
            .Select(r => new { vieta = r.Vieta, pilotas = r.Slapyvardis, taskai = r.Taskai, geriausiasRatas = r.GeriausiasRatas })
            .ToList();

        var prizai = await db.RemejoPrizai.Include(p => p.Remejas).Include(p => p.Laimetojas)
            .Where(p => p.SezonoId == sezonas.Id && p.Busena != PrizoBusena.Atmestas)
            .OrderBy(p => p.UzimamaVieta == null).ThenBy(p => p.UzimamaVieta).ToListAsync();

        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Where(l => l.SezonoId == sezonas.Id).ToListAsync();
        var trasos = lenktynes.GroupBy(l => l.Trasa!)
            .Select(g => new { g.Key.Pavadinimas, g.Key.Vieta, lenktyniuSkaicius = g.Count() })
            .OrderByDescending(t => t.lenktyniuSkaicius).ToList();

        return new
        {
            sezonas = new
            {
                sezonas.Id, sezonas.Pavadinimas, sezonas.Busena, sezonas.PrizuFondoSuma,
                pradziosData = Laikas.Tekstu(sezonas.PradziosData),
                pabaigosData = Laikas.Tekstu(sezonas.PabaigosData),
            },
            lenktyniuSkaicius = lenktynes.Count,
            rezultatai,
            prizai = prizai.Select(p => new
            {
                p.Pavadinimas, remejas = p.Remejas!.ImonesPavadinimas, p.Verte, p.UzimamaVieta, p.Busena,
                laimetojas = p.Laimetojas?.Slapyvardis,
            }),
            trasos,
        };
    }
}
