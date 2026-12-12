using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Vaizdo įrašo duomenų valdiklis – PA „Įvertinti savaitinį lenktynių vaizdo įrašą“ (2.14 pav. sekų diagrama,
/// 3.13 pav. analizės diagrama). Naudoja esybę Vaizdo įrašas ir «control» Rezultatų siuntimo valdiklį
/// (Prisijungęs naudotojas, Pilotas, El. pašto serveris). Langas: Vaizdo įrašo vertinimo langas.
/// </summary>
[Route("api/vaizdo-irasu-vertinimas")]
public class VaizdoIrasoDuomenuValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, RezultatuSiuntimoValdiklis siuntimas)
    : ValdiklioPagrindas
{
    public record Nuosprendis(bool Priimti, string? IvertintasLaikas, string? AtmetimoPriezastis);

    // 1. Atidaro vaizdo įrašų vertinimo langą → 2. Atsiunčia vaizdo įrašų sąrašą
    [HttpGet]
    public async Task<IActionResult> AtsiustiVaizdoIrasuSarasa()
    {
        if (await naudotojas.SavanorioIdAsync() is null) return NeraTeisiu("Vaizdo įrašus vertina tik savanoriai");
        var irasai = await db.VaizdoIrasai.Include(v => v.Pilotas).Include(v => v.Lenktynes)
            .OrderBy(v => v.Busena != IrasoBusena.LaukiaPatvirtinimo).ThenByDescending(v => v.IkelimoData).Take(30).ToListAsync();
        return Ok(irasai.Select(v => new
        {
            v.Id, pilotas = v.Pilotas!.Slapyvardis, lenktynes = v.Lenktynes!.Pavadinimas, v.Nuoroda, ikelta = Laikas.Tekstu(v.IkelimoData),
            v.Busena, v.IvertintasLaikas,
        }));
    }

    // 3. Pasirenka, kurį vaizdo įrašą vertinti → 4. Grąžina vaizdo įrašą ir formą, kokį įvertinimą siųsti naudotojui
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GrazintiVaizdoIrasaIrForma(int id)
    {
        if (await naudotojas.SavanorioIdAsync() is null) return NeraTeisiu("Vaizdo įrašus vertina tik savanoriai");
        var v = await db.VaizdoIrasai.Include(x => x.Pilotas).Include(x => x.Lenktynes!).ThenInclude(l => l.Trasa)
            .Include(x => x.VertinesSavanoris!).ThenInclude(s => s.Naudotojas).FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return Klaida(404, "Vaizdo įrašas nerastas");
        return Ok(new
        {
            v.Id, pilotas = v.Pilotas!.Slapyvardis, lenktynes = v.Lenktynes!.Pavadinimas, trasa = v.Lenktynes.Trasa!.Pavadinimas,
            data = Laikas.Tekstu(v.Lenktynes.Data), v.Nuoroda, youtubeId = YouTubeId(v.Nuoroda), ikelta = Laikas.Tekstu(v.IkelimoData),
            v.Busena, v.IvertintasLaikas, v.AtmetimoPriezastis, vertinimoData = Laikas.Tekstu(v.VertinimoData),
            vertino = v.VertinesSavanoris?.Naudotojas?.VardasPavarde,
        });
    }

    // 5. Siunčia nuosprendį → 6. Išsaugomas nuosprendis sistemoje → 7. Nuosprendis siunčiamas pilotui (El. pašto serveris) →
    // 8. Siunčia pabaigos langą
    [HttpPost("{id:int}/nuosprendis")]
    public async Task<IActionResult> SiustiNuosprendi(int id, [FromBody] Nuosprendis u)
    {
        var savanorioId = await naudotojas.SavanorioIdAsync();
        if (savanorioId is null) return NeraTeisiu("Vaizdo įrašus vertina tik savanoriai");
        var v = await db.VaizdoIrasai.Include(x => x.Pilotas).Include(x => x.Lenktynes).FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return Klaida(404, "Vaizdo įrašas nerastas");
        if (v.Busena != IrasoBusena.LaukiaPatvirtinimo) return Klaida(409, "Šis vaizdo įrašas jau įvertintas");

        if (u.Priimti)
        {
            var laikas = LenktyniuLentelesValdiklis.Skaityti(u.IvertintasLaikas);
            if (laikas is null) return Klaida(400, "Įveskite įvertintą rato laiką formatu ss,SS");
            v.Busena = IrasoBusena.Priimtas;
            v.IvertintasLaikas = laikas;
            v.AtmetimoPriezastis = null;
        }
        else
        {
            var priezastis = (u.AtmetimoPriezastis ?? "").Trim();
            if (priezastis.Length is < 5 or > 500) return Klaida(400, "Nurodykite atmetimo priežastį (5–500 simbolių)");
            v.Busena = IrasoBusena.Atmestas;
            v.AtmetimoPriezastis = priezastis;
            v.IvertintasLaikas = null;
        }
        // 6. Išsaugomas nuosprendis sistemoje
        v.VertinusioSavanorioId = savanorioId;
        v.VertinimoData = Laikas.Siandien;
        await db.SaveChangesAsync();

        // 7. Nuosprendis siunčiamas pilotui
        await siuntimas.SiustiNuosprendiPilotuiAsync(v, v.Pilotas!, v.Lenktynes!);
        return Pranesimas("Nuosprendis išsaugotas ir išsiųstas pilotui", new { v.Id, v.Busena });
    }

    private static string? YouTubeId(string nuoroda)
    {
        if (!Uri.TryCreate(nuoroda, UriKind.Absolute, out var uri)) return null;
        if (uri.Host.EndsWith("youtu.be")) return uri.AbsolutePath.Trim('/');
        var q = System.Web.HttpUtility.ParseQueryString(uri.Query)["v"];
        return q ?? uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
    }
}
