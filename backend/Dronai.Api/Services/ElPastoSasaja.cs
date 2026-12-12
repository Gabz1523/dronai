using System.Net;
using System.Net.Mail;
using System.Text;

namespace Dronai.Api.Services;

/// <summary>
/// «boundary» sąsaja su išorine sistema „El. pašto serveris“.
/// Jei appsettings.json nurodytas SMTP serveris, laiškai siunčiami juo. Kitaip (kūrimo ir demonstravimo aplinkoje)
/// kiekvienas laiškas įrašomas į aplanką „SiunciamiLaiskai“ ir į žurnalą, kad siuntimą būtų galima patikrinti.
/// Debesyje failai neišlieka, todėl ten visas laiškas įrašomas tik į žurnalą.
/// </summary>
public class ElPastoSasaja(IConfiguration config, IWebHostEnvironment env, ILogger<ElPastoSasaja> logger)
{
    public async Task SiustiLaiskaAsync(string gavejas, string tema, string turinys)
    {
        var host = config["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            if (!env.IsDevelopment())
            {
                logger.LogInformation("El. laiškas → {Gavejas} | {Tema}\n{Turinys}", gavejas, tema, turinys);
                return;
            }

            logger.LogInformation("El. laiškas → {Gavejas} | {Tema}", gavejas, tema);
            var dir = Path.Combine(env.ContentRootPath, "SiunciamiLaiskai");
            Directory.CreateDirectory(dir);
            var failas = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid().ToString()[..6]}.txt");
            await File.WriteAllTextAsync(failas, $"Kam: {gavejas}\nTema: {tema}\n\n{turinys}\n", new UTF8Encoding(false));
            return;
        }

        try
        {
            using var smtp = new SmtpClient(host, config.GetValue("Smtp:Port", 587)) { EnableSsl = true };
            var naudotojas = config["Smtp:Naudotojas"];
            if (!string.IsNullOrEmpty(naudotojas))
                smtp.Credentials = new NetworkCredential(naudotojas, config["Smtp:Slaptazodis"]);
            using var laiskas = new MailMessage(config["Smtp:Siuntejas"] ?? "pranesimai@dronai.lt", gavejas, tema, turinys);
            await smtp.SendMailAsync(laiskas);
        }
        catch (Exception e) when (e is SmtpException or InvalidOperationException)
        {
            // Laiško neišsiuntimas neatšaukia jau atlikto veiksmo – klaida įrašoma į žurnalą
            logger.LogError(e, "Nepavyko išsiųsti laiško {Gavejas}", gavejas);
        }
    }
}
