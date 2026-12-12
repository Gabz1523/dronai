using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Priminimų valdiklis – PA „Sukurti priminimą apie registracijos terminą“ (2.6 pav. sekų diagrama,
/// 3.5 pav. analizės diagrama). Naudoja esybes Lenktynės, Priminimas, Pilotas ir «boundary» El. laiško šabloną
/// (El. pašto serveris). Langai: Lenktynių informacijos langas, Priminimo kūrimo langas.
/// </summary>
[Route("api/priminimai")]
public class PriminimuValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, ElPastoSasaja elPastas) : ValdiklioPagrindas
{
    public record PriminimoUzklausa(int LenktyniuId, string? Budas);
    public record MetodoSprendimas(bool IssaugotiMetoda);

    // 3. Pasirenka sukurti priminimą → 4. Patikrina pasirinktą priminimo metodą →
    // 5. Pateikiami metodai su pažymėtu anksčiau naudotu
    [HttpGet("kurimas/{lenktyniuId:int}")]
    public async Task<IActionResult> PatikrintiPriminimoMetoda(int lenktyniuId)
    {
        var p = await ManoPilotas();
        if (p is null) return naudotojas.Prisijunges ? NeraTeisiu("Priminimus kuria tik pilotai") : Prisijunkite();
        var l = await db.Lenktynes.Include(x => x.Trasa).FirstOrDefaultAsync(x => x.Id == lenktyniuId);
        if (l is null) return Klaida(404, "Lenktynės nerastos");

        var anksciauNaudotas = p.PageidaujamasPriminimoBudas ?? await db.Priminimai.Where(x => x.PilotoId == p.Id)
            .OrderByDescending(x => x.Id).Select(x => x.Budas).FirstOrDefaultAsync();
        return Ok(new
        {
            lenktynes = new
            {
                l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), laikas = Laikas.Tekstu(l.PradziosLaikas), trasa = l.Trasa!.Pavadinimas,
                registracijosPabaiga = Laikas.Tekstu(l.RegistracijosPabaiga),
            },
            metodai = PriminimoBudas.Visi,
            pazymetas = anksciauNaudotas,
            pageidaujamas = p.PageidaujamasPriminimoBudas,
            siuntimoLaikas = Laikas.Tekstu(SiuntimoLaikas(l)),
        });
    }

    // 6. Pasirenka metodą → 7. Išsaugomas priminimas → 8. Paklausiama, ar išsaugoti metodą
    [HttpPost]
    public async Task<IActionResult> IssaugotiPriminima([FromBody] PriminimoUzklausa u)
    {
        var p = await ManoPilotas();
        if (p is null) return naudotojas.Prisijunges ? NeraTeisiu("Priminimus kuria tik pilotai") : Prisijunkite();
        if (!PriminimoBudas.Visi.Contains(u.Budas)) return Klaida(400, "Pasirinkite priminimo būdą");
        var l = await db.Lenktynes.FirstOrDefaultAsync(x => x.Id == u.LenktyniuId);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        if (l.RegistracijosPabaiga < Laikas.Siandien || l.Busena is LenktyniuBusena.Atsauktos or LenktyniuBusena.Ivykusios)
            return Klaida(409, "Registracija į šias lenktynes jau baigėsi – priminimo sukurti negalima");
        if (await db.Priminimai.AnyAsync(x => x.PilotoId == p.Id && x.LenktyniuId == l.Id && !x.Issiustas && x.Turinys.StartsWith("Primename")))
            return Klaida(409, "Priminimas apie šių lenktynių registracijos terminą jau sukurtas");

        var priminimas = new Priminimas
        {
            PilotoId = p.Id, LenktyniuId = l.Id, Budas = u.Budas!, SiuntimoLaikas = SiuntimoLaikas(l), Issiustas = false,
            SukurimoData = Laikas.Siandien,
            Turinys = $"Primename: registracija į „{l.Pavadinimas}“ baigiasi {Laikas.Tekstu(l.RegistracijosPabaiga)}.",
        };
        db.Priminimai.Add(priminimas);
        await db.SaveChangesAsync();
        return Pranesimas("Ar išsaugoti pasirinktą priminimo būdą kitiems kartams?", new { priminimoId = priminimas.Id, priminimas.Budas });
    }

    // 9. Pasirenkama
    // opt [pasirenka išsaugoti priminimo metodą] 10. Išsaugomas pasirinkimas
    // opt [pasirinkta gauti priminimą per el. paštą] 11. Pranešimo išsiuntimas į el. paštą
    // 12. Sėkmingos registracijos žinutė
    [HttpPost("{priminimoId:int}/metodas")]
    public async Task<IActionResult> PriimtiMetodoSprendima(int priminimoId, [FromBody] MetodoSprendimas u)
    {
        var p = await ManoPilotas();
        if (p is null) return naudotojas.Prisijunges ? NeraTeisiu("Priminimus kuria tik pilotai") : Prisijunkite();
        var priminimas = await db.Priminimai.Include(x => x.Lenktynes).FirstOrDefaultAsync(x => x.Id == priminimoId && x.PilotoId == p.Id);
        if (priminimas is null) return Klaida(404, "Priminimas nerastas");

        if (u.IssaugotiMetoda)
        {
            p.PageidaujamasPriminimoBudas = priminimas.Budas;
            await db.SaveChangesAsync();
        }
        if (priminimas.Budas == PriminimoBudas.ElektroniniuPastu)
        {
            var laiskas = LaiskoSablonas.PriminimasSukurtas(p, priminimas.Lenktynes!, priminimas.SiuntimoLaikas);
            await elPastas.SiustiLaiskaAsync(p.Naudotojas!.ElPastas, laiskas.Tema, laiskas.Turinys);
        }
        return Pranesimas($"Priminimas sėkmingai užregistruotas. Jį gausite {Laikas.Tekstu(priminimas.SiuntimoLaikas)}.");
    }

    /// <summary>Pagrindiniame lange rodomi svetainėje paskelbti priminimai ir pranešimai pilotui.</summary>
    [HttpGet("pranesimai")]
    public async Task<IActionResult> GautiSvetainesPranesimus()
    {
        var pilotoId = await naudotojas.PilotoIdAsync();
        if (pilotoId is null) return Ok(Array.Empty<object>());
        var pranesimai = await db.Priminimai.Include(x => x.Lenktynes)
            .Where(x => x.PilotoId == pilotoId && x.Issiustas && x.Budas == PriminimoBudas.Svetaineje)
            .OrderByDescending(x => x.SiuntimoLaikas).Take(6).ToListAsync();
        return Ok(pranesimai.Select(x => new
        {
            x.Id, x.Turinys, laikas = Laikas.Tekstu(x.SiuntimoLaikas), lenktyniuId = x.LenktyniuId, lenktynes = x.Lenktynes!.Pavadinimas,
        }));
    }

    /// <summary>Priminimas siunčiamas likus dienai iki registracijos pabaigos 9:00 (jei tas laikas praėjęs – iš karto).</summary>
    private static DateTime SiuntimoLaikas(Lenktynes l)
    {
        var laikas = l.RegistracijosPabaiga.AddDays(-1).ToDateTime(new TimeOnly(9, 0));
        return laikas < Laikas.Dabar ? Laikas.Dabar : laikas;
    }

    private async Task<Pilotas?> ManoPilotas() =>
        naudotojas.NaudotojoId is int id ? await db.Pilotai.Include(p => p.Naudotojas).FirstOrDefaultAsync(p => p.NaudotojoId == id) : null;
}
