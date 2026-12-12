using System.Text;
using Dronai.Api.Model;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dronai.Api.Data;

/// <summary>
/// EF Core kontekstas. Duomenų bazę kuria Db/schema.sql (ne migracijos), todėl čia tik susiejamos
/// «Entity» klasės su schemos lentelėmis: lentelių ir stulpelių vardai – klasių ir savybių vardai snake_case formatu,
/// o ryšiai aprašomi pagal esybių klasių diagramos asociacijas.
/// </summary>
public class DronaiDbContext(DbContextOptions<DronaiDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    // Piloto profilio valdymo posistemė
    public DbSet<PrisijungesNaudotojas> Naudotojai => Set<PrisijungesNaudotojas>();
    public DbSet<Pilotas> Pilotai => Set<Pilotas>();
    public DbSet<Priminimas> Priminimai => Set<Priminimas>();

    // Lenktynių organizavimo posistemė
    public DbSet<Lenktynes> Lenktynes => Set<Lenktynes>();
    public DbSet<Registracija> Registracijos => Set<Registracija>();
    public DbSet<OruPatikrinimas> OruPatikrinimai => Set<OruPatikrinimas>();

    // Rezultatų ir vertinimo posistemė
    public DbSet<Savanoris> Savanoriai => Set<Savanoris>();
    public DbSet<Rezultatas> Rezultatai => Set<Rezultatas>();
    public DbSet<VaizdoIrasas> VaizdoIrasai => Set<VaizdoIrasas>();
    public DbSet<Reitingas> Reitingai => Set<Reitingas>();
    public DbSet<Pasiekimas> Pasiekimai => Set<Pasiekimas>();
    public DbSet<PilotoPasiekimas> PilotuPasiekimai => Set<PilotoPasiekimas>();

    // Bendruomenės turinio posistemė
    public DbSet<Organizatorius> Organizatoriai => Set<Organizatorius>();
    public DbSet<Naujiena> Naujienos => Set<Naujiena>();
    public DbSet<Naujienlaiskis> Naujienlaiskiai => Set<Naujienlaiskis>();
    public DbSet<NaujienlaiskioGavejas> NaujienlaiskioGavejai => Set<NaujienlaiskioGavejas>();

    // Trasos ir rėmėjų valdymo posistemė
    public DbSet<Trasa> Trasos => Set<Trasa>();
    public DbSet<TreniruotesRezervacija> TreniruociuRezervacijos => Set<TreniruotesRezervacija>();
    public DbSet<Remejas> Remejai => Set<Remejas>();
    public DbSet<RemejoPrizas> RemejoPrizai => Set<RemejoPrizas>();
    public DbSet<Sezonas> Sezonai => Set<Sezonas>();

    // Techninė lentelė: prisijungimo slapukų šifravimo raktai (sukuria DbInit)
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    // Schemoje (Db/schema.sql) laiko stulpeliai yra TIMESTAMP be laiko juostos, o Laikas.Dabar grąžina Kind = Unspecified
    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<DateTime>().HaveColumnType("timestamp without time zone");
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Vaidmenys: Pilotas, Organizatorius, Savanoris, Rėmėjas „yra“ Prisijungęs naudotojas (0..1 – 1)
        b.Entity<Pilotas>().HasOne(p => p.Naudotojas).WithOne(n => n.Pilotas).HasForeignKey<Pilotas>(p => p.NaudotojoId);
        b.Entity<Organizatorius>().HasOne(o => o.Naudotojas).WithOne(n => n.Organizatorius).HasForeignKey<Organizatorius>(o => o.NaudotojoId);
        b.Entity<Savanoris>().HasOne(s => s.Naudotojas).WithOne(n => n.Savanoris).HasForeignKey<Savanoris>(s => s.NaudotojoId);
        b.Entity<Remejas>().HasOne(r => r.Naudotojas).WithOne(n => n.Remejas).HasForeignKey<Remejas>(r => r.NaudotojoId);

        // Piloto profilio valdymo posistemė
        b.Entity<Priminimas>().HasOne(p => p.Pilotas).WithMany().HasForeignKey(p => p.PilotoId);
        b.Entity<Priminimas>().HasOne(p => p.Lenktynes).WithMany().HasForeignKey(p => p.LenktyniuId);

        // Lenktynių organizavimo posistemė
        b.Entity<Lenktynes>().HasOne(l => l.Trasa).WithMany(t => t.Lenktynes).HasForeignKey(l => l.TrasosId);
        b.Entity<Lenktynes>().HasOne(l => l.Sezonas).WithMany(s => s.Lenktynes).HasForeignKey(l => l.SezonoId);
        b.Entity<Lenktynes>().HasOne(l => l.Organizatorius).WithMany().HasForeignKey(l => l.OrganizatoriausId);
        b.Entity<Registracija>().HasOne(r => r.Pilotas).WithMany(p => p.Registracijos).HasForeignKey(r => r.PilotoId);
        b.Entity<Registracija>().HasOne(r => r.Lenktynes).WithMany(l => l.Registracijos).HasForeignKey(r => r.LenktyniuId);
        b.Entity<OruPatikrinimas>().HasOne(o => o.Lenktynes).WithMany(l => l.OruPatikrinimai).HasForeignKey(o => o.LenktyniuId);
        b.Entity<OruPatikrinimas>().HasOne(o => o.Organizatorius).WithMany().HasForeignKey(o => o.OrganizatoriausId);

        // Rezultatų ir vertinimo posistemė
        b.Entity<Rezultatas>().HasOne(r => r.Registracija).WithOne(r => r.Rezultatas).HasForeignKey<Rezultatas>(r => r.RegistracijosId);
        b.Entity<Rezultatas>().HasOne(r => r.Savanoris).WithMany().HasForeignKey(r => r.SavanorioId);
        b.Entity<VaizdoIrasas>().HasOne(v => v.Pilotas).WithMany().HasForeignKey(v => v.PilotoId);
        b.Entity<VaizdoIrasas>().HasOne(v => v.Lenktynes).WithMany().HasForeignKey(v => v.LenktyniuId);
        b.Entity<VaizdoIrasas>().HasOne(v => v.VertinesSavanoris).WithMany().HasForeignKey(v => v.VertinusioSavanorioId);
        b.Entity<Reitingas>().HasOne(r => r.Pilotas).WithMany(p => p.Reitingai).HasForeignKey(r => r.PilotoId);
        b.Entity<Reitingas>().HasOne(r => r.Sezonas).WithMany(s => s.Reitingai).HasForeignKey(r => r.SezonoId);
        b.Entity<PilotoPasiekimas>().HasOne(p => p.Pilotas).WithMany(p => p.Pasiekimai).HasForeignKey(p => p.PilotoId);
        b.Entity<PilotoPasiekimas>().HasOne(p => p.Pasiekimas).WithMany().HasForeignKey(p => p.PasiekimoId);

        // Bendruomenės turinio posistemė
        b.Entity<Naujiena>().HasOne(n => n.Organizatorius).WithMany().HasForeignKey(n => n.OrganizatoriausId);
        b.Entity<Naujienlaiskis>().HasOne(n => n.Naujiena).WithMany().HasForeignKey(n => n.NaujienosId);
        b.Entity<NaujienlaiskioGavejas>().HasOne(g => g.Naujienlaiskis).WithMany(n => n.Gavejai).HasForeignKey(g => g.NaujienlaiskioId);
        b.Entity<NaujienlaiskioGavejas>().HasOne(g => g.Naudotojas).WithMany().HasForeignKey(g => g.NaudotojoId);

        // Trasos ir rėmėjų valdymo posistemė
        b.Entity<TreniruotesRezervacija>().HasOne(r => r.Pilotas).WithMany().HasForeignKey(r => r.PilotoId);
        b.Entity<TreniruotesRezervacija>().HasOne(r => r.Trasa).WithMany(t => t.Rezervacijos).HasForeignKey(r => r.TrasosId);
        b.Entity<RemejoPrizas>().HasOne(p => p.Remejas).WithMany(r => r.Prizai).HasForeignKey(p => p.RemejoId);
        b.Entity<RemejoPrizas>().HasOne(p => p.Sezonas).WithMany(s => s.Prizai).HasForeignKey(p => p.SezonoId);
        b.Entity<RemejoPrizas>().HasOne(p => p.PatvirtinesOrganizatorius).WithMany().HasForeignKey(p => p.PatvirtinusioOrganizatoriausId);
        b.Entity<RemejoPrizas>().HasOne(p => p.Laimetojas).WithMany().HasForeignKey(p => p.LaimetojoPilotoId);
        b.Entity<RemejoPrizas>().Property(p => p.Verte).HasPrecision(10, 2);
        b.Entity<Sezonas>().HasOne(s => s.ArchyvavesOrganizatorius).WithMany().HasForeignKey(s => s.ArchyvavusioOrganizatoriausId);
        b.Entity<Sezonas>().Property(s => s.PrizuFondoSuma).HasPrecision(10, 2);

        foreach (var entity in b.Model.GetEntityTypes())
        {
            entity.SetTableName(SnakeCase(entity.ClrType.Name));
            foreach (var property in entity.GetProperties())
                property.SetColumnName(SnakeCase(property.Name));
        }
    }

    /// <summary>„TrukmeMinutemis“ → „trukme_minutemis“.</summary>
    public static string SnakeCase(string name)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0) sb.Append('_');
            sb.Append(char.ToLowerInvariant(name[i]));
        }
        return sb.ToString();
    }
}
