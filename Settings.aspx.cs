using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Helpers;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink
{
    public partial class Settings : Page
    {
        private static readonly string[] PermittedAvailabilities = { "Full-time", "Part-time", "Side Hustle / Nights & Weekends", "Advisory" };
        private readonly IValidationService _validationService = new ValidationService();
        private int CurrentUserId;

        protected void Page_Load(object sender, EventArgs e)
        {
            int? loggedInUserId = SecurityHelper.GetCurrentUserId();
            if (!loggedInUserId.HasValue)
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }
            CurrentUserId = loggedInUserId.Value;

            if (Page.Form != null)
            {
                Page.Form.Enctype = "multipart/form-data";
            }

            pnlAlertSuccess.Visible = false;
            pnlAlertError.Visible = false;

            if (!IsPostBack)
            {
                LoadUserData();
            }
        }

        private void LoadUserData()
        {
            try
            {
                string sql = "SELECT UserId, FullName, Email, Role, Title, Location, Bio, AvatarUrl, Company FROM Users WHERE UserId = @UserId";
                DataTable dt = DbHelper.ExecuteDataTable(sql, new SqlParameter("@UserId", CurrentUserId));

                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    string fullName = r["FullName"].ToString().Trim();
                    txtFullName.Text = fullName;
                    var nameParts = fullName.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                    txtFirstName.Text = nameParts.Length > 0 ? nameParts[0] : string.Empty;
                    txtLastName.Text = nameParts.Length > 1 ? nameParts[1] : string.Empty;
                    txtEmail.Text = r["Email"].ToString();
                    txtTitle.Text = r["Title"] != DBNull.Value ? r["Title"].ToString() : "";
                    txtCompany.Text = r["Company"] != DBNull.Value ? r["Company"].ToString() : "";
                    txtLocation.Text = r["Location"] != DBNull.Value ? r["Location"].ToString() : "";
                    txtBio.Text = r["Bio"] != DBNull.Value ? r["Bio"].ToString() : "";
                    txtAvatarUrl.Text = r["AvatarUrl"] != DBNull.Value ? r["AvatarUrl"].ToString() : "";

                    string role = r["Role"]?.ToString();
                    if (ddlRole.Items.FindByValue(role) != null)
                    {
                        ddlRole.SelectedValue = role;
                    }

                    imgAvatarPreview.ImageUrl = !string.IsNullOrEmpty(txtAvatarUrl.Text) 
                        ? txtAvatarUrl.Text 
                        : "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=120";
                }

                // Load Founder Profile preferences
                string profSql = "SELECT Skills, ICanOffer, LookingFor, Availability, Interests FROM dbo.FounderProfiles WHERE UserId = @UserId";
                DataTable dtProf = DbHelper.ExecuteDataTable(profSql, new SqlParameter("@UserId", CurrentUserId));
                if (dtProf.Rows.Count > 0)
                {
                    DataRow pr = dtProf.Rows[0];
                    txtSkills.Text = pr["Skills"] != DBNull.Value ? pr["Skills"].ToString() : "";
                    txtCanOffer.Text = pr["ICanOffer"] != DBNull.Value ? pr["ICanOffer"].ToString() : "";
                    txtLookingFor.Text = pr["LookingFor"] != DBNull.Value ? pr["LookingFor"].ToString() : "";
                    txtInterests.Text = pr["Interests"] != DBNull.Value ? pr["Interests"].ToString() : "";

                    string avail = pr["Availability"]?.ToString();
                    if (!string.IsNullOrEmpty(avail) && ddlAvailability.Items.FindByValue(avail) != null)
                    {
                        ddlAvailability.SelectedValue = avail;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadUserData error: " + ex);
                litAlertError.Text = "An error occurred while loading profile data. Please refresh the page.";
                pnlAlertError.Visible = true;
            }
        }

        protected void cvAvatar_ServerValidate(object source, ServerValidateEventArgs args)
        {
            if (!fuAvatar.HasFile)
            {
                args.IsValid = true;
                return;
            }

            const int maxSizeBytes = 5 * 1024 * 1024;
            if (!SecurityHelper.ValidateUploadedImage(fuAvatar.PostedFile, maxSizeBytes, out string uploadError))
            {
                cvAvatar.ErrorMessage = uploadError;
                args.IsValid = false;
                return;
            }
            args.IsValid = true;
        }

        protected void cvProfileName_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string combined = GetCombinedFullName();
            args.IsValid = !string.IsNullOrWhiteSpace(combined) && combined.Length >= 2 && combined.Length <= 200;
        }

        protected void cvEmailUnique_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string email = (args.Value ?? string.Empty).Trim();
            if (!_validationService.ValidateEmail(email, out _))
            {
                args.IsValid = true;
                return;
            }

            string checkEmailSql = "SELECT COUNT(1) FROM Users WHERE Email = @Email AND UserId <> @UserId";
            int exists = Convert.ToInt32(DbHelper.ExecuteScalar(checkEmailSql,
                new SqlParameter("@Email", email),
                new SqlParameter("@UserId", CurrentUserId)));
            args.IsValid = exists == 0;
        }

        protected void cvBioLength_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string bio = (args.Value ?? string.Empty).Trim();
            args.IsValid = bio.Length <= 2000;
        }

        protected void cvNewPasswordPolicy_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string newPass = args.Value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(newPass) || newPass.Length < 8 || newPass.Length > 128)
            {
                args.IsValid = true; // Length and required checks handled by rfvNewPassword and revNewPassword
                return;
            }
            if (!_validationService.ValidatePassword(newPass, out string err))
            {
                cvNewPasswordPolicy.ErrorMessage = err;
                args.IsValid = false;
                return;
            }
            args.IsValid = true;
        }

        private string GetCombinedFullName()
        {
            string first = _validationService.SanitizeText(txtFirstName.Text);
            string last = _validationService.SanitizeText(txtLastName.Text);
            return string.IsNullOrWhiteSpace(last) ? first : (first + " " + last).Trim();
        }

        protected void btnSaveProfile_Click(object sender, EventArgs e)
        {
            Page.Validate("ProfileGroup");
            if (!Page.IsValid) return;

            string fullName = GetCombinedFullName();
            txtFullName.Text = fullName;
            string email = txtEmail.Text.Trim();
            string title = _validationService.SanitizeText(txtTitle.Text);
            string company = _validationService.SanitizeText(txtCompany.Text);
            string location = _validationService.SanitizeText(txtLocation.Text);
            string bio = _validationService.SanitizeText(txtBio.Text);
            string avatarUrl = txtAvatarUrl.Text.Trim();
            string newSavedPhysicalPath = null;

            // Handle file upload if a file was provided
            if (fuAvatar.HasFile)
            {
                const int maxSizeBytes = 5 * 1024 * 1024;
                if (!SecurityHelper.ValidateUploadedImage(fuAvatar.PostedFile, maxSizeBytes, out string uploadError))
                {
                    litAlertError.Text = uploadError;
                    pnlAlertError.Visible = true;
                    return;
                }

                try
                {
                    string ext = Path.GetExtension(fuAvatar.FileName).ToLowerInvariant();
                    string folderVirtualPath = "~/Images/Avatars/";
                    string folderPhysicalPath = Server.MapPath(folderVirtualPath);
                    if (!Directory.Exists(folderPhysicalPath))
                    {
                        Directory.CreateDirectory(folderPhysicalPath);
                    }

                    string fileName = string.Format("avatar_{0}_{1:N}{2}", CurrentUserId, Guid.NewGuid(), ext);
                    string saveFullPath = Path.Combine(folderPhysicalPath, fileName);

                    fuAvatar.SaveAs(saveFullPath);
                    newSavedPhysicalPath = saveFullPath;

                    // Update avatar URL to new upload
                    avatarUrl = ResolveUrl(folderVirtualPath + fileName);
                    txtAvatarUrl.Text = avatarUrl;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Avatar save error: " + ex);
                    litAlertError.Text = "An error occurred while saving the profile image. Previous photo has been preserved.";
                    pnlAlertError.Visible = true;
                    return;
                }
            }

            try
            {
                // Check if email already used by someone else
                string checkEmailSql = "SELECT COUNT(1) FROM Users WHERE Email = @Email AND UserId <> @UserId";
                int exists = Convert.ToInt32(DbHelper.ExecuteScalar(checkEmailSql, new SqlParameter("@Email", email), new SqlParameter("@UserId", CurrentUserId)));
                if (exists > 0)
                {
                    if (!string.IsNullOrEmpty(newSavedPhysicalPath) && File.Exists(newSavedPhysicalPath))
                    {
                        try { File.Delete(newSavedPhysicalPath); } catch { }
                    }

                    litAlertError.Text = "This email is already in use by another account.";
                    pnlAlertError.Visible = true;
                    return;
                }

                // Explicitly omitted Role from update to prevent unauthorized privilege escalation
                string updateSql = @"
                    UPDATE Users
                    SET FullName = @FullName,
                        Email = @Email,
                        Title = @Title,
                        Company = @Company,
                        Location = @Location,
                        Bio = @Bio,
                        AvatarUrl = @AvatarUrl,
                        UpdatedAt = SYSUTCDATETIME()
                    WHERE UserId = @UserId
                ";

                SqlParameter[] p = new SqlParameter[]
                {
                    new SqlParameter("@FullName", fullName),
                    new SqlParameter("@Email", email),
                    new SqlParameter("@Title", (object)title ?? DBNull.Value),
                    new SqlParameter("@Company", (object)company ?? DBNull.Value),
                    new SqlParameter("@Location", (object)location ?? DBNull.Value),
                    new SqlParameter("@Bio", (object)bio ?? DBNull.Value),
                    new SqlParameter("@AvatarUrl", (object)avatarUrl ?? DBNull.Value),
                    new SqlParameter("@UserId", CurrentUserId)
                };

                DbHelper.ExecuteNonQuery(updateSql, p);

                // Update or create FounderProfiles completion and base location
                int completion = 40;
                if (!string.IsNullOrWhiteSpace(title)) completion += 15;
                if (!string.IsNullOrWhiteSpace(location)) completion += 15;
                if (!string.IsNullOrWhiteSpace(bio)) completion += 15;
                if (!string.IsNullOrWhiteSpace(avatarUrl)) completion += 15;

                string syncProfileSql = @"
                    IF EXISTS (SELECT 1 FROM dbo.FounderProfiles WHERE UserId = @UserId)
                    BEGIN
                        UPDATE dbo.FounderProfiles
                        SET BaseLocation = COALESCE(@Location, BaseLocation),
                            ProfileCompletionPercentage = @Completion
                        WHERE UserId = @UserId;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO dbo.FounderProfiles (UserId, BaseLocation, ProfileCompletionPercentage)
                        VALUES (@UserId, @Location, @Completion);
                    END";

                DbHelper.ExecuteNonQuery(syncProfileSql,
                    new SqlParameter("@UserId", CurrentUserId),
                    new SqlParameter("@Location", string.IsNullOrWhiteSpace(location) ? (object)DBNull.Value : location),
                    new SqlParameter("@Completion", completion));

                // Update session cache
                Session["FullName"] = fullName;
                Session["Email"] = email;
                if (!string.IsNullOrEmpty(avatarUrl)) Session["AvatarUrl"] = avatarUrl;

                imgAvatarPreview.ImageUrl = !string.IsNullOrEmpty(avatarUrl) ? avatarUrl : "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=120";

                litAlertSuccess.Text = "Your profile information and photo have been saved successfully.";
                pnlAlertSuccess.Visible = true;
            }
            catch (Exception ex)
            {
                // Clean up orphaned file on database failure
                if (!string.IsNullOrEmpty(newSavedPhysicalPath) && File.Exists(newSavedPhysicalPath))
                {
                    try { File.Delete(newSavedPhysicalPath); } catch { }
                }

                System.Diagnostics.Trace.TraceError("SaveProfile error: " + ex);
                litAlertError.Text = "An error occurred while saving your profile. Please try again.";
                pnlAlertError.Visible = true;
            }
        }

        protected void cvSkillsLength_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? string.Empty).Trim().Length <= 500;
        }

        protected void cvAvailability_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedAvailabilities, a => string.Equals(a, args.Value, StringComparison.Ordinal));
        }

        protected void cvInterestsLength_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? string.Empty).Trim().Length <= 500;
        }

        protected void cvCanOfferLength_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? string.Empty).Trim().Length <= 2000;
        }

        protected void cvLookingForLength_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? string.Empty).Trim().Length <= 2000;
        }

        protected void btnSaveFounderProfile_Click(object sender, EventArgs e)
        {
            Page.Validate("FounderProfileGroup");
            if (!Page.IsValid) return;

            string skills = _validationService.SanitizeText(txtSkills.Text);
            string availability = ddlAvailability.SelectedValue;
            string interests = _validationService.SanitizeText(txtInterests.Text);
            string canOffer = _validationService.SanitizeText(txtCanOffer.Text);
            string lookingFor = _validationService.SanitizeText(txtLookingFor.Text);

            try
            {
                // Dynamic profile completion evaluation
                int completion = 40;
                if (!string.IsNullOrWhiteSpace(txtTitle.Text)) completion += 10;
                if (!string.IsNullOrWhiteSpace(txtLocation.Text)) completion += 10;
                if (!string.IsNullOrWhiteSpace(txtBio.Text)) completion += 10;
                if (!string.IsNullOrWhiteSpace(txtAvatarUrl.Text)) completion += 10;
                if (!string.IsNullOrWhiteSpace(skills)) completion += 10;
                if (!string.IsNullOrWhiteSpace(canOffer)) completion += 10;

                string saveSql = @"
                    IF EXISTS (SELECT 1 FROM dbo.FounderProfiles WHERE UserId = @UserId)
                    BEGIN
                        UPDATE dbo.FounderProfiles
                        SET Skills = @Skills,
                            Availability = @Availability,
                            Interests = @Interests,
                            ICanOffer = @ICanOffer,
                            LookingFor = @LookingFor,
                            ProfileCompletionPercentage = @Completion
                        WHERE UserId = @UserId;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO dbo.FounderProfiles (UserId, Skills, Availability, Interests, ICanOffer, LookingFor, ProfileCompletionPercentage)
                        VALUES (@UserId, @Skills, @Availability, @Interests, @ICanOffer, @LookingFor, @Completion);
                    END";

                DbHelper.ExecuteNonQuery(saveSql,
                    new SqlParameter("@UserId", CurrentUserId),
                    new SqlParameter("@Skills", (object)skills ?? DBNull.Value),
                    new SqlParameter("@Availability", (object)availability ?? "Full-time"),
                    new SqlParameter("@Interests", (object)interests ?? DBNull.Value),
                    new SqlParameter("@ICanOffer", (object)canOffer ?? DBNull.Value),
                    new SqlParameter("@LookingFor", (object)lookingFor ?? DBNull.Value),
                    new SqlParameter("@Completion", Math.Min(100, completion)));

                litAlertSuccess.Text = "Your co-founder matching profile and preferences have been successfully updated.";
                pnlAlertSuccess.Visible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("SaveFounderProfile error: " + ex);
                litAlertError.Text = "An error occurred while saving your co-founder preferences. Please try again.";
                pnlAlertError.Visible = true;
            }
        }

        protected void btnUpdatePassword_Click(object sender, EventArgs e)
        {
            Page.Validate("PasswordGroup");
            if (!Page.IsValid) return;

            // ASVS V2.1: Do not trim or alter passwords
            string currentPass = txtCurrentPassword.Text;
            string newPass = txtNewPassword.Text;

            if (string.IsNullOrWhiteSpace(currentPass))
            {
                litAlertError.Text = "Please provide your current password.";
                pnlAlertError.Visible = true;
                return;
            }

            if (!_validationService.ValidatePassword(newPass, out string policyErr))
            {
                litAlertError.Text = policyErr;
                pnlAlertError.Visible = true;
                return;
            }

            if (!string.Equals(newPass, txtConfirmPassword.Text, StringComparison.Ordinal))
            {
                litAlertError.Text = "New password and confirm password do not match.";
                pnlAlertError.Visible = true;
                return;
            }

            try
            {
                // Fetch stored password hash
                string sql = "SELECT PasswordHash FROM Users WHERE UserId = @UserId";
                object hashObj = DbHelper.ExecuteScalar(sql, new SqlParameter("@UserId", CurrentUserId));

                if (hashObj == null || !SecurityHelper.VerifyPassword(currentPass, hashObj.ToString()))
                {
                    litAlertError.Text = "The current password you entered is incorrect.";
                    pnlAlertError.Visible = true;
                    return;
                }

                // Hash and update
                string newHash = SecurityHelper.HashPassword(newPass);
                string updatePassSql = "UPDATE Users SET PasswordHash = @Hash, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId";
                DbHelper.ExecuteNonQuery(updatePassSql, new SqlParameter("@Hash", newHash), new SqlParameter("@UserId", CurrentUserId));

                txtCurrentPassword.Text = string.Empty;
                txtNewPassword.Text = string.Empty;
                txtConfirmPassword.Text = string.Empty;

                litAlertSuccess.Text = "Your password has been successfully updated.";
                pnlAlertSuccess.Visible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("UpdatePassword error: " + ex);
                litAlertError.Text = "An error occurred while updating your password. Please try again.";
                pnlAlertError.Visible = true;
            }
        }

        protected void btnDeactivate_Click(object sender, EventArgs e)
        {
            try
            {
                string sql = "UPDATE Users SET Status = 'Inactive', UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId";
                DbHelper.ExecuteNonQuery(sql, new SqlParameter("@UserId", CurrentUserId));

                SecurityHelper.Logout();
                Response.Redirect("~/Login.aspx?deactivated=1");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Deactivate account error: " + ex);
                litAlertError.Text = "An error occurred while deactivating your account. Please try again.";
                pnlAlertError.Visible = true;
            }
        }
    }
}
