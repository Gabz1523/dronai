using System.Text.RegularExpressions;
using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Vaizdo įrašo nuorodos validavimo valdiklis – PA „Įkelti savaitinį lenktynių vaizdo įrašą atrankai“
/// (2.13 pav. sekų diagrama, 3.12 pav. analizės diagrama). Naudoja esybę Vaizdo įrašas ir «control» Rezultatų siuntimo
/// valdiklį (Savanoris, El. pašto serveris). Langas: Video įkėlimo langas.
/// </summary>
[Route("api/vaizdo-iraso-ikelimas")]
public partial class VaizdoIrasoNuorodosValidavimoValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, RezultatuSiuntimoValdiklis siuntimas)
    : ValdiklioPagrindas
{
    public record NuorodosDuomenys(int LenktyniuId, string? Nuoroda);

    // 1. Atidaryti vykstamų lenktynių vaizdo įrašo įkėlimo puslapį →
    // 2. Atidaryti formą su teksto lauku nuorodai į lenktynių vaizdo įrašo „YouTube“ įkelti
    [HttpGet]
    public async Task<IActionResult> AtidarytiIkelimoForma()
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        if (pilotoId is null) return naudotojas.Prisijunges ? NeraTeisiu("Vaizdo įrašus įkelia tik pilotai") : Prisijunkite();
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa)
            .Where(l => (l.Busena == LenktyniuBusena.Vyksta || l.Busena == LenktyniuBusena.Patvirtintos) &&
                        l.Registracijos.Any(r => r.PilotoId == pilotoId && r.Busena == RegistracijosBusena.Uzregistruota))
            .OrderBy(l => l.Data).ToListAsync();
        var irasai = await db.VaizdoIrasai.Include(v => v.Lenktynes).Where(v => v.PilotoId == pilotoId)
            .OrderByDescending(v => v.IkelimoData).ToListAsync();
        return Ok(new
        {
            lenktynes = lenktynes.Select(l => new { l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), trasa = l.Trasa!.Pavadinimas, l.Busena }),
            irasai = irasai.Select(v => new
            {
                v.Id, lenktynes = v.Lenktynes!.Pavadinimas, v.Nuoroda, ikelta = Laikas.Tekstu(v.IkelimoData), v.Busena,
                v.IvertintasLaikas, v.AtmetimoPriezastis,
            }),
        });
    }

    // 3. Įveda nuorodą → 4. Patikrina, ar nuoroda yra „YouTube“ nuoroda
    // alt [nuoroda teisinga] 5. Nuoroda išsaugoma sistemoje → 6. Nuoroda siunčiama savanoriui el. paštu →
    //                        7. Gauna langą su žinute, kad vaizdo įrašas laukia patvirtinimo
    //     [else] 8. Pilotas grąžinamas į praeitą formos puslapį ir gauna klaidos pranešimą
    [HttpPost]
    public async Task<IActionResult> PatikrintiNuoroda([FromBody] NuorodosDuomenys u)
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        if (pilotoId is null) return naudotojas.Prisijunges ? NeraTeisiu("Vaizdo įrašus įkelia tik pilotai") : Prisijunkite();
        var reg = await db.Registracijos.Include(r => r.Lenktynes).Include(r => r.Pilotas)
            .FirstOrDefaultAsync(r => r.PilotoId == pilotoId && r.LenktyniuId == u.LenktyniuId && r.Busena == RegistracijosBusena.Uzregistruota);
        if (reg is null || reg.Lenktynes!.Busena is not (LenktyniuBusena.Vyksta or LenktyniuBusena.Patvirtintos))
            return Klaida(400, "Pasirinkite vykstančias lenktynes, į kurias esate užsiregistravę");

        // 4. Patikrina, ar nuoroda yra „YouTube“ nuoroda
        var nuoroda = (u.Nuoroda ?? "").Trim();
        if (!YouTubeNuoroda().IsMatch(nuoroda))
            return Klaida(400, "Nuoroda neteisinga – įveskite „YouTube“ vaizdo įrašo nuorodą (pvz., https://youtu.be/… arba https://www.youtube.com/watch?v=…)");
        if (await db.VaizdoIrasai.AnyAsync(v => v.PilotoId == pilotoId && v.LenktyniuId == u.LenktyniuId && v.Busena == IrasoBusena.LaukiaPatvirtinimo))
            return Klaida(409, "Šių lenktynių vaizdo įrašas jau laukia patvirtinimo");

        // 5. Nuoroda išsaugoma sistemoje
        var irasas = new VaizdoIrasas
        {
            PilotoId = pilotoId.Value, LenktyniuId = u.LenktyniuId, Nuoroda = nuoroda, IkelimoData = Laikas.Dabar, Busena = IrasoBusena.LaukiaPatvirtinimo,
        };
        db.VaizdoIrasai.Add(irasas);
        await db.SaveChangesAsync();

        // 6. Nuoroda siunčiama savanoriui el. paštu
        await siuntimas.SiustiNuorodaSavanoriamsAsync(irasas, reg.Pilotas!, reg.Lenktynes);
        return Pranesimas("Vaizdo įrašas laukia patvirtinimo", new { irasas.Id, irasas.Busena }, StatusCodes.Status201Created);
    }

    [GeneratedRegex(@"^https?://(www\.|m\.)?(youtube\.com/(watch\?v=|shorts/|live/)|youtu\.be/)[A-Za-z0-9_-]{11}([?&#][^\s]*)?$")]
    private static partial Regex YouTubeNuoroda();
}
