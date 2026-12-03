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
        public int ActivePartnerId
        {
            get => ViewState["ActivePartnerId"] is int id ? id : 0;
            set => ViewState["ActivePartnerId"] = value;
        }
        private long LastSeenMessageId
        {
            get => ViewState["LastSeenMessageId"] is long id ? id : 0L;
            set => ViewState["LastSeenMessageId"] = value;
        }
        private bool _activePartnerValid = false;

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
                if (int.TryParse(Request.QueryString["partnerId"], out int pId) && pId > 0)
                {
                    ActivePartnerId = pId;
                }
                else
                {
                    ActivePartnerId = -1;
                }
            }

            if (!IsPostBack)
            {
                LoadThreads();
                LoadActivePartner();
                LoadMessages();
                LastSeenMessageId = GetLatestUserMessageId(CurrentUserId);
            }
            else
            {
                ValidateActivePartnerExists();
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

                if (dt.Rows.Count > 0 && Request.QueryString["partnerId"] == null)
                {
                    ActivePartnerId = Convert.ToInt32(dt.Rows[0]["PartnerUserId"]);
                }

                rptThreads.DataSource = dt;
                rptThreads.DataBind();
                pnlNoThreads.Visible = dt.Rows.Count == 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadThreads error: " + ex);
            }
        }

        private void ValidateActivePartnerExists()
        {
            _activePartnerValid = false;
            if (ActivePartnerId <= 0 || ActivePartnerId == CurrentUserId) return;

            object count = DbHelper.ExecuteScalar(
                "SELECT COUNT(1) FROM dbo.Users WHERE UserId = @PartnerId AND Status = 'Active'",
                new SqlParameter("@PartnerId", ActivePartnerId));
            _activePartnerValid = count != null && count != DBNull.Value && Convert.ToInt32(count) > 0;
        }

        private void LoadActivePartner()
        {
            _activePartnerValid = false;

            if (ActivePartnerId <= 0)
            {
                litActivePartnerName.Text = ActivePartnerId < 0 ? "Invalid Member Selected" : "No Conversation Selected";
                litActivePartnerRole.Text = "Choose a thread on the left or visit Find Co-Founders to start messaging";
                lnkViewProfile.Visible = false;
                pnlComposer.Visible = false;
                pnlNoMessages.Visible = true;
                litEmptyChatMsg.Text = ActivePartnerId < 0
                    ? "The requested conversation partner could not be found."
                    : "Select an existing conversation or message a founder from their profile.";
                return;
            }

            if (ActivePartnerId == CurrentUserId)
            {
                litActivePartnerName.Text = "Direct Messaging";
                litActivePartnerRole.Text = "Select another member to start a conversation";
                lnkViewProfile.Visible = false;
                pnlComposer.Visible = false;
                pnlNoMessages.Visible = true;
                litEmptyChatMsg.Text = "You cannot start a conversation with yourself.";
                return;
            }

            try
            {
                string sql = "SELECT UserId, FullName, Role, Company, AvatarUrl FROM dbo.Users WHERE UserId = @PartnerId AND Status = 'Active'";
                SqlParameter[] p = { new SqlParameter("@PartnerId", ActivePartnerId) };
                DataTable dt = DbHelper.ExecuteDataTable(sql, p);

                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    _activePartnerValid = true;
                    litActivePartnerName.Text = r["FullName"].ToString();
                    string role = r["Role"] != DBNull.Value ? r["Role"].ToString().Trim() : "Member";
                    string company = r["Company"] != DBNull.Value ? r["Company"].ToString().Trim() : string.Empty;
                    litActivePartnerRole.Text = string.IsNullOrEmpty(company) ? role : $"{role} @ {company}";

                    string avatar = r["AvatarUrl"] != DBNull.Value ? r["AvatarUrl"].ToString() : string.Empty;
                    imgActivePartner.ImageUrl = SecurityHelper.ResolveAvatarUrl(avatar);
                    lnkViewProfile.HRef = "Profile.aspx?id=" + ActivePartnerId;
                    lnkViewProfile.Visible = true;
                    pnlComposer.Visible = true;
                }
                else
                {
                    litActivePartnerName.Text = "User Unavailable";
                    litActivePartnerRole.Text = "This member is unavailable or no longer active";
                    lnkViewProfile.Visible = false;
                    pnlComposer.Visible = false;
                    pnlNoMessages.Visible = true;
                    litEmptyChatMsg.Text = "The requested conversation partner could not be found.";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadActivePartner error: " + ex);
            }
        }

        private void LoadMessages()
        {
            if (!_activePartnerValid || CurrentUserId == ActivePartnerId)
            {
                rptMessages.DataSource = new DataTable();
                rptMessages.DataBind();
                pnlNoMessages.Visible = true;
                return;
            }

            try
            {
                int? existingConvId = FindConversationId(CurrentUserId, ActivePartnerId);
                if (!existingConvId.HasValue)
                {
                    rptMessages.DataSource = new DataTable();
                    rptMessages.DataBind();
                    pnlNoMessages.Visible = true;
                    litEmptyChatMsg.Text = "No messages yet. Say hello to start the conversation.";
                    return;
                }

                int convId = existingConvId.Value;

                // Mark unread messages as read
                string markReadSql = "UPDATE dbo.Messages SET IsRead = 1 WHERE ConversationId = @ConvId AND ReceiverId = @UserId AND IsRead = 0";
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
                pnlNoMessages.Visible = dt.Rows.Count == 0;
                if (dt.Rows.Count == 0)
                {
                    litEmptyChatMsg.Text = "No messages yet. Say hello to start the conversation.";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LoadMessages error: " + ex);
            }
        }

        private int? FindConversationId(int u1, int u2)
        {
            string findSql = "SELECT ConversationId FROM dbo.Conversations WHERE (User1Id = @U1 AND User2Id = @U2) OR (User1Id = @U2 AND User2Id = @U1)";
            object obj = DbHelper.ExecuteScalar(findSql, new SqlParameter("@U1", u1), new SqlParameter("@U2", u2));

            if (obj != null && obj != DBNull.Value)
            {
                return Convert.ToInt32(obj);
            }
            return null;
        }

        private int GetOrCreateConversationId(int u1, int u2)
        {
            int? existing = FindConversationId(u1, u2);
            if (existing.HasValue) return existing.Value;

            // Create new conversation only when sending a message to a verified active partner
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
            upThreads.Update();
        }

        private long GetLatestUserMessageId(int userId)
        {
            if (userId <= 0) return 0L;

            try
            {
                const string sql = "SELECT ISNULL(MAX(MessageId), 0) FROM dbo.Messages WHERE ReceiverId = @UserId OR SenderId = @UserId;";
                object result = DbHelper.ExecuteScalar(sql, new SqlParameter("@UserId", userId));
                if (result != null && result != DBNull.Value && long.TryParse(result.ToString(), out long maxId))
                {
                    return maxId;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("GetLatestUserMessageId error: " + ex);
            }

            return 0L;
        }

        protected void tmrChatPoll_Tick(object sender, EventArgs e)
        {
            if (CurrentUserId <= 0) return;

            long latestMessageId = GetLatestUserMessageId(CurrentUserId);
            if (latestMessageId <= LastSeenMessageId)
            {
                return;
            }

            LastSeenMessageId = latestMessageId;

            if (ActivePartnerId <= 0)
            {
                Response.Redirect("~/Messages.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            LoadThreads();
            upThreads.Update();

            LoadMessages();
            upMessages.Update();

            ScriptManager.RegisterStartupScript(
                upMessages,
                upMessages.GetType(),
                "ScrollChatToBottom",
                "var el=document.getElementById('msgScrollArea');if(el){el.scrollTop=el.scrollHeight;}",
                true);
        }

        protected void cvMessageInput_ServerValidate(object source, ServerValidateEventArgs args)
        {
            if (!_activePartnerValid || ActivePartnerId <= 0)
            {
                cvMessageInput.ErrorMessage = "Please select an active conversation recipient.";
                args.IsValid = false;
                return;
            }
            if (CurrentUserId == ActivePartnerId)
            {
                cvMessageInput.ErrorMessage = "You cannot send a message to yourself.";
                args.IsValid = false;
                return;
            }
            string msg = _validationService.SanitizeText(args.Value);
            if (string.IsNullOrWhiteSpace(msg) || msg.Length > 2000)
            {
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
            if (string.IsNullOrEmpty(msg) || !_activePartnerValid || CurrentUserId == ActivePartnerId) return;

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

                // Post/Redirect/Get (PRG) prevents browser refresh from resubmitting the POST request
                Response.Redirect("~/Messages.aspx?partnerId=" + ActivePartnerId, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("btnSend_Click error: " + ex);
            }
        }
    }
}
