using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using FoundrLink.Helpers;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink
{
    public partial class ForgotPassword : Page
    {
        private readonly IValidationService _validationService;
        private readonly IEmailService _emailService;

        public ForgotPassword()
        {
            _validationService = new ValidationService();
            _emailService = new EmailService();
        }

        public ForgotPassword(IEmailService emailService, IValidationService validationService)
        {
            _emailService = emailService ?? new EmailService();
            _validationService = validationService ?? new ValidationService();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                pnlNotice.Visible = false;
                pnlDevResetLink.Visible = false;
            }
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            Page.Validate("vgForgot");
            if (!Page.IsValid) return;

            pnlDevResetLink.Visible = false;
            pnlNotice.Visible = false;

            string email = txtEmail.Text.Trim();
            if (!_validationService.ValidateEmail(email, out string emailErr))
            {
                ShowNotice(emailErr, isError: true);
                return;
            }

            if (!_emailService.IsConfigured(out string smtpConfigErr))
            {
                System.Diagnostics.Trace.TraceWarning("ForgotPassword blocked: " + smtpConfigErr);
                ShowNotice("Password reset email delivery is not configured yet. Please contact the platform administrator.", isError: true);
                return;
            }

            if (!TryGetTrustedBaseUri(out Uri trustedBaseUri))
            {
                System.Diagnostics.Trace.TraceError("ForgotPassword blocked: AppBaseUrl is missing or invalid in Web.config.");
                ShowNotice("Password reset link configuration is unavailable. Please contact the platform administrator.", isError: true);
                return;
            }

            try
            {
                string userSql = "SELECT UserId, FullName, Status FROM dbo.Users WHERE Email = @Email";
                DataTable dt = DbHelper.ExecuteDataTable(userSql, DbHelper.CreateParam("@Email", SqlDbType.NVarChar, email));

                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    string status = row["Status"]?.ToString() ?? "Active";

                    if (!string.Equals(status, "Inactive", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(status, "Suspended", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(status, "Banned", StringComparison.OrdinalIgnoreCase))
                    {
                        int userId = Convert.ToInt32(row["UserId"]);
                        string fullName = row["FullName"]?.ToString() ?? "Member";

                        // Generate cryptographic secret token (32 bytes raw -> 64 hex chars)
                        string rawToken = SecurityHelper.GenerateSecureToken(32);
                        string tokenHash = SecurityHelper.HashToken(rawToken);
                        DateTime expiresAt = DateTime.UtcNow.AddHours(1);

                        // Invalidate prior unused tokens and store new hashed token atomically
                        DbHelper.ExecuteInTransaction((conn, tx) =>
                        {
                            using (var invalidateCmd = conn.CreateCommand())
                            {
                                invalidateCmd.Transaction = tx;
                                invalidateCmd.CommandText = "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE UserId = @UserId AND IsUsed = 0;";
                                invalidateCmd.Parameters.Add(DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                                invalidateCmd.ExecuteNonQuery();
                            }

                            using (var insertCmd = conn.CreateCommand())
                            {
                                insertCmd.Transaction = tx;
                                insertCmd.CommandText = @"
                                    INSERT INTO dbo.PasswordResetTokens (UserId, TokenHash, ExpiresAt, IsUsed, CreatedAt)
                                    VALUES (@UserId, @TokenHash, @ExpiresAt, 0, SYSUTCDATETIME());";
                                insertCmd.Parameters.Add(DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                                insertCmd.Parameters.Add(DbHelper.CreateParam("@TokenHash", SqlDbType.NVarChar, tokenHash));
                                insertCmd.Parameters.Add(DbHelper.CreateParam("@ExpiresAt", SqlDbType.DateTime2, expiresAt));
                                insertCmd.ExecuteNonQuery();
                            }
                        });

                        // Build reset URL exclusively from trusted configured AppBaseUrl
                        Uri resetEndpoint = new Uri(trustedBaseUri, ResolveUrl("~/ResetPassword.aspx"));
                        string resetUrl = resetEndpoint.AbsoluteUri + "?token=" + Uri.EscapeDataString(rawToken);

                        var sendResult = _emailService.SendPasswordResetEmail(email, fullName, resetUrl);
                        if (!sendResult.Success)
                        {
                            // Revoke the undelivered token so unused dead tokens do not persist
                            try
                            {
                                DbHelper.ExecuteNonQuery(
                                    "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE TokenHash = @TokenHash AND IsUsed = 0;",
                                    DbHelper.CreateParam("@TokenHash", SqlDbType.NVarChar, tokenHash));
                            }
                            catch (Exception revokeEx)
                            {
                                System.Diagnostics.Trace.TraceError("Failed to revoke undelivered reset token: " + revokeEx.Message);
                            }

                            ShowNotice(sendResult.Message ?? "We were unable to send the password reset email. Please try again later.", isError: true);
                            return;
                        }
                    }
                }

                // Consistent confirmation regardless of whether email is registered to prevent account enumeration
                ShowNotice(
                    "If an active account exists with <strong>" + Server.HtmlEncode(email) + "</strong>, a password reset link has been sent to your email address. Please check your inbox.",
                    isError: false);
                pnlForm.Visible = false;
            }
            catch (SqlException sqlEx)
            {
                System.Diagnostics.Trace.TraceError("ForgotPassword database error: " + sqlEx.Message);
                ShowNotice("We are unable to process your password reset request due to a temporary database issue. Please try again later.", isError: true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ForgotPassword error: " + ex.Message);
                ShowNotice("An error occurred while processing your request. Please try again later.", isError: true);
            }
        }

        private bool TryGetTrustedBaseUri(out Uri baseUri)
        {
            baseUri = null;
            string configured = ConfigurationManager.AppSettings["AppBaseUrl"]?.Trim();
            if (string.IsNullOrWhiteSpace(configured))
            {
                return false;
            }

            if (!Uri.TryCreate(configured, UriKind.Absolute, out Uri parsed))
            {
                return false;
            }

            if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            baseUri = parsed;
            return true;
        }

        private void ShowNotice(string htmlMessage, bool isError)
        {
            litNoticeMessage.Text = htmlMessage;
            pnlNotice.CssClass = isError ? "alert alert-danger py-3 small mb-4" : "alert alert-info py-3 small mb-4";
            pnlNotice.Visible = true;
        }
    }
}
