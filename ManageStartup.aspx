<%@ Page Title="Manage Startup" Language="C#" MasterPageFile="~/User.Master" AutoEventWireup="true" CodeBehind="ManageStartup.aspx.cs" Inherits="FoundrLink.ManageStartup" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .fl-form-card {
            background: #FFFFFF;
            border: 1px solid var(--fl-border-color);
            border-radius: var(--fl-radius-card);
            padding: 28px;
            margin-bottom: 24px;
        }
        .fl-section-title {
            display: flex;
            align-items: center;
            gap: 10px;
            font-size: 1.1rem;
            font-weight: 700;
            color: #0F172A;
            margin-bottom: 20px;
        }
        .fl-section-title i {
            color: #0284C7;
            font-size: 1.15rem;
        }
        .fl-logo-preview-box {
            width: 56px;
            height: 56px;
            border: 1px solid #E2E8F0;
            border-radius: 8px;
            display: flex;
            align-items: center;
            justify-content: center;
            color: #64748B;
            font-size: 1.5rem;
            background: #F8FAFC;
            flex-shrink: 0;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mb-3">
        <a href="ExploreStartups.aspx" class="text-secondary small text-decoration-none fw-semibold d-inline-flex align-items-center gap-1">
            <i class="bi bi-arrow-left"></i> Back to Startups
        </a>
    </div>

    <div class="d-flex justify-content-between align-items-center mb-4">
        <div>
            <h2 class="fw-bold mb-1 text-dark" style="font-size: 1.85rem; letter-spacing: -0.02em;">Create Your Startup</h2>
            <p class="text-muted small mb-0">Detail your vision to connect with co-founders and investors.</p>
        </div>
        <span class="badge bg-light text-muted border px-3 py-1 fw-semibold" style="font-size: 0.75rem; border-radius: 6px;">
            <i class="bi bi-file-earmark me-1"></i>
            <asp:Literal ID="litStatusBadge" runat="server" Text="Draft" />
        </span>
    </div>

    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert alert-success py-2 small mb-4">
        <asp:Literal ID="litSuccess" runat="server" />
    </asp:Panel>

    <asp:ValidationSummary ID="vsStartup" runat="server" ValidationGroup="vgStartup" CssClass="alert alert-danger py-2 small mb-4" HeaderText="Please fix the following startup form errors:" DisplayMode="BulletList" ForeColor="" />

    <!-- 1. Basic Information -->
    <div class="fl-form-card">
        <div class="fl-section-title">
            <i class="bi bi-info-circle"></i>
            <span>Basic Information</span>
        </div>

        <div class="mb-3">
            <label class="form-label small fw-semibold text-dark mb-1">Startup Name <span class="text-danger">*</span></label>
            <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="200" placeholder="e.g. Apex AI" style="height: 44px;" />
            <asp:RequiredFieldValidator ID="rfvName" runat="server" ControlToValidate="txtName" ErrorMessage="Startup Name is required." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            <asp:CustomValidator ID="cvName" runat="server" ControlToValidate="txtName" OnServerValidate="cvName_ServerValidate" ErrorMessage="Startup Name must be between 2 and 200 characters." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
        </div>

        <div class="mb-3">
            <label class="form-label small fw-semibold text-dark mb-1">Tagline</label>
            <asp:TextBox ID="txtTagline" runat="server" CssClass="form-control" MaxLength="400" placeholder="One sentence describing what you do" style="height: 44px;" />
        </div>

        <div class="row g-3 mb-3">
            <div class="col-md-6">
                <label class="form-label small fw-semibold text-dark mb-1">Industry</label>
                <asp:DropDownList ID="ddlIndustry" runat="server" CssClass="form-select" style="height: 44px;">
                    <asp:ListItem Value="" Text="Select industry..." />
                    <asp:ListItem Value="AI/ML" Text="AI/ML" />
                    <asp:ListItem Value="FinTech" Text="FinTech" />
                    <asp:ListItem Value="HealthTech" Text="HealthTech" />
                    <asp:ListItem Value="Sustainability" Text="Sustainability" />
                    <asp:ListItem Value="PropTech" Text="PropTech" />
                    <asp:ListItem Value="Climate Tech" Text="Climate Tech" />
                    <asp:ListItem Value="B2B SaaS" Text="B2B SaaS" />
                </asp:DropDownList>
                <asp:CustomValidator ID="cvIndustry" runat="server" OnServerValidate="cvIndustry_ServerValidate" ErrorMessage="Please select a valid industry." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
            <div class="col-md-6">
                <label class="form-label small fw-semibold text-dark mb-1">Current Stage</label>
                <asp:DropDownList ID="ddlStage" runat="server" CssClass="form-select" style="height: 44px;">
                    <asp:ListItem Value="" Text="Select stage..." />
                    <asp:ListItem Value="Pre-Seed" Text="Pre-Seed" />
                    <asp:ListItem Value="Seed Stage" Text="Seed Stage" />
                    <asp:ListItem Value="Series A" Text="Series A" />
                    <asp:ListItem Value="MVP" Text="MVP" />
                </asp:DropDownList>
                <asp:CustomValidator ID="cvStage" runat="server" OnServerValidate="cvStage_ServerValidate" ErrorMessage="Please select a valid startup stage." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
        </div>

        <div class="d-flex align-items-center gap-3 pt-2">
            <div class="fl-logo-preview-box">
                <i class="bi bi-image"></i>
            </div>
            <div class="flex-grow-1">
                <label class="form-label small fw-semibold text-dark mb-1">Startup Logo</label>
                <asp:FileUpload ID="fuLogo" runat="server" CssClass="form-control form-control-sm mb-1" accept=".jpg,.jpeg,.png,.webp,.gif" style="max-width: 380px;" />
                <div class="text-muted" style="font-size: 0.72rem;">Recommended: 256&times;256px square image (JPG, PNG, WebP, GIF, max 5 MB).</div>
                <asp:CustomValidator ID="cvLogo" runat="server" OnServerValidate="cvLogo_ServerValidate" ErrorMessage="Invalid startup logo image." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
        </div>
    </div>

    <!-- 2. Overview -->
    <div class="fl-form-card">
        <div class="fl-section-title">
            <i class="bi bi-file-earmark-text"></i>
            <span>Overview</span>
        </div>

        <div class="mb-3">
            <label class="form-label small fw-semibold text-dark mb-1">Short Description (Elevator Pitch)</label>
            <asp:TextBox ID="txtShortDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Briefly describe your startup in 1-2 sentences..." />
            <asp:CustomValidator ID="cvShortDesc" runat="server" ControlToValidate="txtShortDesc" OnServerValidate="cvShortDesc_ServerValidate" ErrorMessage="Short Description cannot exceed 500 characters." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
        </div>

        <div class="mb-2">
            <label class="form-label small fw-semibold text-dark mb-1">Full Description</label>
            <asp:TextBox ID="txtFullDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="4" MaxLength="4000" placeholder="Elaborate on your vision, target market, and business model..." />
            <asp:CustomValidator ID="cvFullDesc" runat="server" ControlToValidate="txtFullDesc" OnServerValidate="cvFullDesc_ServerValidate" ErrorMessage="Full Description cannot exceed 4000 characters." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
        </div>
    </div>

    <!-- 3. The Problem & Solution -->
    <div class="fl-form-card">
        <div class="row g-4">
            <div class="col-md-6">
                <div class="fl-section-title">
                    <i class="bi bi-pin-angle"></i>
                    <span>The Problem</span>
                </div>
                <asp:TextBox ID="txtProblem" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="4" MaxLength="2000" placeholder="What specific problem are you solving?" />
            </div>
            <div class="col-md-6">
                <div class="fl-section-title">
                    <i class="bi bi-lightbulb"></i>
                    <span>The Solution</span>
                </div>
                <asp:TextBox ID="txtSolution" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="4" MaxLength="2000" placeholder="How does your product solve this problem?" />
            </div>
        </div>
    </div>

    <!-- 4. Team & Hiring -->
    <div class="fl-form-card">
        <div class="fl-section-title">
            <i class="bi bi-people"></i>
            <span>Team &amp; Hiring</span>
        </div>

        <div class="row g-3 mb-3">
            <div class="col-md-4">
                <label class="form-label small fw-semibold text-dark mb-1">Current Team Size</label>
                <asp:TextBox ID="txtTeamSize" runat="server" CssClass="form-control" TextMode="SingleLine" MaxLength="6" Text="1" style="height: 44px;" />
                <asp:RequiredFieldValidator ID="rfvTeamSize" runat="server" ControlToValidate="txtTeamSize" ErrorMessage="Team Size is required." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
                <asp:RangeValidator ID="rvTeamSize" runat="server" ControlToValidate="txtTeamSize" Type="Integer" MinimumValue="1" MaximumValue="10000" ErrorMessage="Team Size must be a whole number between 1 and 10,000." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
            <div class="col-md-8">
                <label class="form-label small fw-semibold text-dark mb-1">Required Skills (Comma separated)</label>
                <asp:TextBox ID="txtSkills" runat="server" CssClass="form-control" MaxLength="400" placeholder="React, Node.js, B2B Sales" style="height: 44px;" />
            </div>
        </div>

        <div class="p-3 border rounded-3" style="background-color: #FAFAFA; border-color: #E2E8F0 !important;">
            <div class="d-flex justify-content-between align-items-center mb-2">
                <label class="form-label small fw-semibold text-dark mb-0">Open Positions</label>
                <span class="small text-muted" style="font-size: 0.75rem;">Add roles (separated by commas or newlines)</span>
            </div>
            <asp:TextBox ID="txtOpenRole" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="1000" placeholder="e.g. Technical Co-Founder (CTO), Lead Full-Stack Engineer" />
            <asp:CustomValidator ID="cvOpenRoles" runat="server" ControlToValidate="txtOpenRole" OnServerValidate="cvOpenRoles_ServerValidate" ErrorMessage="Each open position title must be 200 characters or fewer." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
        </div>
    </div>

    <!-- 5. Investment & Traction -->
    <div class="fl-form-card">
        <div class="fl-section-title">
            <i class="bi bi-graph-up-arrow"></i>
            <span>Investment &amp; Traction</span>
        </div>

        <div class="row g-3 mb-3">
            <div class="col-md-4">
                <label class="form-label small fw-semibold text-dark mb-1">Funding Goal (₹)</label>
                <asp:TextBox ID="txtFundingGoal" runat="server" CssClass="form-control" TextMode="SingleLine" MaxLength="15" placeholder="5000000" style="height: 44px;" />
                <asp:RangeValidator ID="rvFundingGoal" runat="server" ControlToValidate="txtFundingGoal" Type="Double" MinimumValue="0" MaximumValue="1000000000000" ErrorMessage="Funding Goal must be a valid non-negative number." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
            <div class="col-md-4">
                <label class="form-label small fw-semibold text-dark mb-1">Capital Raised So Far (₹)</label>
                <asp:TextBox ID="txtFundingRaised" runat="server" CssClass="form-control" TextMode="SingleLine" MaxLength="15" placeholder="1000000" style="height: 44px;" />
                <asp:RangeValidator ID="rvFundingRaised" runat="server" ControlToValidate="txtFundingRaised" Type="Double" MinimumValue="0" MaximumValue="1000000000000" ErrorMessage="Capital Raised must be a valid non-negative number." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
            <div class="col-md-4">
                <label class="form-label small fw-semibold text-dark mb-1">Monthly Recurring Revenue (MRR ₹)</label>
                <asp:TextBox ID="txtMRR" runat="server" CssClass="form-control" TextMode="SingleLine" MaxLength="15" placeholder="50000" style="height: 44px;" />
                <asp:RangeValidator ID="rvMRR" runat="server" ControlToValidate="txtMRR" Type="Double" MinimumValue="0" MaximumValue="100000000000" ErrorMessage="MRR must be a valid non-negative number." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
        </div>

        <div class="row g-3">
            <div class="col-md-6">
                <label class="form-label small fw-semibold text-dark mb-1">Year Founded</label>
                <asp:TextBox ID="txtFoundedYear" runat="server" CssClass="form-control" TextMode="SingleLine" MaxLength="4" placeholder="2024" style="height: 44px;" />
                <asp:RangeValidator ID="rvFoundedYear" runat="server" ControlToValidate="txtFoundedYear" Type="Integer" MinimumValue="1900" MaximumValue="2100" ErrorMessage="Year Founded must be between 1900 and 2100." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
            <div class="col-md-6">
                <label class="form-label small fw-semibold text-dark mb-1">Commitment Model</label>
                <asp:DropDownList ID="ddlCommitment" runat="server" CssClass="form-select" style="height: 44px;">
                    <asp:ListItem Value="Full-time / Equity" Text="Full-time / Equity" />
                    <asp:ListItem Value="Part-time / Equity" Text="Part-time / Equity" />
                    <asp:ListItem Value="Sweat Equity Only" Text="Sweat Equity Only" />
                    <asp:ListItem Value="Salaried + Equity" Text="Salaried + Equity" />
                    <asp:ListItem Value="Flexible" Text="Flexible" />
                </asp:DropDownList>
                <asp:CustomValidator ID="cvCommitment" runat="server" ControlToValidate="ddlCommitment" OnServerValidate="cvCommitment_ServerValidate" ErrorMessage="Please select a valid commitment model." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
        </div>
    </div>

    <!-- 5. Additional Details -->
    <div class="fl-form-card">
        <div class="fl-section-title">
            <i class="bi bi-globe"></i>
            <span>Additional Details</span>
        </div>

        <div class="row g-3">
            <div class="col-md-6">
                <label class="form-label small fw-semibold text-dark mb-1">Location</label>
                <div class="input-group">
                    <span class="input-group-text bg-white text-muted" style="border-color: #E2E8F0;"><i class="bi bi-geo-alt"></i></span>
                    <asp:TextBox ID="txtLocation" runat="server" CssClass="form-control border-start-0 ps-0" MaxLength="200" placeholder="City, Country or Remote" style="height: 44px;" />
                </div>
            </div>
            <div class="col-md-6">
                <label class="form-label small fw-semibold text-dark mb-1">Website URL</label>
                <div class="input-group">
                    <span class="input-group-text bg-white text-muted" style="border-color: #E2E8F0;"><i class="bi bi-link-45deg"></i></span>
                    <asp:TextBox ID="txtWebsite" runat="server" CssClass="form-control border-start-0 ps-0" MaxLength="300" placeholder="https://" style="height: 44px;" />
                </div>
                <asp:RegularExpressionValidator ID="revWebsite" runat="server" ControlToValidate="txtWebsite" ValidationExpression="^https?://[^\s]+$" ErrorMessage="Website URL must start with http:// or https://." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
                <asp:CustomValidator ID="cvWebsite" runat="server" ControlToValidate="txtWebsite" OnServerValidate="cvWebsite_ServerValidate" ErrorMessage="Please enter a valid web URL (http:// or https://)." CssClass="text-danger small mt-1 d-block" Display="Dynamic" EnableClientScript="false" ValidationGroup="vgStartup" />
            </div>
        </div>
    </div>

    <!-- Footer Action Buttons -->
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 pt-3 mb-5">
        <asp:Button ID="btnDelete" runat="server" Text="Delete Startup" CssClass="btn btn-outline-danger" CausesValidation="false" OnClick="btnDelete_Click" OnClientClick="return confirm('Are you sure you want to delete this startup?');" Visible="false" />
        <div class="ms-auto d-flex gap-2">
            <a href="ExploreStartups.aspx" class="btn-fl-outline">Cancel</a>
            <asp:Button ID="btnSaveDraft" runat="server" Text="Save Draft" CssClass="btn-fl-outline" OnClick="btnSaveDraft_Click" ValidationGroup="vgStartup" />
            <asp:Button ID="btnPublish" runat="server" Text="Publish Startup" CssClass="btn-fl-primary px-4" OnClick="btnPublish_Click" ValidationGroup="vgStartup" />
        </div>
    </div>
</asp:Content>
