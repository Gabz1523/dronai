using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Kalendoriaus valdiklis – PA „Peržiūrėti lenktynių kalendorių“ (2.10 pav. sekų diagrama, 3.9 pav. analizės diagrama).
/// Naudoja esybes Lenktynės, Trasa, Registracija, Pilotas. Langai: Lenktynių kalendoriaus langas, Lenktynių informacijos langas.
/// </summary>
[Route("api/kalendorius")]
public class KalendoriausValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    // 1. Atidaryti lenktynių kalendorių → 2. Gauti mėnesio lenktynes → 3. Pateikti kalendorių su lenktynėmis
    // alt [mėnesį yra suplanuotų lenktynių]
    //     opt [naudotojas nori filtruoti] 4. Pasirinkti filtrus (mėnuo, trasa, būsena) → 5. Atrinkti lenktynes pagal filtrus →
    //                                     6. Pateikti atnaujintą kalendorių
    //     [mėnesį lenktynių nėra] 10. Pranešimas „Šį mėnesį lenktynių nėra“
    [HttpGet]
    public async Task<IActionResult> GautiMenesioLenktynes([FromQuery] int? metai, [FromQuery] int? menuo, [FromQuery] int? trasaId, [FromQuery] string? busena)
    {
        if (!naudotojas.Prisijunges) return Prisijunkite();
        var m = menuo is >= 1 and <= 12 ? menuo.Value : Laikas.Siandien.Month;
        var y = metai is >= 2020 and <= 2100 ? metai.Value : Laikas.Siandien.Year;
        var nuo = new DateOnly(y, m, 1);
        var iki = nuo.AddMonths(1).AddDays(-1);
        var pilotoId = await naudotojas.PilotoIdAsync();

        var menesio = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.Registracijos)
            .Where(l => l.Data >= nuo && l.Data <= iki).OrderBy(l => l.Data).ThenBy(l => l.PradziosLaikas).ToListAsync();
        // 5. Atrinkti lenktynes pagal filtrus
        var atrinktos = menesio.Where(l => (trasaId == null || l.TrasosId == trasaId) && (string.IsNullOrEmpty(busena) || l.Busena == busena)).ToList();
        var trasos = await db.Trasos.OrderBy(t => t.Pavadinimas).Select(t => new { t.Id, t.Pavadinimas }).ToListAsync();

        string? pranesimas = menesio.Count == 0 ? "Šį mėnesį lenktynių nėra"
            : atrinktos.Count == 0 ? "Pagal pasirinktus filtrus lenktynių nerasta" : null;
        return Ok(new
        {
            metai = y, menuo = m, pranesimas,
            filtrai = new { trasos, busenos = LenktyniuBusena.Visos },
            lenktynes = atrinktos.Select(l => RegistracijosValdiklis.Santrauka(l, pilotoId)),
        });
    }

    // opt [naudotojas nori peržiūrėti lenktynių informaciją]
    // 7. Pasirinkti lenktynes kalendoriuje → 8. Gauti lenktynių informaciją ir užsiregistravusius pilotus → 9. Pateikti lenktynių informaciją
    [HttpGet("lenktynes/{id:int}")]
    public async Task<IActionResult> GautiLenktyniuInformacija(int id)
    {
        if (!naudotojas.Prisijunges) return Prisijunkite();
        var pilotoId = await naudotojas.PilotoIdAsync();
        var l = await db.Lenktynes.Include(x => x.Trasa).Include(x => x.Organizatorius!).ThenInclude(o => o.Naudotojas)
            .Include(x => x.Registracijos).ThenInclude(r => r.Pilotas)
            .Include(x => x.OruPatikrinimai)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        var oras = l.OruPatikrinimai.OrderByDescending(o => o.TikrinimoLaikas).FirstOrDefault();
        var turiPriminima = pilotoId != null && await db.Priminimai.AnyAsync(p => p.PilotoId == pilotoId && p.LenktyniuId == id && p.Turinys.StartsWith("Primename"));
        return Ok(new
        {
            lenktynes = RegistracijosValdiklis.Santrauka(l, pilotoId),
            organizatorius = l.Organizatorius!.Naudotojas!.VardasPavarde,
            pilotai = l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota).OrderBy(r => r.StartoNumeris)
                .Select(r => new { r.PilotoId, r.Pilotas!.Slapyvardis, r.Pilotas.Regionas, r.Pilotas.Lygis, r.StartoNumeris }),
            oruPatikrinimas = oras is null ? null : new
            {
                laikas = Laikas.Tekstu(oras.TikrinimoLaikas), oras.Temperatura, oras.VejoGreitis, oras.KrituliuKiekis, oras.TinkamosSalygos,
            },
            taisykles = RegistracijosValdiklis.Taisykles,
            galimaRegistruotis = pilotoId != null && RegistracijosValdiklis.RegistracijaAtvira(l),
            galimaKurtiPriminima = pilotoId != null && l.RegistracijosPabaiga >= Laikas.Siandien && l.Busena is not (LenktyniuBusena.Atsauktos or LenktyniuBusena.Ivykusios),
            turiPriminima,
        });
    }
}
