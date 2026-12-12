namespace Dronai.Api.Model;

// Lenktynių organizavimo posistemės «Entity» klasės (Gabrielius Paulikas).

/// <summary>«Entity» Lenktynės (vyksta Trasoje, priklauso Sezonui, Organizatorius organizuoja) → lentelė lenktynes</summary>
public class Lenktynes
{
    public int Id { get; set; }
    public int TrasosId { get; set; }
    public Trasa? Trasa { get; set; }
    public int SezonoId { get; set; }
    public Sezonas? Sezonas { get; set; }
    public int OrganizatoriausId { get; set; }
    public Organizatorius? Organizatorius { get; set; }
    public string Pavadinimas { get; set; } = "";
    public DateOnly Data { get; set; }
    public TimeOnly PradziosLaikas { get; set; }
    public DateOnly RegistracijosPabaiga { get; set; }
    public int MaksDalyviuSkaicius { get; set; }
    public string? Aprasymas { get; set; }
    public bool Reitingines { get; set; } = true;
    public string Busena { get; set; } = LenktyniuBusena.Planuojamos;
    public string DronoKategorija { get; set; } = Model.DronoKategorija.PenkiuColiu;

    public List<Registracija> Registracijos { get; set; } = new();
    public List<OruPatikrinimas> OruPatikrinimai { get; set; } = new();
}

/// <summary>«Entity» Registracija (Pilotas pateikia, skirta Lenktynėms) → lentelė registracija</summary>
public class Registracija
{
    public int Id { get; set; }
    public int PilotoId { get; set; }
    public Pilotas? Pilotas { get; set; }
    public int LenktyniuId { get; set; }
    public Lenktynes? Lenktynes { get; set; }
    public DateOnly RegistracijosData { get; set; }
    public int StartoNumeris { get; set; }
    public string Busena { get; set; } = RegistracijosBusena.Uzregistruota;

    public Rezultatas? Rezultatas { get; set; }
}

/// <summary>«Entity» Orų patikrinimas (atliktas Lenktynėms, Organizatorius tikrina) → lentelė oru_patikrinimas</summary>
public class OruPatikrinimas
{
    public int Id { get; set; }
    public int LenktyniuId { get; set; }
    public Lenktynes? Lenktynes { get; set; }
    public int OrganizatoriausId { get; set; }
    public Organizatorius? Organizatorius { get; set; }
    public DateTime TikrinimoLaikas { get; set; }
    public double Temperatura { get; set; }
    public double VejoGreitis { get; set; }
    public double KrituliuKiekis { get; set; }
    public bool TinkamosSalygos { get; set; }
}
