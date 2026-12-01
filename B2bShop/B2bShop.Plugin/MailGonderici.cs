using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace B2bShop.Plugin
{
    /// <summary>
    /// SMTP ile HTML mail (birden fazla alıcı). MailKit kullanılır: .NET'in SmtpClient'ı 465 (doğrudan SSL) portunu
    /// desteklemez ve zaman aşımına düşer. Port 465 → bağlanırken SSL, diğerleri → SSL açıksa STARTTLS.
    /// </summary>
    public static class MailGonderici
    {
        public static SecureSocketOptions Guvenlik(int port, bool ssl) =>
            port == 465 ? SecureSocketOptions.SslOnConnect : ssl ? SecureSocketOptions.StartTls : SecureSocketOptions.StartTlsWhenAvailable;

        public static async Task<bool> GonderAsync(string host, int port, bool ssl, string kullanici, string parola,
            string gonderenAdi, IEnumerable<string> alicilar, string konu, string htmlGovde)
        {
            try
            {
                var mesaj = new MimeMessage();
                mesaj.From.Add(new MailboxAddress(string.IsNullOrWhiteSpace(gonderenAdi) ? kullanici : gonderenAdi, kullanici));
                foreach (var a in alicilar) if (!string.IsNullOrWhiteSpace(a)) mesaj.To.Add(MailboxAddress.Parse(a.Trim()));
                if (mesaj.To.Count == 0) return false;
                mesaj.Subject = konu;
                mesaj.Body = new BodyBuilder { HtmlBody = htmlGovde }.ToMessageBody();

                using var smtp = new SmtpClient { Timeout = 20000 };
                await smtp.ConnectAsync(host, port, Guvenlik(port, ssl));
                await smtp.AuthenticateAsync(kullanici, parola);
                await smtp.SendAsync(mesaj);
                await smtp.DisconnectAsync(true);
                return true;
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex, "Mail gönderilemedi: " + konu);
                return false;
            }
        }
    }
}
