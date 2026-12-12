using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Naujienų valdiklis – PA „Sukurti naujieną“ (2.18 pav.), „Redaguoti naujieną“ (2.19 pav.) ir
/// „Peržiūrėti naujieną“ (2.20 pav.), analizės diagramos 3.17–3.19 pav. Naudoja esybę Naujiena.
/// Langai: Naujienos langas, Naujienos kūrimo langas, Naujienos redagavimo langas.
/// </summary>
[Route("api/naujienos")]
public class NaujienuValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    public record NaujienosDuomenys(string? Pavadinimas, string? Turinys, string? NuotraukosNuoroda, bool Paskelbta = true);

    /// <summary>Pagrindinio lango naujienų sąrašas (organizatoriui – ir neskelbti juodraščiai).</summary>
    [HttpGet]
    public async Task<IActionResult> GautiNaujienuSarasa()
    {
        var organizatorius = await naudotojas.OrganizatoriausIdAsync() is not null;
        var naujienos = await db.Naujienos.Where(n => n.Paskelbta || organizatorius)
            .OrderByDescending(n => n.PaskelbimoData).ThenByDescending(n => n.Id).Take(20).ToListAsync();
        return Ok(naujienos.Select(Santrauka));
    }

    // ------------------------------------------------------------------ PA „Peržiūrėti naujieną“
    // 1. Atidaryti naujieną → 2. Gauti naujienos duomenis → 3. Pateikti naujienos informaciją
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GautiNaujienosDuomenis(int id)
    {
        var n = await db.Naujienos.FirstOrDefaultAsync(x => x.Id == id);
        var organizatorius = await naudotojas.OrganizatoriausIdAsync() is not null;
        if (n is null || (!n.Paskelbta && !organizatorius)) return Klaida(404, "Naujiena nerasta");
        return Ok(new { naujiena = Santrauka(n), galimaRedaguoti = organizatorius });
    }

    // ------------------------------------------------------------------ PA „Sukurti naujieną“
    // 1. Atidaryti naujienos kūrimo langą → 2. Pateikti naujienos kūrimo langą (naudotojo sąsaja)
    // 3. Užpildyti naujienos duomenis → 4. Patikrinti naujienos duomenis
    // alt [duomenys užpildyti teisingai] 5. Išsaugoti naujienos duomenis → 6. Pateikti sėkmės pranešimą
    //     [else] 7. Pateikti klaidos pranešimą
    [HttpPost]
    public async Task<IActionResult> PatikrintiIrIssaugotiNaujiena([FromBody] NaujienosDuomenys u)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Naujienas rašo tik organizatorius");
        var klaida = Patikrinti(u);
        if (klaida != null) return Klaida(400, klaida);
        var autorius = await db.Organizatoriai.Where(o => o.Id == organizatoriausId).Select(o => o.Naudotojas!.Vardas + " " + o.Naudotojas.Pavarde).FirstAsync();
        var n = new Naujiena
        {
            OrganizatoriausId = organizatoriausId.Value, Pavadinimas = u.Pavadinimas!.Trim(), Turinys = u.Turinys!.Trim(), Autorius = autorius,
            PaskelbimoData = Laikas.Siandien, NuotraukosNuoroda = Nuotrauka(u.NuotraukosNuoroda), Paskelbta = u.Paskelbta,
        };
        db.Naujienos.Add(n);
        await db.SaveChangesAsync();
        return Pranesimas(n.Paskelbta ? "Naujiena paskelbta" : "Naujiena išsaugota kaip juodraštis", new { n.Id }, StatusCodes.Status201Created);
    }

    // ------------------------------------------------------------------ PA „Redaguoti naujieną“
    // 1. Atidaryti naujienos redagavimą → 2. Gauti naujienos duomenis → 3. Pateikti naujienos redagavimo langą
    [HttpGet("{id:int}/redagavimas")]
    public async Task<IActionResult> AtidarytiNaujienosRedagavima(int id)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Naujienas redaguoja tik organizatorius");
        var n = await db.Naujienos.FirstOrDefaultAsync(x => x.Id == id);
        return n is null ? Klaida(404, "Naujiena nerasta") : Ok(Santrauka(n));
    }

    // opt [nori išsaugoti redaguotą naujienos formą] 4. Patvirtinti naujienos redagavimo formą →
    //     5. Patikrinti redaguotos naujienos formos duomenis
    //     alt [duomenys užpildyti teisingai] 6. Išsaugoti redaguotą naujieną → 7. Pateikti sėkmės pranešimą
    //         [else] 8. Pateikti klaidos pranešimą
    [HttpPut("{id:int}")]
    public async Task<IActionResult> PatvirtintiNaujienosRedagavimoForma(int id, [FromBody] NaujienosDuomenys u)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Naujienas redaguoja tik organizatorius");
        var n = await db.Naujienos.FirstOrDefaultAsync(x => x.Id == id);
        if (n is null) return Klaida(404, "Naujiena nerasta");
        var klaida = Patikrinti(u);
        if (klaida != null) return Klaida(400, klaida);
        n.Pavadinimas = u.Pavadinimas!.Trim();
        n.Turinys = u.Turinys!.Trim();
        n.NuotraukosNuoroda = Nuotrauka(u.NuotraukosNuoroda);
        if (!n.Paskelbta && u.Paskelbta) n.PaskelbimoData = Laikas.Siandien;
        n.Paskelbta = u.Paskelbta;
        n.AtnaujinimoData = Laikas.Siandien;
        await db.SaveChangesAsync();
        return Pranesimas("Naujiena sėkmingai atnaujinta", new { n.Id });
    }

    //     [nori palikti originalią naujienos formą] 9. Atšaukti naujienos redagavimą → 10. Pateikti atšaukimo pranešimą
    [HttpPost("{id:int}/redagavimo-atsaukimas")]
    public async Task<IActionResult> AtsauktiNaujienosRedagavima(int id)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Naujienas redaguoja tik organizatorius");
        return await db.Naujienos.AnyAsync(x => x.Id == id)
            ? Pranesimas("Redagavimas atšauktas – naujiena nepakeista")
            : Klaida(404, "Naujiena nerasta");
    }

    // ------------------------------------------------------------------ Bendros funkcijos

    private static string? Patikrinti(NaujienosDuomenys u)
    {
        var klaidos = new List<string>();
        var pav = (u.Pavadinimas ?? "").Trim();
        var tur = (u.Turinys ?? "").Trim();
        if (pav.Length is < 5 or > 150) klaidos.Add("pavadinimas turi būti 5–150 simbolių");
        if (tur.Length is < 20 or > 5000) klaidos.Add("turinys turi būti 20–5000 simbolių");
        if (!string.IsNullOrWhiteSpace(u.NuotraukosNuoroda) &&
            !(Uri.TryCreate(u.NuotraukosNuoroda.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
            klaidos.Add("nuotraukos nuoroda turi būti http(s) adresas");
        return klaidos.Count == 0 ? null : "Duomenys užpildyti neteisingai: " + string.Join("; ", klaidos) + ".";
    }

    private static string? Nuotrauka(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static object Santrauka(Naujiena n) => new
    {
        n.Id, n.Pavadinimas, n.Turinys, n.Autorius, paskelbimoData = Laikas.Tekstu(n.PaskelbimoData),
        atnaujinimoData = Laikas.Tekstu(n.AtnaujinimoData), n.NuotraukosNuoroda, n.Paskelbta,
    };
}
