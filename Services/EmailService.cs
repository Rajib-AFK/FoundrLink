using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using FoundrLink.Models;
using FoundrLink.Services.Interfaces;

namespace FoundrLink.Services
{
    /// <summary>
    /// Sends transactional emails through .NET Framework System.Net.Mail.SmtpClient
    /// using Web.config appSettings without hardcoding credentials.
    /// </summary>
    public class EmailService : IEmailService
    {
        private readonly string _smtpHost;
        private readonly string _smtpPortRaw;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly string _smtpFromEmail;
        private readonly string _smtpFromName;
        private readonly string _smtpEnableSslRaw;
        private readonly IValidationService _validationService = new ValidationService();

        public EmailService()
        {
            _smtpHost = ConfigurationManager.AppSettings["SmtpHost"];
            _smtpPortRaw = ConfigurationManager.AppSettings["SmtpPort"];
            _smtpUsername = ConfigurationManager.AppSettings["SmtpUsername"];
            _smtpPassword = ConfigurationManager.AppSettings["SmtpPassword"];
            _smtpFromEmail = ConfigurationManager.AppSettings["SmtpFromEmail"];
            _smtpFromName = ConfigurationManager.AppSettings["SmtpFromName"];
            _smtpEnableSslRaw = ConfigurationManager.AppSettings["SmtpEnableSsl"];
        }

        public EmailService(
            string smtpHost,
            string smtpPort,
            string smtpUsername,
            string smtpPassword,
            string smtpFromEmail,
            string smtpFromName,
            string smtpEnableSsl)
        {
            _smtpHost = smtpHost;
            _smtpPortRaw = smtpPort;
            _smtpUsername = smtpUsername;
            _smtpPassword = smtpPassword;
            _smtpFromEmail = smtpFromEmail;
            _smtpFromName = smtpFromName;
            _smtpEnableSslRaw = smtpEnableSsl;
        }

        public bool IsConfigured(out string configError)
        {
            configError = string.Empty;

            if (string.IsNullOrWhiteSpace(_smtpHost) ||
                _smtpHost.IndexOf("yourprovider", StringComparison.OrdinalIgnoreCase) >= 0 ||
                _smtpHost.IndexOf("placeholder", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                configError = "SMTP host is not configured.";
                return false;
            }

            if (!int.TryParse((_smtpPortRaw ?? string.Empty).Trim(), out int port) || port < 1 || port > 65535)
            {
                configError = "SMTP port is missing or invalid.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_smtpFromEmail) || !_validationService.ValidateEmail(_smtpFromEmail, out _))
            {
                configError = "SMTP sender email address is missing or invalid.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(_smtpUsername) && string.IsNullOrEmpty(_smtpPassword))
            {
                configError = "SMTP password is required when SMTP username is configured.";
                return false;
            }

            return true;
        }

        public ServiceResult SendPasswordResetEmail(string toEmail, string recipientName, string resetUrl)
        {
            if (!IsConfigured(out string configError))
            {
                System.Diagnostics.Trace.TraceWarning("Password reset email skipped: " + configError);
                return ServiceResult.Fail("Password reset email service is not configured. Please contact support.");
            }

            if (string.IsNullOrWhiteSpace(toEmail) || !_validationService.ValidateEmail(toEmail, out _))
            {
                return ServiceResult.Fail("A valid recipient email address is required.");
            }

            if (string.IsNullOrWhiteSpace(resetUrl))
            {
                return ServiceResult.Fail("Password reset link could not be generated.");
            }

            int port = int.Parse(_smtpPortRaw.Trim());
            bool enableSsl = true;
            if (!string.IsNullOrWhiteSpace(_smtpEnableSslRaw))
            {
                bool.TryParse(_smtpEnableSslRaw.Trim(), out enableSsl);
            }

            string fromName = string.IsNullOrWhiteSpace(_smtpFromName) ? "FoundrLink" : _smtpFromName.Trim();
            string safeRecipient = string.IsNullOrWhiteSpace(recipientName) ? "Member" : WebUtility.HtmlEncode(recipientName.Trim());
            string safeResetUrl = WebUtility.HtmlEncode(resetUrl);

            try
            {
                using (var message = new MailMessage())
                {
                    message.From = new MailAddress(_smtpFromEmail.Trim(), fromName);
                    message.To.Add(new MailAddress(toEmail.Trim()));
                    message.Subject = "Reset Your FoundrLink Password";
                    message.IsBodyHtml = true;
                    message.Body = $@"
<div style=""font-family: Arial, Helvetica, sans-serif; color: #0F172A; max-width: 560px; margin: 0 auto; line-height: 1.6;"">
    <h2 style=""color: #0F172A; margin-bottom: 12px;"">Password Reset Request</h2>
    <p>Hello {safeRecipient},</p>
    <p>We received a request to reset the password for your FoundrLink account. Click the button below to choose a new password:</p>
    <p style=""margin: 24px 0;"">
        <a href=""{safeResetUrl}"" style=""background-color: #0F172A; color: #FFFFFF; padding: 12px 22px; text-decoration: none; border-radius: 6px; font-weight: 600; display: inline-block;"">Reset Password</a>
    </p>
    <p style=""font-size: 13px; color: #475569;"">Or copy and paste this link into your browser:<br />
        <a href=""{safeResetUrl}"" style=""color: #0284C7; word-break: break-all;"">{safeResetUrl}</a>
    </p>
    <p style=""font-size: 13px; color: #64748B;"">This link is valid for <strong>1 hour</strong> and can only be used once. If you did not request a password reset, you can safely ignore this email.</p>
</div>";

                    using (var smtp = new SmtpClient(_smtpHost.Trim(), port))
                    {
                        smtp.EnableSsl = enableSsl;
                        smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                        smtp.Timeout = 15000;

                        if (!string.IsNullOrWhiteSpace(_smtpUsername))
                        {
                            smtp.UseDefaultCredentials = false;
                            smtp.Credentials = new NetworkCredential(_smtpUsername.Trim(), _smtpPassword);
                        }
                        else
                        {
                            smtp.UseDefaultCredentials = false;
                        }

                        smtp.Send(message);
                    }
                }

                return ServiceResult.Ok("Password reset email delivered successfully.");
            }
            catch (SmtpException smtpEx)
            {
                System.Diagnostics.Trace.TraceError("SMTP delivery failed (StatusCode={0}): {1}", smtpEx.StatusCode, smtpEx.Message);
                return ServiceResult.Fail("Unable to send password reset email at this time. Please try again later.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Email delivery error: " + ex.Message);
                return ServiceResult.Fail("Unable to send password reset email at this time. Please try again later.");
            }
        }
    }
}
