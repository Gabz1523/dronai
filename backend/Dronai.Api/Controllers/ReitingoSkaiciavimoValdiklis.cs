using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Reitingo skaičiavimo valdiklis – PA „Suskaičiuoti reitingą“ (2.17 pav. sekų diagrama, 3.16 pav. analizės diagrama).
/// Naudoja esybes Lenktynės, Rezultatas, Reitingas, Sezonas (ir Pasiekimas ženkliukams).
/// Langai: Reitingo perskaičiavimo langas, Reitingo peržiūros langas.
/// Sezono reitingo tvarką naudoja ir Bendros statistikos skaičiavimo bei Prizų fondo valdikliai.
/// </summary>
[Route("api/reitingas")]
public class ReitingoSkaiciavimoValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas) : ValdiklioPagrindas
{
    /// <summary>Taškai už užimtą vietą reitinginėse lenktynėse (1–10 vieta).</summary>
    public static readonly int[] TaskaiUzVieta = [25, 18, 15, 12, 10, 8, 6, 4, 2, 1];
    public static int TaskaiUz(int? vieta) => vieta is int v && v >= 1 && v <= TaskaiUzVieta.Length ? TaskaiUzVieta[v - 1] : 0;

    public record ReitingoEilute(int Vieta, int PilotoId, string Slapyvardis, string Regionas, int Taskai, int Pokytis,
        int Dalyvauta, int Laimeta, double? GeriausiasRatas);

    public record PerskaiciavimoSprendimas(bool Patvirtinti);

    // ------------------------------------------------------------------ PA „Suskaičiuoti reitingą“

    // 1. Atidaro reitingo perskaičiavimo langą → 2. Siunčia pasirinkimą perskaičiuoti reitingą
    [HttpGet("perskaiciavimas")]
    public async Task<IActionResult> AtidarytiReitingoPerskaiciavima()
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Reitingą perskaičiuoja tik organizatorius");
        var lenktynes = await db.Lenktynes.Include(l => l.Trasa).Include(l => l.Sezonas)
            .Include(l => l.Registracijos).ThenInclude(r => r.Rezultatas)
            .Include(l => l.Registracijos).ThenInclude(r => r.Pilotas)
            .Where(l => l.Registracijos.Any(r => r.Rezultatas != null && r.Rezultatas.Busena == RezultatoBusena.LaukiaPatvirtinimo))
            .OrderBy(l => l.Data).ToListAsync();
        return Ok(lenktynes.Select(l => new
        {
            l.Id, l.Pavadinimas, data = Laikas.Tekstu(l.Data), trasa = l.Trasa!.Pavadinimas, sezonas = l.Sezonas!.Pavadinimas,
            l.Reitingines, kategorija = l.DronoKategorija,
            rezultatai = l.Registracijos.Where(r => r.Rezultatas?.Busena == RezultatoBusena.LaukiaPatvirtinimo)
                .OrderBy(r => r.Rezultatas!.UzimtaVieta ?? int.MaxValue)
                .Select(r => new
                {
                    pilotas = r.Pilotas!.Slapyvardis, vieta = r.Rezultatas!.UzimtaVieta,
                    geriausiasRatas = r.Rezultatas.GeriausiasRatoLaikas, bendrasLaikas = r.Rezultatas.BendrasLaikas,
                    taskai = l.Reitingines ? TaskaiUz(r.Rezultatas.UzimtaVieta) : 0,
                }),
        }));
    }

    // alt [varžybos reitinginės]   3. Pasirenka patvirtinti reitingo perskaičiavimą →
    //       4. Apskaičiuoja naują reitingą pagal senus ir naujus duomenis → 5. Atnaujina pilotų reitingo lenteles →
    //       6. Suteikia pasiekimų ženkliukus nusipelniusiems pilotams →
    //       7. Grąžina žinutę, kad reitingai perskaičiuoti, ir pokyčių lentelę
    //     [varžybos nereitinginės] 8. Pasirenka atšaukti reitingo perskaičiavimą → 9. Grąžina žinutę, kad reitingas neatnaujintas
    [HttpPost("{lenktyniuId:int}/perskaiciavimas")]
    public async Task<IActionResult> PriimtiPerskaiciavimoSprendima(int lenktyniuId, [FromBody] PerskaiciavimoSprendimas u)
    {
        if (await naudotojas.OrganizatoriausIdAsync() is null) return NeraTeisiu("Reitingą perskaičiuoja tik organizatorius");
        var l = await db.Lenktynes.Include(x => x.Sezonas)
            .Include(x => x.Registracijos).ThenInclude(r => r.Rezultatas)
            .Include(x => x.Registracijos).ThenInclude(r => r.Pilotas)
            .FirstOrDefaultAsync(x => x.Id == lenktyniuId);
        if (l is null) return Klaida(404, "Lenktynės nerastos");
        var laukiantys = l.Registracijos.Where(r => r.Rezultatas?.Busena == RezultatoBusena.LaukiaPatvirtinimo)
            .OrderBy(r => r.Rezultatas!.UzimtaVieta ?? int.MaxValue).ToList();
        if (laukiantys.Count == 0) return Klaida(409, "Šių lenktynių rezultatai jau apdoroti");

        if (!u.Patvirtinti)
        {
            // 8–9. Atšaukus nereitinginių varžybų perskaičiavimą rezultatai patvirtinami be taškų – reitingas nekinta
            if (!l.Reitingines)
            {
                foreach (var r in laukiantys) { r.Rezultatas!.Busena = RezultatoBusena.Patvirtintas; r.Rezultatas.Taskai = 0; }
                await db.SaveChangesAsync();
            }
            return Pranesimas("Reitingas neatnaujintas");
        }
        if (!l.Reitingines)
            return Klaida(409, "Varžybos nereitinginės – jų rezultatai reitingo neįtakoja, perskaičiavimą galima tik atšaukti");

        // 4. Apskaičiuoja naują reitingą pagal senus ir naujus duomenis
        var reitingai = await db.Reitingai.Include(r => r.Pilotas)
            .Where(r => r.SezonoId == l.SezonoId && r.Kategorija == l.DronoKategorija).ToListAsync();
        var ratai = await GeriausiRataiAsync(db, l.SezonoId, l.DronoKategorija);
        var senaTvarka = Surikiuoti(reitingai.Select(r => Suma(r)), ratai).ToDictionary(e => e.PilotoId, e => e.Vieta);
        var senasTaskai = reitingai.ToDictionary(r => r.PilotoId, r => r.Taskai);

        foreach (var reg in laukiantys)
        {
            var rez = reg.Rezultatas!;
            rez.Taskai = TaskaiUz(rez.UzimtaVieta);
            rez.Busena = RezultatoBusena.Patvirtintas;
            var reitingas = reitingai.FirstOrDefault(r => r.PilotoId == reg.PilotoId);
            if (reitingas is null)
            {
                reitingas = new Reitingas { PilotoId = reg.PilotoId, Pilotas = reg.Pilotas, SezonoId = l.SezonoId, Kategorija = l.DronoKategorija };
                db.Reitingai.Add(reitingas);
                reitingai.Add(reitingas);
            }
            reitingas.Taskai += rez.Taskai ?? 0;
            reitingas.DalyvautaLenktyniu += 1;
            if (rez.UzimtaVieta == 1) reitingas.LaimetaLenktyniu += 1;
            if (!ratai.TryGetValue(reg.PilotoId, out var r0) || rez.GeriausiasRatoLaikas < r0) ratai[reg.PilotoId] = rez.GeriausiasRatoLaikas;
        }

        // 5. Atnaujina pilotų reitingo lenteles (vieta ir pokytis)
        var naujaTvarka = Surikiuoti(reitingai.Select(r => Suma(r)), ratai);
        foreach (var e in naujaTvarka)
        {
            var r = reitingai.First(x => x.PilotoId == e.PilotoId);
            r.Vieta = e.Vieta;
            r.Pokytis = senaTvarka.TryGetValue(e.PilotoId, out var sena) ? sena - e.Vieta : 0;
        }

        // 6. Suteikia pasiekimų ženkliukus nusipelniusiems pilotams
        var suteikti = await SuteiktiPasiekimusAsync(laukiantys);
        await db.SaveChangesAsync();

        // 7. Pokyčių lentelė
        var pokyciai = naujaTvarka.Select(e =>
        {
            var gauta = laukiantys.FirstOrDefault(x => x.PilotoId == e.PilotoId)?.Rezultatas?.Taskai;
            return new
            {
                e.Vieta, pilotas = e.Slapyvardis, taskaiPries = senasTaskai.GetValueOrDefault(e.PilotoId), gauta = gauta ?? 0,
                taskaiPo = e.Taskai, vietaPries = senaTvarka.TryGetValue(e.PilotoId, out var v) ? v : (int?)null,
                pokytis = reitingai.First(x => x.PilotoId == e.PilotoId).Pokytis,
            };
        });
        return Pranesimas("Reitingai perskaičiuoti", new
        {
            sezonoId = l.SezonoId, sezonas = l.Sezonas!.Pavadinimas, kategorija = l.DronoKategorija, lenktynes = l.Pavadinimas,
            pokyciai, pasiekimai = suteikti,
        });
    }

    // ------------------------------------------------------------------ Reitingo peržiūros langas

    [HttpGet("perziura")]
    public async Task<IActionResult> PerziuretiReitinga([FromQuery] int? sezonoId, [FromQuery] string? kategorija)
    {
        var sezonai = await db.Sezonai.OrderByDescending(s => s.PradziosData).ToListAsync();
        var sezonas = sezonoId is int id ? sezonai.FirstOrDefault(s => s.Id == id) : sezonai.FirstOrDefault(s => s.Busena == SezonoBusena.Aktyvus) ?? sezonai.FirstOrDefault();
        if (sezonas is null) return Klaida(404, "Sezonas nerastas");
        kategorija ??= DronoKategorija.PenkiuColiu;
        var eiles = await SezonoReitingasAsync(db, sezonas.Id, kategorija);
        return Ok(new
        {
            sezonas = new { sezonas.Id, sezonas.Pavadinimas, sezonas.Busena }, kategorija,
            sezonai = sezonai.Select(s => new { s.Id, s.Pavadinimas }), kategorijos = DronoKategorija.Visos,
            reitingas = eiles,
        });
    }

    // ------------------------------------------------------------------ Bendros funkcijos

    public static Task<Sezonas?> AktyvusSezonasAsync(DronaiDbContext db) =>
        db.Sezonai.Where(s => s.Busena == SezonoBusena.Aktyvus).OrderByDescending(s => s.PradziosData).FirstOrDefaultAsync();

    /// <summary>Sezono reitingas (kategorija null – visų kategorijų taškų suma, naudojama prizų fondui).</summary>
    public static async Task<List<ReitingoEilute>> SezonoReitingasAsync(DronaiDbContext db, int sezonoId, string? kategorija)
    {
        var reitingai = await db.Reitingai.Include(r => r.Pilotas)
            .Where(r => r.SezonoId == sezonoId && (kategorija == null || r.Kategorija == kategorija)).ToListAsync();
        var ratai = await GeriausiRataiAsync(db, sezonoId, kategorija);
        var sumos = reitingai.GroupBy(r => r.PilotoId).Select(g => g.Count() == 1 ? Suma(g.First()) : (
            g.First().Pilotas!, g.Sum(r => r.Taskai), 0, g.Sum(r => r.DalyvautaLenktyniu), g.Sum(r => r.LaimetaLenktyniu)));
        return Surikiuoti(sumos, ratai);
    }

    /// <summary>Geriausi patvirtinti rato laikai sezone (lygiųjų taisyklei).</summary>
    public static Task<Dictionary<int, double>> GeriausiRataiAsync(DronaiDbContext db, int sezonoId, string? kategorija) =>
        db.Rezultatai
            .Where(r => r.Busena == RezultatoBusena.Patvirtintas && r.Registracija!.Lenktynes!.SezonoId == sezonoId &&
                        (kategorija == null || r.Registracija.Lenktynes.DronoKategorija == kategorija))
            .GroupBy(r => r.Registracija!.PilotoId)
            .Select(g => new { PilotoId = g.Key, Geriausias = g.Min(r => r.GeriausiasRatoLaikas) })
            .ToDictionaryAsync(x => x.PilotoId, x => x.Geriausias);

    private static (Pilotas, int, int, int, int) Suma(Reitingas r) => (r.Pilotas!, r.Taskai, r.Pokytis, r.DalyvautaLenktyniu, r.LaimetaLenktyniu);

    /// <summary>Tvarka: daugiau taškų – aukščiau; lygiosios – geresnis geriausias ratas; toliau – slapyvardis.</summary>
    public static List<ReitingoEilute> Surikiuoti(IEnumerable<(Pilotas Pilotas, int Taskai, int Pokytis, int Dalyvauta, int Laimeta)> eiles,
        Dictionary<int, double> ratai) =>
        eiles.OrderByDescending(e => e.Taskai)
            .ThenBy(e => ratai.TryGetValue(e.Pilotas.Id, out var r) ? r : double.MaxValue)
            .ThenBy(e => e.Pilotas.Slapyvardis)
            .Select((e, i) => new ReitingoEilute(i + 1, e.Pilotas.Id, e.Pilotas.Slapyvardis, e.Pilotas.Regionas, e.Taskai, e.Pokytis,
                e.Dalyvauta, e.Laimeta, ratai.TryGetValue(e.Pilotas.Id, out var g) ? g : null))
            .ToList();

    private async Task<List<object>> SuteiktiPasiekimusAsync(List<Registracija> registracijos)
    {
        var pasiekimai = await db.Pasiekimai.ToDictionaryAsync(p => p.Pavadinimas);
        var pilotai = registracijos.Select(r => r.PilotoId).ToList();
        var turimi = await db.PilotuPasiekimai.Where(p => pilotai.Contains(p.PilotoId)).ToListAsync();
        var startai = await db.Rezultatai.Where(r => r.Busena == RezultatoBusena.Patvirtintas && pilotai.Contains(r.Registracija!.PilotoId))
            .GroupBy(r => r.Registracija!.PilotoId).Select(g => new { g.Key, Kiek = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Kiek);
        var greiciausias = registracijos.MinBy(r => r.Rezultatas!.GeriausiasRatoLaikas)?.PilotoId;
        var suteikti = new List<object>();

        void Suteikti(Registracija reg, string pavadinimas)
        {
            if (!pasiekimai.TryGetValue(pavadinimas, out var p)) return;
            if (turimi.Any(t => t.PilotoId == reg.PilotoId && t.PasiekimoId == p.Id)) return;
            var naujas = new PilotoPasiekimas { PilotoId = reg.PilotoId, PasiekimoId = p.Id, SuteikimoData = Laikas.Siandien };
            db.PilotuPasiekimai.Add(naujas);
            turimi.Add(naujas);
            suteikti.Add(new { pilotas = reg.Pilotas!.Slapyvardis, pasiekimas = p.Pavadinimas, p.Aprasymas });
        }

        foreach (var reg in registracijos)
        {
            var vieta = reg.Rezultatas!.UzimtaVieta;
            if (vieta == 1) Suteikti(reg, "Pirmoji pergalė");
            if (vieta is >= 1 and <= 3) Suteikti(reg, "Podiumas");
            if (reg.PilotoId == greiciausias) Suteikti(reg, "Greičiausias ratas");
            if (startai.GetValueOrDefault(reg.PilotoId) + 1 >= 10) Suteikti(reg, "Dešimt startų");
        }
        return suteikti;
    }
}
