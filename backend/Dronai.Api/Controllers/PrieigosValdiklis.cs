using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Prieigos valdiklis – PA „Peržiūrėti piloto profilį“ (2.3 pav. sekų diagrama, 3.2 pav. analizės diagrama).
/// Naudoja esybę Pilotas. Langai: Pagrindinis langas, Piloto profilis.
/// </summary>
[Route("api/piloto-profilis")]
public class PrieigosValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    /// <summary>„Mano profilis“: prisijungusio piloto profilio identifikatorius.</summary>
    [HttpGet("mano")]
    public async Task<IActionResult> GautiManoProfili()
    {
        if (!naudotojas.Prisijunges) return Prisijunkite();
        var pilotoId = await naudotojas.PilotoIdAsync();
        return pilotoId is null ? NeraTeisiu("Piloto profilį turi tik pilotai") : Ok(new { pilotoId });
    }

    // 1. Atidaryti piloto profilį → 2. Tikrinamas profilio tipas
    // alt [bandoma pasiekti savo profilį]  3. Pateikiamas profilis su galimybe redaguoti
    //     [bandoma pasiekti viešą profilį]  4. Pateikiamas profilis
    //     [bandoma pasiekti privatų profilį] 5. Pateikiama „Privatus profilis“ žinutė
    [HttpGet("{pilotoId:int}")]
    public async Task<IActionResult> AtidarytiPilotoProfili(int pilotoId)
    {
        var p = await db.Pilotai.Include(x => x.Naudotojas)
            .Include(x => x.Pasiekimai).ThenInclude(x => x.Pasiekimas)
            .FirstOrDefaultAsync(x => x.Id == pilotoId);
        if (p is null) return Klaida(404, "Pilotas nerastas");

        var savo = p.Id == await naudotojas.PilotoIdAsync();
        if (!savo && p.ProfilioMatomumas == ProfilioMatomumas.Privatus)
            return Ok(new { tipas = "privatus", pranesimas = "Privatus profilis", profilis = new { p.Id, p.Slapyvardis } });

        var sezonas = await ReitingoSkaiciavimoValdiklis.AktyvusSezonasAsync(db);
        var reitingai = sezonas is null ? new List<Reitingas>()
            : await db.Reitingai.Where(r => r.PilotoId == p.Id && r.SezonoId == sezonas.Id).ToListAsync();
        var rezultatai = await db.Rezultatai.Include(r => r.Registracija!).ThenInclude(r => r.Lenktynes!).ThenInclude(l => l.Trasa)
            .Where(r => r.Registracija!.PilotoId == p.Id && r.Busena != RezultatoBusena.Paneigtas)
            .OrderByDescending(r => r.Registracija!.Lenktynes!.Data).Take(8).ToListAsync();
        var artimiausios = await db.Registracijos.Include(r => r.Lenktynes!).ThenInclude(l => l.Trasa)
            .Where(r => r.PilotoId == p.Id && r.Busena == RegistracijosBusena.Uzregistruota && r.Lenktynes!.Data >= Laikas.Siandien
                        && r.Lenktynes.Busena != LenktyniuBusena.Atsauktos)
            .OrderBy(r => r.Lenktynes!.Data).Take(5).ToListAsync();
        var geriausias = await db.Rezultatai.Where(r => r.Registracija!.PilotoId == p.Id && r.Busena == RezultatoBusena.Patvirtintas)
            .Select(r => (double?)r.GeriausiasRatoLaikas).MinAsync();

        return Ok(new
        {
            tipas = savo ? "savo" : "viešas",
            profilis = new
            {
                p.Id, p.Slapyvardis, vardasPavarde = p.Naudotojas!.VardasPavarde, p.Regionas, p.Lygis, p.ProfilioMatomumas,
                narysNuo = Laikas.Tekstu(p.Naudotojas.RegistracijosData),
                galimaRedaguoti = savo,
                sezonas = sezonas?.Pavadinimas,
                reitingai = reitingai.Select(r => new { r.Kategorija, r.Taskai, r.Vieta, r.Pokytis, dalyvauta = r.DalyvautaLenktyniu, laimeta = r.LaimetaLenktyniu }),
                geriausiasRatas = geriausias,
                pasiekimai = p.Pasiekimai.OrderBy(x => x.SuteikimoData).Select(x => new
                {
                    x.Pasiekimas!.Pavadinimas, x.Pasiekimas.Aprasymas, ikona = x.Pasiekimas.IkonosNuoroda, data = Laikas.Tekstu(x.SuteikimoData),
                }),
                rezultatai = rezultatai.Select(r => new
                {
                    lenktyniuId = r.Registracija!.LenktyniuId, lenktynes = r.Registracija.Lenktynes!.Pavadinimas,
                    data = Laikas.Tekstu(r.Registracija.Lenktynes.Data), trasa = r.Registracija.Lenktynes.Trasa!.Pavadinimas,
                    vieta = r.UzimtaVieta, geriausiasRatas = r.GeriausiasRatoLaikas, r.Taskai, r.Busena,
                }),
                artimiausiosLenktynes = artimiausios.Select(r => new
                {
                    id = r.LenktyniuId, r.Lenktynes!.Pavadinimas, data = Laikas.Tekstu(r.Lenktynes.Data),
                    laikas = Laikas.Tekstu(r.Lenktynes.PradziosLaikas), trasa = r.Lenktynes.Trasa!.Pavadinimas, r.StartoNumeris,
                }),
            },
        });
    }
}
