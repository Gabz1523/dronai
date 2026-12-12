using System.Security.Claims;
using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Controllers;

/// <summary>
/// «control» Autentifikacijos valdiklis – PA „Prisijungti prie paskyros“ (2.2 pav. sekų diagrama, 3.1 pav. analizės diagrama).
/// Naudoja esybę Prisijungęs naudotojas. Langai: Pagrindinis langas, Prisijungimo langas.
/// </summary>
[Route("api/autentifikacija")]
public class AutentifikacijosValdiklis(DronaiDbContext db, DabartinisNaudotojas naudotojas, IPasswordHasher<PrisijungesNaudotojas> slaptazodziai)
    : ValdiklioPagrindas
{
    public record PrisijungimoDuomenys(string? ElPastas, string? Slaptazodis);

    // 1–2. Atidaryti prisijungimo langą → Pateikti prisijungimo langą (naudotojo sąsaja)
    // 3. Įvesti prisijungimo duomenis → 4. Tikrinti prisijungimo duomenis
    // alt [prisijungimo duomenys teisingi]   5. Prijungti naudotoją → 6. Pateikti pagrindinį langą
    //     [prisijungimo duomenys neteisingi] 7. Pateikti klaidos pranešimą
    [HttpPost("prisijungti")]
    public async Task<IActionResult> TikrintiPrisijungimoDuomenis([FromBody] PrisijungimoDuomenys u)
    {
        var elPastas = (u.ElPastas ?? "").Trim().ToLowerInvariant();
        var n = await db.Naudotojai.Include(x => x.Pilotas).Include(x => x.Organizatorius).Include(x => x.Savanoris).Include(x => x.Remejas)
            .FirstOrDefaultAsync(x => x.ElPastas == elPastas);
        var teisingi = n is not null && n.Aktyvus && !string.IsNullOrEmpty(u.Slaptazodis) &&
                       slaptazodziai.VerifyHashedPassword(n, n.SlaptazodzioHash, u.Slaptazodis) != PasswordVerificationResult.Failed;
        if (!teisingi) return Klaida(401, "Neteisingas el. paštas arba slaptažodis. Patikrinkite duomenis ir bandykite dar kartą.");

        // 5. Prijungti naudotoją
        var tapatybe = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, n!.Id.ToString()), new Claim(ClaimTypes.Name, n.VardasPavarde), new Claim(ClaimTypes.Email, n.ElPastas)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(tapatybe));
        return Pranesimas($"Sveiki, {n.Vardas}!", NaudotojoDuomenys(n));
    }

    /// <summary>Prisijungusio naudotojo duomenys ir vaidmenys (svečiui – null).</summary>
    [HttpGet("naudotojas")]
    public async Task<IActionResult> GautiPrisijungusiNaudotoja()
    {
        if (naudotojas.NaudotojoId is not int id) return Ok(null);
        var n = await db.Naudotojai.Include(x => x.Pilotas).Include(x => x.Organizatorius).Include(x => x.Savanoris).Include(x => x.Remejas)
            .FirstOrDefaultAsync(x => x.Id == id && x.Aktyvus);
        return Ok(n is null ? null : NaudotojoDuomenys(n));
    }

    [HttpPost("atsijungti")]
    public async Task<IActionResult> Atsijungti()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Pranesimas("Atsijungėte");
    }

    private static object NaudotojoDuomenys(PrisijungesNaudotojas n)
    {
        var vaidmenys = new List<string>();
        if (n.Pilotas != null) vaidmenys.Add("Pilotas");
        if (n.Organizatorius != null) vaidmenys.Add("Organizatorius");
        if (n.Savanoris != null) vaidmenys.Add("Savanoris");
        if (n.Remejas != null) vaidmenys.Add("Rėmėjas");
        return new
        {
            n.Id, n.Vardas, n.Pavarde, n.ElPastas, n.NaujienlaiskioPrenumerata, vaidmenys,
            pilotoId = n.Pilotas?.Id, slapyvardis = n.Pilotas?.Slapyvardis,
            organizatoriausId = n.Organizatorius?.Id, savanorioId = n.Savanoris?.Id,
            remejoId = n.Remejas?.Id, imone = n.Remejas?.ImonesPavadinimas,
        };
    }
}
