using System.Globalization;
using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Prizų fondo valdiklis – PA „Apskaičiuoti ir paskirstyti prizų fondą“ (2.26 pav. sekų diagrama).
/// Naudoja esybes Sezonas, Rėmėjo prizas, Reitingas, Rezultatas, Pilotas ir «boundary» El. pašto sąsają.
/// </summary>
[Route("api/prizu-fondas")]
public class PrizuFondoValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, ElPastoSasaja elPastas) : ValdiklioPagrindas
{
    public record SprendimoUzklausa(bool Patvirtina);

    private record Vieta(int Nr, Pilotas Pilotas, int Taskai, double? GeriausiasRatas);
    private record Priskyrimas(RemejoPrizas Prizas, Vieta? Vieta);
    private record Paskirstymas(decimal FondoSuma, List<Priskyrimas> Priskyrimai, List<string> LygiujuTaisykle);

    [HttpGet("sezonai")]
    public async Task<IActionResult> GautiSezonus()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Prizų fondą skirsto tik organizatorius");
        var sezonai = await db.Sezonai.OrderByDescending(s => s.PradziosData).ToListAsync();
        return Ok(sezonai.Select(s => new { s.Id, s.Pavadinimas, s.Busena }));
    }

    // 1. Atidaryti sezono prizų fondo langą → 2. Tikrinti, ar sezonas pasibaigęs
    // alt [sezonas pasibaigęs] 3. Surinkti patvirtintus sezono prizus → 4. Apskaičiuoti bendrą prizų fondo sumą →
    //     5. Gauti galutinį sezono pilotų reitingą → 6. Priskirti prizus pilotams pagal užimtą vietą →
    //     opt 7. Taikyti lygiųjų taisyklę → 8. Pateikti paskirstymo suvestinę (pilotas, vieta, prizas)
    //     [sezonas dar vyksta] 14. Klaidos pranešimas „Sezonas dar nesibaigęs“
    [HttpGet("{sezonoId:int}")]
    public async Task<IActionResult> AtidarytiSezonoPrizuFonda(int sezonoId)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Prizų fondą skirsto tik organizatorius");
        var sezonas = await db.Sezonai.FindAsync(sezonoId);
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");
        if (sezonas.Busena == SezonoBusena.Aktyvus) return Klaida(409, "Sezonas dar nesibaigęs");

        var p = await ApskaiciuotiPaskirstyma(sezonas);
        var jauPaskirstyta = p.Priskyrimai.Count > 0 && p.Priskyrimai.All(x => x.Prizas.Busena == PrizoBusena.Iteiktas);
        return Ok(new
        {
            sezonas = new { sezonas.Id, sezonas.Pavadinimas, sezonas.Busena },
            fondoSuma = p.FondoSuma,
            jauPaskirstyta,
            lygiujuTaisykle = p.LygiujuTaisykle,
            suvestine = p.Priskyrimai.Select(x => new
            {
                vieta = x.Vieta?.Nr,
                pilotas = x.Vieta?.Pilotas.Slapyvardis,
                taskai = x.Vieta?.Taskai,
                geriausiasRatas = x.Vieta?.GeriausiasRatas,
                prizas = x.Prizas.Pavadinimas,
                remejas = x.Prizas.Remejas!.ImonesPavadinimas,
                verte = x.Prizas.Verte,
                skirtaVietai = x.Prizas.UzimamaVieta,
                busena = x.Prizas.Busena,
            }),
        });
    }

    // 9. Organizatorius priima nuosprendį
    // alt [patvirtina] 10. Išsaugoti prizų laimėtojus (būsena „Įteiktas“) → 11. Pranešimas apie laimėtą prizą
    //     (El. pašto serveris) → 12. Pranešimas „Prizų fondas paskirstytas“
    //     [atmeta] 13. Pranešimas „Prizų fondo skirstymas atšauktas“
    [HttpPost("{sezonoId:int}/sprendimas")]
    public async Task<IActionResult> PriimtiSprendima(int sezonoId, [FromBody] SprendimoUzklausa u)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Prizų fondą skirsto tik organizatorius");
        var sezonas = await db.Sezonai.FindAsync(sezonoId);
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");
        if (sezonas.Busena != SezonoBusena.Pasibaiges) return Klaida(409, "Sezonas dar nesibaigęs");

        if (!u.Patvirtina) return Pranesimas("Prizų fondo skirstymas atšauktas");

        var p = await ApskaiciuotiPaskirstyma(sezonas);
        if (p.Priskyrimai.Count == 0) return Klaida(409, "Sezonui nėra patvirtintų prizų");
        if (p.Priskyrimai.All(x => x.Prizas.Busena == PrizoBusena.Iteiktas)) return Klaida(409, "Prizų fondas jau paskirstytas");

        var laimetojai = IssaugotiPrizuLaimetojus(p);
        sezonas.PrizuFondoSuma = p.FondoSuma;
        await db.SaveChangesAsync();

        foreach (var (pilotas, prizas) in laimetojai)
        {
            await elPastas.SiustiLaiskaAsync(pilotas.Naudotojas!.ElPastas, "Laimėjote prizą!",
                $"Sveikiname, {pilotas.Slapyvardis}! Už {sezonas.Pavadinimas} sezoną Jums skirtas prizas „{prizas.Pavadinimas}“ " +
                $"(rėmėjas {prizas.Remejas!.ImonesPavadinimas}, vertė {prizas.Verte.ToString("0.00", CultureInfo.InvariantCulture)} €).");
        }

        return Pranesimas("Prizų fondas paskirstytas", new { issiustaPranesimu = laimetojai.Count, fondoSuma = p.FondoSuma });
    }

    private async Task<Paskirstymas> ApskaiciuotiPaskirstyma(Sezonas sezonas)
    {
        // 3. Surinkti patvirtintus sezono prizus
        var prizai = await db.RemejoPrizai.Include(x => x.Remejas).Include(x => x.Laimetojas)
            .Where(x => x.SezonoId == sezonas.Id && (x.Busena == PrizoBusena.Patvirtintas || x.Busena == PrizoBusena.Iteiktas))
            .OrderBy(x => x.UzimamaVieta == null).ThenBy(x => x.UzimamaVieta).ThenByDescending(x => x.Verte)
            .ToListAsync();

        // 4. Apskaičiuoti bendrą prizų fondo sumą
        var fondoSuma = prizai.Sum(x => x.Verte);

        // 5. Gauti galutinį sezono pilotų reitingą (tvarka – Reitingo skaičiavimo valdiklio: taškai, lygiosioms – geriausias ratas)
        var reitingas = await ReitingoSkaiciavimoValdiklis.SezonoReitingasAsync(db, sezonas.Id, null);
        var ids = reitingas.Select(r => r.PilotoId).ToList();
        var pilotai = await db.Pilotai.Include(pl => pl.Naudotojas).Where(pl => ids.Contains(pl.Id)).ToDictionaryAsync(pl => pl.Id);
        var eile = reitingas.Select(r => new Vieta(r.Vieta, pilotai[r.PilotoId], r.Taskai, r.GeriausiasRatas)).ToList();

        // Jau paskirstytas fondas rodomas toks, koks išsaugotas
        if (prizai.Count > 0 && prizai.All(x => x.Busena == PrizoBusena.Iteiktas))
        {
            var issaugoti = prizai.Select(x => new Priskyrimas(x, eile.FirstOrDefault(v => v.Pilotas.Id == x.LaimetojoPilotoId))).ToList();
            return new Paskirstymas(fondoSuma, issaugoti, new());
        }

        // 6. Priskirti prizus pilotams pagal užimtą vietą: prizas su nurodyta vieta – tą vietą užėmusiam pilotui;
        //    prizai be vietos (nuo brangiausio) – aukščiausiai esantiems pilotams, dar negavusiems prizo.
        var priskyrimai = new List<Priskyrimas>();
        var apdovanoti = new HashSet<int>();
        foreach (var prizas in prizai.Where(x => x.UzimamaVieta != null))
        {
            var vieta = eile.FirstOrDefault(v => v.Nr == prizas.UzimamaVieta);
            priskyrimai.Add(new(prizas, vieta));
            if (vieta != null) apdovanoti.Add(vieta.Pilotas.Id);
        }
        foreach (var prizas in prizai.Where(x => x.UzimamaVieta == null).OrderByDescending(x => x.Verte))
        {
            var vieta = eile.FirstOrDefault(v => !apdovanoti.Contains(v.Pilotas.Id));
            priskyrimai.Add(new(prizas, vieta));
            if (vieta != null) apdovanoti.Add(vieta.Pilotas.Id);
        }

        // opt 7. Taikyti lygiųjų taisyklę (keli pilotai surinko vienodą taškų skaičių – aukščiau geresnis geriausias ratas)
        var lygiosios = TaikytiLygiujuTaisykle(eile, apdovanoti);
        return new Paskirstymas(fondoSuma, priskyrimai, lygiosios);
    }

    private static List<string> TaikytiLygiujuTaisykle(List<Vieta> eile, HashSet<int> apdovanoti)
    {
        static string R(double? s) => s is double v ? v.ToString("0.00", CultureInfo.GetCultureInfo("lt-LT")) + " s" : "nėra";
        return eile.GroupBy(v => v.Taskai)
            .Where(g => g.Count() > 1 && g.Any(v => apdovanoti.Contains(v.Pilotas.Id)))
            .Select(g =>
            {
                var piloti = g.OrderBy(v => v.Nr).ToList();
                return $"{string.Join(" ir ", piloti.Select(v => v.Pilotas.Slapyvardis))} surinko po {g.Key} tšk. – aukščiau " +
                       $"{piloti[0].Pilotas.Slapyvardis}, nes geresnis geriausio rato laikas " +
                       $"({string.Join(" < ", piloti.Select(v => R(v.GeriausiasRatas)))})";
            })
            .ToList();
    }

    // 10. Išsaugoti prizų laimėtojus (būsena „Įteiktas“)
    private static List<(Pilotas Pilotas, RemejoPrizas Prizas)> IssaugotiPrizuLaimetojus(Paskirstymas p)
    {
        var laimetojai = new List<(Pilotas, RemejoPrizas)>();
        foreach (var x in p.Priskyrimai.Where(x => x.Vieta != null && x.Prizas.Busena == PrizoBusena.Patvirtintas))
        {
            x.Prizas.Busena = PrizoBusena.Iteiktas;
            x.Prizas.LaimetojoPilotoId = x.Vieta!.Pilotas.Id;
            laimetojai.Add((x.Vieta.Pilotas, x.Prizas));
        }
        return laimetojai;
    }
}
