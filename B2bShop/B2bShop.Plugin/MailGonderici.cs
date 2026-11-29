using System.Net;
using System.Net.Mail;

namespace B2bShop.Plugin
{
    /// <summary>SMTP ile HTML mail (b2b'deki MailPlugin ile aynı mantık, birden fazla alıcı)</summary>
    public static class MailGonderici
    {
        public static async Task<bool> GonderAsync(string host, int port, bool ssl, string kullanici, string parola,
            string gonderenAdi, IEnumerable<string> alicilar, string konu, string htmlGovde)
        {
            try
            {
                using var smtp = new SmtpClient(host, port) { EnableSsl = ssl, Credentials = new NetworkCredential(kullanici, parola), Timeout = 20000 };
                using var mesaj = new MailMessage
                {
                    From = new MailAddress(kullanici, string.IsNullOrWhiteSpace(gonderenAdi) ? kullanici : gonderenAdi),
                    Subject = konu, Body = htmlGovde, IsBodyHtml = true,
                    BodyEncoding = System.Text.Encoding.UTF8, SubjectEncoding = System.Text.Encoding.UTF8
                };
                foreach (var a in alicilar) mesaj.To.Add(a);
                if (mesaj.To.Count == 0) return false;
                await smtp.SendMailAsync(mesaj);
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
