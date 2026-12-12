namespace Dronai.Api.Model;

// «Entity» klasės, priklausančios Trasos ir rėmėjų valdymo posistemei.
// Lentelių ir stulpelių pavadinimai gaunami iš savybių pavadinimų (snake_case), žr. DronaiDbContext.

/// <summary>«Entity» Trasa → lentelė trasa</summary>
public class Trasa
{
    public int Id { get; set; }
    public string Pavadinimas { get; set; } = "";
    public string Vieta { get; set; } = "";
    public int IlgisMetrais { get; set; }
    public int VartuSkaicius { get; set; }
    public TimeOnly DarboPradzia { get; set; }
    public TimeOnly DarboPabaiga { get; set; }
    public string Busena { get; set; } = TrasosBusena.Aktyvi;
    public DateOnly SukurimoData { get; set; }

    public List<TreniruotesRezervacija> Rezervacijos { get; set; } = new();
    public List<Lenktynes> Lenktynes { get; set; } = new();
}

/// <summary>«Entity» Treniruotės rezervacija → lentelė treniruotes_rezervacija</summary>
public class TreniruotesRezervacija
{
    public int Id { get; set; }
    public int PilotoId { get; set; }
    public Pilotas? Pilotas { get; set; }
    public int TrasosId { get; set; }
    public Trasa? Trasa { get; set; }
    public DateOnly Data { get; set; }
    public TimeOnly PradziosLaikas { get; set; }
    public int TrukmeMinutemis { get; set; }
    public string? Pastaba { get; set; }
    public string Busena { get; set; } = RezervacijosBusena.Patvirtinta;

    public TimeOnly PabaigosLaikas => PradziosLaikas.AddMinutes(TrukmeMinutemis);
}

/// <summary>«Entity» Rėmėjas → lentelė remejas</summary>
public class Remejas
{
    public int Id { get; set; }
    public int NaudotojoId { get; set; }
    public PrisijungesNaudotojas? Naudotojas { get; set; }
    public string ImonesPavadinimas { get; set; } = "";
    public string KontaktinisAsmuo { get; set; } = "";
    public string? Svetaine { get; set; }
    public string? LogotipoNuoroda { get; set; }

    public List<RemejoPrizas> Prizai { get; set; } = new();
}

/// <summary>«Entity» Rėmėjo prizas → lentelė remejo_prizas</summary>
public class RemejoPrizas
{
    public int Id { get; set; }
    public int RemejoId { get; set; }
    public Remejas? Remejas { get; set; }
    public int SezonoId { get; set; }
    public Sezonas? Sezonas { get; set; }
    public int? PatvirtinusioOrganizatoriausId { get; set; }
    public Organizatorius? PatvirtinesOrganizatorius { get; set; }
    public int? LaimetojoPilotoId { get; set; }
    public Pilotas? Laimetojas { get; set; }
    public string Pavadinimas { get; set; } = "";
    public string Aprasymas { get; set; } = "";
    public decimal Verte { get; set; }
    public int? UzimamaVieta { get; set; }
    public string Busena { get; set; } = PrizoBusena.LaukiaPatvirtinimo;
    public string? AtmetimoPriezastis { get; set; }
    public DateOnly RegistravimoData { get; set; }
}

/// <summary>«Entity» Sezonas → lentelė sezonas</summary>
public class Sezonas
{
    public int Id { get; set; }
    public int? ArchyvavusioOrganizatoriausId { get; set; }
    public Organizatorius? ArchyvavesOrganizatorius { get; set; }
    public string Pavadinimas { get; set; } = "";
    public DateOnly PradziosData { get; set; }
    public DateOnly PabaigosData { get; set; }
    public decimal PrizuFondoSuma { get; set; }
    public string Busena { get; set; } = SezonoBusena.Aktyvus;
    public DateOnly? ArchyvavimoData { get; set; }

    public List<RemejoPrizas> Prizai { get; set; } = new();
    public List<Lenktynes> Lenktynes { get; set; } = new();
    public List<Reitingas> Reitingai { get; set; } = new();
}
