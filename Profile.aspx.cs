using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Core.Interfaces;
using FoundrLink.Core.Models;
using FoundrLink.DataAccess;
using FoundrLink.Helpers;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink
{
    public partial class Profile : Page
    {
        private static readonly string[] PermittedReportCategories = { "Impersonation", "Spam", "Suspicious Activity", "Inappropriate Content", "Other" };
        private readonly IValidationService _validationService = new ValidationService();
        private readonly IUserRepository _userRepository;

        public Profile()
        {
            _userRepository = new UserRepository();
        }

        public Profile(IUserRepository userRepository)
        {
            _userRepository = userRepository ?? new UserRepository();
        }
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int targetUserId = 0;

                if (!string.IsNullOrEmpty(Request.QueryString["id"]))
                {
                    if (!int.TryParse(Request.QueryString["id"], out int qId) || qId <= 0)
                    {
                        Response.Redirect("~/FindCoFounders.aspx");
                        return;
                    }
                    targetUserId = qId;
                }
                else if (SecurityHelper.GetCurrentUserId().HasValue)
                {
                    targetUserId = SecurityHelper.GetCurrentUserId().Value;
                }
                else
                {
                    object firstId = DbHelper.ExecuteScalar("SELECT TOP 1 UserId FROM dbo.Users WHERE Role != 'Admin' AND Status = 'Active' ORDER BY UserId ASC");
                    if (firstId != null && firstId != DBNull.Value)
                    {
                        targetUserId = Convert.ToInt32(firstId);
                    }
                }

                if (targetUserId > 0)
                {
                    LoadProfile(targetUserId);
                }
                else
                {
                    Response.Redirect("~/FindCoFounders.aspx");
                }
            }
        }

        private static string GetNonEmpty(object value, string fallback)
        {
            if (value == null || value == DBNull.Value) return fallback;
            string s = value.ToString().Trim();
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        private static string FormatRoleLabel(BaseUser user)
        {
            if (user == null) return "Member";
            return user.Role == UserRole.CoFounder ? "Co-Founder" : user.Role.ToString();
        }

        private void LoadProfile(int userId)
        {
            try
            {
                BaseUser profileUser = _userRepository.GetUserById(userId);
                if (profileUser == null)
                {
                    Response.Redirect("~/FindCoFounders.aspx");
                    return;
                }

                FounderProfile founderProfile = _userRepository.GetFounderProfile(userId);

                litFullName.Text = string.IsNullOrWhiteSpace(profileUser.FullName) ? "Member" : profileUser.FullName;
                string roleLabel = FormatRoleLabel(profileUser);
                litHeadline.Text = string.IsNullOrWhiteSpace(profileUser.Title) ? roleLabel : profileUser.Title;
                litLocation.Text = string.IsNullOrWhiteSpace(profileUser.Location) ? "Location not specified" : profileUser.Location;

                // Polymorphic role badge styling dispatched at runtime by derived BaseUser type
                pnlRoleBadge.CssClass = "fl-badge " + profileUser.GetRoleBadgeCssClass();
                litRoleBadge.Text = roleLabel;
                pnlVerified.Visible = profileUser.IsVerified;

                string interestsRaw = founderProfile != null && !string.IsNullOrWhiteSpace(founderProfile.Interests)
                    ? founderProfile.Interests.Trim()
                    : string.Empty;
                litIndustry.Text = !string.IsNullOrWhiteSpace(profileUser.Company)
                    ? profileUser.Company.Trim()
                    : (!string.IsNullOrEmpty(interestsRaw) ? interestsRaw : "Industry not specified");

                if (!string.IsNullOrWhiteSpace(profileUser.AvatarUrl))
                {
                    imgAvatar.ImageUrl = profileUser.AvatarUrl.Trim();
                }

                string bioText = string.IsNullOrWhiteSpace(profileUser.Bio) ? "No bio provided yet." : profileUser.Bio;
                litBio.Text = Server.HtmlEncode(bioText).Replace("\n", "<br/>");

                // Real database-derived platform impact metrics
                object connCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.Connections WHERE (RequesterUserId = @UserId OR ReceiverUserId = @UserId) AND Status IN ('Accepted', 'Connected')",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                int conns = connCount != null && connCount != DBNull.Value ? Convert.ToInt32(connCount) : 0;
                if (conns == 0 && founderProfile != null) conns = founderProfile.PlatformImpactConnections;
                litImpactConnections.Text = conns.ToString();

                object introCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.ConnectionRequests WHERE (SenderId = @UserId OR ReceiverId = @UserId) AND Status = 'Accepted'",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                int intros = introCount != null && introCount != DBNull.Value ? Convert.ToInt32(introCount) : 0;
                if (intros == 0 && founderProfile != null) intros = founderProfile.PlatformImpactIntros;
                litImpactIntros.Text = intros.ToString();

                object teamCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.TeamMembers WHERE UserId = @UserId",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                int teams = teamCount != null && teamCount != DBNull.Value ? Convert.ToInt32(teamCount) : 0;
                if (teams == 0 && founderProfile != null) teams = founderProfile.PlatformImpactTeams;
                litImpactTeams.Text = teams.ToString();

                int saved = founderProfile != null ? founderProfile.PlatformImpactSaved : 0;
                litImpactSaved.Text = saved.ToString();

                string baseLoc = founderProfile != null && !string.IsNullOrWhiteSpace(founderProfile.BaseLocation)
                    ? founderProfile.BaseLocation.Trim()
                    : string.Empty;
                litBaseLocation.Text = !string.IsNullOrEmpty(baseLoc)
                    ? baseLoc
                    : (string.IsNullOrWhiteSpace(profileUser.Location) ? "Location not specified" : profileUser.Location);

                // Split I Can Offer
                string canOfferStr = founderProfile != null ? (founderProfile.ICanOffer ?? string.Empty).Trim() : string.Empty;
                var canOfferList = new List<string>();
                if (!string.IsNullOrEmpty(canOfferStr))
                {
                    foreach (var item in canOfferStr.Split(new[] { '\n', '\r', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (!string.IsNullOrWhiteSpace(item)) canOfferList.Add(item.Trim());
                    }
                }
                if (canOfferList.Count == 0)
                {
                    canOfferList.Add("No specific offerings listed yet.");
                }
                rptCanOffer.DataSource = canOfferList;
                rptCanOffer.DataBind();

                // Split Looking For
                string lookingForStr = founderProfile != null ? (founderProfile.LookingFor ?? string.Empty).Trim() : string.Empty;
                var lookingForList = new List<string>();
                if (!string.IsNullOrEmpty(lookingForStr))
                {
                    foreach (var item in lookingForStr.Split(new[] { '\n', '\r', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (!string.IsNullOrWhiteSpace(item)) lookingForList.Add(item.Trim());
                    }
                }
                if (lookingForList.Count == 0)
                {
                    lookingForList.Add("No collaboration preferences listed yet.");
                }
                rptLookingFor.DataSource = lookingForList;
                rptLookingFor.DataBind();

                // Split Interests & Skills
                var interestsList = new List<string>();
                string skillsRaw = founderProfile != null ? (founderProfile.Skills ?? string.Empty).Trim() : string.Empty;
                string combinedTags = string.Join(",", new[] { interestsRaw, skillsRaw });
                foreach (var item in combinedTags.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = item.Trim();
                    if (!string.IsNullOrWhiteSpace(trimmed) && !interestsList.Contains(trimmed))
                    {
                        interestsList.Add(trimmed);
                    }
                }
                if (interestsList.Count == 0)
                {
                    interestsList.Add("No skills or interests added");
                }
                rptInterests.DataSource = interestsList;
                rptInterests.DataBind();

                // Load User's Startup Preview
                string startupQuery = @"
                    SELECT TOP 1 StartupId, Name, Tagline, Industry, Stage, LogoUrl, ShortDescription, TeamSize, 
                                 WebsiteUrl, FoundedYear, FundingRaised, MRR
                    FROM dbo.Startups 
                    WHERE FounderId = @UserId 
                    ORDER BY StartupId ASC";

                DataTable dtStartup = DbHelper.ExecuteDataTable(startupQuery, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                if (dtStartup.Rows.Count > 0)
                {
                    DataRow sr = dtStartup.Rows[0];
                    int sId = Convert.ToInt32(sr["StartupId"]);
                    string logo = GetNonEmpty(sr["LogoUrl"], string.Empty);
                    if (!string.IsNullOrEmpty(logo))
                    {
                        imgStartupLogo.ImageUrl = logo;
                    }

                    string web = GetNonEmpty(sr["WebsiteUrl"], string.Empty);
                    if (!string.IsNullOrEmpty(web) && _validationService.ValidateUrl(web, false, out _))
                    {
                        litStartupWebsite.Text = web.Replace("https://", "").Replace("http://", "");
                        lnkStartupWebsite.HRef = web;
                        lnkStartupWebsite.Target = "_blank";
                    }
                    else
                    {
                        litStartupWebsite.Text = GetNonEmpty(sr["Name"], "Startup Details");
                        lnkStartupWebsite.HRef = "StartupDetails.aspx?id=" + sId;
                        lnkStartupWebsite.Attributes.Remove("target");
                    }

                    litStartupStage.Text = GetNonEmpty(sr["Stage"], "N/A");
                    litFoundedYear.Text = sr["FoundedYear"] != DBNull.Value ? sr["FoundedYear"].ToString() : "-";
                    litTeamSize.Text = sr["TeamSize"] != DBNull.Value ? sr["TeamSize"].ToString() : "1";

                    decimal funding = (sr["FundingRaised"] != DBNull.Value) ? Convert.ToDecimal(sr["FundingRaised"]) : 0m;
                    decimal mrr = (sr["MRR"] != DBNull.Value) ? Convert.ToDecimal(sr["MRR"]) : 0m;
                    litFunding.Text = funding > 0 ? "₹" + funding.ToString("N0") : "₹0";
                    litMRR.Text = mrr > 0 ? "₹" + mrr.ToString("N0") : "₹0";

                    litStartupDescription.Text = GetNonEmpty(sr["ShortDescription"], GetNonEmpty(sr["Tagline"], "No startup description added yet."));
                }
                else
                {
                    litStartupWebsite.Text = "No active startup yet";
                    lnkStartupWebsite.HRef = "ExploreStartups.aspx";
                    lnkStartupWebsite.Attributes.Remove("target");
                    litStartupStage.Text = "NONE";
                    litFoundedYear.Text = "-";
                    litTeamSize.Text = "-";
                    litFunding.Text = "₹0";
                    litMRR.Text = "₹0";
                    litStartupDescription.Text = "This member has not created a startup listing yet.";
                }

                TargetUserId = userId;
                int? currentUserId = SecurityHelper.GetCurrentUserId();
                bool isOwnProfile = currentUserId.HasValue && currentUserId.Value == userId;
                lnkEditProfile.Visible = isOwnProfile;
                pnlVisitorActions.Visible = !isOwnProfile;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Profile load error: " + ex.Message);
            }
        }

        private int TargetUserId
        {
            get { return ViewState["TargetProfileUserId"] != null ? (int)ViewState["TargetProfileUserId"] : 0; }
            set { ViewState["TargetProfileUserId"] = value; }
        }

        protected void btnConnect_Click(object sender, EventArgs e)
        {
            if (!SecurityHelper.IsUserLoggedIn())
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }

            int currentUserId = SecurityHelper.GetCurrentUserId().Value;
            if (currentUserId == TargetUserId || TargetUserId <= 0) return;

            try
            {
                object connectedObj = DbHelper.ExecuteScalar(
                    @"SELECT COUNT(1) FROM dbo.Connections 
                      WHERE ((RequesterUserId = @U1 AND ReceiverUserId = @U2) OR (RequesterUserId = @U2 AND ReceiverUserId = @U1))
                        AND Status IN ('Connected', 'Accepted')",
                    DbHelper.CreateParam("@U1", SqlDbType.Int, currentUserId),
                    DbHelper.CreateParam("@U2", SqlDbType.Int, TargetUserId));

                if (connectedObj != null && connectedObj != DBNull.Value && Convert.ToInt32(connectedObj) > 0)
                {
                    pnlProfileAlert.CssClass = "alert alert-info alert-dismissible fade show rounded-3 shadow-sm mb-4";
                    pnlProfileAlert.Visible = true;
                    litProfileAlertMessage.Text = "You are already connected with this member.";
                    return;
                }

                object pendingObj = DbHelper.ExecuteScalar(
                    @"SELECT COUNT(1) FROM dbo.ConnectionRequests 
                      WHERE ((SenderId = @U1 AND ReceiverId = @U2) OR (SenderId = @U2 AND ReceiverId = @U1))
                        AND Status = 'Pending'",
                    DbHelper.CreateParam("@U1", SqlDbType.Int, currentUserId),
                    DbHelper.CreateParam("@U2", SqlDbType.Int, TargetUserId));

                if (pendingObj != null && pendingObj != DBNull.Value && Convert.ToInt32(pendingObj) > 0)
                {
                    pnlProfileAlert.CssClass = "alert alert-info alert-dismissible fade show rounded-3 shadow-sm mb-4";
                    pnlProfileAlert.Visible = true;
                    litProfileAlertMessage.Text = "A pending connection request already exists with this member.";
                    return;
                }

                string insertSql = @"
                    INSERT INTO dbo.ConnectionRequests (SenderId, ReceiverId, Note, Status, CreatedAt)
                    VALUES (@SenderId, @ReceiverId, 'Hi, I would love to connect with you on FoundrLink!', 'Pending', SYSUTCDATETIME());

                    INSERT INTO dbo.Notifications (UserId, Title, Message, NotificationType, ActionRequired, IsRead, CreatedAt)
                    VALUES (@ReceiverId, 'New Connection Request', @SenderName + ' sent you a connection request.', 'Requests', 1, 0, SYSUTCDATETIME());";

                DbHelper.ExecuteNonQuery(insertSql,
                    DbHelper.CreateParam("@SenderId", SqlDbType.Int, currentUserId),
                    DbHelper.CreateParam("@ReceiverId", SqlDbType.Int, TargetUserId),
                    DbHelper.CreateParam("@SenderName", SqlDbType.NVarChar, SecurityHelper.GetCurrentUserName()));

                pnlProfileAlert.CssClass = "alert alert-success alert-dismissible fade show rounded-3 shadow-sm mb-4";
                pnlProfileAlert.Visible = true;
                litProfileAlertMessage.Text = "Connection request sent successfully!";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Profile connect error: " + ex);
                pnlProfileAlert.CssClass = "alert alert-danger alert-dismissible fade show rounded-3 shadow-sm mb-4";
                pnlProfileAlert.Visible = true;
                litProfileAlertMessage.Text = "Unable to send connection request right now.";
            }
        }

        protected void btnMessage_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Messages.aspx?partnerId=" + TargetUserId);
        }

        protected void btnOpenReportProfile_Click(object sender, EventArgs e)
        {
            if (!SecurityHelper.IsUserLoggedIn())
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }
            pnlReportUser.Visible = !pnlReportUser.Visible;
            txtReportUserDetails.Text = string.Empty;
        }

        protected void btnCancelReportUser_Click(object sender, EventArgs e)
        {
            pnlReportUser.Visible = false;
            txtReportUserDetails.Text = string.Empty;
        }

        protected void cvReportUserCategory_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedReportCategories, c => string.Equals(c, args.Value, StringComparison.Ordinal));
        }

        protected void cvReportUserDetails_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string details = _validationService.SanitizeText(args.Value);
            args.IsValid = !string.IsNullOrWhiteSpace(details) && details.Length >= 10 && details.Length <= 500;
        }

        protected void btnSubmitReportUser_Click(object sender, EventArgs e)
        {
            if (!SecurityHelper.IsUserLoggedIn())
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }

            Page.Validate("vgReportProfile");
            if (!Page.IsValid) return;

            int currentUserId = SecurityHelper.GetCurrentUserId().Value;
            if (currentUserId == TargetUserId)
            {
                pnlProfileAlert.CssClass = "alert alert-warning alert-dismissible fade show rounded-3 shadow-sm mb-4";
                pnlProfileAlert.Visible = true;
                litProfileAlertMessage.Text = "You cannot report your own profile.";
                pnlReportUser.Visible = false;
                return;
            }

            string details = _validationService.SanitizeText(txtReportUserDetails.Text);
            if (string.IsNullOrWhiteSpace(details))
            {
                pnlProfileAlert.CssClass = "alert alert-danger alert-dismissible fade show rounded-3 shadow-sm mb-4";
                pnlProfileAlert.Visible = true;
                litProfileAlertMessage.Text = "Please provide an explanation describing the issue.";
                return;
            }

            if (details.Length > 500) details = details.Substring(0, 500);

            string category = ddlReportUserCategory.SelectedValue;
            string email = Session["Email"]?.ToString();
            if (string.IsNullOrEmpty(email))
            {
                object emailObj = DbHelper.ExecuteScalar("SELECT Email FROM dbo.Users WHERE UserId = @UserId",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, currentUserId));
                email = emailObj?.ToString() ?? "user@ripaldesign.studio";
            }

            string reportedItemIdentifier = "User: " + litFullName.Text + " (ID: " + TargetUserId + ")";

            try
            {
                string checkDuplicateSql = @"
                    SELECT COUNT(1) FROM dbo.ModerationReports 
                    WHERE ReporterEmail = @Email AND ReportedItem = @ReportedItem AND Status = 'Pending'";

                int existingPending = Convert.ToInt32(DbHelper.ExecuteScalar(checkDuplicateSql,
                    DbHelper.CreateParam("@Email", SqlDbType.NVarChar, email),
                    DbHelper.CreateParam("@ReportedItem", SqlDbType.NVarChar, reportedItemIdentifier)));

                if (existingPending > 0)
                {
                    pnlProfileAlert.CssClass = "alert alert-info alert-dismissible fade show rounded-3 shadow-sm mb-4";
                    pnlProfileAlert.Visible = true;
                    litProfileAlertMessage.Text = "You have already submitted a pending report for this user profile. Our moderation desk is currently reviewing it.";
                    pnlReportUser.Visible = false;
                    return;
                }

                string reportCode = "#RPT-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
                string priority = (category == "Suspicious Activity" || category == "Harassment" || category == "Inappropriate Content") ? "High" : "Medium";

                string insertSql = @"
                    INSERT INTO dbo.ModerationReports 
                    (ReportCode, ReporterEmail, ReportedItem, ReportType, Priority, Details, Status, CreatedAt)
                    VALUES 
                    (@ReportCode, @Email, @ReportedItem, @Category, @Priority, @Details, 'Pending', SYSUTCDATETIME());";

                DbHelper.ExecuteNonQuery(insertSql,
                    DbHelper.CreateParam("@ReportCode", SqlDbType.NVarChar, reportCode),
                    DbHelper.CreateParam("@Email", SqlDbType.NVarChar, email),
                    DbHelper.CreateParam("@ReportedItem", SqlDbType.NVarChar, reportedItemIdentifier),
                    DbHelper.CreateParam("@Category", SqlDbType.NVarChar, category),
                    DbHelper.CreateParam("@Priority", SqlDbType.NVarChar, priority),
                    DbHelper.CreateParam("@Details", SqlDbType.NVarChar, details));

                pnlReportUser.Visible = false;
                txtReportUserDetails.Text = string.Empty;
                pnlProfileAlert.CssClass = "alert alert-success alert-dismissible fade show rounded-3 shadow-sm mb-4";
                pnlProfileAlert.Visible = true;
                litProfileAlertMessage.Text = $"Thank you. Your report (Ticket <strong>{reportCode}</strong>) has been submitted to platform moderation for review.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Submit user report error: " + ex);
                pnlProfileAlert.CssClass = "alert alert-danger alert-dismissible fade show rounded-3 shadow-sm mb-4";
                pnlProfileAlert.Visible = true;
                litProfileAlertMessage.Text = "An error occurred while submitting your report. Please try again later.";
            }
        }
    }
}
