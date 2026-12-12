using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Oro sąlygų valdiklis – PA „Patikrinti oro sąlygas ir atnaujinti lenktynių statusą“ (2.11 pav. sekų diagrama,
/// 3.10 pav. analizės diagrama). Naudoja esybes Lenktynės, Trasa, Orų patikrinimas, Registracija, Priminimas ir
/// «boundary» Oro prognozių sąsają. Langai: Artėjančių lenktynių sąrašo langas, Oro sąlygų įvertinimo langas.
/// </summary>
[Route("api/oro-salygos")]
public class OroSalyguValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, OroPrognoziuSasaja oroSasaja) : ValdiklioPagrindas
{
    public record VeiksmoPasirinkimas(string? Veiksmas);

    private static readonly string[] Tikrinamos = [LenktyniuBusena.Planuojamos, LenktyniuBusena.Patvirtintos, LenktyniuBusena.Atidetos];

    // 1. Atidaryti artėjančių lenktynių sąrašą → 2. Gauti artimiausių 7 dienų lenktynes → 3. Pateikti lenktynių sąrašą
    [HttpGet("artejancios")]
    public async Task<IActionResult> GautiArtimiausiuLenktynes()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Oro sąlygas tikrina tik organizatorius");
        var nuo = Laikas.Siandien;
        var iki = nuo.AddDays(7);
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.OruPatikrinimai)
            .Where(l => l.Data >= nuo && l.Data <= iki &&
                        (l.Busena == LenktyniuBusena.Planuojamos || l.Busena == LenktyniuBusena.Patvirtintos || l.Busena == LenktyniuBusena.Atidetos))
            .OrderBy(l => l.Data).ThenBy(l => l.PradziosLaikas).ToListAsync();
        return Ok(lenktynes.Select(l =>
        {
            var p = l.OruPatikrinimai.OrderByDescending(o => o.TikrinimoLaikas).FirstOrDefault();
            return new
            {
                l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), laikas = Laikas.Tekstu(l.PradziosLaikas), trasa = l.Trasa!.Pavadinimas,
                vieta = l.Trasa.Vieta, l.Busena,
                paskutinisPatikrinimas = p is null ? null : new { laikas = Laikas.Tekstu(p.TikrinimoLaikas), p.TinkamosSalygos },
            };
        }));
    }

    // 4. Pasirinkti lenktynes → 5. Užklausti orų prognozės (trasos vieta, lenktynių data) → 6. Grąžinti prognozę →
    // 7. Įvertinti vėją ir kritulius pagal leistinas ribas → 8. Išsaugoti oro patikrinimo rezultatą → 9. Pateikti prognozę ir įvertinimą
    [HttpPost("{id:int}/patikrinimas")]
    public async Task<IActionResult> PatikrintiOroSalygas(int id)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Oro sąlygas tikrina tik organizatorius");
        var l = await db.Lenktynes.Include(x => x.Trasa).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        if (!Tikrinamos.Contains(l.Busena)) return Klaida(409, $"Lenktynių, kurių būsena „{l.Busena}“, oro sąlygų tikrinti nereikia");

        OroPrognoze prognoze;
        try { prognoze = await oroSasaja.UzklaustiPrognozesAsync(l.Trasa!.Vieta, l.Data, l.PradziosLaikas); }
        catch (OroPaslaugaNepasiekiama e) { return Klaida(503, e.Message); }

        // 7. Įvertinti vėją ir kritulius pagal leistinas ribas
        var vejas = prognoze.VejoGreitis <= oroSasaja.LeistinasVejoGreitis;
        var krituliai = prognoze.Krituliai <= oroSasaja.LeistiniKrituliai;
        var patikrinimas = new OruPatikrinimas
        {
            LenktyniuId = l.Id, OrganizatoriausId = organizatoriausId.Value, TikrinimoLaikas = Laikas.Dabar,
            Temperatura = Math.Round(prognoze.Temperatura, 1), VejoGreitis = Math.Round(prognoze.VejoGreitis, 1),
            KrituliuKiekis = Math.Round(prognoze.Krituliai, 1), TinkamosSalygos = vejas && krituliai,
        };
        // 8. Išsaugoti oro patikrinimo rezultatą
        db.OruPatikrinimai.Add(patikrinimas);
        await db.SaveChangesAsync();

        var priezastys = new List<string>();
        if (!vejas) priezastys.Add($"vėjo greitis {patikrinimas.VejoGreitis:0.0} m/s viršija leistiną {oroSasaja.LeistinasVejoGreitis:0.0} m/s");
        if (!krituliai) priezastys.Add($"krituliai {patikrinimas.KrituliuKiekis:0.0} mm viršija leistinus {oroSasaja.LeistiniKrituliai:0.0} mm");
        return Pranesimas(patikrinimas.TinkamosSalygos ? "Oro sąlygos tinkamos lenktynėms" : "Oro sąlygos netinkamos: " + string.Join("; ", priezastys), new
        {
            lenktynes = new { l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), laikas = Laikas.Tekstu(l.PradziosLaikas), trasa = l.Trasa!.Pavadinimas, vieta = l.Trasa.Vieta, l.Busena },
            prognoze = new { patikrinimas.Temperatura, patikrinimas.VejoGreitis, krituliai = patikrinimas.KrituliuKiekis, saltinis = prognoze.Saltinis },
            ribos = new { vejoGreitis = oroSasaja.LeistinasVejoGreitis, krituliai = oroSasaja.LeistiniKrituliai },
            tinkamos = patikrinimas.TinkamosSalygos, vejasTinka = vejas, krituliaiTinka = krituliai,
        });
    }

    // alt [oro sąlygos tinkamos] 10. Patvirtinti lenktynes → 11. Atnaujinti būseną „Patvirtintos“ → 12. Pranešimas „Statusas atnaujintas“
    [HttpPost("{id:int}/patvirtinti")]
    public async Task<IActionResult> PatvirtintiLenktynes(int id)
    {
        var (l, klaida) = await LenktynesSuPatikrinimu(id);
        if (klaida != null) return klaida;
        if (!l!.OruPatikrinimai.OrderByDescending(o => o.TikrinimoLaikas).First().TinkamosSalygos)
            return Klaida(409, "Paskutinio patikrinimo oro sąlygos netinkamos – lenktynių patvirtinti negalima");
        l.Busena = LenktyniuBusena.Patvirtintos;
        await db.SaveChangesAsync();
        return Pranesimas("Statusas atnaujintas", new { l.Id, l.Busena });
    }

    //     [oro sąlygos netinkamos] 13. Pasirinkti veiksmą (redaguoti, atšaukti lenktynes) →
    //     14. Atnaujinti būseną „Atidėtos“ arba „Atšauktos“ → 15. Išsaugoti pranešimą pilotams apie lenktynių atidėjimą arba atšaukimą →
    //     16. Pranešimas „Statusas atnaujintas“
    [HttpPost("{id:int}/veiksmas")]
    public async Task<IActionResult> PasirinktiVeiksma(int id, [FromBody] VeiksmoPasirinkimas u)
    {
        var (l, klaida) = await LenktynesSuPatikrinimu(id);
        if (klaida != null) return klaida;
        if (l!.OruPatikrinimai.OrderByDescending(o => o.TikrinimoLaikas).First().TinkamosSalygos)
            return Klaida(409, "Oro sąlygos tinkamos – lenktynes galima patvirtinti");
        var nauja = u.Veiksmas switch { "atideti" => LenktyniuBusena.Atidetos, "atsaukti" => LenktyniuBusena.Atsauktos, _ => null };
        if (nauja is null) return Klaida(400, "Pasirinkite veiksmą: atidėti (vėliau redaguoti datą) arba atšaukti lenktynes");

        l.Busena = nauja;
        var tekstas = nauja == LenktyniuBusena.Atidetos
            ? $"Lenktynės „{l.Pavadinimas}“ atidėtos dėl netinkamų oro sąlygų. Nauja data bus paskelbta."
            : $"Lenktynės „{l.Pavadinimas}“ atšauktos dėl netinkamų oro sąlygų.";
        var pilotai = l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota).Select(r => r.PilotoId).ToList();
        foreach (var pilotoId in pilotai)
            db.Priminimai.Add(new Priminimas
            {
                PilotoId = pilotoId, LenktyniuId = l.Id, Turinys = tekstas, Budas = PriminimoBudas.Svetaineje,
                SiuntimoLaikas = Laikas.Dabar, Issiustas = true, SukurimoData = Laikas.Siandien,
            });
        await db.SaveChangesAsync();
        return Pranesimas("Statusas atnaujintas", new { l.Id, l.Busena, pranesimuPilotams = pilotai.Count });
    }

    private async Task<(Lenktynes?, IActionResult?)> LenktynesSuPatikrinimu(int id)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return (null, NeraTeisiu("Lenktynių statusą keičia tik organizatorius"));
        var l = await db.Lenktynes.Include(x => x.OruPatikrinimai).Include(x => x.Registracijos).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return (null, Klaida(404, "Lenktynės nerastos"));
        if (!Tikrinamos.Contains(l.Busena)) return (null, Klaida(409, $"Lenktynių būsenos „{l.Busena}“ keisti negalima"));
        if (l.OruPatikrinimai.Count == 0) return (null, Klaida(409, "Pirmiausia patikrinkite oro sąlygas"));
        return (l, null);
    }
}
