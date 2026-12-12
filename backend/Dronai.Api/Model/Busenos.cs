namespace Dronai.Api.Model;

// «enumeration» klasės iš esybių klasių diagramos (2.28 pav.).
// Reikšmės saugomos duomenų bazėje tekstu ir sutampa su CHECK apribojimais faile Db/schema.sql.

/// <summary>«enumeration» Trasos būsena</summary>
public static class TrasosBusena
{
    public const string Aktyvi = "Aktyvi";
    public const string Uzdaryta = "Uždaryta";
    public const string Remontuojama = "Remontuojama";
}

/// <summary>«enumeration» Rezervacijos būsena</summary>
public static class RezervacijosBusena
{
    public const string Patvirtinta = "Patvirtinta";
    public const string Atsaukta = "Atšaukta";
    public const string Ivykusi = "Įvykusi";
}

/// <summary>«enumeration» Prizo būsena</summary>
public static class PrizoBusena
{
    public const string LaukiaPatvirtinimo = "Laukia patvirtinimo";
    public const string Patvirtintas = "Patvirtintas";
    public const string Atmestas = "Atmestas";
    public const string Iteiktas = "Įteiktas";
}

/// <summary>«enumeration» Sezono būsena</summary>
public static class SezonoBusena
{
    public const string Aktyvus = "Aktyvus";
    public const string Pasibaiges = "Pasibaigęs";
    public const string Archyvuotas = "Archyvuotas";
}

/// <summary>«enumeration» Lenktynių būsena</summary>
public static class LenktyniuBusena
{
    public const string Planuojamos = "Planuojamos";
    public const string Patvirtintos = "Patvirtintos";
    public const string Atidetos = "Atidėtos";
    public const string Vyksta = "Vyksta";
    public const string Ivykusios = "Įvykusios";
    public const string Atsauktos = "Atšauktos";

    public static readonly string[] Visos = [Planuojamos, Patvirtintos, Atidetos, Vyksta, Ivykusios, Atsauktos];
}

/// <summary>«enumeration» Registracijos būsena</summary>
public static class RegistracijosBusena
{
    public const string Uzregistruota = "Užregistruota";
    public const string Atsaukta = "Atšaukta";
}

/// <summary>«enumeration» Rezultato būsena</summary>
public static class RezultatoBusena
{
    public const string LaukiaPatvirtinimo = "Laukia patvirtinimo";
    public const string Patvirtintas = "Patvirtintas";
    public const string Paneigtas = "Paneigtas";
}

/// <summary>«enumeration» Įrašo būsena (vaizdo įrašo)</summary>
public static class IrasoBusena
{
    public const string LaukiaPatvirtinimo = "Laukia patvirtinimo";
    public const string Priimtas = "Priimtas";
    public const string Atmestas = "Atmestas";
}

/// <summary>«enumeration» Piloto lygis</summary>
public static class PilotoLygis
{
    public const string Pradedantysis = "Pradedantysis";
    public const string Pazenges = "Pažengęs";
    public const string Profesionalas = "Profesionalas";
    public const string Pasitraukes = "Pasitraukęs";

    public static readonly string[] Visi = [Pradedantysis, Pazenges, Profesionalas, Pasitraukes];
}

/// <summary>«enumeration» Profilio matomumas</summary>
public static class ProfilioMatomumas
{
    public const string Viesas = "Viešas";
    public const string Privatus = "Privatus";
}

/// <summary>«enumeration» Priminimo būdas</summary>
public static class PriminimoBudas
{
    public const string ElektroniniuPastu = "Elektroniniu paštu";
    public const string Svetaineje = "Svetainėje";

    public static readonly string[] Visi = [ElektroniniuPastu, Svetaineje];
}

/// <summary>«enumeration» Drono kategorija</summary>
public static class DronoKategorija
{
    public const string PenkiuColiu = "5 colių dronas";
    public const string Tinywhoop = "Tinywhoop";

    public static readonly string[] Visos = [PenkiuColiu, Tinywhoop];
}
