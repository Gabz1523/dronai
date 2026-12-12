using Microsoft.AspNetCore.Mvc;

namespace Dronai.Api.Controllers;

/// <summary>Bendri «control» klasių atsakymai: kiekvienas sistemos pranešimas grąžinamas lauke „pranesimas“.</summary>
[ApiController]
public abstract class ValdiklioPagrindas : ControllerBase
{
    protected ObjectResult Pranesimas(string tekstas, object? duomenys = null, int kodas = StatusCodes.Status200OK) =>
        StatusCode(kodas, new { pranesimas = tekstas, duomenys });

    protected ObjectResult Klaida(int kodas, string tekstas) => StatusCode(kodas, new { pranesimas = tekstas });

    protected ObjectResult NeraTeisiu(string tekstas) => Klaida(StatusCodes.Status403Forbidden, tekstas);

    protected ObjectResult Prisijunkite() => Klaida(StatusCodes.Status401Unauthorized, "Prisijunkite prie paskyros");
}
