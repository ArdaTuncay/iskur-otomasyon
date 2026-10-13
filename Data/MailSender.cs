using System.Net;
using System.Net.Mail;
using System.Text;

namespace IskurOtomasyon.Data;

// E-posta gönderir (.NET'in kendi SmtpClient'ı, ek paket yok). Ayar appsettings.json > "Mail" bölümünde:
// SmtpHost boşsa mail gönderilmez, App_Data/mails klasörüne .eml dosyası olarak yazılır (çift tıklayınca posta
// programında açılır). SmtpHost doluysa gerçek sunucu kullanılır; kullanıcı adı ve şifre user-secrets'ta durur.
public class MailSender
{
    private readonly IConfiguration _config;
    private readonly string _pickupFolder;

    public MailSender(IConfiguration config, string contentRootPath)
    {
        _config = config;
        _pickupFolder = Path.Combine(contentRootPath, "App_Data", "mails");
    }

    // Gönderildiyse true. Bildirim gönderilemezse asıl işlem (onay, kayıt) bozulmasın diye hata fırlatılmaz.
    public async Task<bool> SendAsync(string? to, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(to)) return false;

        using var message = new MailMessage(_config["Mail:From"] ?? "iskur-takip@example.com", to, subject, body);
        message.SubjectEncoding = Encoding.UTF8;   // Türkçe harfler bozulmasın
        message.BodyEncoding = Encoding.UTF8;
        using var client = CreateClient();
        try
        {
            await client.SendMailAsync(message);
            return true;
        }
        catch (SmtpException)
        {
            return false;
        }
    }

    private SmtpClient CreateClient()
    {
        var host = _config["Mail:SmtpHost"];
        if (string.IsNullOrEmpty(host))
        {
            Directory.CreateDirectory(_pickupFolder);
            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = _pickupFolder
            };
        }

        return new SmtpClient(host, int.Parse(_config["Mail:SmtpPort"] ?? "587"))
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_config["Mail:SmtpUser"], _config["Mail:SmtpPassword"])
        };
    }
}
