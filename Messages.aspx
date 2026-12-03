<%@ Page Title="Messages" Language="C#" MasterPageFile="~/User.Master" AutoEventWireup="true" CodeBehind="Messages.aspx.cs" Inherits="FoundrLink.Messages" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .fl-chat-layout {
            height: calc(100vh - 130px);
            background: #FFFFFF;
            border: 1px solid var(--fl-border-color);
            border-radius: var(--fl-radius-card);
            overflow: hidden;
            display: flex;
        }
        .fl-chat-sidebar-pane {
            width: 340px;
            min-width: 340px;
            border-right: 1px solid var(--fl-border-color);
            display: flex;
            flex-direction: column;
            background: #FFFFFF;
        }
        .fl-chat-content-pane {
            flex: 1;
            display: flex;
            flex-direction: column;
            background: #FAFCFE;
        }
        .fl-conversation-item {
            padding: 16px 20px;
            border-bottom: 1px solid #F1F5F9;
            cursor: pointer;
            text-decoration: none;
            color: inherit;
            display: flex;
            gap: 12px;
            transition: all 0.15s ease;
            position: relative;
        }
        .fl-conversation-item:hover {
            background-color: #F8FAFC;
            color: inherit;
        }
        .fl-conversation-item.active {
            background-color: #F8FAFC;
            border-left: 4px solid #10B981;
            color: inherit;
        }
        .fl-chat-messages-container {
            flex: 1;
            overflow-y: auto;
            padding: 24px 40px;
            display: flex;
            flex-direction: column;
            gap: 16px;
        }
        .fl-chat-messages-container > div {
            display: flex;
            flex-direction: column;
            gap: 16px;
            min-height: 100%;
        }
        .fl-msg-received {
            align-self: flex-start;
            max-width: 60%;
            background: #FFFFFF;
            border: 1px solid #E2E8F0;
            border-radius: 14px;
            padding: 14px 18px;
            font-size: 0.9rem;
            color: #0F172A;
            line-height: 1.5;
            box-shadow: 0 1px 3px rgba(0,0,0,0.02);
        }
        .fl-msg-sent {
            align-self: flex-end;
            max-width: 60%;
            background: #0F172A;
            color: #FFFFFF;
            border-radius: 14px;
            padding: 14px 18px;
            font-size: 0.9rem;
            line-height: 1.5;
        }
        .fl-chat-input-container {
            padding: 16px 24px;
            background: #FFFFFF;
            border-top: 1px solid var(--fl-border-color);
        }
        .fl-chat-input-box {
            display: flex;
            align-items: flex-end;
            gap: 12px;
            background: #F8FAFC;
            border: 1px solid #E2E8F0;
            border-radius: 10px;
            padding: 6px 12px;
        }
        .fl-chat-input-box input,
        .fl-chat-input-box textarea {
            background: transparent;
            border: none;
            outline: none;
            font-size: 0.9rem;
            line-height: 1.5;
            min-height: 24px;
            max-height: 120px;
            padding: 6px 0;
            resize: none;
            overflow-y: auto;
            flex: 1;
        }
        .fl-send-btn {
            width: 36px;
            height: 36px;
            border-radius: 8px;
            background-color: #008477;
            color: #FFFFFF;
            display: flex;
            align-items: center;
            justify-content: center;
            border: none;
            cursor: pointer;
            text-decoration: none;
            transition: background-color 0.15s ease;
        }
        .fl-send-btn:hover {
            background-color: #006591;
            color: #FFFFFF;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="fl-chat-layout">
        <!-- Left Conversations List -->
        <div class="fl-chat-sidebar-pane">
            <div class="p-4 border-bottom" style="border-color: #F1F5F9 !important;">
                <h4 class="fw-bold mb-3 text-dark" style="font-size: 1.4rem; letter-spacing: -0.02em;">Messages</h4>
                <div class="input-group">
                    <span class="input-group-text bg-white border-end-0 text-muted" style="border-color: #E2E8F0;"><i class="bi bi-search"></i></span>
                    <asp:TextBox ID="txtSearchThreads" runat="server" CssClass="form-control border-start-0 ps-0" placeholder="Search conversations..." CausesValidation="false" MaxLength="100" AutoPostBack="true" OnTextChanged="txtSearchThreads_TextChanged" style="border-color: #E2E8F0; height: 40px; font-size: 0.85rem;" />
                </div>
            </div>

            <div class="flex-grow-1 overflow-auto">
                <asp:UpdatePanel ID="upThreads" runat="server" UpdateMode="Conditional">
                    <ContentTemplate>
                        <asp:Repeater ID="rptThreads" runat="server">
                            <ItemTemplate>
                                <a href='<%# "Messages.aspx?partnerId=" + Eval("PartnerUserId") %>' class='<%# "fl-conversation-item " + (Convert.ToInt32(Eval("PartnerUserId")) == ActivePartnerId ? "active" : "") %>'>
                                    <div class="position-relative">
                                        <img src='<%# FoundrLink.Helpers.SecurityHelper.ResolveAvatarUrl(Eval("AvatarUrl")) %>' class="rounded-circle" width="44" height="44" style="object-fit:cover; flex-shrink: 0;" onerror="this.onerror=null;this.src='/Images/default-avatar.svg';" />
                                    </div>
                                    <div class="flex-grow-1 overflow-hidden">
                                        <div class="d-flex justify-content-between align-items-center mb-1">
                                            <div class="fw-bold text-dark text-truncate small" style="font-size: 0.88rem;"><%#: Eval("FullName") %></div>
                                            <div class="d-flex align-items-center gap-1">
                                                <span class="text-muted" style="font-size: 0.72rem;"><%#: Eval("TimeText") %></span>
                                                <%# Convert.ToInt32(Eval("UnreadCount")) > 0 ? "<span class='rounded-circle d-inline-block' style='width:7px; height:7px; background:#10B981;'></span>" : "" %>
                                            </div>
                                        </div>
                                        <div class="text-muted text-truncate" style="font-size: 0.8rem; line-height: 1.3;">
                                            <%#: string.IsNullOrWhiteSpace(Convert.ToString(Eval("LastMessage"))) ? "No messages yet" : Convert.ToString(Eval("LastMessage")) %>
                                        </div>
                                    </div>
                                </a>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoThreads" runat="server" Visible="false" CssClass="p-4 text-center text-muted small">
                            No conversations yet. Connect with founders in <a href="FindCoFounders.aspx" class="fw-semibold text-decoration-none">Find Co-Founders</a>.
                        </asp:Panel>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
        </div>

        <!-- Right Active Chat Window -->
        <div class="fl-chat-content-pane">
            <!-- Header Bar -->
            <div class="p-3 bg-white border-bottom d-flex justify-content-between align-items-center px-4" style="border-color: #E2E8F0 !important;">
                <div class="d-flex align-items-center gap-3">
                    <asp:Image ID="imgActivePartner" runat="server" CssClass="rounded-circle" Width="44" height="44" style="object-fit:cover;" ImageUrl="~/Images/default-avatar.svg" />
                    <div>
                        <div class="fw-bold text-dark mb-0 lh-1" style="font-size: 0.95rem;">
                            <asp:Literal ID="litActivePartnerName" runat="server" Mode="Encode" Text="No Conversation Selected" />
                        </div>
                        <div class="text-muted small mt-1" style="font-size: 0.75rem;">
                            <asp:Literal ID="litActivePartnerRole" runat="server" Mode="Encode" Text="Select a conversation or member to start messaging" />
                        </div>
                    </div>
                </div>

                <div class="d-flex align-items-center gap-2">
                    <a id="lnkViewProfile" runat="server" href="FindCoFounders.aspx" class="btn btn-sm btn-outline-secondary rounded-circle" style="width: 34px; height: 34px; padding: 0; display:flex; align-items:center; justify-content:center; border-color: #E2E8F0;" title="View Profile">
                        <i class="bi bi-person"></i>
                    </a>
                </div>
            </div>

            <!-- Messages Stream Area -->
            <div class="fl-chat-messages-container" id="msgScrollArea">
                <asp:UpdatePanel ID="upMessages" runat="server" UpdateMode="Conditional">
                    <ContentTemplate>
                        <asp:Panel ID="pnlNoMessages" runat="server" Visible="false" CssClass="text-center my-auto py-5 text-muted small">
                            <i class="bi bi-chat-square-text fs-2 d-block mb-2 text-secondary"></i>
                            <asp:Literal ID="litEmptyChatMsg" runat="server" Mode="Encode" Text="No messages yet. Say hello to start the conversation." />
                        </asp:Panel>

                        <asp:Repeater ID="rptMessages" runat="server">
                            <ItemTemplate>
                                <div class='<%# Convert.ToInt32(Eval("SenderId")) == CurrentUserId ? "fl-msg-sent" : "fl-msg-received" %>'>
                                    <div><%# Server.HtmlEncode(Eval("Content")?.ToString() ?? "").Replace("\n", "<br/>") %></div>
                                    <div class='<%# "text-end mt-1 " + (Convert.ToInt32(Eval("SenderId")) == CurrentUserId ? "text-light text-opacity-75" : "text-muted") %>' style="font-size: 0.68rem;">
                                        <%#: Eval("TimeText") %>
                                        <%# Convert.ToInt32(Eval("SenderId")) == CurrentUserId ? "<i class='bi bi-check2-all ms-1' style='color:#10B981;'></i>" : "" %>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>

            <!-- Input Bar -->
            <asp:Panel ID="pnlComposer" runat="server" CssClass="fl-chat-input-container">
                <div class="fl-chat-input-box mb-2">
                    <asp:TextBox ID="txtMessageInput" runat="server" TextMode="MultiLine" Rows="1" placeholder="Type a message..." MaxLength="2000" AutoCompleteType="None" />
                    <asp:LinkButton ID="btnSend" runat="server" CssClass="fl-send-btn flex-shrink-0" ValidationGroup="vgSendMessage" OnClick="btnSend_Click">
                        <i class="bi bi-send-fill" style="font-size: 0.85rem;"></i>
                    </asp:LinkButton>
                </div>
                <asp:RequiredFieldValidator ID="rfvMessageInput" runat="server" ControlToValidate="txtMessageInput" ErrorMessage="Please enter a message before sending." CssClass="text-danger small mb-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgSendMessage" />
                <asp:CustomValidator ID="cvMessageInput" runat="server" ControlToValidate="txtMessageInput" OnServerValidate="cvMessageInput_ServerValidate" ErrorMessage="Message must be between 1 and 2000 characters." CssClass="text-danger small mb-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgSendMessage" />
                <div class="text-center text-muted" style="font-size: 0.7rem;">
                    Press Enter to send &middot; Shift + Enter for new line
                </div>
            </asp:Panel>
        </div>
    </div>

    <asp:UpdatePanel ID="upChatPoll" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:Timer ID="tmrChatPoll" runat="server" Interval="3000" OnTick="tmrChatPoll_Tick" />
        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script>
        document.addEventListener('DOMContentLoaded', function () {
            var scrollArea = document.getElementById('msgScrollArea');
            if (scrollArea) {
                scrollArea.scrollTop = scrollArea.scrollHeight;
            }

            var inputEl = document.getElementById('<%= txtMessageInput.ClientID %>');
            var sendBtn = document.getElementById('<%= btnSend.ClientID %>');

            if (inputEl) {
                var autoResize = function () {
                    inputEl.style.height = 'auto';
                    inputEl.style.height = Math.min(inputEl.scrollHeight, 120) + 'px';
                };

                inputEl.addEventListener('input', autoResize);
                autoResize();

                inputEl.addEventListener('keydown', function (e) {
                    if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
                        e.preventDefault();
                        if (sendBtn) {
                            sendBtn.click();
                        }
                    }
                });
            }
        });
    </script>
</asp:Content>
