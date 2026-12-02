using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Helpers;

namespace FoundrLink
{
    public partial class Dashboard : Page
    {
        public int CompletionPercentage = 0;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SecurityHelper.IsUserLoggedIn())
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }

            pnlDashAlert.Visible = false;

            if (!IsPostBack)
            {
                LoadDashboardData();
            }
        }

        private void LoadDashboardData()
        {
            int? currentUserId = SecurityHelper.GetCurrentUserId();
            if (!currentUserId.HasValue)
            {
                Response.Redirect("~/Login.aspx");
                return;
            }
            int userId = currentUserId.Value;

            try
            {
                // 1. User details & profile
                string userQuery = @"
                    SELECT u.FullName, u.AvatarUrl, u.Title, u.Role, p.ProfileCompletionPercentage
                    FROM dbo.Users u
                    LEFT JOIN dbo.FounderProfiles p ON u.UserId = p.UserId
                    WHERE u.UserId = @UserId";

                DataTable dtUser = DbHelper.ExecuteDataTable(userQuery, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                if (dtUser.Rows.Count > 0)
                {
                    DataRow r = dtUser.Rows[0];
                    string name = r["FullName"] != DBNull.Value && !string.IsNullOrWhiteSpace(r["FullName"].ToString())
                        ? r["FullName"].ToString().Trim()
                        : "Member";
                    litUserName.Text = name.Split(' ')[0];

                    string title = r["Title"] != DBNull.Value ? r["Title"].ToString().Trim() : string.Empty;
                    string role = r["Role"] != DBNull.Value ? r["Role"].ToString().Trim() : string.Empty;
                    litUserHeadline.Text = !string.IsNullOrWhiteSpace(title)
                        ? title
                        : (!string.IsNullOrWhiteSpace(role) ? role : "Add your role & headline in Settings");

                    string avatar = r["AvatarUrl"] != DBNull.Value ? r["AvatarUrl"].ToString() : string.Empty;
                    if (!string.IsNullOrWhiteSpace(avatar))
                    {
                        imgHeroAvatar.ImageUrl = avatar;
                    }

                    if (r["ProfileCompletionPercentage"] != DBNull.Value)
                    {
                        CompletionPercentage = Convert.ToInt32(r["ProfileCompletionPercentage"]);
                    }
                    else
                    {
                        CompletionPercentage = 0;
                    }
                    litCompletionPct.Text = CompletionPercentage + "%";
                    divProgressBar.Style["width"] = CompletionPercentage + "%";
                }

                // 2. Metric Counters
                object connObj = DbHelper.ExecuteScalar(
                    @"SELECT COUNT(1) FROM dbo.Connections 
                      WHERE (RequesterUserId = @UserId OR ReceiverUserId = @UserId) AND Status IN ('Accepted', 'Connected')",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                int connectionsCount = connObj != null && connObj != DBNull.Value ? Convert.ToInt32(connObj) : 0;
                litProfileViews.Text = connectionsCount.ToString();

                object msgObj = DbHelper.ExecuteScalar(
                    @"SELECT COUNT(1) FROM dbo.Messages 
                      WHERE SenderId = @UserId OR ReceiverId = @UserId",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                int activeMsgs = msgObj != null && msgObj != DBNull.Value ? Convert.ToInt32(msgObj) : 0;
                litActiveMessages.Text = activeMsgs.ToString();

                object teamObj = DbHelper.ExecuteScalar(
                    @"SELECT COUNT(DISTINCT StartupId) FROM dbo.TeamMembers 
                      WHERE UserId = @UserId",
                    DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                int teamsJoined = teamObj != null && teamObj != DBNull.Value ? Convert.ToInt32(teamObj) : 0;
                litTeamsJoined.Text = teamsJoined.ToString();

                // 3. Chart Data from ConnectionGrowth
                string growthQuery = @"
                    SELECT MonthLabel, CountValue 
                    FROM dbo.ConnectionGrowth 
                    WHERE UserId = @UserId 
                    ORDER BY MonthOrder ASC";

                DataTable dtGrowth = DbHelper.ExecuteDataTable(growthQuery, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                var labels = new List<string>();
                var values = new List<string>();
                if (dtGrowth.Rows.Count > 0)
                {
                    foreach (DataRow row in dtGrowth.Rows)
                    {
                        labels.Add("'" + row["MonthLabel"].ToString() + "'");
                        values.Add(row["CountValue"].ToString());
                    }
                }
                else
                {
                    // Real zero-state timeline for the past 6 calendar months
                    DateTime now = DateTime.UtcNow;
                    for (int i = 5; i >= 0; i--)
                    {
                        labels.Add("'" + now.AddMonths(-i).ToString("MMM") + "'");
                        values.Add("0");
                    }
                }
                hfChartLabels.Value = "[" + string.Join(",", labels) + "]";
                hfChartData.Value = "[" + string.Join(",", values) + "]";

                // 4. Recent Activity
                string activityQuery = @"
                    SELECT TOP 3 ActivityText, ActivityType, TimeAgo 
                    FROM dbo.ActivityLogs 
                    WHERE UserId = @UserId 
                    ORDER BY ActivityId DESC";

                DataTable dtActivity = DbHelper.ExecuteDataTable(activityQuery, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                rptActivities.DataSource = dtActivity;
                rptActivities.DataBind();
                pnlNoActivities.Visible = dtActivity.Rows.Count == 0;

                // 5. Deadlines
                string deadlineQuery = @"
                    SELECT TOP 2 Title, Description, MonthText, DayText 
                    FROM dbo.Deadlines 
                    WHERE UserId = @UserId 
                    ORDER BY DeadlineDate ASC";

                DataTable dtDeadlines = DbHelper.ExecuteDataTable(deadlineQuery, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                rptDeadlines.DataSource = dtDeadlines;
                rptDeadlines.DataBind();
                pnlNoDeadlines.Visible = dtDeadlines.Rows.Count == 0;

                // 6. Suggested Connections
                string suggestedQuery = @"
                    SELECT TOP 3 UserId, FullName, Role, AvatarUrl 
                    FROM dbo.Users 
                    WHERE UserId != @UserId AND Role != 'Admin' AND Status = 'Active'
                    ORDER BY UserId DESC";

                DataTable dtSuggested = DbHelper.ExecuteDataTable(suggestedQuery, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));
                rptSuggested.DataSource = dtSuggested;
                rptSuggested.DataBind();
                pnlNoSuggested.Visible = dtSuggested.Rows.Count == 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Dashboard error: " + ex);
            }
        }

        protected void rptSuggested_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "Connect")
            {
                if (!int.TryParse(e.CommandArgument?.ToString(), out int targetUserId) || targetUserId <= 0) return;
                int? currentUserId = SecurityHelper.GetCurrentUserId();
                if (!currentUserId.HasValue)
                {
                    Response.Redirect("~/Login.aspx");
                    return;
                }
                int senderId = currentUserId.Value;

                if (senderId == targetUserId) return;

                try
                {
                    object alreadyConnected = DbHelper.ExecuteScalar(
                        @"SELECT COUNT(1) FROM dbo.Connections 
                          WHERE ((RequesterUserId = @U1 AND ReceiverUserId = @U2) OR (RequesterUserId = @U2 AND ReceiverUserId = @U1))
                            AND Status IN ('Connected', 'Accepted')",
                        DbHelper.CreateParam("@U1", SqlDbType.Int, senderId),
                        DbHelper.CreateParam("@U2", SqlDbType.Int, targetUserId));

                    if (alreadyConnected != null && alreadyConnected != DBNull.Value && Convert.ToInt32(alreadyConnected) > 0)
                    {
                        ShowDashAlert("You are already connected with this member.", "info");
                        return;
                    }

                    object pendingObj = DbHelper.ExecuteScalar(
                        @"SELECT COUNT(1) FROM dbo.ConnectionRequests 
                          WHERE ((SenderId = @U1 AND ReceiverId = @U2) OR (SenderId = @U2 AND ReceiverId = @U1))
                            AND Status = 'Pending'",
                        DbHelper.CreateParam("@U1", SqlDbType.Int, senderId),
                        DbHelper.CreateParam("@U2", SqlDbType.Int, targetUserId));

                    if (pendingObj != null && pendingObj != DBNull.Value && Convert.ToInt32(pendingObj) > 0)
                    {
                        ShowDashAlert("A pending connection request already exists with this member.", "info");
                        return;
                    }

                    string insertReq = @"
                        INSERT INTO dbo.ConnectionRequests (SenderId, ReceiverId, Note, Status, CreatedAt)
                        VALUES (@SenderId, @ReceiverId, 'Hi, I would love to connect with you on FoundrLink!', 'Pending', SYSUTCDATETIME());

                        INSERT INTO dbo.Notifications (UserId, Title, Message, NotificationType, ActionRequired, IsRead, CreatedAt)
                        VALUES (@ReceiverId, 'New Connection Request', @SenderName + ' sent you a connection request.', 'Requests', 1, 0, SYSUTCDATETIME());";

                    DbHelper.ExecuteNonQuery(insertReq,
                        DbHelper.CreateParam("@SenderId", SqlDbType.Int, senderId),
                        DbHelper.CreateParam("@ReceiverId", SqlDbType.Int, targetUserId),
                        DbHelper.CreateParam("@SenderName", SqlDbType.NVarChar, SecurityHelper.GetCurrentUserName()));

                    ShowDashAlert("Connection request sent successfully!", "success");
                    LoadDashboardData();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Connection request error: " + ex);
                    ShowDashAlert("Unable to send connection request right now.", "danger");
                }
            }
        }

        private void ShowDashAlert(string message, string type)
        {
            litDashAlert.Text = message;
            pnlDashAlert.CssClass = $"alert alert-{type} alert-dismissible fade show mb-4";
            pnlDashAlert.Visible = true;
        }

        protected string GetActivityIcon(object type)
        {
            string t = type?.ToString() ?? "";
            switch (t.ToLowerInvariant())
            {
                case "like": return "bi bi-hand-thumbs-up-fill";
                case "join": return "bi bi-person-check-fill";
                case "message": return "bi bi-chat-left-text-fill";
                default: return "bi bi-bell-fill";
            }
        }

        protected string GetActivityIconClass(object type)
        {
            string t = type?.ToString() ?? "";
            switch (t.ToLowerInvariant())
            {
                case "like": return "fl-stat-icon-wrapper bg-dark text-white";
                case "join": return "fl-stat-icon-wrapper bg-teal-subtle text-teal";
                case "message": return "fl-stat-icon-wrapper bg-light text-dark border";
                default: return "fl-stat-icon-wrapper bg-light text-muted border";
            }
        }

        protected int GetMatchPercent(object roleObj)
        {
            string otherRole = roleObj?.ToString() ?? "";
            string currentRole = Session["Role"]?.ToString() ?? "";

            if (!string.IsNullOrEmpty(currentRole) && !string.IsNullOrEmpty(otherRole))
            {
                if ((currentRole.IndexOf("Founder", StringComparison.OrdinalIgnoreCase) >= 0 && otherRole.IndexOf("Technical", StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (currentRole.IndexOf("Technical", StringComparison.OrdinalIgnoreCase) >= 0 && otherRole.IndexOf("Founder", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return 94;
                }
                if (otherRole.IndexOf("Investor", StringComparison.OrdinalIgnoreCase) >= 0 || currentRole.IndexOf("Investor", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return 88;
                }
                if (currentRole.Equals(otherRole, StringComparison.OrdinalIgnoreCase))
                {
                    return 78;
                }
            }
            return 82;
        }
    }
}
