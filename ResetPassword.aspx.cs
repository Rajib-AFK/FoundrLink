using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Helpers;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink
{
    public partial class ResetPassword : Page
    {
        private readonly IValidationService _validationService = new ValidationService();
        private string TokenParam => Request.QueryString["token"]?.Trim();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ValidateResetToken();
            }
        }

        private bool ValidateResetToken(out int tokenId, out int userId)
        {
            tokenId = 0;
            userId = 0;

            if (string.IsNullOrWhiteSpace(TokenParam))
            {
                ShowTokenError("No reset token was supplied.");
                return false;
            }

            try
            {
                string tokenHash = SecurityHelper.HashToken(TokenParam);

                string sql = @"
                    SELECT TokenId, UserId, ExpiresAt, IsUsed 
                    FROM dbo.PasswordResetTokens 
                    WHERE TokenHash = @TokenHash";

                DataTable dt = DbHelper.ExecuteDataTable(sql, DbHelper.CreateParam("@TokenHash", SqlDbType.NVarChar, tokenHash));

                if (dt.Rows.Count == 0)
                {
                    ShowTokenError("The password reset token is invalid or does not exist.");
                    return false;
                }

                DataRow row = dt.Rows[0];
                bool isUsed = Convert.ToBoolean(row["IsUsed"]);
                DateTime expiresAtUtc = DateTime.SpecifyKind(Convert.ToDateTime(row["ExpiresAt"]), DateTimeKind.Utc);

                if (isUsed)
                {
                    ShowTokenError("This password reset token has already been used. Please request a new link.");
                    return false;
                }

                if (DateTime.UtcNow > expiresAtUtc)
                {
                    ShowTokenError("This password reset link has expired. Reset links are only valid for 1 hour.");
                    return false;
                }

                tokenId = Convert.ToInt32(row["TokenId"]);
                userId = Convert.ToInt32(row["UserId"]);
                return true;
            }
            catch (SqlException sqlEx)
            {
                System.Diagnostics.Trace.TraceError("ValidateResetToken database error: " + sqlEx.Message);
                ShowTokenError("Unable to verify your reset link due to a temporary database issue. Please try again later.");
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ValidateResetToken error: " + ex.Message);
                ShowTokenError("An error occurred while validating the reset token. Please try again.");
                return false;
            }
        }

        private bool ValidateResetToken()
        {
            return ValidateResetToken(out _, out _);
        }

        private void ShowTokenError(string message)
        {
            pnlInvalidToken.Visible = true;
            litInvalidTokenMsg.Text = Server.HtmlEncode(message);
            pnlResetForm.Visible = false;
            pnlSuccess.Visible = false;
        }

        protected void cvPasswordPolicy_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string password = args.Value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 128)
            {
                args.IsValid = true; // Length and required checks handled by rfvNewPassword and revNewPassword
                return;
            }
            if (!_validationService.ValidatePassword(password, out string errorMsg))
            {
                cvPasswordPolicy.ErrorMessage = errorMsg;
                args.IsValid = false;
                return;
            }
            args.IsValid = true;
        }

        protected void btnResetPassword_Click(object sender, EventArgs e)
        {
            Page.Validate("vgReset");
            if (!Page.IsValid) return;

            if (!ValidateResetToken(out int tokenId, out int userId))
            {
                return;
            }

            string newPassword = txtNewPassword.Text;
            if (!_validationService.ValidatePassword(newPassword, out string passwordErr))
            {
                ShowTokenError(passwordErr);
                return;
            }

            try
            {
                string tokenHash = SecurityHelper.HashToken(TokenParam);
                string passwordHash = SecurityHelper.HashPassword(newPassword);

                // Atomically consume the single-use token and update user password inside one transaction
                DbHelper.ExecuteInTransaction((conn, tx) =>
                {
                    using (var consumeCmd = conn.CreateCommand())
                    {
                        consumeCmd.Transaction = tx;
                        consumeCmd.CommandText = @"
                            UPDATE dbo.PasswordResetTokens 
                            SET IsUsed = 1 
                            WHERE TokenId = @TokenId 
                              AND TokenHash = @TokenHash 
                              AND IsUsed = 0 
                              AND ExpiresAt > SYSUTCDATETIME();";
                        consumeCmd.Parameters.Add(DbHelper.CreateParam("@TokenId", SqlDbType.Int, tokenId));
                        consumeCmd.Parameters.Add(DbHelper.CreateParam("@TokenHash", SqlDbType.NVarChar, tokenHash));
                        int consumed = consumeCmd.ExecuteNonQuery();
                        if (consumed != 1)
                        {
                            throw new InvalidOperationException("TOKEN_CONSUMED_OR_EXPIRED");
                        }
                    }

                    using (var updateCmd = conn.CreateCommand())
                    {
                        updateCmd.Transaction = tx;
                        updateCmd.CommandText = @"
                            UPDATE dbo.Users 
                            SET PasswordHash = @PasswordHash, UpdatedAt = SYSUTCDATETIME() 
                            WHERE UserId = @UserId;";
                        updateCmd.Parameters.Add(DbHelper.CreateParam("@PasswordHash", SqlDbType.NVarChar, passwordHash));
                        updateCmd.Parameters.Add(DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                        int updated = updateCmd.ExecuteNonQuery();
                        if (updated != 1)
                        {
                            throw new InvalidOperationException("USER_NOT_FOUND");
                        }
                    }

                    using (var cleanupCmd = conn.CreateCommand())
                    {
                        cleanupCmd.Transaction = tx;
                        cleanupCmd.CommandText = @"
                            UPDATE dbo.PasswordResetTokens 
                            SET IsUsed = 1 
                            WHERE UserId = @UserId AND IsUsed = 0;";
                        cleanupCmd.Parameters.Add(DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                        cleanupCmd.ExecuteNonQuery();
                    }
                });

                // ASVS V7.3: Terminate session if reset was performed in active browser session
                if (SecurityHelper.GetCurrentUserId() == userId)
                {
                    SecurityHelper.Logout();
                }

                Response.Redirect("~/Login.aspx?reset=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (InvalidOperationException opEx) when (opEx.Message == "TOKEN_CONSUMED_OR_EXPIRED")
            {
                ShowTokenError("This password reset link is invalid, has expired, or has already been used.");
            }
            catch (SqlException sqlEx)
            {
                System.Diagnostics.Trace.TraceError("btnResetPassword database error: " + sqlEx.Message);
                ShowTokenError("A database error occurred while updating your password. Please try again later.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("btnResetPassword error: " + ex.Message);
                ShowTokenError("An error occurred while updating your password. Please try again.");
            }
        }
    }
}
