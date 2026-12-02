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
    public partial class Messages : Page
    {
        private readonly IValidationService _validationService = new ValidationService();
        public int CurrentUserId { get; set; }
        public int ActivePartnerId { get; set; } = 0;

        protected void Page_Load(object sender, EventArgs e)
        {
            int? currentUserId = SecurityHelper.GetCurrentUserId();
            if (!currentUserId.HasValue)
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode(Request.RawUrl));
                return;
            }
            CurrentUserId = currentUserId.Value;

            if (!string.IsNullOrEmpty(Request.QueryString["partnerId"]))
            {
                if (int.TryParse(Request.QueryString["partnerId"], out int pId))
                {
                    ActivePartnerId = pId;
                }
            }

            if (!IsPostBack)
            {
                LoadThreads();
                LoadActivePartner();
                LoadMessages();
            }
        }

        private void LoadThreads()
        {
            try
            {
                string search = txtSearchThreads.Text.Trim();
                string sql = @"
                    SELECT 
                        u.UserId AS PartnerUserId,
                        u.FullName,
                        u.AvatarUrl,
                        u.Role,
                        u.Company,
                        c.ConversationId,
                        c.LastMessageAt,
                        (SELECT TOP 1 Content FROM dbo.Messages WHERE ConversationId = c.ConversationId ORDER BY SentAt DESC) AS LastMessage,
                        (SELECT COUNT(1) FROM dbo.Messages WHERE ConversationId = c.ConversationId AND ReceiverId = @UserId AND IsRead = 0) AS UnreadCount,
                        FORMAT(ISNULL(c.LastMessageAt, GETDATE()), 'hh:mm tt') AS TimeText
                    FROM dbo.Conversations c
                    INNER JOIN dbo.Users u ON (CASE WHEN c.User1Id = @UserId THEN c.User2Id ELSE c.User1Id END) = u.UserId
                    WHERE (c.User1Id = @UserId OR c.User2Id = @UserId)
                ";

                if (!string.IsNullOrEmpty(search))
                {
                    sql += " AND (u.FullName LIKE '%' + @Search + '%' OR u.Company LIKE '%' + @Search + '%')";
                }

                sql += " ORDER BY c.LastMessageAt DESC";

                SqlParameter[] p = new SqlParameter[]
                {
                    new SqlParameter("@UserId", CurrentUserId),
                    new SqlParameter("@Search", search)
                };

                DataTable dt = DbHelper.ExecuteDataTable(sql, p);

                // If no conversations found, check if we need to load active partner or create one
                if (dt.Rows.Count > 0 && Request.QueryString["partnerId"] == null)
                {
                    ActivePartnerId = Convert.ToInt32(dt.Rows[0]["PartnerUserId"]);
                }
                else if (dt.Rows.Count == 0 && Request.QueryString["partnerId"] == null && ActivePartnerId == 0)
                {
                    object otherUser = DbHelper.ExecuteScalar("SELECT TOP 1 UserId FROM dbo.Users WHERE UserId != @UserId AND Status = 'Active' ORDER BY UserId ASC", new SqlParameter("@UserId", CurrentUserId));
                    if (otherUser != null && otherUser != DBNull.Value)
                    {
                        ActivePartnerId = Convert.ToInt32(otherUser);
                    }
                }

                rptThreads.DataSource = dt;
                rptThreads.DataBind();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadThreads error: " + ex);
            }
        }

        private void LoadActivePartner()
        {
            try
            {
                string sql = "SELECT UserId, FullName, Role, Company, AvatarUrl FROM dbo.Users WHERE UserId = @PartnerId";
                SqlParameter[] p = { new SqlParameter("@PartnerId", ActivePartnerId) };
                DataTable dt = DbHelper.ExecuteDataTable(sql, p);

                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    litActivePartnerName.Text = r["FullName"].ToString();
                    litActivePartnerRole.Text = $"{r["Role"]} @ {r["Company"]}";
                    imgActivePartner.ImageUrl = !string.IsNullOrEmpty(r["AvatarUrl"]?.ToString()) 
                        ? r["AvatarUrl"].ToString() 
                        : "https://images.unsplash.com/photo-1580489944761-15a19d654956?w=100";
                    lnkViewProfile.HRef = "Profile.aspx?id=" + ActivePartnerId;
                    lnkViewProfile.Visible = true;
                }
                else
                {
                    litActivePartnerName.Text = "Team Member";
                    litActivePartnerRole.Text = "FoundrLink Member";
                    lnkViewProfile.Visible = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadActivePartner error: " + ex);
            }
        }

        private void LoadMessages()
        {
            if (CurrentUserId == ActivePartnerId) return;

            try
            {
                // Find or get conversation id
                int convId = GetOrCreateConversationId(CurrentUserId, ActivePartnerId);

                // Mark unread messages as read
                string markReadSql = "UPDATE dbo.Messages SET IsRead = 1 WHERE ConversationId = @ConvId AND ReceiverId = @UserId";
                DbHelper.ExecuteNonQuery(markReadSql, new SqlParameter("@ConvId", convId), new SqlParameter("@UserId", CurrentUserId));

                // Query messages
                string sql = @"
                    SELECT 
                        MessageId,
                        ConversationId,
                        SenderId,
                        ReceiverId,
                        Content,
                        SentAt,
                        FORMAT(SentAt, 'hh:mm tt') AS TimeText
                    FROM dbo.Messages
                    WHERE ConversationId = @ConvId
                    ORDER BY SentAt ASC
                ";

                DataTable dt = DbHelper.ExecuteDataTable(sql, new SqlParameter("@ConvId", convId));
                rptMessages.DataSource = dt;
                rptMessages.DataBind();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadMessages error: " + ex);
            }
        }

        private int GetOrCreateConversationId(int u1, int u2)
        {
            string findSql = "SELECT ConversationId FROM dbo.Conversations WHERE (User1Id = @U1 AND User2Id = @U2) OR (User1Id = @U2 AND User2Id = @U1)";
            object obj = DbHelper.ExecuteScalar(findSql, new SqlParameter("@U1", u1), new SqlParameter("@U2", u2));

            if (obj != null && obj != DBNull.Value)
            {
                return Convert.ToInt32(obj);
            }

            // Create new conversation
            string insertSql = @"
                INSERT INTO dbo.Conversations (User1Id, User2Id, LastMessageAt)
                OUTPUT INSERTED.ConversationId
                VALUES (@U1, @U2, SYSUTCDATETIME())
            ";
            return Convert.ToInt32(DbHelper.ExecuteScalar(insertSql, new SqlParameter("@U1", u1), new SqlParameter("@U2", u2)));
        }

        protected void txtSearchThreads_TextChanged(object sender, EventArgs e)
        {
            LoadThreads();
        }

        protected void cvMessageInput_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string msg = _validationService.SanitizeText(args.Value);
            if (string.IsNullOrWhiteSpace(msg) || msg.Length > 2000)
            {
                args.IsValid = false;
                return;
            }
            if (CurrentUserId == ActivePartnerId)
            {
                cvMessageInput.ErrorMessage = "You cannot send a message to yourself.";
                args.IsValid = false;
                return;
            }
            args.IsValid = true;
        }

        protected void btnSend_Click(object sender, EventArgs e)
        {
            Page.Validate("vgSendMessage");
            if (!Page.IsValid) return;

            string msg = _validationService.SanitizeText(txtMessageInput.Text);
            if (string.IsNullOrEmpty(msg) || CurrentUserId == ActivePartnerId) return;

            try
            {
                int convId = GetOrCreateConversationId(CurrentUserId, ActivePartnerId);

                string sql = @"
                    INSERT INTO dbo.Messages (ConversationId, SenderId, ReceiverId, Content, IsRead, SentAt)
                    VALUES (@ConvId, @SenderId, @ReceiverId, @Content, 0, SYSUTCDATETIME());

                    UPDATE dbo.Conversations
                    SET LastMessageAt = SYSUTCDATETIME()
                    WHERE ConversationId = @ConvId;
                ";

                SqlParameter[] p = new SqlParameter[]
                {
                    new SqlParameter("@ConvId", convId),
                    new SqlParameter("@SenderId", CurrentUserId),
                    new SqlParameter("@ReceiverId", ActivePartnerId),
                    new SqlParameter("@Content", msg)
                };

                DbHelper.ExecuteNonQuery(sql, p);

                txtMessageInput.Text = string.Empty;

                LoadThreads();
                LoadMessages();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("btnSend_Click error: " + ex);
            }
        }
    }
}
