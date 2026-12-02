<%@ Page Title="Settings" Language="C#" MasterPageFile="~/User.Master" AutoEventWireup="true" CodeBehind="Settings.aspx.cs" Inherits="FoundrLink.Settings" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .fl-settings-tab-btn {
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 10px 16px;
            border-radius: 8px;
            font-size: 0.9rem;
            font-weight: 500;
            color: #475569;
            text-decoration: none;
            transition: all 0.15s ease;
        }
        .fl-settings-tab-btn:hover {
            background-color: #F1F5F9;
            color: #0F172A;
        }
        .fl-settings-tab-btn.active {
            background-color: #E2E8F0;
            color: #0F172A;
            font-weight: 600;
        }
        .fl-settings-card {
            background: #FFFFFF;
            border: 1px solid var(--fl-border-color);
            border-radius: var(--fl-radius-card);
            padding: 32px;
            margin-bottom: 24px;
        }
        .fl-danger-card {
            background: #FFFFFF;
            border: 1px solid #FECACA;
            border-radius: var(--fl-radius-card);
            padding: 32px;
        }
        .fl-deactivate-inner-box {
            background-color: #FEF2F2;
            border: 1px solid #FEE2E2;
            border-radius: 8px;
            padding: 18px 24px;
            display: flex;
            align-items: center;
            justify-content: space-between;
        }
        .btn-fl-danger {
            background-color: #B91C1C;
            color: #FFFFFF;
            border: none;
            border-radius: 6px;
            padding: 8px 18px;
            font-size: 0.88rem;
            font-weight: 600;
            cursor: pointer;
            transition: background-color 0.15s ease;
        }
        .btn-fl-danger:hover {
            background-color: #991B1B;
            color: #FFFFFF;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mb-4">
        <h2 class="fw-bold fs-3 text-dark mb-1" style="font-size: 2rem; letter-spacing: -0.02em;">Settings</h2>
        <p class="text-muted small mb-0">Manage your account preferences and security settings.</p>
    </div>

    <!-- Feedback Messages -->
    <asp:Panel ID="pnlAlertSuccess" runat="server" Visible="false" CssClass="alert alert-success alert-dismissible fade show" role="alert">
        <i class="bi bi-check-circle-fill me-2"></i>
        <asp:Literal ID="litAlertSuccess" runat="server" />
        <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
    </asp:Panel>

    <asp:Panel ID="pnlAlertError" runat="server" Visible="false" CssClass="alert alert-danger alert-dismissible fade show" role="alert">
        <i class="bi bi-exclamation-triangle-fill me-2"></i>
        <asp:Literal ID="litAlertError" runat="server" />
        <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
    </asp:Panel>

    <div class="row g-4">
        <!-- Left Tab Navigation -->
        <div class="col-lg-3">
            <div class="d-flex flex-column gap-1">
                <a href="#account" class="fl-settings-tab-btn active">
                    <i class="bi bi-person fs-5"></i>
                    <span>Account</span>
                </a>
                <a href="Notifications.aspx" class="fl-settings-tab-btn">
                    <i class="bi bi-bell fs-5"></i>
                    <span>Notifications</span>
                </a>
            </div>
        </div>

        <!-- Right Content Area -->
        <div class="col-lg-9">
            <!-- 1. Profile Information Card -->
            <div class="fl-settings-card">
                <h4 class="fw-bold text-dark mb-4" style="font-size: 1.25rem;">Profile Information</h4>

                <asp:ValidationSummary ID="vsProfile" runat="server" ValidationGroup="ProfileGroup" CssClass="alert alert-danger py-2 small mb-3" HeaderText="Please fix the following profile errors:" DisplayMode="BulletList" ForeColor="" />

                <!-- Profile Photo Upload Section -->
                <div class="d-flex flex-wrap align-items-center gap-4 mb-4 p-3 bg-light rounded-3 border">
                    <asp:Image ID="imgAvatarPreview" runat="server" CssClass="rounded-circle border shadow-sm" Width="80" Height="80" style="object-fit: cover; flex-shrink: 0;" ImageUrl="~/Images/default-avatar.png" />
                    <div class="flex-grow-1" style="min-width: 240px;">
                        <label class="form-label small fw-semibold text-dark mb-1">Profile Photo</label>
                        <asp:FileUpload ID="fuAvatar" runat="server" CssClass="form-control form-control-sm mb-1" accept=".jpg,.jpeg,.png,.webp,.gif" />
                        <div class="text-muted small" style="font-size: 0.75rem;">
                            Upload a JPG, PNG, or WebP image (max 5 MB).
                        </div>
                        <asp:CustomValidator ID="cvAvatar" runat="server" OnServerValidate="cvAvatar_ServerValidate" ErrorMessage="Invalid profile photo file." Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ValidationGroup="ProfileGroup" />
                    </div>
                </div>

                <div class="row g-3 mb-3">
                    <div class="col-6">
                        <label class="form-label small fw-semibold text-dark mb-1">First Name <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtFirstName" runat="server" CssClass="form-control" MaxLength="100" style="height: 44px;" />
                        <asp:RequiredFieldValidator ID="rfvFirstName" runat="server" ControlToValidate="txtFirstName" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="First Name is required." ValidationGroup="ProfileGroup" />
                        <asp:CustomValidator ID="cvProfileName" runat="server" ControlToValidate="txtFirstName" OnServerValidate="cvProfileName_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Full Name must be between 2 and 200 characters." ValidationGroup="ProfileGroup" />
                    </div>
                    <div class="col-6">
                        <label class="form-label small fw-semibold text-dark mb-1">Last Name</label>
                        <asp:TextBox ID="txtLastName" runat="server" CssClass="form-control" MaxLength="100" style="height: 44px;" />
                    </div>
                </div>

                <!-- Hidden compatibility control kept for code-behind compatibility -->
                <asp:TextBox ID="txtFullName" runat="server" style="display:none;" />

                <div class="mb-3">
                    <label class="form-label small fw-semibold text-dark mb-1">Email Address <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="SingleLine" MaxLength="254" style="height: 44px;" />
                    <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ControlToValidate="txtEmail" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Email address is required." ValidationGroup="ProfileGroup" />
                    <asp:RegularExpressionValidator ID="revEmail" runat="server" ControlToValidate="txtEmail" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Please enter a valid email address format (e.g. you@ripaldesign.studio)." ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ValidationGroup="ProfileGroup" />
                    <asp:CustomValidator ID="cvEmailUnique" runat="server" ControlToValidate="txtEmail" OnServerValidate="cvEmailUnique_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="This email is already in use by another account." ValidationGroup="ProfileGroup" />
                </div>

                <div class="row g-3 mb-3">
                    <div class="col-md-6">
                        <label class="form-label small fw-semibold text-dark mb-1">Professional Title</label>
                        <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="200" placeholder="e.g. Technical Co-Founder & CTO" style="height: 44px;" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label small fw-semibold text-dark mb-1">Company / Startup Name</label>
                        <asp:TextBox ID="txtCompany" runat="server" CssClass="form-control" MaxLength="200" placeholder="Acme Corp" style="height: 44px;" />
                    </div>
                </div>

                <div class="mb-3">
                    <label class="form-label small fw-semibold text-dark mb-1">Location / Base of Operations</label>
                    <asp:TextBox ID="txtLocation" runat="server" CssClass="form-control" MaxLength="200" placeholder="City, Country (e.g. Mumbai, India)" style="height: 44px;" />
                </div>

                <div class="mb-4">
                    <label class="form-label small fw-semibold text-dark mb-1">Bio &amp; Summary</label>
                    <asp:TextBox ID="txtBio" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="2000" placeholder="Tell other founders about your journey, interests, and background..." />
                    <asp:CustomValidator ID="cvBioLength" runat="server" ControlToValidate="txtBio" OnServerValidate="cvBioLength_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Bio cannot exceed 2000 characters." ValidationGroup="ProfileGroup" />
                </div>

                <!-- Hidden controls kept for code-behind compatibility -->
                <div style="display:none;">
                    <asp:TextBox ID="txtAvatarUrl" runat="server" />
                    <asp:DropDownList ID="ddlRole" runat="server">
                        <asp:ListItem Text="Founder" Value="Founder" />
                        <asp:ListItem Text="Co-Founder" Value="Co-Founder" />
                        <asp:ListItem Text="Investor" Value="Investor" />
                        <asp:ListItem Text="Advisor" Value="Advisor" />
                    </asp:DropDownList>
                </div>

                <div class="d-flex justify-content-end">
                    <asp:Button ID="btnSaveProfile" runat="server" Text="Save Changes" CssClass="btn-fl-dark px-4" ValidationGroup="ProfileGroup" OnClick="btnSaveProfile_Click" />
                </div>
            </div>

            <!-- 2. Co-Founder Matching Profile Card -->
            <div class="fl-settings-card">
                <div class="d-flex justify-content-between align-items-center mb-4 flex-wrap gap-2">
                    <div>
                        <h4 class="fw-bold text-dark mb-1" style="font-size: 1.25rem;">Co-Founder Matching Profile</h4>
                        <p class="text-muted small mb-0">Highlight your technical stack, complementary abilities, and partnership preferences.</p>
                    </div>
                    <span class="badge bg-teal-subtle text-teal border px-3 py-1 fw-semibold" style="font-size: 0.75rem; border-radius: 6px;">
                        <i class="bi bi-stars me-1"></i> Matchmaking Active
                    </span>
                </div>

                <asp:ValidationSummary ID="vsFounderProfile" runat="server" ValidationGroup="FounderProfileGroup" CssClass="alert alert-danger py-2 small mb-3" HeaderText="Please fix the following matching profile errors:" DisplayMode="BulletList" ForeColor="" />

                <div class="mb-3">
                    <label class="form-label small fw-semibold text-dark mb-1">Skills &amp; Tech Stack <span class="text-muted fw-normal">(Comma-separated)</span></label>
                    <asp:TextBox ID="txtSkills" runat="server" CssClass="form-control" MaxLength="500" placeholder="e.g. React, Node.js, Python, System Architecture, AWS" style="height: 44px;" />
                    <asp:CustomValidator ID="cvSkillsLength" runat="server" ControlToValidate="txtSkills" OnServerValidate="cvSkillsLength_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Skills cannot exceed 500 characters." ValidationGroup="FounderProfileGroup" />
                    <div class="text-muted small mt-1" style="font-size: 0.72rem;">These skills power the matchmaking engine on Find Co-Founders.</div>
                </div>

                <div class="row g-3 mb-3">
                    <div class="col-md-6">
                        <label class="form-label small fw-semibold text-dark mb-1">Time Availability</label>
                        <asp:DropDownList ID="ddlAvailability" runat="server" CssClass="form-select" style="height: 44px;">
                            <asp:ListItem Value="Full-time" Text="Full-time" />
                            <asp:ListItem Value="Part-time" Text="Part-time" />
                            <asp:ListItem Value="Side Hustle / Nights & Weekends" Text="Side Hustle / Nights & Weekends" />
                            <asp:ListItem Value="Advisory" Text="Advisory" />
                        </asp:DropDownList>
                        <asp:CustomValidator ID="cvAvailability" runat="server" ControlToValidate="ddlAvailability" OnServerValidate="cvAvailability_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Please select a valid availability option." ValidationGroup="FounderProfileGroup" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label small fw-semibold text-dark mb-1">Industry Interests <span class="text-muted fw-normal">(Comma-separated)</span></label>
                        <asp:TextBox ID="txtInterests" runat="server" CssClass="form-control" MaxLength="500" placeholder="e.g. AI/ML, SaaS, FinTech, HealthTech" style="height: 44px;" />
                        <asp:CustomValidator ID="cvInterestsLength" runat="server" ControlToValidate="txtInterests" OnServerValidate="cvInterestsLength_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Industry interests cannot exceed 500 characters." ValidationGroup="FounderProfileGroup" />
                    </div>
                </div>

                <div class="mb-3">
                    <label class="form-label small fw-semibold text-dark mb-1">What I Can Offer <span class="text-muted fw-normal">(Separated by semicolons or newlines)</span></label>
                    <asp:TextBox ID="txtCanOffer" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="2000" placeholder="e.g. Fullstack engineering from 0-to-1; Cloud infrastructure & DevOps; System architecture & design" />
                    <asp:CustomValidator ID="cvCanOfferLength" runat="server" ControlToValidate="txtCanOffer" OnServerValidate="cvCanOfferLength_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="What I Can Offer cannot exceed 2000 characters." ValidationGroup="FounderProfileGroup" />
                </div>

                <div class="mb-4">
                    <label class="form-label small fw-semibold text-dark mb-1">What I'm Looking For in a Co-Founder</label>
                    <asp:TextBox ID="txtLookingFor" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="2000" placeholder="e.g. Business/domain expert with strong B2B sales track record and customer discovery experience..." />
                    <asp:CustomValidator ID="cvLookingForLength" runat="server" ControlToValidate="txtLookingFor" OnServerValidate="cvLookingForLength_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Looking For cannot exceed 2000 characters." ValidationGroup="FounderProfileGroup" />
                </div>

                <div class="d-flex justify-content-end">
                    <asp:Button ID="btnSaveFounderProfile" runat="server" Text="Save Matching Preferences" CssClass="btn-fl-primary px-4" ValidationGroup="FounderProfileGroup" OnClick="btnSaveFounderProfile_Click" />
                </div>
            </div>

            <!-- 2. Change Password Card -->
            <div class="fl-settings-card">
                <h4 class="fw-bold text-dark mb-4" style="font-size: 1.25rem;">Change Password</h4>

                <asp:ValidationSummary ID="vsPassword" runat="server" ValidationGroup="PasswordGroup" CssClass="alert alert-danger py-2 small mb-3" HeaderText="Please fix the following password errors:" DisplayMode="BulletList" ForeColor="" />

                <div class="mb-3">
                    <label class="form-label small fw-semibold text-dark mb-1">Current Password</label>
                    <asp:TextBox ID="txtCurrentPassword" runat="server" CssClass="form-control" TextMode="Password" MaxLength="128" style="height: 44px;" autocomplete="current-password" />
                    <asp:RequiredFieldValidator ID="rfvCurrentPassword" runat="server" ControlToValidate="txtCurrentPassword" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Current password is required." ValidationGroup="PasswordGroup" />
                </div>

                <div class="row g-3 mb-4">
                    <div class="col-6">
                        <label class="form-label small fw-semibold text-dark mb-1">New Password</label>
                        <asp:TextBox ID="txtNewPassword" runat="server" CssClass="form-control" TextMode="Password" MaxLength="128" style="height: 44px;" autocomplete="new-password" />
                        <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server" ControlToValidate="txtNewPassword" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="New password is required." ValidationGroup="PasswordGroup" />
                        <asp:RegularExpressionValidator ID="revNewPassword" runat="server" ControlToValidate="txtNewPassword" ValidationExpression="^.{8,128}$" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Password must be between 8 and 128 characters." ValidationGroup="PasswordGroup" />
                        <asp:CustomValidator ID="cvNewPasswordPolicy" runat="server" ControlToValidate="txtNewPassword" OnServerValidate="cvNewPasswordPolicy_ServerValidate" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Password must contain at least one digit or special character." ValidationGroup="PasswordGroup" />
                    </div>

                    <div class="col-6">
                        <label class="form-label small fw-semibold text-dark mb-1">Confirm New Password</label>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control" TextMode="Password" MaxLength="128" style="height: 44px;" autocomplete="new-password" />
                        <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Please confirm new password." ValidationGroup="PasswordGroup" />
                        <asp:CompareValidator ID="cvPasswords" runat="server" ControlToCompare="txtNewPassword" ControlToValidate="txtConfirmPassword" Display="Dynamic" EnableClientScript="false" CssClass="text-danger small mt-1 d-block" ErrorMessage="Passwords do not match." ValidationGroup="PasswordGroup" />
                    </div>
                </div>

                <div class="d-flex justify-content-end">
                    <asp:Button ID="btnUpdatePassword" runat="server" Text="Update Password" CssClass="btn-fl-outline px-4" ValidationGroup="PasswordGroup" OnClick="btnUpdatePassword_Click" />
                </div>
            </div>

            <!-- 3. Deactivate Account Card -->
            <div class="fl-danger-card">
                <h4 class="fw-bold text-danger mb-1" style="font-size: 1.25rem;">Deactivate Account</h4>
                <p class="text-muted small mb-4">Temporarily disable your profile, hidden from discovery until reactivated.</p>

                <div class="fl-deactivate-inner-box">
                    <div>
                        <div class="fw-bold text-dark small" style="font-size: 0.9rem;">Deactivate Account</div>
                        <div class="text-muted small" style="font-size: 0.8rem;">Temporarily remove your data from FoundrLink discovery.</div>
                    </div>
                    <asp:Button ID="btnDeactivate" runat="server" Text="Deactivate Account" CssClass="btn-fl-danger" CausesValidation="false" OnClientClick="return confirm('Are you sure you want to deactivate your account?');" OnClick="btnDeactivate_Click" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
