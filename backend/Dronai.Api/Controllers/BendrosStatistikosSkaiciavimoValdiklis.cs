using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Bendros statistikos skaičiavimo valdiklis – PA „Peržiūrėti bendrą statistiką“ (2.15 pav. sekų diagrama,
/// 3.14 pav. analizės diagrama). Duomenis gauna per Lenktynių lentelės valdiklį (Lenktynės, Rezultatas) ir
/// Reitingo skaičiavimo valdiklį (Reitingas). Langas: Bendros statistikos langas.
/// </summary>
[Route("api/statistika")]
public class BendrosStatistikosSkaiciavimoValdiklis(DronaiDbContext db) : ValdiklioPagrindas
{
    // 1. Atidaryti pilotų statistikos lentelę → 2. Paimti duomenis iš duomenų bazės → 3. Grąžinti statistikos lentelę
    // opt [naudotojas nori rikiuoti pagal tam tikrą elementą(-us)] 4. Pasirinko elementus → 5. Surikiavo elementus pagal vartotoją →
    //                                                              6. Grąžino rikiuotą lentelę pagal pasirinktus elementus
    // opt [naudotojas nori filtruoti lentelę] 7. Pasirinko filtrus (reitingas daugiau nei, kategorijos) → 8. Filtruoja lentelę →
    //                                         9. Grąžino filtruotą lentelę
    [HttpGet]
    public async Task<IActionResult> PaimtiStatistika([FromQuery] int? sezonoId, [FromQuery] string? kategorija, [FromQuery] int? reitingasDaugiauNei,
        [FromQuery] string? rikiuoti, [FromQuery] bool atvirksciai = false)
    {
        var sezonai = await db.Sezonai.OrderByDescending(s => s.PradziosData).ToListAsync();
        var sezonas = sezonoId is int id ? sezonai.FirstOrDefault(s => s.Id == id) : sezonai.FirstOrDefault(s => s.Busena == SezonoBusena.Aktyvus) ?? sezonai.FirstOrDefault();
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");
        kategorija = DronoKategorija.Visos.Contains(kategorija) ? kategorija : null;

        // 2. Paimti duomenis: reitingas (Reitingo skaičiavimo valdiklis) ir rezultatai (Lenktynių lentelės valdiklis)
        var reitingas = await ReitingoSkaiciavimoValdiklis.SezonoReitingasAsync(db, sezonas.Id, kategorija);
        var rezultatai = await LenktyniuLentelesValdiklis.PatvirtintiRezultataiAsync(db, sezonas.Id, kategorija);
        var lenktyniu = await db.Lenktynes.CountAsync(l => l.SezonoId == sezonas.Id && l.Busena == LenktyniuBusena.Ivykusios &&
                                                         (kategorija == null || l.DronoKategorija == kategorija));

        var eilutes = reitingas.Select(r =>
        {
            var mano = rezultatai.Where(x => x.PilotoId == r.PilotoId).ToList();
            var vietos = mano.Where(x => x.Vieta != null).Select(x => x.Vieta!.Value).ToList();
            return new StatistikosEilute(r.Vieta, r.PilotoId, r.Slapyvardis, r.Regionas, r.Taskai, r.Pokytis, r.Dalyvauta, r.Laimeta,
                vietos.Count(v => v <= 3), vietos.Count > 0 ? Math.Round(vietos.Average(), 1) : null, r.GeriausiasRatas);
        }).ToList();

        // 8. Filtruoja lentelę
        if (reitingasDaugiauNei is int min) eilutes = eilutes.Where(e => e.Taskai > min).ToList();

        // 5. Surikiavo elementus pagal vartotoją
        IEnumerable<StatistikosEilute> tvarka = rikiuoti switch
        {
            "pilotas" => eilutes.OrderBy(e => e.Slapyvardis, StringComparer.Create(Laikas.Lt, true)),
            "dalyvauta" => eilutes.OrderByDescending(e => e.Dalyvauta).ThenBy(e => e.Vieta),
            "laimeta" => eilutes.OrderByDescending(e => e.Laimeta).ThenBy(e => e.Vieta),
            "podiumai" => eilutes.OrderByDescending(e => e.Podiumai).ThenBy(e => e.Vieta),
            "ratas" => eilutes.OrderBy(e => e.GeriausiasRatas ?? double.MaxValue),
            "vidutineVieta" => eilutes.OrderBy(e => e.VidutineVieta ?? double.MaxValue),
            _ => eilutes.OrderBy(e => e.Vieta),
        };
        var lentele = atvirksciai ? tvarka.Reverse().ToList() : tvarka.ToList();

        return Ok(new
        {
            sezonas = new { sezonas.Id, sezonas.Pavadinimas, sezonas.Busena }, kategorija, rikiuoti = rikiuoti ?? "vieta", atvirksciai,
            sezonai = sezonai.Select(s => new { s.Id, s.Pavadinimas }), kategorijos = DronoKategorija.Visos,
            suvestine = new
            {
                lenktyniu, pilotu = reitingas.Count,
                greiciausiasRatas = reitingas.Where(r => r.GeriausiasRatas != null).OrderBy(r => r.GeriausiasRatas)
                    .Select(r => new { r.Slapyvardis, r.GeriausiasRatas }).FirstOrDefault(),
                daugiausiaPergaliu = reitingas.OrderByDescending(r => r.Laimeta).Select(r => new { r.Slapyvardis, r.Laimeta }).FirstOrDefault(),
            },
            lentele,
        });
    }

    public record StatistikosEilute(int Vieta, int PilotoId, string Slapyvardis, string Regionas, int Taskai, int Pokytis, int Dalyvauta,
        int Laimeta, int Podiumai, double? VidutineVieta, double? GeriausiasRatas);
}
