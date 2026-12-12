using System.Text.RegularExpressions;
using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Profilio redagavimo valdiklis – PA „Redaguoti piloto profilį“ (2.4 pav. sekų diagrama, 3.3 pav. analizės diagrama).
/// Naudoja esybę Pilotas (ir jo Prisijungusio naudotojo duomenis). Langai: Piloto profilis, Profilio redagavimo langas.
/// </summary>
[Route("api/profilio-redagavimas")]
public partial class ProfilioRedagavimoValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    public record ProfilioDuomenys(string? Vardas, string? Pavarde, string? Telefonas, string? Slapyvardis, string? Regionas,
        string? Lygis, string? ProfilioMatomumas);

    // 3. Pasirenka „Redaguoti profilį“ → 4. Pateikia esamo profilio duomenis
    [HttpGet]
    public async Task<IActionResult> PateiktiEsamoProfilioDuomenis()
    {
        var p = await ManoPilotas();
        if (p is null) return naudotojas.Prisijunges ? NeraTeisiu("Profilį redaguoti gali tik pilotas") : Prisijunkite();
        return Ok(new
        {
            p.Id, p.Naudotojas!.Vardas, p.Naudotojas.Pavarde, p.Naudotojas.Telefonas, elPastas = p.Naudotojas.ElPastas,
            p.Slapyvardis, p.Regionas, p.Lygis, p.ProfilioMatomumas,
            lygiai = PilotoLygis.Visi, matomumai = new[] { ProfilioMatomumas.Viesas, ProfilioMatomumas.Privatus },
        });
    }

    // 5. Pateikia atnaujintus duomenis → 6. Patikrinamas profilio atnaujinimas
    // opt [duomenys teisingi]   7. Išsaugomi pakeitimai → 8. Rodo sėkmės pranešimą
    //     [duomenys neteisingi] 9. Rodo klaidos pranešimą
    [HttpPut]
    public async Task<IActionResult> PateiktiAtnaujintusDuomenis([FromBody] ProfilioDuomenys u)
    {
        var p = await ManoPilotas();
        if (p is null) return naudotojas.Prisijunges ? NeraTeisiu("Profilį redaguoti gali tik pilotas") : Prisijunkite();

        // 6. Patikrinamas profilio atnaujinimas
        var klaidos = new List<string>();
        var vardas = (u.Vardas ?? "").Trim();
        var pavarde = (u.Pavarde ?? "").Trim();
        var telefonas = string.IsNullOrWhiteSpace(u.Telefonas) ? null : u.Telefonas.Trim();
        var slapyvardis = (u.Slapyvardis ?? "").Trim();
        var regionas = (u.Regionas ?? "").Trim();
        if (vardas.Length is < 1 or > 50) klaidos.Add("vardas privalomas (iki 50 simbolių)");
        if (pavarde.Length is < 1 or > 50) klaidos.Add("pavardė privaloma (iki 50 simbolių)");
        if (telefonas != null && !TelefonoFormatas().IsMatch(telefonas)) klaidos.Add("neteisingas telefono numeris");
        if (!SlapyvardzioFormatas().IsMatch(slapyvardis)) klaidos.Add("slapyvardis – 3–30 raidžių, skaitmenų, „_“ arba „-“");
        else if (await db.Pilotai.AnyAsync(x => x.Slapyvardis.ToLower() == slapyvardis.ToLower() && x.Id != p.Id)) klaidos.Add("toks slapyvardis jau užimtas");
        if (regionas.Length is < 2 or > 50) klaidos.Add("regionas privalomas (iki 50 simbolių)");
        if (!PilotoLygis.Visi.Contains(u.Lygis)) klaidos.Add("neteisingas lygis");
        if (u.ProfilioMatomumas is not (ProfilioMatomumas.Viesas or ProfilioMatomumas.Privatus)) klaidos.Add("neteisingas profilio matomumas");
        if (klaidos.Count > 0) return Klaida(400, "Duomenys neteisingi: " + string.Join("; ", klaidos) + ".");

        // 7. Išsaugomi pakeitimai
        p.Naudotojas!.Vardas = vardas;
        p.Naudotojas.Pavarde = pavarde;
        p.Naudotojas.Telefonas = telefonas;
        p.Slapyvardis = slapyvardis;
        p.Regionas = regionas;
        p.Lygis = u.Lygis!;
        p.ProfilioMatomumas = u.ProfilioMatomumas!;
        await db.SaveChangesAsync();
        return Pranesimas("Profilis sėkmingai atnaujintas", new { p.Id });
    }

    private async Task<Pilotas?> ManoPilotas() =>
        naudotojas.NaudotojoId is int id ? await db.Pilotai.Include(p => p.Naudotojas).FirstOrDefaultAsync(p => p.NaudotojoId == id) : null;

    [GeneratedRegex(@"^[\p{L}0-9_-]{3,30}$")] private static partial Regex SlapyvardzioFormatas();
    [GeneratedRegex(@"^\+?[0-9 ]{6,20}$")] private static partial Regex TelefonoFormatas();
}
