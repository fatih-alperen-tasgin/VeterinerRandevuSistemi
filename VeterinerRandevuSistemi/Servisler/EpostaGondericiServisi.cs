using System.Net;
using System.Net.Mail;

namespace VeterinerRandevuSistemi.Servisler;

public class EpostaGondericiServisi : IEpostaGonderici
{
    private readonly IConfiguration _yapilandirma;
    private readonly IHostEnvironment _ortam;
    private readonly ILogger<EpostaGondericiServisi> _gunlukleyici;

    public EpostaGondericiServisi(
        IConfiguration yapilandirma,
        IHostEnvironment ortam,
        ILogger<EpostaGondericiServisi> gunlukleyici)
    {
        _yapilandirma = yapilandirma ?? throw new ArgumentNullException(nameof(yapilandirma));
        _ortam = ortam ?? throw new ArgumentNullException(nameof(ortam));
        _gunlukleyici = gunlukleyici ?? throw new ArgumentNullException(nameof(gunlukleyici));
    }

    public async Task<EpostaGonderimSonucu> SifreSifirlamaBaglantisiGonderAsync(
        string aliciEposta,
        string sifirlamaBaglantisi,
        CancellationToken iptalBelirteci = default)
    {
        if (string.IsNullOrWhiteSpace(aliciEposta) || string.IsNullOrWhiteSpace(sifirlamaBaglantisi))
        {
            return new EpostaGonderimSonucu(false, false);
        }

        string temizAlici = aliciEposta.Trim();
        string? host = _yapilandirma["Smtp:Host"]?.Trim();
        string? portStr = _yapilandirma["Smtp:Port"]?.Trim();
        string? kullanici = _yapilandirma["Smtp:Kullanici"]?.Trim();
        string? sifre = _yapilandirma["Smtp:Sifre"];
        string? gonderen = _yapilandirma["Smtp:GonderenEposta"]?.Trim();

        bool smtpTanimliMi = !string.IsNullOrWhiteSpace(host) &&
                             int.TryParse(portStr, out int port) &&
                             port > 0 &&
                             port <= 65535 &&
                             !string.IsNullOrWhiteSpace(kullanici) &&
                             !string.IsNullOrWhiteSpace(sifre);

        if (smtpTanimliMi && int.TryParse(portStr, out int gecerliPort))
        {
            string gonderenAdresi = string.IsNullOrWhiteSpace(gonderen) ? kullanici! : gonderen;

            try
            {
                using MailMessage ileti = new MailMessage();
                ileti.From = new MailAddress(gonderenAdresi, "Veteriner Randevu Sistemi");
                ileti.To.Add(temizAlici);
                ileti.Subject = "Şifre Sıfırlama Talebi";
                ileti.IsBodyHtml = false;
                ileti.Body =
                    "Veteriner Randevu Sistemi hesabınız için şifre sıfırlama talebi alındı.\r\n\r\n" +
                    "Yeni şifre belirlemek için aşağıdaki bağlantıyı kullanabilirsiniz:\r\n" +
                    sifirlamaBaglantisi + "\r\n\r\n" +
                    "Bu talebi siz oluşturmadıysanız bu e-postayı dikkate almayınız.";

                using SmtpClient istemci = new SmtpClient(host, gecerliPort);
                istemci.EnableSsl = true;
                istemci.UseDefaultCredentials = false;
                istemci.Credentials = new NetworkCredential(kullanici, sifre);
                istemci.DeliveryMethod = SmtpDeliveryMethod.Network;
                istemci.Timeout = 10000;

                await istemci.SendMailAsync(ileti, iptalBelirteci);
                _gunlukleyici.LogInformation("Sifre sifirlama e-postasi SMTP ile gonderildi.");
                return new EpostaGonderimSonucu(true, false);
            }
            catch (Exception ex)
            {
                // Guvenlik geregi loglarda parola, jeton veya tam sifirlama baglantisi bulundurulmaz.
                _gunlukleyici.LogError(ex, "SMTP ile sifre sifirlama e-postasi gonderilemedi.");
                return new EpostaGonderimSonucu(false, false);
            }
        }

        // GelistiriciEkran modu yalnizca IsDevelopment() ortaminda etkindir; Production ortaminda baglanti asla donmez.
        if (_ortam.IsDevelopment())
        {
            _gunlukleyici.LogInformation("SMTP yapilandirilmadigi icin GelistiriciEkran sifirlama modu kullanildi.");
            return new EpostaGonderimSonucu(true, true, sifirlamaBaglantisi);
        }

        _gunlukleyici.LogWarning("SMTP ayarlari eksik oldugu icin Production ortaminda e-posta gonderilemedi.");
        return new EpostaGonderimSonucu(false, false);
    }
}
