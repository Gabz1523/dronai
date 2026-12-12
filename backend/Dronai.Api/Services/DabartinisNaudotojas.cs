using System.Security.Claims;
using Dronai.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Services;

/// <summary>
/// Nustato, kuris prisijungęs naudotojas siunčia užklausą (slapuko tapatybė, sukurta PA „Prisijungti prie paskyros“),
/// ir kokie jo vaidmenys: pilotas, organizatorius, savanoris, rėmėjas.
/// </summary>
public class DabartinisNaudotojas(IHttpContextAccessor http, DronaiDbContext db)
{
    public int? NaudotojoId =>
        int.TryParse(http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public bool Prisijunges => NaudotojoId is not null;

    public async Task<int?> PilotoIdAsync() =>
        NaudotojoId is int id ? await db.Pilotai.Where(p => p.NaudotojoId == id).Select(p => (int?)p.Id).FirstOrDefaultAsync() : null;

    public async Task<int?> OrganizatoriausIdAsync() =>
        NaudotojoId is int id ? await db.Organizatoriai.Where(o => o.NaudotojoId == id).Select(o => (int?)o.Id).FirstOrDefaultAsync() : null;

    public async Task<int?> SavanorioIdAsync() =>
        NaudotojoId is int id ? await db.Savanoriai.Where(s => s.NaudotojoId == id).Select(s => (int?)s.Id).FirstOrDefaultAsync() : null;

    public async Task<int?> RemejoIdAsync() =>
        NaudotojoId is int id ? await db.Remejai.Where(r => r.NaudotojoId == id).Select(r => (int?)r.Id).FirstOrDefaultAsync() : null;
}
