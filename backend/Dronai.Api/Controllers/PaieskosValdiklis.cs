using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Paieškos valdiklis – PA „Filtruoti ir ieškoti pilotų profilius“ (2.5 pav. sekų diagrama, 3.4 pav. analizės diagrama).
/// Naudoja esybę Pilotas. Langai: Pagrindinis langas, Pilotų paieškos langas.
/// </summary>
[Route("api/pilotu-paieska")]
public class PaieskosValdiklis(DronaiDbContext db) : ValdiklioPagrindas
{
    // 1. Pasirenka pilotų paiešką → 2. Pateikia filtravimo parametrus
    [HttpGet("parametrai")]
    public async Task<IActionResult> PateiktiFiltravimoParametrus()
    {
        var regionai = await db.Pilotai.Select(p => p.Regionas).Distinct().OrderBy(r => r).ToListAsync();
        return Ok(new { regionai, lygiai = PilotoLygis.Visi, kategorijos = DronoKategorija.Visos });
    }

    // 3. Pasirenka filtravimo kriterijus → 4. Filtruoja ir randa atitinkančius pilotus → 5. Grąžina rezultatų sąrašą
    [HttpGet]
    public async Task<IActionResult> FiltruotiIrRastiPilotus([FromQuery] string? tekstas, [FromQuery] string? regionas,
        [FromQuery] string? lygis, [FromQuery] int? minTaskai)
    {
        var q = db.Pilotai.Include(p => p.Naudotojas).AsQueryable();
        if (!string.IsNullOrWhiteSpace(tekstas))
        {
            var t = tekstas.Trim().ToLower();
            q = q.Where(p => p.Slapyvardis.ToLower().Contains(t) ||
                             (p.ProfilioMatomumas == ProfilioMatomumas.Viesas &&
                              (p.Naudotojas!.Vardas.ToLower().Contains(t) || p.Naudotojas.Pavarde.ToLower().Contains(t))));
        }
        if (!string.IsNullOrWhiteSpace(regionas)) q = q.Where(p => p.Regionas == regionas);
        if (!string.IsNullOrWhiteSpace(lygis)) q = q.Where(p => p.Lygis == lygis);
        var pilotai = await q.OrderBy(p => p.Slapyvardis).ToListAsync();

        var sezonas = await ReitingoSkaiciavimoValdiklis.AktyvusSezonasAsync(db);
        var reitingas = sezonas is null ? new() : await ReitingoSkaiciavimoValdiklis.SezonoReitingasAsync(db, sezonas.Id, null);
        var rezultatai = pilotai
            .Select(p => new { p, r = reitingas.FirstOrDefault(e => e.PilotoId == p.Id) })
            .Where(x => minTaskai is null || (x.r?.Taskai ?? 0) >= minTaskai)
            .OrderByDescending(x => x.r?.Taskai ?? -1).ThenBy(x => x.p.Slapyvardis)
            .Select(x => new
            {
                x.p.Id, x.p.Slapyvardis, x.p.Regionas, x.p.Lygis, x.p.ProfilioMatomumas,
                vardasPavarde = x.p.ProfilioMatomumas == ProfilioMatomumas.Viesas ? x.p.Naudotojas!.VardasPavarde : null,
                taskai = x.r?.Taskai ?? 0, vieta = x.r?.Vieta,
            }).ToList();
        return Ok(new { sezonas = sezonas?.Pavadinimas, rasta = rezultatai.Count, pilotai = rezultatai });
    }
}
