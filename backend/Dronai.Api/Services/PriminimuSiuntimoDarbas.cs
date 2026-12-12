using Dronai.Api.Data;
using Dronai.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Services;

/// <summary>
/// Foninis darbas (ASP.NET Core BackgroundService): kas minutę randa priminimus, kurių siuntimo laikas atėjo,
/// išsiunčia el. paštu (būdas „Elektroniniu paštu“) arba paskelbia svetainėje (būdas „Svetainėje“) ir pažymi „išsiųstas“.
/// </summary>
public class PriminimuSiuntimoDarbas(IServiceScopeFactory scopes, ILogger<PriminimuSiuntimoDarbas> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try { await SiustiAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogError(e, "Priminimų siuntimo klaida"); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task SiustiAsync(CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DronaiDbContext>();
        var elPastas = scope.ServiceProvider.GetRequiredService<ElPastoSasaja>();
        var dabar = Laikas.Dabar;
        var priminimai = await db.Priminimai.Include(p => p.Pilotas!).ThenInclude(p => p.Naudotojas)
            .Where(p => !p.Issiustas && p.SiuntimoLaikas <= dabar).ToListAsync(ct);
        foreach (var p in priminimai)
        {
            if (p.Budas == PriminimoBudas.ElektroniniuPastu)
            {
                var laiskas = LaiskoSablonas.Priminimas(p);
                await elPastas.SiustiLaiskaAsync(p.Pilotas!.Naudotojas!.ElPastas, laiskas.Tema, laiskas.Turinys);
            }
            p.Issiustas = true;
        }
        if (priminimai.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Išsiųsta priminimų: {Kiekis}", priminimai.Count);
        }
    }
}
