using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Naujienlaiškio valdiklis – PA „Prenumeruoti naujienlaiškį“ (2.21 pav.) ir „Sukurti naujienlaiškį“ (2.22 pav.),
/// analizės diagramos 3.20 ir 3.21 pav. Naudoja esybes Prisijungęs naudotojas, Naujiena, Naujienlaiškis ir «boundary»
/// Laiško šabloną (El. pašto serveris). Langai: Naujienlaiškio prenumeratos langas, Naujienlaiškio kūrimo langas.
/// </summary>
[Route("api/naujienlaiskis")]
public class NaujienlaiskioValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, ElPastoSasaja elPastas) : ValdiklioPagrindas
{
    public record PrenumeratosNustatymai(bool Prenumeruoti);
    public record NaujienlaiskioDuomenys(int NaujienosId, string? Tema, string? Turinys);

    // ------------------------------------------------------------------ PA „Prenumeruoti naujienlaiškį“
    // 1. Paspausti naujienlaiškio mygtuką → 2. Pateikti naujienlaiškio prenumeratos langą
    [HttpGet("prenumerata")]
    public async Task<IActionResult> PateiktiPrenumeratosLanga()
    {
        if (naudotojas.NaudotojoId is not int id) return Prisijunkite();
        var n = await db.Naudotojai.FirstAsync(x => x.Id == id);
        var paskutinis = await db.Naujienlaiskiai.OrderByDescending(x => x.IssiuntimoLaikas).FirstOrDefaultAsync();
        return Ok(new
        {
            n.ElPastas, prenumeruoja = n.NaujienlaiskioPrenumerata,
            paskutinis = paskutinis is null ? null : new { paskutinis.Tema, issiusta = Laikas.Tekstu(paskutinis.IssiuntimoLaikas) },
        });
    }

    // 3. Pasirinkti prenumeratos nustatymus → 4. Išsaugoti prenumeratos nustatymus → 5. Pateikti patvirtinimą apie pasirinkimą
    [HttpPost("prenumerata")]
    public async Task<IActionResult> IssaugotiPrenumeratosNustatymus([FromBody] PrenumeratosNustatymai u)
    {
        if (naudotojas.NaudotojoId is not int id) return Prisijunkite();
        var n = await db.Naudotojai.FirstAsync(x => x.Id == id);
        n.NaujienlaiskioPrenumerata = u.Prenumeruoti;
        await db.SaveChangesAsync();
        return Pranesimas(u.Prenumeruoti
            ? $"Prenumerata įjungta – naujienlaiškius gausite adresu {n.ElPastas}"
            : "Prenumerata išjungta – naujienlaiškių nebegausite");
    }

    // ------------------------------------------------------------------ PA „Sukurti naujienlaiškį“
    // 1. Atidaryti naujienlaiškio kūrimo langą → 2. Pateikti naujienlaiškio kūrimo langą
    [HttpGet("kurimas")]
    public async Task<IActionResult> PateiktiKurimoLanga()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Naujienlaiškius kuria tik organizatorius");
        var naujienos = await db.Naujienos.Where(n => n.Paskelbta).OrderByDescending(n => n.PaskelbimoData).Take(15)
            .Select(n => new { n.Id, n.Pavadinimas, n.PaskelbimoData }).ToListAsync();
        var prenumeratoriu = await db.Naudotojai.CountAsync(n => n.NaujienlaiskioPrenumerata && n.Aktyvus);
        var issiusti = await db.Naujienlaiskiai.Include(n => n.Gavejai).OrderByDescending(n => n.IssiuntimoLaikas).Take(5).ToListAsync();
        return Ok(new
        {
            naujienos = naujienos.Select(n => new { n.Id, n.Pavadinimas, data = Laikas.Tekstu(n.PaskelbimoData) }), prenumeratoriu,
            issiusti = issiusti.Select(n => new { n.Id, n.Tema, issiusta = Laikas.Tekstu(n.IssiuntimoLaikas), gaveju = n.Gavejai.Count }),
        });
    }

    // 3. Užpildyti naujienlaiškio duomenis → 4. Patikrinti naujienlaiškio duomenis
    // alt [duomenys užpildyti teisingai] 5. Išsaugoti naujienlaiškio duomenis → 6. Išsiųsti naujienlaiškį prenumeratoriams
    //                                    (El. pašto serveris) → 7. Pateikti sėkmės pranešimą
    //     [else] 8. Pateikti klaidos pranešimą
    [HttpPost]
    public async Task<IActionResult> PatikrintiNaujienlaiskioDuomenis([FromBody] NaujienlaiskioDuomenys u)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Naujienlaiškius kuria tik organizatorius");
        var tema = (u.Tema ?? "").Trim();
        var turinys = (u.Turinys ?? "").Trim();
        var naujiena = await db.Naujienos.FirstOrDefaultAsync(n => n.Id == u.NaujienosId && n.Paskelbta);
        var klaidos = new List<string>();
        if (naujiena is null) klaidos.Add("pasirinkite paskelbtą naujieną");
        if (tema.Length is < 5 or > 150) klaidos.Add("tema turi būti 5–150 simbolių");
        if (turinys.Length is < 20 or > 5000) klaidos.Add("turinys turi būti 20–5000 simbolių");
        if (klaidos.Count > 0) return Klaida(400, "Duomenys užpildyti neteisingai: " + string.Join("; ", klaidos) + ".");

        var prenumeratoriai = await db.Naudotojai.Where(n => n.NaujienlaiskioPrenumerata && n.Aktyvus).ToListAsync();
        if (prenumeratoriai.Count == 0) return Klaida(409, "Naujienlaiškio prenumeratorių nėra");

        // 5. Išsaugoti naujienlaiškio duomenis (kartu – gavėjai)
        var laiskas = new Naujienlaiskis
        {
            NaujienosId = naujiena!.Id, Tema = tema, Turinys = turinys, IssiuntimoLaikas = Laikas.Dabar,
            Gavejai = prenumeratoriai.Select(p => new NaujienlaiskioGavejas { NaudotojoId = p.Id }).ToList(),
        };
        db.Naujienlaiskiai.Add(laiskas);
        await db.SaveChangesAsync();

        // 6. Išsiųsti naujienlaiškį prenumeratoriams
        var sablonas = LaiskoSablonas.Naujienlaiskis(laiskas, naujiena);
        foreach (var p in prenumeratoriai) await elPastas.SiustiLaiskaAsync(p.ElPastas, sablonas.Tema, sablonas.Turinys);
        return Pranesimas($"Naujienlaiškis išsiųstas {prenumeratoriai.Count} prenumeratoriams", new { laiskas.Id, gaveju = prenumeratoriai.Count },
            StatusCodes.Status201Created);
    }
}
