namespace Dronai.Api.Model;

// Rezultatų ir vertinimo posistemės «Entity» klasės (Darius Čipkus).

/// <summary>«Entity» Savanoris (yra Prisijungęs naudotojas) → lentelė savanoris</summary>
public class Savanoris
{
    public int Id { get; set; }
    public int NaudotojoId { get; set; }
    public PrisijungesNaudotojas? Naudotojas { get; set; }
    public string Pareigos { get; set; } = "";
    public DateOnly PaskyrimoData { get; set; }
}

/// <summary>«Entity» Rezultatas (Registracija turi Rezultatą, Savanoris įrašo) → lentelė rezultatas</summary>
public class Rezultatas
{
    public int Id { get; set; }
    public int RegistracijosId { get; set; }
    public Registracija? Registracija { get; set; }
    public int SavanorioId { get; set; }
    public Savanoris? Savanoris { get; set; }
    public double GeriausiasRatoLaikas { get; set; }
    public double BendrasLaikas { get; set; }
    public int? UzimtaVieta { get; set; }
    public int? Taskai { get; set; }
    public string Busena { get; set; } = RezultatoBusena.LaukiaPatvirtinimo;
    public string? PaneigimoPriezastis { get; set; }
    public DateOnly IrasymoData { get; set; }
}

/// <summary>«Entity» Vaizdo įrašas (Pilotas įkelia, skirtas Lenktynėms, Savanoris įvertina) → lentelė vaizdo_irasas</summary>
public class VaizdoIrasas
{
    public int Id { get; set; }
    public int PilotoId { get; set; }
    public Pilotas? Pilotas { get; set; }
    public int LenktyniuId { get; set; }
    public Lenktynes? Lenktynes { get; set; }
    public int? VertinusioSavanorioId { get; set; }
    public Savanoris? VertinesSavanoris { get; set; }
    public string Nuoroda { get; set; } = "";
    public DateTime IkelimoData { get; set; }
    public string Busena { get; set; } = IrasoBusena.LaukiaPatvirtinimo;
    public double? IvertintasLaikas { get; set; }
    public string? AtmetimoPriezastis { get; set; }
    public DateOnly? VertinimoData { get; set; }
}

/// <summary>«Entity» Reitingas (Pilotas turi, skaičiuojamas Sezonui) → lentelė reitingas</summary>
public class Reitingas
{
    public int Id { get; set; }
    public int PilotoId { get; set; }
    public Pilotas? Pilotas { get; set; }
    public int SezonoId { get; set; }
    public Sezonas? Sezonas { get; set; }
    public int Taskai { get; set; }
    public int? Vieta { get; set; }
    public int Pokytis { get; set; }
    public int DalyvautaLenktyniu { get; set; }
    public int LaimetaLenktyniu { get; set; }
    public string Kategorija { get; set; } = DronoKategorija.PenkiuColiu;
}

/// <summary>«Entity» Pasiekimas → lentelė pasiekimas</summary>
public class Pasiekimas
{
    public int Id { get; set; }
    public string Pavadinimas { get; set; } = "";
    public string Aprasymas { get; set; } = "";
    public string IkonosNuoroda { get; set; } = "";
}

/// <summary>Asociacija „Pasiekimas suteiktas Pilotui“ (0..* – 0..*) → jungiamoji lentelė piloto_pasiekimas</summary>
public class PilotoPasiekimas
{
    public int Id { get; set; }
    public int PilotoId { get; set; }
    public Pilotas? Pilotas { get; set; }
    public int PasiekimoId { get; set; }
    public Pasiekimas? Pasiekimas { get; set; }
    public DateOnly SuteikimoData { get; set; }
}
