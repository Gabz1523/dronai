using Dronai.Api.Model;

namespace Dronai.Api.Services;

/// <summary>
/// «boundary» Laiško šablonas (El. laiško šablonas) – sudaro el. laiškų, siunčiamų per „El. pašto serverį“, temą ir turinį.
/// </summary>
public static class LaiskoSablonas
{
    public record Laiskas(string Tema, string Turinys);

    // Piloto profilio valdymo posistemė – PA „Sukurti priminimą apie registracijos terminą“
    public static Laiskas PriminimasSukurtas(Pilotas p, Lenktynes l, DateTime siuntimoLaikas) => new(
        $"Priminimas sukurtas: {l.Pavadinimas}",
        $"Sveiki, {p.Slapyvardis}!\n\nSukūrėte priminimą apie registracijos į lenktynes „{l.Pavadinimas}“ terminą. " +
        $"Registracija baigiasi {Laikas.Tekstu(l.RegistracijosPabaiga)}, priminimą išsiųsime {Laikas.Tekstu(siuntimoLaikas)}.");

    public static Laiskas Priminimas(Priminimas p) => new("Priminimas apie registracijos terminą", p.Turinys);

    // Rezultatų ir vertinimo posistemė
    public static Laiskas ReitingoPerskaiciavimoUzklausa(Lenktynes l, int rezultatu) => new(
        $"Prašome perskaičiuoti reitingą: {l.Pavadinimas}",
        $"Savanoriai įrašė {rezultatu} lenktynių „{l.Pavadinimas}“ ({Laikas.Tekstu(l.Data)}) rezultatų. " +
        "Prašome atidaryti „Reitingo perskaičiavimo langą“ ir perskaičiuoti reitingą.");

    public static Laiskas VaizdoIrasasVertinimui(VaizdoIrasas v, Pilotas p, Lenktynes l) => new(
        $"Naujas vaizdo įrašas vertinimui: {p.Slapyvardis}",
        $"Pilotas {p.Slapyvardis} įkėlė lenktynių „{l.Pavadinimas}“ vaizdo įrašą atrankai: {v.Nuoroda}\n" +
        "Įvertinkite jį „Vaizdo įrašo vertinimo lange“.");

    public static Laiskas VertinimoNuosprendis(VaizdoIrasas v, Pilotas p, Lenktynes l) => new(
        $"Vaizdo įrašo vertinimas: {l.Pavadinimas}",
        v.Busena == IrasoBusena.Priimtas
            ? $"Sveiki, {p.Slapyvardis}! Jūsų vaizdo įrašas priimtas. Įvertintas rato laikas: {Laikas.Sekundes(v.IvertintasLaikas ?? 0)} s."
            : $"Sveiki, {p.Slapyvardis}! Jūsų vaizdo įrašas atmestas. Priežastis: {v.AtmetimoPriezastis}");

    // Bendruomenės turinio posistemė – PA „Sukurti naujienlaiškį“
    public static Laiskas Naujienlaiskis(Naujienlaiskis n, Naujiena naujiena) => new(
        n.Tema, $"{n.Turinys}\n\nSkaitykite daugiau: „{naujiena.Pavadinimas}“.\n\nNorėdami atsisakyti prenumeratos, pakeiskite naujienlaiškio nustatymus svetainėje.");
}
