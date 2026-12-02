using System;
using System.Data;
using System.IO;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Helpers;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink
{
    public partial class ManageStartup : Page
    {
        private static readonly string[] PermittedIndustries = { "", "AI/ML", "FinTech", "HealthTech", "Sustainability", "PropTech", "Climate Tech", "B2B SaaS" };
        private static readonly string[] PermittedStages = { "", "Pre-Seed", "Seed Stage", "Series A", "MVP" };
        private static readonly string[] PermittedCommitments = { "Full-time / Equity", "Part-time / Equity", "Sweat Equity Only", "Salaried + Equity", "Flexible" };
        private readonly IValidationService _validationService = new ValidationService();
        private int? _startupId = null;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SecurityHelper.IsUserLoggedIn())
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }

            if (!string.IsNullOrEmpty(Request.QueryString["id"]))
            {
                if (int.TryParse(Request.QueryString["id"], out int sId) && sId > 0)
                {
                    _startupId = sId;
                }
                else
                {
                    Response.Redirect("~/MyStartups.aspx");
                    return;
                }
            }

            if (!IsPostBack)
            {
                if (_startupId.HasValue)
                {
                    LoadStartupData(_startupId.Value);
                    btnDelete.Visible = true;
                }
            }
        }

        private void LoadStartupData(int startupId)
        {
            try
            {
                int currentUserId = SecurityHelper.GetCurrentUserId().Value;
                bool isAdmin = SecurityHelper.IsUserAdmin();

                string sql = "SELECT * FROM dbo.Startups WHERE StartupId = @StartupId";
                DataTable dt = DbHelper.ExecuteDataTable(sql, DbHelper.CreateParam("@StartupId", SqlDbType.Int, startupId));
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    int founderId = Convert.ToInt32(r["FounderId"]);

                    // ASVS V8: Enforce object-level authorization (IDOR protection)
                    if (founderId != currentUserId && !isAdmin)
                    {
                        System.Diagnostics.Trace.TraceWarning($"IDOR attempt: User {currentUserId} attempted to view/edit Startup {startupId} owned by {founderId}.");
                        Response.Redirect("~/ExploreStartups.aspx");
                        return;
                    }

                    txtName.Text = r["Name"]?.ToString();
                    txtTagline.Text = r["Tagline"]?.ToString();
                    if (ddlIndustry.Items.FindByValue(r["Industry"]?.ToString()) != null)
                        ddlIndustry.SelectedValue = r["Industry"].ToString();
                    if (ddlStage.Items.FindByValue(r["Stage"]?.ToString()) != null)
                        ddlStage.SelectedValue = r["Stage"].ToString();
                    txtShortDesc.Text = r["ShortDescription"]?.ToString();
                    txtFullDesc.Text = r["FullDescription"]?.ToString();
                    txtProblem.Text = r["Problem"]?.ToString();
                    txtSolution.Text = r["Solution"]?.ToString();
                    txtTeamSize.Text = r["TeamSize"]?.ToString();
                    txtSkills.Text = r["RequiredSkills"]?.ToString();
                    txtLocation.Text = r["Location"]?.ToString();
                    txtWebsite.Text = r["WebsiteUrl"]?.ToString();
                    txtFundingGoal.Text = r["FundingGoal"] != DBNull.Value ? Convert.ToDecimal(r["FundingGoal"]).ToString("0") : "";
                    txtFundingRaised.Text = r["FundingRaised"] != DBNull.Value ? Convert.ToDecimal(r["FundingRaised"]).ToString("0") : "";
                    txtMRR.Text = r["MRR"] != DBNull.Value ? Convert.ToDecimal(r["MRR"]).ToString("0") : "";
                    txtFoundedYear.Text = r["FoundedYear"] != DBNull.Value ? r["FoundedYear"].ToString() : DateTime.Now.Year.ToString();
                    string commitment = r["Commitment"]?.ToString();
                    if (!string.IsNullOrEmpty(commitment) && ddlCommitment.Items.FindByValue(commitment) != null)
                        ddlCommitment.SelectedValue = commitment;

                    litStatusBadge.Text = r["Status"]?.ToString() ?? "Draft";

                    // Load open positions for edit
                    string posSql = "SELECT Title FROM dbo.OpenPositions WHERE StartupId = @StartupId ORDER BY PositionId ASC";
                    DataTable dtPos = DbHelper.ExecuteDataTable(posSql, DbHelper.CreateParam("@StartupId", SqlDbType.Int, startupId));
                    var rolesList = new System.Collections.Generic.List<string>();
                    foreach (DataRow pr in dtPos.Rows)
                    {
                        rolesList.Add(pr["Title"].ToString());
                    }
                    txtOpenRole.Text = string.Join(", ", rolesList);
                }
                else
                {
                    Response.Redirect("~/ExploreStartups.aspx");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadStartup error: " + ex);
                Response.Redirect("~/ExploreStartups.aspx");
            }
        }

        protected void cvName_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string val = _validationService.SanitizeText(args.Value);
            args.IsValid = !string.IsNullOrWhiteSpace(val) && val.Length >= 2 && val.Length <= 200;
        }

        protected void cvIndustry_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedIndustries, i => string.Equals(i, ddlIndustry.SelectedValue, StringComparison.Ordinal));
        }

        protected void cvStage_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedStages, s => string.Equals(s, ddlStage.SelectedValue, StringComparison.Ordinal));
        }

        protected void cvLogo_ServerValidate(object source, ServerValidateEventArgs args)
        {
            if (!fuLogo.HasFile)
            {
                args.IsValid = true;
                return;
            }

            if (!SecurityHelper.ValidateUploadedImage(fuLogo.PostedFile, 5 * 1024 * 1024, out string logoError))
            {
                cvLogo.ErrorMessage = logoError;
                args.IsValid = false;
                return;
            }
            args.IsValid = true;
        }

        protected void cvShortDesc_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? string.Empty).Trim().Length <= 500;
        }

        protected void cvFullDesc_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? string.Empty).Trim().Length <= 4000;
        }

        protected void cvOpenRoles_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string raw = args.Value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                args.IsValid = true;
                return;
            }

            var roles = raw.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var role in roles)
            {
                if (role.Trim().Length > 200)
                {
                    args.IsValid = false;
                    return;
                }
            }
            args.IsValid = true;
        }

        protected void cvCommitment_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedCommitments, c => string.Equals(c, args.Value, StringComparison.Ordinal));
        }

        protected void cvWebsite_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string url = (args.Value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(url))
            {
                args.IsValid = true;
                return;
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(url, @"^https?://[^\s]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                args.IsValid = true; // Scheme prefix check handled by revWebsite
                return;
            }

            if (url.Length > 300 || !_validationService.ValidateUrl(url, false, out _))
            {
                args.IsValid = false;
                return;
            }
            args.IsValid = true;
        }

        protected void btnSaveDraft_Click(object sender, EventArgs e)
        {
            SaveStartup("Draft");
        }

        protected void btnPublish_Click(object sender, EventArgs e)
        {
            SaveStartup("Active");
        }

        private void SaveStartup(string status)
        {
            Page.Validate("vgStartup");
            if (!Page.IsValid) return;

            int? currentUserId = SecurityHelper.GetCurrentUserId();
            if (!currentUserId.HasValue)
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }

            int founderId = currentUserId.Value;
            bool isAdmin = SecurityHelper.IsUserAdmin();

            string name = _validationService.SanitizeText(txtName.Text);
            string tagline = _validationService.SanitizeText(txtTagline.Text);
            string industry = ddlIndustry.SelectedValue;
            string stage = !string.IsNullOrEmpty(ddlStage.SelectedValue) ? ddlStage.SelectedValue : "Seed Stage";
            string shortDesc = _validationService.SanitizeText(txtShortDesc.Text);
            string fullDesc = _validationService.SanitizeText(txtFullDesc.Text);
            string problem = _validationService.SanitizeText(txtProblem.Text);
            string solution = _validationService.SanitizeText(txtSolution.Text);
            int.TryParse(txtTeamSize.Text.Trim(), out int teamSize);
            if (teamSize < 1) teamSize = 1;
            string skills = _validationService.SanitizeText(txtSkills.Text);
            string location = _validationService.SanitizeText(txtLocation.Text);
            string website = txtWebsite.Text.Trim();

            decimal.TryParse(txtFundingGoal.Text.Trim(), out decimal fundingGoal);
            decimal.TryParse(txtFundingRaised.Text.Trim(), out decimal fundingRaised);
            decimal.TryParse(txtMRR.Text.Trim(), out decimal mrr);
            int.TryParse(txtFoundedYear.Text.Trim(), out int foundedYear);
            if (foundedYear == 0) foundedYear = DateTime.UtcNow.Year;
            string commitment = !string.IsNullOrEmpty(ddlCommitment.SelectedValue) ? ddlCommitment.SelectedValue : "Part-time / Equity";

            string logoUrl = SecurityHelper.DefaultStartupLogoPath;
            bool hasNewLogo = fuLogo.HasFile;

            if (fuLogo.HasFile)
            {
                // ASVS V5: Strict file upload validation (no SVG, magic byte checks, size limit)
                const int maxSizeBytes = 5 * 1024 * 1024;
                if (!SecurityHelper.ValidateUploadedImage(fuLogo.PostedFile, maxSizeBytes, out string uploadError))
                {
                    litSuccess.Text = Server.HtmlEncode(uploadError);
                    pnlSuccess.CssClass = "alert alert-danger py-2 small mb-4";
                    pnlSuccess.Visible = true;
                    return;
                }

                try
                {
                    string ext = Path.GetExtension(fuLogo.FileName).ToLowerInvariant();
                    string fileName = "startup_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ext;
                    string directoryPath = Server.MapPath("~/Images/");
                    if (!Directory.Exists(directoryPath))
                    {
                        Directory.CreateDirectory(directoryPath);
                    }
                    string savePath = Path.Combine(directoryPath, fileName);
                    fuLogo.SaveAs(savePath);
                    logoUrl = "Images/" + fileName;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Logo upload failed: " + ex);
                    litSuccess.Text = "An error occurred while uploading the logo.";
                    pnlSuccess.CssClass = "alert alert-danger py-2 small mb-4";
                    pnlSuccess.Visible = true;
                    return;
                }
            }

            try
            {
                if (_startupId.HasValue)
                {
                    // ASVS V8: Enforce authorization on update (must be owner or Admin)
                    string updateSql = @"
                        UPDATE dbo.Startups 
                        SET Name = @Name, Tagline = @Tagline, Industry = @Industry, Stage = @Stage,
                            ShortDescription = @ShortDescription, FullDescription = @FullDescription,
                            Problem = @Problem, Solution = @Solution, TeamSize = @TeamSize,
                            RequiredSkills = @RequiredSkills, Location = @Location, WebsiteUrl = @WebsiteUrl,
                            Commitment = @Commitment, FoundedYear = @FoundedYear, FundingRaised = @FundingRaised,
                            FundingGoal = @FundingGoal, MRR = @MRR,
                            LogoUrl = CASE WHEN @UpdateLogo = 1 THEN @LogoUrl ELSE LogoUrl END,
                            Status = @Status, UpdatedAt = SYSUTCDATETIME()
                        WHERE StartupId = @StartupId AND (FounderId = @CurrentUserId OR @IsAdmin = 1)";

                    int rows = DbHelper.ExecuteNonQuery(updateSql,
                        DbHelper.CreateParam("@Name", SqlDbType.NVarChar, name),
                        DbHelper.CreateParam("@Tagline", SqlDbType.NVarChar, tagline),
                        DbHelper.CreateParam("@Industry", SqlDbType.NVarChar, industry),
                        DbHelper.CreateParam("@Stage", SqlDbType.NVarChar, stage),
                        DbHelper.CreateParam("@ShortDescription", SqlDbType.NVarChar, shortDesc),
                        DbHelper.CreateParam("@FullDescription", SqlDbType.NVarChar, fullDesc),
                        DbHelper.CreateParam("@Problem", SqlDbType.NVarChar, problem),
                        DbHelper.CreateParam("@Solution", SqlDbType.NVarChar, solution),
                        DbHelper.CreateParam("@TeamSize", SqlDbType.Int, teamSize),
                        DbHelper.CreateParam("@RequiredSkills", SqlDbType.NVarChar, skills),
                        DbHelper.CreateParam("@Location", SqlDbType.NVarChar, location),
                        DbHelper.CreateParam("@WebsiteUrl", SqlDbType.NVarChar, website),
                        DbHelper.CreateParam("@Commitment", SqlDbType.NVarChar, commitment),
                        DbHelper.CreateParam("@FoundedYear", SqlDbType.Int, foundedYear),
                        DbHelper.CreateParam("@FundingRaised", SqlDbType.Decimal, fundingRaised),
                        DbHelper.CreateParam("@FundingGoal", SqlDbType.Decimal, fundingGoal),
                        DbHelper.CreateParam("@MRR", SqlDbType.Decimal, mrr),
                        DbHelper.CreateParam("@UpdateLogo", SqlDbType.Bit, hasNewLogo ? 1 : 0),
                        DbHelper.CreateParam("@LogoUrl", SqlDbType.NVarChar, logoUrl),
                        DbHelper.CreateParam("@Status", SqlDbType.NVarChar, status),
                        DbHelper.CreateParam("@StartupId", SqlDbType.Int, _startupId.Value),
                        DbHelper.CreateParam("@CurrentUserId", SqlDbType.Int, founderId),
                        DbHelper.CreateParam("@IsAdmin", SqlDbType.Bit, isAdmin ? 1 : 0)
                    );

                    if (rows == 0)
                    {
                        litSuccess.Text = "You do not have permission to modify this startup listing.";
                        pnlSuccess.CssClass = "alert alert-danger py-2 small mb-4";
                        pnlSuccess.Visible = true;
                        return;
                    }

                    litStatusBadge.Text = status;
                    SaveOpenPositions(_startupId.Value, txtOpenRole.Text.Trim(), location, true);

                    litSuccess.Text = "Startup updated successfully!";
                    pnlSuccess.CssClass = "alert alert-success py-2 small mb-4";
                    pnlSuccess.Visible = true;
                }
                else
                {
                    // Insert
                    string insertSql = @"
                        INSERT INTO dbo.Startups (FounderId, Name, Tagline, Industry, Stage, LogoUrl, ShortDescription, FullDescription, Problem, Solution, TeamSize, RequiredSkills, Location, WebsiteUrl, Commitment, FoundedYear, FundingRaised, FundingGoal, MRR, Status, CreatedAt, UpdatedAt)
                        OUTPUT INSERTED.StartupId
                        VALUES (@FounderId, @Name, @Tagline, @Industry, @Stage, @LogoUrl, @ShortDescription, @FullDescription, @Problem, @Solution, @TeamSize, @RequiredSkills, @Location, @WebsiteUrl, @Commitment, @FoundedYear, @FundingRaised, @FundingGoal, @MRR, @Status, SYSUTCDATETIME(), SYSUTCDATETIME());";

                    object newId = DbHelper.ExecuteScalar(insertSql,
                        DbHelper.CreateParam("@FounderId", SqlDbType.Int, founderId),
                        DbHelper.CreateParam("@Name", SqlDbType.NVarChar, name),
                        DbHelper.CreateParam("@Tagline", SqlDbType.NVarChar, tagline),
                        DbHelper.CreateParam("@Industry", SqlDbType.NVarChar, industry),
                        DbHelper.CreateParam("@Stage", SqlDbType.NVarChar, stage),
                        DbHelper.CreateParam("@LogoUrl", SqlDbType.NVarChar, logoUrl),
                        DbHelper.CreateParam("@ShortDescription", SqlDbType.NVarChar, shortDesc),
                        DbHelper.CreateParam("@FullDescription", SqlDbType.NVarChar, fullDesc),
                        DbHelper.CreateParam("@Problem", SqlDbType.NVarChar, problem),
                        DbHelper.CreateParam("@Solution", SqlDbType.NVarChar, solution),
                        DbHelper.CreateParam("@TeamSize", SqlDbType.Int, teamSize),
                        DbHelper.CreateParam("@RequiredSkills", SqlDbType.NVarChar, skills),
                        DbHelper.CreateParam("@Location", SqlDbType.NVarChar, location),
                        DbHelper.CreateParam("@WebsiteUrl", SqlDbType.NVarChar, website),
                        DbHelper.CreateParam("@Commitment", SqlDbType.NVarChar, commitment),
                        DbHelper.CreateParam("@FoundedYear", SqlDbType.Int, foundedYear),
                        DbHelper.CreateParam("@FundingRaised", SqlDbType.Decimal, fundingRaised),
                        DbHelper.CreateParam("@FundingGoal", SqlDbType.Decimal, fundingGoal),
                        DbHelper.CreateParam("@MRR", SqlDbType.Decimal, mrr),
                        DbHelper.CreateParam("@Status", SqlDbType.NVarChar, status)
                    );

                    if (newId != null && int.TryParse(newId.ToString(), out int sId))
                    {
                        // Auto-add founder as key team member
                        DataTable dtUser = DbHelper.ExecuteDataTable("SELECT FullName, Title, Role, AvatarUrl FROM dbo.Users WHERE UserId = @UserId",
                            DbHelper.CreateParam("@UserId", SqlDbType.Int, founderId));
                        string founderName = dtUser.Rows.Count > 0 && dtUser.Rows[0]["FullName"] != DBNull.Value ? dtUser.Rows[0]["FullName"].ToString() : "Founder";
                        string founderRole = dtUser.Rows.Count > 0 && dtUser.Rows[0]["Title"] != DBNull.Value && !string.IsNullOrWhiteSpace(dtUser.Rows[0]["Title"].ToString())
                            ? dtUser.Rows[0]["Title"].ToString()
                            : (dtUser.Rows.Count > 0 && dtUser.Rows[0]["Role"] != DBNull.Value && !string.IsNullOrWhiteSpace(dtUser.Rows[0]["Role"].ToString()) ? dtUser.Rows[0]["Role"].ToString() : "Founder");
                        string rawFounderAvatar = dtUser.Rows.Count > 0 && dtUser.Rows[0]["AvatarUrl"] != DBNull.Value ? dtUser.Rows[0]["AvatarUrl"].ToString() : string.Empty;
                        string founderAvatar = SecurityHelper.ResolveAvatarUrl(rawFounderAvatar);

                        DbHelper.ExecuteNonQuery(@"
                            INSERT INTO dbo.TeamMembers (StartupId, UserId, Name, Role, AvatarUrl, JoinedDate)
                            VALUES (@StartupId, @UserId, @Name, @Role, @AvatarUrl, SYSUTCDATETIME());",
                            DbHelper.CreateParam("@StartupId", SqlDbType.Int, sId),
                            DbHelper.CreateParam("@UserId", SqlDbType.Int, founderId),
                            DbHelper.CreateParam("@Name", SqlDbType.NVarChar, founderName),
                            DbHelper.CreateParam("@Role", SqlDbType.NVarChar, founderRole),
                            DbHelper.CreateParam("@AvatarUrl", SqlDbType.NVarChar, founderAvatar)
                        );

                        SaveOpenPositions(sId, txtOpenRole.Text.Trim(), location, false);

                        Response.Redirect("~/StartupDetails.aspx?id=" + sId);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("SaveStartup error: " + ex);
                litSuccess.Text = "An error occurred while saving the startup.";
                pnlSuccess.CssClass = "alert alert-danger py-2 small mb-4";
                pnlSuccess.Visible = true;
            }
        }

        private void SaveOpenPositions(int startupId, string rolesText, string location, bool syncExisting)
        {
            var desiredRoles = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(rolesText))
            {
                string[] roles = rolesText.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string rawRole in roles)
                {
                    string role = rawRole.Trim();
                    if (!string.IsNullOrEmpty(role) && !desiredRoles.Contains(role))
                    {
                        desiredRoles.Add(role);
                    }
                }
            }

            if (syncExisting)
            {
                DbHelper.ExecuteNonQuery(
                    "DELETE FROM dbo.OpenPositions WHERE StartupId = @StartupId",
                    DbHelper.CreateParam("@StartupId", SqlDbType.Int, startupId));
            }

            foreach (string role in desiredRoles)
            {
                object exists = DbHelper.ExecuteScalar(
                    "SELECT COUNT(1) FROM dbo.OpenPositions WHERE StartupId = @StartupId AND Title = @Title",
                    DbHelper.CreateParam("@StartupId", SqlDbType.Int, startupId),
                    DbHelper.CreateParam("@Title", SqlDbType.NVarChar, role)
                );

                if (exists == null || Convert.ToInt32(exists) == 0)
                {
                    DbHelper.ExecuteNonQuery(@"
                        INSERT INTO dbo.OpenPositions (StartupId, Title, Location, PositionType, CreatedAt)
                        VALUES (@StartupId, @Title, @Location, 'Full-time', SYSUTCDATETIME());",
                        DbHelper.CreateParam("@StartupId", SqlDbType.Int, startupId),
                        DbHelper.CreateParam("@Title", SqlDbType.NVarChar, role),
                        DbHelper.CreateParam("@Location", SqlDbType.NVarChar, string.IsNullOrEmpty(location) ? "Remote" : location)
                    );
                }
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            if (_startupId.HasValue)
            {
                int? currentUserId = SecurityHelper.GetCurrentUserId();
                if (!currentUserId.HasValue)
                {
                    Response.Redirect("~/Login.aspx");
                    return;
                }

                bool isAdmin = SecurityHelper.IsUserAdmin();

                try
                {
                    int deletedRows = 0;
                    DbHelper.ExecuteInTransaction((conn, trans) =>
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = trans;
                            cmd.CommandText = @"
                                IF EXISTS (SELECT 1 FROM dbo.Startups WHERE StartupId = @StartupId AND (FounderId = @CurrentUserId OR @IsAdmin = 1))
                                BEGIN
                                    DELETE FROM dbo.CollaborationRequests WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.ConnectionRequests WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.TeamMembers WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.StartupMembers WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.OpenPositions WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.StartupOpenRoles WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.StartupUpdates WHERE StartupId = @StartupId;
                                    DELETE FROM dbo.Startups WHERE StartupId = @StartupId;
                                END";
                            cmd.Parameters.Add(DbHelper.CreateParam("@StartupId", SqlDbType.Int, _startupId.Value));
                            cmd.Parameters.Add(DbHelper.CreateParam("@CurrentUserId", SqlDbType.Int, currentUserId.Value));
                            cmd.Parameters.Add(DbHelper.CreateParam("@IsAdmin", SqlDbType.Bit, isAdmin ? 1 : 0));
                            deletedRows = cmd.ExecuteNonQuery();
                        }
                    });

                    if (deletedRows > 0)
                    {
                        Response.Redirect("~/MyStartups.aspx");
                    }
                    else
                    {
                        litSuccess.Text = "You do not have permission to delete this startup.";
                        pnlSuccess.CssClass = "alert alert-danger py-2 small mb-4";
                        pnlSuccess.Visible = true;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("DeleteStartup error: " + ex);
                    litSuccess.Text = "Error deleting startup: " + ex.Message;
                    pnlSuccess.CssClass = "alert alert-danger py-2 small mb-4";
                    pnlSuccess.Visible = true;
                }
            }
        }
    }
}
