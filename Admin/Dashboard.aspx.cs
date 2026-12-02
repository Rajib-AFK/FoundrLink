using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Helpers;

namespace FoundrLink.Admin
{
    public partial class Dashboard : Page
    {
        private int ChartDays
        {
            get => ViewState["AdminChartDays"] is int d ? d : 7;
            set => ViewState["AdminChartDays"] = value;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SecurityHelper.IsUserLoggedIn())
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }
            if (!SecurityHelper.IsUserAdmin())
            {
                Response.Redirect("~/Dashboard.aspx");
                return;
            }

            pnlAlert.Visible = false;

            if (!IsPostBack)
            {
                LoadStats();
                LoadChartData();
                LoadStartups();
                LoadUsers();
            }
        }

        private void LoadStats()
        {
            try
            {
                // Total Users
                object userCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.Users");
                litTotalUsers.Text = userCount != null && userCount != DBNull.Value ? Convert.ToInt32(userCount).ToString("N0") : "0";

                // Active Startups
                object startupCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.Startups WHERE Status IN ('Active', 'Approved', 'Published')");
                litActiveStartups.Text = startupCount != null && startupCount != DBNull.Value ? Convert.ToInt32(startupCount).ToString("N0") : "0";

                // Pending Reports
                object reportCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.ModerationReports WHERE Status = 'Pending'");
                litPendingReports.Text = reportCount != null && reportCount != DBNull.Value ? Convert.ToInt32(reportCount).ToString("N0") : "0";

                // Total Connections
                object connCount = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.ConnectionRequests");
                litTotalConnections.Text = connCount != null && connCount != DBNull.Value ? Convert.ToInt32(connCount).ToString("N0") : "0";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Admin LoadStats error: " + ex);
            }
        }

        private void LoadChartData()
        {
            int days = ChartDays == 30 ? 30 : 7;

            const string activeRangeCls = "btn btn-sm text-white px-3 py-1 rounded-pill fw-semibold shadow-none border-0 text-decoration-none";
            const string inactiveRangeCls = "btn btn-sm text-secondary px-3 py-1 rounded-pill fw-semibold shadow-none border text-decoration-none";
            btnRange7.CssClass = days == 7 ? activeRangeCls : inactiveRangeCls;
            btnRange7.Style["background"] = days == 7 ? "#0F172A" : "#F1F5F9";
            btnRange30.CssClass = days == 30 ? activeRangeCls : inactiveRangeCls;
            btnRange30.Style["background"] = days == 30 ? "#0F172A" : "#F1F5F9";

            try
            {
                DateTime todayUtc = DateTime.UtcNow.Date;
                DateTime startDateUtc = todayUtc.AddDays(-(days - 1));

                var userBuckets = QueryDailyCounts("SELECT CAST(CreatedAt AS DATE) AS Dt, COUNT(1) AS Cnt FROM dbo.Users WHERE CreatedAt >= @Start GROUP BY CAST(CreatedAt AS DATE)", startDateUtc);
                var startupBuckets = QueryDailyCounts("SELECT CAST(CreatedAt AS DATE) AS Dt, COUNT(1) AS Cnt FROM dbo.Startups WHERE CreatedAt >= @Start GROUP BY CAST(CreatedAt AS DATE)", startDateUtc);
                var collabBuckets = QueryDailyCounts("SELECT CAST(CreatedAt AS DATE) AS Dt, COUNT(1) AS Cnt FROM dbo.CollaborationRequests WHERE CreatedAt >= @Start GROUP BY CAST(CreatedAt AS DATE)", startDateUtc);

                var labels = new System.Collections.Generic.List<string>();
                var uVals = new System.Collections.Generic.List<int>();
                var sVals = new System.Collections.Generic.List<int>();
                var cVals = new System.Collections.Generic.List<int>();

                for (int i = 0; i < days; i++)
                {
                    DateTime d = startDateUtc.AddDays(i);
                    labels.Add("\"" + d.ToString(days == 7 ? "ddd" : "MMM dd") + "\"");
                    uVals.Add(userBuckets.ContainsKey(d) ? userBuckets[d] : 0);
                    sVals.Add(startupBuckets.ContainsKey(d) ? startupBuckets[d] : 0);
                    cVals.Add(collabBuckets.ContainsKey(d) ? collabBuckets[d] : 0);
                }

                hfChartLabels.Value = "[" + string.Join(",", labels) + "]";
                hfChartUsers.Value = "[" + string.Join(",", uVals) + "]";
                hfChartStartups.Value = "[" + string.Join(",", sVals) + "]";
                hfChartCollabs.Value = "[" + string.Join(",", cVals) + "]";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Admin LoadChartData error: " + ex);
                hfChartLabels.Value = "[]";
                hfChartUsers.Value = "[]";
                hfChartStartups.Value = "[]";
                hfChartCollabs.Value = "[]";
            }
        }

        private static System.Collections.Generic.Dictionary<DateTime, int> QueryDailyCounts(string sql, DateTime startDateUtc)
        {
            var dict = new System.Collections.Generic.Dictionary<DateTime, int>();
            DataTable dt = DbHelper.ExecuteDataTable(sql, DbHelper.CreateParam("@Start", SqlDbType.DateTime2, startDateUtc));
            foreach (DataRow row in dt.Rows)
            {
                if (row["Dt"] != DBNull.Value && row["Cnt"] != DBNull.Value)
                {
                    DateTime dtVal = Convert.ToDateTime(row["Dt"]).Date;
                    dict[dtVal] = Convert.ToInt32(row["Cnt"]);
                }
            }
            return dict;
        }

        protected void Range_Click(object sender, EventArgs e)
        {
            if (sender is LinkButton btn && int.TryParse(btn.CommandArgument, out int days))
            {
                ChartDays = days == 30 ? 30 : 7;
                LoadChartData();
            }
        }

        private void LoadStartups()
        {
            try
            {
                string sql = "SELECT TOP 5 StartupId, Name, Industry, Stage, Location, LogoUrl, Status FROM dbo.Startups ORDER BY StartupId DESC";
                DataTable dt = DbHelper.ExecuteDataTable(sql);
                rptStartups.DataSource = dt;
                rptStartups.DataBind();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Admin LoadStartups error: " + ex);
            }
        }

        private void LoadUsers()
        {
            try
            {
                string sql = "SELECT TOP 5 UserId, FullName, Email, Role, AvatarUrl, Status, CreatedAt FROM dbo.Users ORDER BY UserId DESC";
                DataTable dt = DbHelper.ExecuteDataTable(sql);
                rptUsers.DataSource = dt;
                rptUsers.DataBind();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Admin LoadUsers error: " + ex);
            }
        }

        protected void rptStartups_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!SecurityHelper.IsUserAdmin())
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            if (!int.TryParse(e.CommandArgument?.ToString(), out int startupId) || startupId <= 0) return;

            try
            {
                if (e.CommandName == "Approve")
                {
                    string sql = "UPDATE dbo.Startups SET Status = 'Published' WHERE StartupId = @Id";
                    int rows = DbHelper.ExecuteNonQuery(sql, new SqlParameter("@Id", startupId));

                    litAlertMsg.Text = rows > 0 ? "Startup status updated to <strong>Published</strong>." : "Startup could not be found.";
                    pnlAlert.CssClass = rows > 0
                        ? "alert alert-success alert-dismissible fade show rounded-3 shadow-sm border-0"
                        : "alert alert-warning alert-dismissible fade show rounded-3 shadow-sm border-0";
                    pnlAlert.Visible = true;
                    LoadStartups();
                    LoadStats();
                }
                else if (e.CommandName == "Reject")
                {
                    string sql = "UPDATE dbo.Startups SET Status = 'Draft' WHERE StartupId = @Id";
                    int rows = DbHelper.ExecuteNonQuery(sql, new SqlParameter("@Id", startupId));

                    litAlertMsg.Text = rows > 0 ? "Startup status set to <strong>Draft</strong>." : "Startup could not be found.";
                    pnlAlert.CssClass = rows > 0
                        ? "alert alert-success alert-dismissible fade show rounded-3 shadow-sm border-0"
                        : "alert alert-warning alert-dismissible fade show rounded-3 shadow-sm border-0";
                    pnlAlert.Visible = true;
                    LoadStartups();
                    LoadStats();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Admin rptStartups_ItemCommand error: " + ex);
                litAlertMsg.Text = "An error occurred while updating startup status.";
                pnlAlert.CssClass = "alert alert-danger alert-dismissible fade show rounded-3 shadow-sm border-0";
                pnlAlert.Visible = true;
            }
        }
    }
}
