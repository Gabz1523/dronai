using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Rezervacijų valdiklis – PA „Rezervuoti treniruočių laiką trasoje“ (2.23 pav. sekų diagrama).
/// Naudoja esybes Trasa, Treniruotės rezervacija, Lenktynės, Pilotas.
/// </summary>
[Route("api/rezervacijos")]
public class RezervacijuValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    private const int Zingsnis = 30; // laisvų laiko tarpsnių žingsnis minutėmis

    public record SukurtiRezervacijaUzklausa(int TrasaId, string Data, string PradziosLaikas, int TrukmeMinutemis, string? Pastaba);

    // 1–3. Atidaryti treniruočių rezervavimo langą → Gauti aktyvių trasų sąrašą → Pateikti aktyvių trasų sąrašą
    [HttpGet("trasos")]
    public async Task<IActionResult> GautiAktyviuTrasuSarasa()
    {
        var trasos = await db.Trasos.Where(t => t.Busena == TrasosBusena.Aktyvi).OrderBy(t => t.Pavadinimas).ToListAsync();
        return Ok(trasos.Select(t => new
        {
            t.Id, t.Pavadinimas, t.Vieta,
            darboPradzia = Laikas.Tekstu(t.DarboPradzia),
            darboPabaiga = Laikas.Tekstu(t.DarboPabaiga),
        }));
    }

    // 4–5. Pasirinkti trasą ir datą → Pateikti laisvus trasos laiko tarpsnius
    [HttpGet("laisvi-tarpsniai")]
    public async Task<IActionResult> GautiLaisvusLaikoTarpsnius([FromQuery] int trasaId, [FromQuery] string data)
    {
        if (!Laikas.BandytiData(data, out var diena)) return Klaida(400, "Neteisinga data");
        if (diena < Laikas.Siandien) return Klaida(400, "Negalima rezervuoti praėjusios dienos");
        var trasa = await db.Trasos.FirstOrDefaultAsync(t => t.Id == trasaId && t.Busena == TrasosBusena.Aktyvi);
        if (trasa is null) return Klaida(404, "Trasa nerasta arba neaktyvi");

        var uzimti = await GautiUzimtusLaikus(trasa, diena);
        return Ok(new
        {
            trasa = new { trasa.Id, trasa.Pavadinimas, darboPradzia = Laikas.Tekstu(trasa.DarboPradzia), darboPabaiga = Laikas.Tekstu(trasa.DarboPabaiga) },
            data = Laikas.Tekstu(diena),
            laisvi = SudarytiLaisvusTarpsnius(trasa, diena, uzimti).Select(t => new { nuo = Laikas.Tekstu(t.Nuo), iki = Laikas.Tekstu(t.Iki) }),
            uzimti = uzimti.Select(u => new { nuo = Laikas.Tekstu(u.Nuo), iki = Laikas.Tekstu(u.Iki), u.Priezastis }),
        });
    }

    // 6–7. Pateikti rezervacijos duomenis (ir, jei pilotas nori, pastabą) → 8. Tikrinti, ar laikas nepersidengia
    // alt [laiko tarpsnis laisvas]  9. Išsaugoti rezervaciją (būsena „Patvirtinta“) → 10. „Rezervacija sėkmingai sukurta“
    //     [laiko tarpsnis užimtas] 11. Klaidos pranešimas „Pasirinktas laikas jau užimtas“
    [HttpPost]
    public async Task<IActionResult> SukurtiRezervacija([FromBody] SukurtiRezervacijaUzklausa u)
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        if (pilotoId is null) return NeraTeisiu("Rezervuoti treniruočių laiką gali tik pilotas");

        if (!Laikas.BandytiData(u.Data, out var diena)) return Klaida(400, "Neteisinga data");
        if (!Laikas.BandytiLaika(u.PradziosLaikas, out var pradzia)) return Klaida(400, "Neteisingas pradžios laikas");
        if (u.TrukmeMinutemis < 30 || u.TrukmeMinutemis > 240 || u.TrukmeMinutemis % Zingsnis != 0)
            return Klaida(400, "Trukmė turi būti nuo 30 iki 240 minučių, kas 30 minučių");
        var pastaba = string.IsNullOrWhiteSpace(u.Pastaba) ? null : u.Pastaba.Trim();
        if (pastaba?.Length > 500) return Klaida(400, "Pastaba negali būti ilgesnė nei 500 simbolių");

        var trasa = await db.Trasos.FirstOrDefaultAsync(t => t.Id == u.TrasaId && t.Busena == TrasosBusena.Aktyvi);
        if (trasa is null) return Klaida(404, "Trasa nerasta arba neaktyvi");

        var nuo = Laikas.Minutes(pradzia);
        var iki = nuo + u.TrukmeMinutemis;
        if (nuo < Laikas.Minutes(trasa.DarboPradzia) || iki > Laikas.Minutes(trasa.DarboPabaiga))
            return Klaida(400, $"Rezervacija turi tilpti į trasos darbo valandas ({Laikas.Tekstu(trasa.DarboPradzia)}–{Laikas.Tekstu(trasa.DarboPabaiga)})");
        if (diena < Laikas.Siandien || (diena == Laikas.Siandien && nuo < Laikas.Minutes(Laikas.DabartinisLaikas)))
            return Klaida(400, "Negalima rezervuoti praėjusio laiko");

        await using var tx = await db.Database.BeginTransactionAsync();
        // Užrakinama trasa, kad du pilotai vienu metu negalėtų užimti to paties laiko
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM trasa WHERE id = {trasa.Id} FOR UPDATE");

        if (!await TikrintiArLaikasNepersidengia(trasa, diena, nuo, iki))
            return Klaida(409, "Pasirinktas laikas jau užimtas");

        var rezervacija = new TreniruotesRezervacija
        {
            PilotoId = pilotoId.Value,
            TrasosId = trasa.Id,
            Data = diena,
            PradziosLaikas = pradzia,
            TrukmeMinutemis = u.TrukmeMinutemis,
            Pastaba = pastaba,
            Busena = RezervacijosBusena.Patvirtinta,
        };
        db.TreniruociuRezervacijos.Add(rezervacija);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Pranesimas("Rezervacija sėkmingai sukurta", new
        {
            rezervacija.Id,
            trasa = trasa.Pavadinimas,
            data = Laikas.Tekstu(diena),
            nuo = Laikas.Tekstu(pradzia),
            iki = Laikas.Tekstu(rezervacija.PabaigosLaikas),
            rezervacija.TrukmeMinutemis,
            rezervacija.Pastaba,
            rezervacija.Busena,
        }, StatusCodes.Status201Created);
    }

    private record Uzimtas(TimeOnly Nuo, TimeOnly Iki, string Priezastis);
    private record Tarpsnis(TimeOnly Nuo, TimeOnly Iki);

    /// <summary>Patvirtintos kitų pilotų rezervacijos ir lenktynės (lenktynės užima trasą nuo pradžios iki darbo pabaigos).</summary>
    private async Task<List<Uzimtas>> GautiUzimtusLaikus(Trasa trasa, DateOnly diena)
    {
        var rezervacijos = await db.TreniruociuRezervacijos
            .Where(r => r.TrasosId == trasa.Id && r.Data == diena && r.Busena == RezervacijosBusena.Patvirtinta)
            .ToListAsync();
        var lenktynes = await db.Lenktynes
            .Where(l => l.TrasosId == trasa.Id && l.Data == diena && l.Busena != LenktyniuBusena.Atsauktos)
            .ToListAsync();

        return rezervacijos.Select(r => new Uzimtas(r.PradziosLaikas, r.PabaigosLaikas, "Rezervacija"))
            .Concat(lenktynes.Select(l => new Uzimtas(l.PradziosLaikas, trasa.DarboPabaiga, $"Lenktynės „{l.Pavadinimas}“")))
            .OrderBy(x => x.Nuo)
            .ToList();
    }

    private static List<Tarpsnis> SudarytiLaisvusTarpsnius(Trasa trasa, DateOnly diena, List<Uzimtas> uzimti)
    {
        var pradzia = Laikas.Minutes(trasa.DarboPradzia);
        if (diena == Laikas.Siandien)
        {
            var dabar = Laikas.Minutes(Laikas.DabartinisLaikas);
            pradzia = Math.Max(pradzia, (dabar + Zingsnis - 1) / Zingsnis * Zingsnis);
        }
        var pabaiga = Laikas.Minutes(trasa.DarboPabaiga);

        var laisvi = new List<Tarpsnis>();
        var dabartinis = pradzia;
        foreach (var u in uzimti)
        {
            var un = Laikas.Minutes(u.Nuo);
            var ui = Laikas.Minutes(u.Iki);
            if (un - dabartinis >= Zingsnis) laisvi.Add(new(Laikas.IsMinuciu(dabartinis), Laikas.IsMinuciu(Math.Min(un, pabaiga))));
            dabartinis = Math.Max(dabartinis, ui);
        }
        if (pabaiga - dabartinis >= Zingsnis) laisvi.Add(new(Laikas.IsMinuciu(dabartinis), Laikas.IsMinuciu(pabaiga)));
        return laisvi;
    }

    // 8. Tikrinti, ar laikas nepersidengia su kitomis rezervacijomis (ir lenktynėmis)
    private async Task<bool> TikrintiArLaikasNepersidengia(Trasa trasa, DateOnly diena, int nuo, int iki)
    {
        var uzimti = await GautiUzimtusLaikus(trasa, diena);
        return uzimti.All(u => iki <= Laikas.Minutes(u.Nuo) || nuo >= Laikas.Minutes(u.Iki));
    }
}
