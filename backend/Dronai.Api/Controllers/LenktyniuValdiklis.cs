using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Lenktynių valdiklis – PA „Sukurti lenktynes“ (2.7 pav.) ir „Redaguoti lenktynių duomenis“ (2.8 pav.),
/// analizės diagramos 3.6 ir 3.7 pav. Naudoja esybes Lenktynės, Trasa, Organizatorius, Registracija, Priminimas.
/// Langai: Lenktynių kūrimo langas, Organizuojamų lenktynių sąrašo langas, Lenktynių redagavimo langas.
/// </summary>
[Route("api/lenktynes")]
public class LenktyniuValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    public record LenktyniuDuomenys(string? Pavadinimas, string? Data, string? PradziosLaikas, int TrasaId, int MaksDalyviuSkaicius,
        string? RegistracijosPabaiga, string? Aprasymas, bool Reitingines = true, string? DronoKategorija = null);

    public record PakeistiDuomenys(string? Data, string? PradziosLaikas, int TrasaId, int MaksDalyviuSkaicius, string? Aprasymas);

    private static readonly string[] Redaguojamos = [LenktyniuBusena.Planuojamos, LenktyniuBusena.Patvirtintos, LenktyniuBusena.Atidetos];

    // ------------------------------------------------------------------ PA „Sukurti lenktynes“

    // 1. Atidaryti lenktynių kūrimo langą → 2. Gauti aktyvių trasų sąrašą → 3. Pateikti kūrimo formą su trasų sąrašu
    [HttpGet("kurimas")]
    public async Task<IActionResult> GautiAktyviuTrasuSarasa()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Lenktynes kuria tik organizatorius");
        var trasos = await db.Trasos.Where(t => t.Busena == TrasosBusena.Aktyvi).OrderBy(t => t.Pavadinimas).ToListAsync();
        var sezonas = await ReitingoSkaiciavimoValdiklis.AktyvusSezonasAsync(db);
        return Ok(new
        {
            trasos = trasos.Select(t => new { t.Id, t.Pavadinimas, t.Vieta, darboPradzia = Laikas.Tekstu(t.DarboPradzia), darboPabaiga = Laikas.Tekstu(t.DarboPabaiga) }),
            kategorijos = DronoKategorija.Visos,
            sezonas = sezonas is null ? null : new { sezonas.Pavadinimas, nuo = Laikas.Tekstu(sezonas.PradziosData), iki = Laikas.Tekstu(sezonas.PabaigosData) },
        });
    }

    // 4. Pateikti lenktynių duomenis (pavadinimas, data, pradžios laikas, trasa, maks. dalyvių skaičius, registracijos pabaiga)
    // opt [organizatorius nori pridėti aprašymą] 5. Įvesti lenktynių aprašymą
    // 6. Pateikti lenktynių kūrimo formą → 7. Tikrinti, ar trasa laisva pasirinktu laiku
    // alt [trasa laisva pasirinktu laiku] 8. Išsaugoti lenktynes (būsena „Planuojamos“) → 9. „Lenktynės sėkmingai sukurtos“
    //     [trasa užimta pasirinktu laiku] 10. Klaida „Trasa pasirinktu laiku užimta“
    [HttpPost]
    public async Task<IActionResult> PateiktiLenktyniuKurimoForma([FromBody] LenktyniuDuomenys u)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Lenktynes kuria tik organizatorius");

        var pavadinimas = (u.Pavadinimas ?? "").Trim();
        if (pavadinimas.Length is < 3 or > 150) return Klaida(400, "Pavadinimas turi būti 3–150 simbolių");
        if (!Laikas.BandytiData(u.Data, out var data)) return Klaida(400, "Neteisinga lenktynių data");
        if (!Laikas.BandytiLaika(u.PradziosLaikas, out var pradzia)) return Klaida(400, "Neteisingas pradžios laikas");
        if (!Laikas.BandytiData(u.RegistracijosPabaiga, out var regPabaiga)) return Klaida(400, "Neteisinga registracijos pabaigos data");
        if (data <= Laikas.Siandien) return Klaida(400, "Lenktynių data turi būti ateityje");
        if (regPabaiga < Laikas.Siandien || regPabaiga > data) return Klaida(400, "Registracijos pabaiga turi būti tarp šiandienos ir lenktynių datos");
        if (u.MaksDalyviuSkaicius is < 2 or > 64) return Klaida(400, "Maksimalus dalyvių skaičius turi būti nuo 2 iki 64");
        var aprasymas = string.IsNullOrWhiteSpace(u.Aprasymas) ? null : u.Aprasymas.Trim();
        if (aprasymas?.Length > 2000) return Klaida(400, "Aprašymas negali būti ilgesnis nei 2000 simbolių");
        var kategorija = u.DronoKategorija ?? DronoKategorija.PenkiuColiu;
        if (!DronoKategorija.Visos.Contains(kategorija)) return Klaida(400, "Neteisinga drono kategorija");

        var trasa = await db.Trasos.FirstOrDefaultAsync(t => t.Id == u.TrasaId && t.Busena == TrasosBusena.Aktyvi);
        if (trasa is null) return Klaida(400, "Pasirinkite aktyvią trasą");
        if (pradzia < trasa.DarboPradzia || pradzia >= trasa.DarboPabaiga)
            return Klaida(400, $"Pradžios laikas turi būti trasos darbo valandomis ({Laikas.Tekstu(trasa.DarboPradzia)}–{Laikas.Tekstu(trasa.DarboPabaiga)})");
        var sezonas = await db.Sezonai.FirstOrDefaultAsync(s => s.Busena == SezonoBusena.Aktyvus && s.PradziosData <= data && s.PabaigosData >= data);
        if (sezonas is null) return Klaida(400, "Pasirinkta data nepatenka į aktyvų sezoną");

        // 7. Tikrinti, ar trasa laisva pasirinktu laiku
        if (!await TrasaLaisvaAsync(db, trasa.Id, data, pradzia, null)) return Klaida(409, "Trasa pasirinktu laiku užimta");

        // 8. Išsaugoti lenktynes (būsena „Planuojamos“)
        var l = new Lenktynes
        {
            TrasosId = trasa.Id, SezonoId = sezonas.Id, OrganizatoriausId = organizatoriausId.Value, Pavadinimas = pavadinimas,
            Data = data, PradziosLaikas = pradzia, RegistracijosPabaiga = regPabaiga, MaksDalyviuSkaicius = u.MaksDalyviuSkaicius,
            Aprasymas = aprasymas, Reitingines = u.Reitingines, DronoKategorija = kategorija, Busena = LenktyniuBusena.Planuojamos,
        };
        db.Lenktynes.Add(l);
        await db.SaveChangesAsync();
        return Pranesimas("Lenktynės sėkmingai sukurtos", new { l.Id, l.Pavadinimas, l.Busena }, StatusCodes.Status201Created);
    }

    // ------------------------------------------------------------------ PA „Redaguoti lenktynių duomenis“

    // 1. Atidaryti organizuojamų lenktynių sąrašą → 2. Gauti organizatoriaus lenktynes → 3. Pateikti lenktynių sąrašą
    [HttpGet("organizuojamos")]
    public async Task<IActionResult> GautiOrganizatoriausLenktynes()
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return NeraTeisiu("Organizuojamas lenktynes mato tik organizatorius");
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.Registracijos)
            .Where(l => l.OrganizatoriausId == organizatoriausId && l.Busena != LenktyniuBusena.Atsauktos)
            .OrderByDescending(l => l.Data).ToListAsync();
        return Ok(lenktynes.Select(l => new
        {
            l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), laikas = Laikas.Tekstu(l.PradziosLaikas), trasa = l.Trasa!.Pavadinimas,
            l.Busena, dalyviu = l.Registracijos.Count(r => r.Busena == RegistracijosBusena.Uzregistruota), maks = l.MaksDalyviuSkaicius,
            redaguojamos = Redaguojamos.Contains(l.Busena),
        }));
    }

    // 4. Pasirinkti lenktynes → 5. Tikrinti lenktynių būseną
    // alt [būsena „Planuojamos“, „Patvirtintos“, „Atidėtos“] 6. Pateikti redagavimo formą su duomenimis
    //     [būsena „Vyksta“ arba „Įvykusios“]               13. Klaida „Vykstančių ar įvykusių lenktynių redaguoti negalima“
    [HttpGet("{id:int}/redagavimas")]
    public async Task<IActionResult> TikrintiLenktyniuBusena(int id)
    {
        var (l, klaida) = await ManoLenktynes(id);
        if (klaida != null) return klaida;
        if (!Redaguojamos.Contains(l!.Busena)) return Klaida(409, "Vykstančių ar įvykusių lenktynių redaguoti negalima");
        var trasos = await db.Trasos.Where(t => t.Busena == TrasosBusena.Aktyvi || t.Id == l.TrasosId).OrderBy(t => t.Pavadinimas).ToListAsync();
        return Ok(new
        {
            l.Id, l.Pavadinimas, l.Busena, data = Laikas.Tekstu(l.Data), pradziosLaikas = Laikas.Tekstu(l.PradziosLaikas), trasaId = l.TrasosId,
            l.MaksDalyviuSkaicius, l.Aprasymas, registracijosPabaiga = Laikas.Tekstu(l.RegistracijosPabaiga),
            dalyviu = l.Registracijos.Count(r => r.Busena == RegistracijosBusena.Uzregistruota),
            trasos = trasos.Select(t => new { t.Id, t.Pavadinimas, t.Busena, darboPradzia = Laikas.Tekstu(t.DarboPradzia), darboPabaiga = Laikas.Tekstu(t.DarboPabaiga) }),
        });
    }

    // 7. Pateikti pakeistus duomenis (data, pradžios laikas, trasa, maks. dalyvių skaičius, aprašymas) →
    // 8. Tikrinti, ar trasa nauju laiku laisva
    // alt [trasa laisva] 9. Išsaugoti atnaujintus duomenis → 10. Išsaugoti pranešimą užsiregistravusiems pilotams →
    //                    11. Pranešimas „Lenktynių duomenys atnaujinti“
    //     [trasa nauju laiku užimta] 12. Klaida „Trasa pasirinktu laiku užimta“
    [HttpPut("{id:int}")]
    public async Task<IActionResult> PateiktiPakeistusDuomenis(int id, [FromBody] PakeistiDuomenys u)
    {
        var (l, klaida) = await ManoLenktynes(id);
        if (klaida != null) return klaida;
        if (!Redaguojamos.Contains(l!.Busena)) return Klaida(409, "Vykstančių ar įvykusių lenktynių redaguoti negalima");

        if (!Laikas.BandytiData(u.Data, out var data)) return Klaida(400, "Neteisinga lenktynių data");
        if (!Laikas.BandytiLaika(u.PradziosLaikas, out var pradzia)) return Klaida(400, "Neteisingas pradžios laikas");
        if (data < Laikas.Siandien) return Klaida(400, "Lenktynių data negali būti praeityje");
        var dalyviu = l.Registracijos.Count(r => r.Busena == RegistracijosBusena.Uzregistruota);
        if (u.MaksDalyviuSkaicius < Math.Max(2, dalyviu) || u.MaksDalyviuSkaicius > 64)
            return Klaida(400, $"Maksimalus dalyvių skaičius turi būti nuo {Math.Max(2, dalyviu)} iki 64 (jau užsiregistravo {dalyviu})");
        var aprasymas = string.IsNullOrWhiteSpace(u.Aprasymas) ? null : u.Aprasymas.Trim();
        if (aprasymas?.Length > 2000) return Klaida(400, "Aprašymas negali būti ilgesnis nei 2000 simbolių");
        var trasa = await db.Trasos.FirstOrDefaultAsync(t => t.Id == u.TrasaId);
        if (trasa is null || (trasa.Busena != TrasosBusena.Aktyvi && trasa.Id != l.TrasosId)) return Klaida(400, "Pasirinkite aktyvią trasą");
        if (pradzia < trasa.DarboPradzia || pradzia >= trasa.DarboPabaiga)
            return Klaida(400, $"Pradžios laikas turi būti trasos darbo valandomis ({Laikas.Tekstu(trasa.DarboPradzia)}–{Laikas.Tekstu(trasa.DarboPabaiga)})");
        if (data < l.Sezonas!.PradziosData || data > l.Sezonas.PabaigosData)
            return Klaida(400, $"Nauja data turi patekti į sezoną „{l.Sezonas.Pavadinimas}“");

        // 8. Tikrinti, ar trasa nauju laiku laisva
        if (!await TrasaLaisvaAsync(db, trasa.Id, data, pradzia, l.Id)) return Klaida(409, "Trasa pasirinktu laiku užimta");

        // 9. Išsaugoti atnaujintus duomenis
        var pakeitimai = new List<string>();
        if (l.Data != data) pakeitimai.Add($"data – {Laikas.Tekstu(data)}");
        if (l.PradziosLaikas != pradzia) pakeitimai.Add($"pradžia – {Laikas.Tekstu(pradzia)}");
        if (l.TrasosId != trasa.Id) pakeitimai.Add($"trasa – {trasa.Pavadinimas}");
        l.Data = data;
        l.PradziosLaikas = pradzia;
        l.TrasosId = trasa.Id;
        l.MaksDalyviuSkaicius = u.MaksDalyviuSkaicius;
        l.Aprasymas = aprasymas;
        if (l.RegistracijosPabaiga > data) l.RegistracijosPabaiga = data;

        // 10. Išsaugoti pranešimą užsiregistravusiems pilotams
        var tekstas = $"Lenktynių „{l.Pavadinimas}“ duomenys atnaujinti" + (pakeitimai.Count > 0 ? ": " + string.Join(", ", pakeitimai) + "." : ".");
        foreach (var r in l.Registracijos.Where(r => r.Busena == RegistracijosBusena.Uzregistruota))
            db.Priminimai.Add(new Priminimas
            {
                PilotoId = r.PilotoId, LenktyniuId = l.Id, Turinys = tekstas, Budas = PriminimoBudas.Svetaineje,
                SiuntimoLaikas = Laikas.Dabar, Issiustas = true, SukurimoData = Laikas.Siandien,
            });
        await db.SaveChangesAsync();
        return Pranesimas("Lenktynių duomenys atnaujinti", new { l.Id, pranesimuPilotams = dalyviu });
    }

    // ------------------------------------------------------------------ Bendros funkcijos

    private async Task<(Lenktynes?, IActionResult?)> ManoLenktynes(int id)
    {
        var organizatoriausId = await naudotojas.OrganizatoriausIdAsync();
        if (organizatoriausId is null) return (null, NeraTeisiu("Lenktynes redaguoja tik organizatorius"));
        var l = await db.Lenktynes.Include(x => x.Registracijos).Include(x => x.Sezonas).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return (null, Klaida(404, "Lenktynės nerastos"));
        if (l.OrganizatoriausId != organizatoriausId) return (null, NeraTeisiu("Galite redaguoti tik savo organizuojamas lenktynes"));
        return (l, null);
    }

    /// <summary>
    /// Trasa laisva, jei tą dieną joje nėra kitų (neatšauktų) lenktynių – lenktynės užima trasą nuo pradžios iki darbo pabaigos –
    /// ir nėra patvirtintų treniruočių rezervacijų, kurios baigiasi po lenktynių pradžios.
    /// </summary>
    public static async Task<bool> TrasaLaisvaAsync(DronaiDbContext db, int trasaId, DateOnly data, TimeOnly pradzia, int? isskyrusLenktyniuId)
    {
        if (await db.Lenktynes.AnyAsync(l => l.TrasosId == trasaId && l.Data == data && l.Busena != LenktyniuBusena.Atsauktos &&
                                             (isskyrusLenktyniuId == null || l.Id != isskyrusLenktyniuId)))
            return false;
        var rezervacijos = await db.TreniruociuRezervacijos
            .Where(r => r.TrasosId == trasaId && r.Data == data && r.Busena == RezervacijosBusena.Patvirtinta).ToListAsync();
        var nuo = Laikas.Minutes(pradzia);
        return !rezervacijos.Any(r => Laikas.Minutes(r.PradziosLaikas) + r.TrukmeMinutemis > nuo);
    }
}
