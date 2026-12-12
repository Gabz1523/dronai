using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Registracijos valdiklis – PA „Registruotis į lenktynes“ (2.9 pav. sekų diagrama, 3.8 pav. analizės diagrama).
/// Naudoja esybes Lenktynės, Registracija, Pilotas. Langai: Lenktynių sąrašo langas, Lenktynių informacijos langas.
/// </summary>
[Route("api/registracijos")]
public class RegistracijosValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    public const string Taisykles =
        "Dalyvauju savo rizika, laikausi trasos saugumo reikalavimų, naudoju techniškai tvarkingą droną su propelerių apsaugomis " +
        "ir paskirtu vaizdo kanalu, o startą atšaukiu ne vėliau kaip registracijos pabaigoje.";

    public record RegistracijosPatvirtinimas(int LenktyniuId, bool SutinkaSuTaisyklemis);

    // 1. Atidaryti lenktynių sąrašą → 2. Gauti lenktynes su atvira registracija → 3. Pateikti lenktynių sąrašą
    [HttpGet("lenktynes")]
    public async Task<IActionResult> GautiLenktynesSuAtviraRegistracija()
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        var siandien = Laikas.Siandien;
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.Registracijos)
            .Where(l => (l.Busena == LenktyniuBusena.Planuojamos || l.Busena == LenktyniuBusena.Patvirtintos) && l.RegistracijosPabaiga >= siandien)
            .OrderBy(l => l.Data).ThenBy(l => l.PradziosLaikas).ToListAsync();
        return Ok(lenktynes.Select(l => Santrauka(l, pilotoId)));
    }

    // 4. Pasirinkti lenktynes → 5. Pateikti lenktynių informaciją ir formą
    [HttpGet("lenktynes/{id:int}")]
    public async Task<IActionResult> PateiktiLenktyniuInformacijaIrForma(int id)
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        var l = await db.Lenktynes.Include(x => x.Trasa).Include(x => x.Registracijos).ThenInclude(r => r.Pilotas)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        return Ok(new { lenktynes = Santrauka(l, pilotoId), taisykles = Taisykles, galimaRegistruotis = RegistracijaAtvira(l) && pilotoId != null });
    }

    // 6. Patvirtinti registraciją (sutikimas su lenktynių taisyklėmis) →
    // 7. Tikrinti, ar yra laisvų vietų ir ar pilotas dar neužsiregistravęs
    // alt [yra laisvų vietų ir pilotas neužsiregistravęs] 8. Išsaugoti registraciją (būsena „Užregistruota“) →
    //                                                    9. Pranešimas „Sėkmingai užsiregistravote“
    //     [vietų nėra]               10. Pranešimas „Pageidautinose lenktynėse nėra laisvų vietų“
    //     [pilotas jau užsiregistravęs] 11. Klaida „Pilotas jau užsiregistravęs“
    [HttpPost]
    public async Task<IActionResult> PatvirtintiRegistracija([FromBody] RegistracijosPatvirtinimas u)
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        if (pilotoId is null) return naudotojas.Prisijunges ? NeraTeisiu("Į lenktynes registruojasi tik pilotai") : Prisijunkite();
        if (!u.SutinkaSuTaisyklemis) return Klaida(400, "Registruojantis būtina sutikti su lenktynių taisyklėmis");

        await using var tx = await db.Database.BeginTransactionAsync();
        // Užrakinamos lenktynės, kad paskutinės vietos negalėtų užimti du pilotai vienu metu
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM lenktynes WHERE id = {u.LenktyniuId} FOR UPDATE");
        var l = await db.Lenktynes.Include(x => x.Registracijos).FirstOrDefaultAsync(x => x.Id == u.LenktyniuId);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        if (!RegistracijaAtvira(l)) return Klaida(409, "Registracija į šias lenktynes nebevyksta");

        // 7. Tikrinti, ar yra laisvų vietų ir ar pilotas dar neužsiregistravęs
        var aktyvios = l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota).ToList();
        if (aktyvios.Any(r => r.PilotoId == pilotoId)) return Klaida(409, "Pilotas jau užsiregistravęs");
        if (aktyvios.Count >= l.MaksDalyviuSkaicius) return Klaida(409, "Pageidautinose lenktynėse nėra laisvų vietų");

        // 8. Išsaugoti registraciją (būsena „Užregistruota“)
        var ankstesne = l.Registracijos.FirstOrDefault(r => r.PilotoId == pilotoId);
        var numeris = l.Registracijos.Count == 0 ? 1 : l.Registracijos.Max(r => r.StartoNumeris) + 1;
        Registracija reg;
        if (ankstesne != null)
        {
            reg = ankstesne;   // anksčiau atšaukta registracija atnaujinama (vienas pilotas – viena registracija)
            reg.Busena = RegistracijosBusena.Uzregistruota;
            reg.RegistracijosData = Laikas.Siandien;
        }
        else
        {
            reg = new Registracija { PilotoId = pilotoId.Value, LenktyniuId = l.Id, RegistracijosData = Laikas.Siandien, StartoNumeris = numeris, Busena = RegistracijosBusena.Uzregistruota };
            db.Registracijos.Add(reg);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Pranesimas("Sėkmingai užsiregistravote", new { reg.Id, reg.StartoNumeris, lenktynes = l.Pavadinimas }, StatusCodes.Status201Created);
    }

    public static bool RegistracijaAtvira(Lenktynes l) =>
        (l.Busena is LenktyniuBusena.Planuojamos or LenktyniuBusena.Patvirtintos) && l.RegistracijosPabaiga >= Laikas.Siandien;

    public static object Santrauka(Lenktynes l, int? pilotoId)
    {
        var aktyvios = l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota).ToList();
        return new
        {
            l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), laikas = Laikas.Tekstu(l.PradziosLaikas),
            trasa = l.Trasa?.Pavadinimas, trasosVieta = l.Trasa?.Vieta, l.Busena, kategorija = l.DronoKategorija, l.Reitingines, l.Aprasymas,
            registracijosPabaiga = Laikas.Tekstu(l.RegistracijosPabaiga), maks = l.MaksDalyviuSkaicius, uzimta = aktyvios.Count,
            laisvu = Math.Max(0, l.MaksDalyviuSkaicius - aktyvios.Count),
            uzsiregistraves = pilotoId != null && aktyvios.Any(r => r.PilotoId == pilotoId),
            startoNumeris = aktyvios.FirstOrDefault(r => r.PilotoId == pilotoId)?.StartoNumeris,
        };
    }
}
