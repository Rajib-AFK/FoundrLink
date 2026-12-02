<%@ Page Title="Team Details" Language="C#" MasterPageFile="~/User.Master" AutoEventWireup="true" CodeBehind="TeamDetails.aspx.cs" Inherits="FoundrLink.TeamDetails" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .fl-team-member-card {
            background: #FFFFFF;
            border: 1px solid var(--fl-border-color);
            border-radius: 12px;
            padding: 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            text-decoration: none;
            color: inherit;
            transition: all 0.15s ease;
        }
        .fl-team-member-card:hover {
            border-color: #CBD5E1;
            box-shadow: 0 4px 12px rgba(0,0,0,0.03);
            color: inherit;
        }
        .fl-role-card {
            border: 1px solid var(--fl-border-color);
            border-radius: 10px;
            padding: 16px;
            background: #FFFFFF;
        }
        .fl-timeline-item {
            position: relative;
            padding-left: 28px;
            margin-bottom: 24px;
        }
        .fl-timeline-dot {
            position: absolute;
            left: 0;
            top: 4px;
            width: 10px;
            height: 10px;
            border-radius: 50%;
            background-color: #006591;
        }
        .fl-timeline-dot-muted {
            background-color: #94A3B8;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <!-- Top Startup Header Card -->
    <div class="fl-card mb-4 p-4">
        <div class="d-flex flex-wrap align-items-center justify-content-between gap-4">
            <div class="d-flex align-items-center gap-4">
                <div class="fl-startup-logo-box" style="width: 80px; height: 80px; border-radius: 14px;">
                    <asp:Image ID="imgLogo" runat="server" Width="72" Height="72" style="object-fit:cover; border-radius:10px;" ImageUrl="https://images.unsplash.com/photo-1550751827-4bd374c3f58b?w=150" />
                </div>
                <div>
                    <h2 class="fw-bold mb-1 text-dark" style="font-size: 2rem; letter-spacing: -0.02em;">
                        <asp:Literal ID="litStartupName" runat="server" Mode="Encode" Text="Startup Team" />
                    </h2>
                    <p class="text-secondary mb-3" style="font-size: 0.95rem; color: #475569 !important;">
                        <asp:Literal ID="litTagline" runat="server" Mode="Encode" Text="" />
                    </p>
                    <div class="d-flex flex-wrap gap-2">
                        <span class="fl-badge" style="background-color: #6DF5E1; color: #0F172A; font-weight: 700;">
                            <i class="bi bi-circle-fill me-1" style="font-size: 0.45rem;"></i> <asp:Literal ID="litStatus" runat="server" Mode="Encode" Text="Active" />
                        </span>
                        <span class="badge bg-light text-muted border rounded-pill px-3 py-1 fw-semibold" style="font-size: 0.75rem;">
                            <i class="bi bi-currency-dollar me-1"></i> <asp:Literal ID="litStage" runat="server" Mode="Encode" Text="N/A" />
                        </span>
                        <span class="badge bg-light text-muted border rounded-pill px-3 py-1 fw-semibold" style="font-size: 0.75rem;">
                            <i class="bi bi-geo-alt me-1"></i> <asp:Literal ID="litLocation" runat="server" Mode="Encode" Text="Location not specified" />
                        </span>
                        <span class="badge bg-light text-muted border rounded-pill px-3 py-1 fw-semibold" style="font-size: 0.75rem;">
                            <i class="bi bi-people me-1"></i> <asp:Literal ID="litTeamSize" runat="server" Mode="Encode" Text="0 Members" />
                        </span>
                    </div>
                </div>
            </div>

            <div class="d-flex align-items-center gap-2">
                <asp:Button ID="btnMessageTeam" runat="server" Text="Message Team" CssClass="btn-fl-outline" CausesValidation="false" OnClick="btnMessageTeam_Click" />
                <a id="lnkManageTeam" runat="server" href="#" class="btn-fl-dark">
                    <i class="bi bi-gear me-1"></i> Manage Team
                </a>
            </div>
        </div>
    </div>

    <!-- Main Grid -->
    <div class="row g-4">
        <!-- Left Column -->
        <div class="col-lg-8">
            <!-- About the Company -->
            <div class="fl-card mb-4 p-4">
                <h5 class="fw-bold mb-3 text-dark">About the Company</h5>
                <p class="text-secondary lh-base mb-0" style="font-size: 0.92rem; color: #475569 !important; line-height: 1.65;">
                    <asp:Literal ID="litAbout" runat="server" Mode="Encode" Text="No company overview added yet." />
                </p>
            </div>

            <!-- Team Members -->
            <div id="team-members" class="fl-card p-4">
                <div class="fl-card-header mb-3">
                    <h5 class="fw-bold mb-0 text-dark">Team Members</h5>
                    <a href="#team-members" class="small fw-semibold text-decoration-none" style="color: #006591;">View All</a>
                </div>

                <div class="row g-3">
                    <asp:Repeater ID="rptMembers" runat="server">
                        <ItemTemplate>
                            <div class="col-md-6">
                                <a href='<%# Eval("UserId") != DBNull.Value ? "Profile.aspx?id=" + Eval("UserId") : "#" %>' class="fl-team-member-card">
                                    <div class="d-flex align-items-center gap-3">
                                        <img src='<%# Eval("AvatarUrl") %>' class="rounded-circle" width="46" height="46" style="object-fit:cover; flex-shrink: 0;" onerror="this.src='https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=100';" />
                                        <div>
                                            <div class="fw-bold text-dark small" style="font-size: 0.88rem;"><%#: Eval("Name") %></div>
                                            <div class="text-muted" style="font-size: 0.75rem;"><%#: Eval("Role") %></div>
                                        </div>
                                    </div>
                                    <i class="bi bi-arrow-right text-muted"></i>
                                </a>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
                <asp:Panel ID="pnlNoMembers" runat="server" Visible="false" CssClass="text-center py-4 text-muted small">
                    No team members listed yet.
                </asp:Panel>
            </div>
        </div>

        <!-- Right Column -->
        <div class="col-lg-4">
            <!-- Open Roles -->
            <div id="open-roles" class="fl-card mb-4 p-4">
                <div class="fl-card-header mb-3">
                    <h5 class="fw-bold mb-0 text-dark">Open Roles</h5>
                    <span class="badge bg-light text-muted border rounded-circle" style="width: 24px; height: 24px; display:inline-flex; align-items:center; justify-content:center; font-size: 0.72rem;">
                        <asp:Literal ID="litRoleCount" runat="server" Mode="Encode" Text="0" />
                    </span>
                </div>

                <div class="d-flex flex-column gap-3 mb-4">
                    <asp:Repeater ID="rptRoles" runat="server">
                        <ItemTemplate>
                            <div class="fl-role-card">
                                <div class="fw-bold small text-dark mb-1"><%#: Eval("Title") %></div>
                                <div class="text-muted small" style="font-size: 0.75rem;">
                                    <i class="bi bi-geo-alt me-1"></i><%#: Eval("Location") %> &bull; <i class="bi bi-clock me-1"></i><%#: Eval("PositionType") %>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Panel ID="pnlNoRoles" runat="server" Visible="false" CssClass="text-center py-3 text-muted small">
                        No open positions listed right now.
                    </asp:Panel>
                </div>

                <a id="lnkCareersPage" runat="server" href="StartupDetails.aspx" class="btn-fl-outline w-100 justify-content-center">
                    View Startup &amp; Apply
                </a>
            </div>

            <!-- Activity Stream -->
            <div class="fl-card p-4">
                <div class="fl-card-header mb-4">
                    <h5 class="fw-bold mb-0 text-dark">Activity</h5>
                </div>

                <div>
                    <asp:Repeater ID="rptUpdates" runat="server">
                        <ItemTemplate>
                            <div class="fl-timeline-item">
                                <div class='<%# "fl-timeline-dot " + (Container.ItemIndex > 0 ? "fl-timeline-dot-muted" : "") %>'></div>
                                <div class="small fw-semibold text-dark"><%#: Eval("AuthorName") %></div>
                                <div class="text-muted small" style="font-size: 0.8rem; line-height: 1.4;"><%#: Eval("Content") %></div>
                                <div class="text-secondary" style="font-size: 0.7rem; margin-top: 3px; color: #94A3B8 !important;"><%#: Eval("TimeAgo") %></div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Panel ID="pnlNoUpdates" runat="server" Visible="false" CssClass="text-center py-3 text-muted small">
                        No activity updates yet.
                    </asp:Panel>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
