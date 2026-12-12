namespace Dronai.Api.Model;

// Piloto profilio valdymo posistemės «Entity» klasės (Arnas Kelpša).
// Lentelių ir stulpelių vardai – klasių ir savybių vardai snake_case formatu (žr. DronaiDbContext).

/// <summary>«Entity» Prisijungęs naudotojas → lentelė prisijunges_naudotojas</summary>
public class PrisijungesNaudotojas
{
    public int Id { get; set; }
    public string ElPastas { get; set; } = "";
    public string Vardas { get; set; } = "";
    public string Pavarde { get; set; } = "";
    public string? Telefonas { get; set; }
    public DateOnly RegistracijosData { get; set; }
    public bool Aktyvus { get; set; } = true;
    public string SlaptazodzioHash { get; set; } = "";
    public bool NaujienlaiskioPrenumerata { get; set; }

    public Pilotas? Pilotas { get; set; }
    public Organizatorius? Organizatorius { get; set; }
    public Savanoris? Savanoris { get; set; }
    public Remejas? Remejas { get; set; }

    public string VardasPavarde => $"{Vardas} {Pavarde}";
}

/// <summary>«Entity» Pilotas (yra Prisijungęs naudotojas) → lentelė pilotas</summary>
public class Pilotas
{
    public int Id { get; set; }
    public int NaudotojoId { get; set; }
    public PrisijungesNaudotojas? Naudotojas { get; set; }
    public string Slapyvardis { get; set; } = "";
    public string Regionas { get; set; } = "";
    public string Lygis { get; set; } = PilotoLygis.Pradedantysis;
    public string ProfilioMatomumas { get; set; } = Model.ProfilioMatomumas.Viesas;
    public string? PageidaujamasPriminimoBudas { get; set; }

    public List<Registracija> Registracijos { get; set; } = new();
    public List<Reitingas> Reitingai { get; set; } = new();
    public List<PilotoPasiekimas> Pasiekimai { get; set; } = new();
}

/// <summary>«Entity» Priminimas (skirtas Pilotui, primena apie Lenktynes) → lentelė priminimas</summary>
public class Priminimas
{
    public int Id { get; set; }
    public int PilotoId { get; set; }
    public Pilotas? Pilotas { get; set; }
    public int LenktyniuId { get; set; }
    public Lenktynes? Lenktynes { get; set; }
    public string Turinys { get; set; } = "";
    public string Budas { get; set; } = PriminimoBudas.Svetaineje;
    public DateTime SiuntimoLaikas { get; set; }
    public bool Issiustas { get; set; }
    public DateOnly SukurimoData { get; set; }
}
