using Dronai.Api.Data;
using Dronai.Api.Model;
using Dronai.Api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Debesyje prievadą nurodo aplinkos kintamasis PORT; vietoje naudojamas launchSettings.json adresas
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } prievadas)
    builder.WebHost.UseUrls($"http://0.0.0.0:{prievadas}");

// Model: EF Core + PostgreSQL
builder.Services.AddDbContext<DronaiDbContext>(o =>
    o.UseNpgsql(DbPrisijungimas.Eilute(builder.Configuration, builder.Environment)));

// Slapukų šifravimo raktai laikomi duomenų bazėje, kad prisijungimas galiotų ir serverį paleidus iš naujo
builder.Services.AddDataProtection().SetApplicationName("dronai").PersistKeysToDbContext<DronaiDbContext>();

// Autentifikacija: ASP.NET Core Identity slaptažodžių maiša + slapukas (PA „Prisijungti prie paskyros“)
builder.Services.AddScoped<IPasswordHasher<PrisijungesNaudotojas>, PasswordHasher<PrisijungesNaudotojas>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "dronai.sesija";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        if (!builder.Environment.IsDevelopment()) o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

// Bendros paslaugos ir išorinių sistemų «boundary» sąsajos
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<DabartinisNaudotojas>();
builder.Services.AddScoped<ElPastoSasaja>();
builder.Services.AddScoped<RezultatuSiuntimoValdiklis>();
builder.Services.AddHttpClient<OroPrognoziuSasaja>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHostedService<PriminimuSiuntimoDarbas>();

// Controller: «control» klasės (Controllers/*Valdiklis.cs)
builder.Services.AddControllers();

var app = builder.Build();

await DbInit.UztikrintiAsync(app.Services, app.Logger);

app.UseDefaultFiles();
app.UseStaticFiles();          // View: sukompiliuota naudotojo sąsaja (frontend → wwwroot)
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
