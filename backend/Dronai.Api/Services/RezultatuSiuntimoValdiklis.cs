using Dronai.Api.Data;
using Dronai.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Services;

/// <summary>
/// «control» Rezultatų siuntimo valdiklis (Rezultatų ir vertinimo posistemė). Neturi savo lango – jį kviečia
/// Lenktynių lentelės, Vaizdo įrašo nuorodos validavimo ir Vaizdo įrašo duomenų valdikliai. Naudoja esybes
/// Savanoris, Prisijungęs naudotojas, Pilotas ir «boundary» Laiško šabloną bei El. pašto sąsają.
/// </summary>
public class RezultatuSiuntimoValdiklis(DronaiDbContext db, ElPastoSasaja elPastas)
{
    /// <summary>PA „Įrašyti lenktynių rezultatą“, 8. Išsiųsti užklausą organizatoriui reitingo perskaičiavimui.</summary>
    public async Task SiustiReitingoPerskaiciavimoUzklausaAsync(Lenktynes l, int rezultatu)
    {
        var gavejas = await db.Organizatoriai.Where(o => o.Id == l.OrganizatoriausId).Select(o => o.Naudotojas!.ElPastas).FirstAsync();
        var laiskas = LaiskoSablonas.ReitingoPerskaiciavimoUzklausa(l, rezultatu);
        await elPastas.SiustiLaiskaAsync(gavejas, laiskas.Tema, laiskas.Turinys);
    }

    /// <summary>PA „Įkelti savaitinį lenktynių vaizdo įrašą atrankai“, 6. Nuoroda siunčiama savanoriui el. paštu.</summary>
    public async Task SiustiNuorodaSavanoriamsAsync(VaizdoIrasas v, Pilotas p, Lenktynes l)
    {
        var gavejai = await db.Savanoriai.Where(s => s.Naudotojas!.Aktyvus).Select(s => s.Naudotojas!.ElPastas).ToListAsync();
        var laiskas = LaiskoSablonas.VaizdoIrasasVertinimui(v, p, l);
        foreach (var g in gavejai) await elPastas.SiustiLaiskaAsync(g, laiskas.Tema, laiskas.Turinys);
    }

    /// <summary>PA „Įvertinti savaitinį lenktynių vaizdo įrašą“, 7. Nuosprendis siunčiamas pilotui.</summary>
    public async Task SiustiNuosprendiPilotuiAsync(VaizdoIrasas v, Pilotas p, Lenktynes l)
    {
        var gavejas = await db.Naudotojai.Where(n => n.Id == p.NaudotojoId).Select(n => n.ElPastas).FirstAsync();
        var laiskas = LaiskoSablonas.VertinimoNuosprendis(v, p, l);
        await elPastas.SiustiLaiskaAsync(gavejas, laiskas.Tema, laiskas.Turinys);
    }
}
