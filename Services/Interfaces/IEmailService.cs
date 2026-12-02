using FoundrLink.Models;

namespace FoundrLink.Services.Interfaces
{
    /// <summary>
    /// Provides transactional email delivery services using configured SMTP settings.
    /// </summary>
    public interface IEmailService
    {
        bool IsConfigured(out string configError);
        ServiceResult SendPasswordResetEmail(string toEmail, string recipientName, string resetUrl);
    }
}
