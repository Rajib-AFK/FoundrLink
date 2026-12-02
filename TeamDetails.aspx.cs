using System;
using System.Data;
using System.Web.UI;
using FoundrLink.Helpers;

namespace FoundrLink
{
    public partial class TeamDetails : Page
    {
        private int _startupId
        {
            get => ViewState["TeamStartupId"] != null ? (int)ViewState["TeamStartupId"] : 0;
            set => ViewState["TeamStartupId"] = value;
        }

        private int _founderId
        {
            get => ViewState["TeamFounderId"] != null ? (int)ViewState["TeamFounderId"] : 0;
            set => ViewState["TeamFounderId"] = value;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (!string.IsNullOrEmpty(Request.QueryString["id"]))
                {
                    if (!int.TryParse(Request.QueryString["id"], out int sId) || sId <= 0)
                    {
                        Response.Redirect("~/ExploreStartups.aspx");
                        return;
                    }
                    _startupId = sId;
                }
                else
                {
                    object firstId = DbHelper.ExecuteScalar("SELECT TOP 1 StartupId FROM dbo.Startups WHERE Status IN ('Active', 'Approved', 'Published') ORDER BY StartupId ASC");
                    if (firstId != null && firstId != DBNull.Value)
                    {
                        _startupId = Convert.ToInt32(firstId);
                    }
                }

                if (_startupId <= 0)
                {
                    Response.Redirect("~/ExploreStartups.aspx");
                    return;
                }

                lnkManageTeam.HRef = "ManageStartup.aspx?id=" + _startupId;
                lnkCareersPage.HRef = "StartupDetails.aspx?id=" + _startupId;
                LoadTeamDetails();
            }
        }

        private static string GetNonEmpty(object value, string fallback)
        {
            if (value == null || value == DBNull.Value) return fallback;
            string s = value.ToString().Trim();
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        private void LoadTeamDetails()
        {
            try
            {
                // 1. Startup header & about
                string startupQuery = @"
                    SELECT StartupId, FounderId, Name, Tagline, Industry, Stage, LogoUrl, 
                           ShortDescription, FullDescription, TeamSize, Location, Status
                    FROM dbo.Startups 
                    WHERE StartupId = @StartupId";

                DataTable dtStartup = DbHelper.ExecuteDataTable(startupQuery, DbHelper.CreateParam("@StartupId", SqlDbType.Int, _startupId));
                if (dtStartup.Rows.Count == 0)
                {
                    Response.Redirect("~/ExploreStartups.aspx");
                    return;
                }

                DataRow sr = dtStartup.Rows[0];
                _founderId = Convert.ToInt32(sr["FounderId"]);
                litStartupName.Text = GetNonEmpty(sr["Name"], "Untitled Startup");
                litTagline.Text = GetNonEmpty(sr["Tagline"], string.Empty);
                litStatus.Text = GetNonEmpty(sr["Status"], "Active");
                litStage.Text = GetNonEmpty(sr["Stage"], "N/A");
                litLocation.Text = GetNonEmpty(sr["Location"], "Location not specified");
                int teamSize = sr["TeamSize"] != DBNull.Value ? Convert.ToInt32(sr["TeamSize"]) : 1;
                litTeamSize.Text = teamSize + (teamSize == 1 ? " Member" : " Members");

                string logo = GetNonEmpty(sr["LogoUrl"], string.Empty);
                if (!string.IsNullOrEmpty(logo))
                {
                    imgLogo.ImageUrl = logo;
                }

                string fullDesc = GetNonEmpty(sr["FullDescription"], string.Empty);
                litAbout.Text = !string.IsNullOrEmpty(fullDesc) ? fullDesc : GetNonEmpty(sr["ShortDescription"], "No company overview added yet.");

                int? currentUserId = SecurityHelper.GetCurrentUserId();
                if (currentUserId.HasValue && (currentUserId.Value == _founderId || SecurityHelper.IsUserAdmin()))
                {
                    lnkManageTeam.HRef = "ManageStartup.aspx?id=" + _startupId;
                    lnkManageTeam.InnerHtml = "<i class=\"bi bi-gear me-1\"></i> Manage Team";
                }
                else
                {
                    lnkManageTeam.HRef = "StartupDetails.aspx?id=" + _startupId;
                    lnkManageTeam.InnerHtml = "<i class=\"bi bi-info-circle me-1\"></i> Startup Overview";
                }
                lnkCareersPage.HRef = "StartupDetails.aspx?id=" + _startupId;
                btnMessageTeam.Visible = !currentUserId.HasValue || currentUserId.Value != _founderId;

                // 2. Team Members
                string membersQuery = @"
                    SELECT TeamMemberId, UserId, Name, Role, AvatarUrl 
                    FROM dbo.TeamMembers 
                    WHERE StartupId = @StartupId 
                    ORDER BY TeamMemberId ASC";

                DataTable dtMembers = DbHelper.ExecuteDataTable(membersQuery, DbHelper.CreateParam("@StartupId", SqlDbType.Int, _startupId));
                if (dtMembers.Rows.Count == 0 && _founderId > 0)
                {
                    // Fallback to founder
                    membersQuery = "SELECT UserId, FullName AS Name, COALESCE(NULLIF(Title, ''), Role, 'Founder') AS Role, AvatarUrl FROM dbo.Users WHERE UserId = @FounderId";
                    dtMembers = DbHelper.ExecuteDataTable(membersQuery, DbHelper.CreateParam("@FounderId", SqlDbType.Int, _founderId));
                }
                rptMembers.DataSource = dtMembers;
                rptMembers.DataBind();
                pnlNoMembers.Visible = dtMembers.Rows.Count == 0;

                // 3. Open Roles
                string rolesQuery = @"
                    SELECT PositionId, Title, Location, PositionType 
                    FROM dbo.OpenPositions 
                    WHERE StartupId = @StartupId 
                    ORDER BY PositionId ASC";

                DataTable dtRoles = DbHelper.ExecuteDataTable(rolesQuery, DbHelper.CreateParam("@StartupId", SqlDbType.Int, _startupId));
                litRoleCount.Text = dtRoles.Rows.Count.ToString();
                rptRoles.DataSource = dtRoles;
                rptRoles.DataBind();
                pnlNoRoles.Visible = dtRoles.Rows.Count == 0;

                // 4. Startup Updates / Activity
                string updatesQuery = @"
                    SELECT UpdateId, AuthorName, Content, CreatedAt,
                           CASE 
                               WHEN DATEDIFF(MINUTE, CreatedAt, GETDATE()) < 60 THEN CAST(ISNULL(NULLIF(DATEDIFF(MINUTE, CreatedAt, GETDATE()), 0), 1) AS VARCHAR(10)) + 'm ago'
                               WHEN DATEDIFF(HOUR, CreatedAt, GETDATE()) < 24 THEN CAST(DATEDIFF(HOUR, CreatedAt, GETDATE()) AS VARCHAR(10)) + 'h ago'
                               ELSE CAST(DATEDIFF(DAY, CreatedAt, GETDATE()) AS VARCHAR(10)) + 'd ago'
                           END AS TimeAgo 
                    FROM dbo.StartupUpdates 
                    WHERE StartupId = @StartupId 
                    ORDER BY UpdateId DESC";

                DataTable dtUpdates = DbHelper.ExecuteDataTable(updatesQuery, DbHelper.CreateParam("@StartupId", SqlDbType.Int, _startupId));
                rptUpdates.DataSource = dtUpdates;
                rptUpdates.DataBind();
                pnlNoUpdates.Visible = dtUpdates.Rows.Count == 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("TeamDetails error: " + ex.Message);
            }
        }

        protected void btnMessageTeam_Click(object sender, EventArgs e)
        {
            if (_founderId > 0)
            {
                Response.Redirect("~/Messages.aspx?partnerId=" + _founderId);
            }
            else
            {
                Response.Redirect("~/Messages.aspx");
            }
        }
    }
}
