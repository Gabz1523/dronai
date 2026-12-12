using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Trasos užimtumo valdiklis – PA „Peržiūrėti trasos užimtumą“ (2.24 pav. sekų diagrama).
/// Naudoja esybes Trasa ir Treniruotės rezervacija. Pasirinkus laisvą laiko tarpsnį, naudotojo sąsaja
/// atveria „Treniruočių rezervavimo langą“ – PA „Rezervuoti treniruočių laiką trasoje“ išplečia (extend) šį PA.
/// </summary>
[Route("api/trasos-uzimtumas")]
public class TrasosUzimtumoValdiklis(DronaiDbContext db) : ValdiklioPagrindas
{
    private const int DidziausiasLaikotarpis = 14; // dienų

    // 1–3. Atidaryti trasos užimtumo langą → Gauti trasų sąrašą → Pateikti trasų sąrašą
    [HttpGet("trasos")]
    public async Task<IActionResult> GautiTrasuSarasa()
    {
        var trasos = await db.Trasos.OrderBy(t => t.Pavadinimas).ToListAsync();
        return Ok(trasos.Select(t => new
        {
            t.Id, t.Pavadinimas, t.Vieta, t.Busena,
            darboPradzia = Laikas.Tekstu(t.DarboPradzia),
            darboPabaiga = Laikas.Tekstu(t.DarboPabaiga),
        }));
    }

    // 4. Pasirinkti trasą ir laikotarpį (trasa, data nuo, data iki) → 5. Tikrinti trasos būseną
    // alt [trasos būsena „Aktyvi“] 6. Gauti pasirinkto laikotarpio rezervacijas → 7. Sudaryti užimtumo kalendorių
    //                              pagal trasos darbo valandas → 8. Pateikti užimtumo kalendorių
    //     [trasa uždaryta arba remontuojama] 11. Pranešimas „Trasa pasirinktu laikotarpiu neprieinama“
    [HttpGet]
    public async Task<IActionResult> GautiUzimtuma([FromQuery] int trasaId, [FromQuery] string nuo, [FromQuery] string iki)
    {
        if (!Laikas.BandytiData(nuo, out var dataNuo) || !Laikas.BandytiData(iki, out var dataIki))
            return Klaida(400, "Neteisingas laikotarpis");
        if (dataIki < dataNuo) return Klaida(400, "Data iki negali būti ankstesnė nei data nuo");
        if (dataIki.DayNumber - dataNuo.DayNumber + 1 > DidziausiasLaikotarpis)
            return Klaida(400, $"Laikotarpis negali būti ilgesnis nei {DidziausiasLaikotarpis} dienų");

        var trasa = await db.Trasos.FindAsync(trasaId);
        if (trasa is null) return Klaida(404, "Trasa nerasta");

        if (trasa.Busena != TrasosBusena.Aktyvi)
            return Klaida(409, "Trasa pasirinktu laikotarpiu neprieinama");

        var rezervacijos = await GautiPasirinktoLaikotarpioRezervacijas(trasa.Id, dataNuo, dataIki);
        var kalendorius = SudarytiUzimtumoKalendoriu(trasa, dataNuo, dataIki, rezervacijos);

        return Ok(new
        {
            trasa = new { trasa.Id, trasa.Pavadinimas, trasa.Vieta, darboPradzia = Laikas.Tekstu(trasa.DarboPradzia), darboPabaiga = Laikas.Tekstu(trasa.DarboPabaiga) },
            nuo = Laikas.Tekstu(dataNuo),
            iki = Laikas.Tekstu(dataIki),
            dienos = kalendorius,
        });
    }

    private Task<List<TreniruotesRezervacija>> GautiPasirinktoLaikotarpioRezervacijas(int trasosId, DateOnly nuo, DateOnly iki) =>
        db.TreniruociuRezervacijos
            .Where(r => r.TrasosId == trasosId && r.Data >= nuo && r.Data <= iki && r.Busena == RezervacijosBusena.Patvirtinta)
            .ToListAsync();

    /// <summary>Kiekviena laikotarpio diena suskirstoma valandos tarpsniais nuo darbo pradžios iki pabaigos.</summary>
    private static List<object> SudarytiUzimtumoKalendoriu(Trasa trasa, DateOnly nuo, DateOnly iki, List<TreniruotesRezervacija> rezervacijos)
    {
        var siandien = Laikas.Siandien;
        var dabar = Laikas.Minutes(Laikas.DabartinisLaikas);
        var pradzia = Laikas.Minutes(trasa.DarboPradzia);
        var pabaiga = Laikas.Minutes(trasa.DarboPabaiga);
        var dienos = new List<object>();

        for (var d = nuo; d <= iki; d = d.AddDays(1))
        {
            var dienosRez = rezervacijos.Where(r => r.Data == d).ToList();
            var tarpsniai = new List<object>();
            for (var m = pradzia; m < pabaiga; m += 60)
            {
                var galas = Math.Min(m + 60, pabaiga);
                var uzimtas = dienosRez.Any(r => Laikas.Minutes(r.PradziosLaikas) < galas && Laikas.Minutes(r.PabaigosLaikas) > m);
                var praejes = d < siandien || (d == siandien && m < dabar);
                tarpsniai.Add(new
                {
                    nuo = Laikas.Tekstu(Laikas.IsMinuciu(m)),
                    iki = Laikas.Tekstu(Laikas.IsMinuciu(galas)),
                    busena = uzimtas ? "užimtas" : praejes ? "praėjęs" : "laisvas",
                });
            }
            dienos.Add(new { data = Laikas.Tekstu(d), tarpsniai });
        }
        return dienos;
    }
}
