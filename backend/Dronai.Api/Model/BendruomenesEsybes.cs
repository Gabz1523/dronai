namespace Dronai.Api.Model;

// Bendruomenės turinio posistemės «Entity» klasės (Arnas Manionis).

/// <summary>«Entity» Organizatorius (yra Prisijungęs naudotojas) → lentelė organizatorius</summary>
public class Organizatorius
{
    public int Id { get; set; }
    public int NaudotojoId { get; set; }
    public PrisijungesNaudotojas? Naudotojas { get; set; }
    public string Pareigos { get; set; } = "";
    public DateOnly PaskyrimoData { get; set; }
}

/// <summary>«Entity» Naujiena (Organizatorius rašo) → lentelė naujiena</summary>
public class Naujiena
{
    public int Id { get; set; }
    public int OrganizatoriausId { get; set; }
    public Organizatorius? Organizatorius { get; set; }
    public string Pavadinimas { get; set; } = "";
    public string Turinys { get; set; } = "";
    public string Autorius { get; set; } = "";
    public DateOnly PaskelbimoData { get; set; }
    public DateOnly? AtnaujinimoData { get; set; }
    public string? NuotraukosNuoroda { get; set; }
    public bool Paskelbta { get; set; } = true;
}

/// <summary>«Entity» Naujienlaiškis (skirtas Naujienai) → lentelė naujienlaiskis</summary>
public class Naujienlaiskis
{
    public int Id { get; set; }
    public int NaujienosId { get; set; }
    public Naujiena? Naujiena { get; set; }
    public string Tema { get; set; } = "";
    public string Turinys { get; set; } = "";
    public DateTime IssiuntimoLaikas { get; set; }

    public List<NaujienlaiskioGavejas> Gavejai { get; set; } = new();
}

/// <summary>Asociacija „Naujienlaiškis siunčiamas Prisijungusiam naudotojui“ (0..* – 0..*) → lentelė naujienlaiskio_gavejas</summary>
public class NaujienlaiskioGavejas
{
    public int Id { get; set; }
    public int NaujienlaiskioId { get; set; }
    public Naujienlaiskis? Naujienlaiskis { get; set; }
    public int NaudotojoId { get; set; }
    public PrisijungesNaudotojas? Naudotojas { get; set; }
}
