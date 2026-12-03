# Co-Founder Matchmaking & Profiles

FoundrLink's matchmaking engine addresses team misalignment by combining `Core/Services/MatchmakingEngine.cs`, structured `FounderProfiles` skill matrices, polymorphic `BaseUser` role models, and direct connection workflows.

---

## 1. Co-Founder Discovery Directory (`FindCoFounders.aspx`)

`FindCoFounders.aspx` enables founders and builders to discover compatible partners across role, skill tags, availability, and location filters:

```mermaid
flowchart TD
    Catalog["FindCoFounders.aspx Directory"] --> RoleFilter["Role Filter:<br/>Founder, Co-Founder, Technical, Investor, Marketing"]
    Catalog --> SkillFilter["Skill Tags Search:<br/>e.g. C#, SQL, React, Cloud, GTM"]
    Catalog --> AvailFilter["Availability:<br/>Full-time, Part-time, Advisory, Equity"]
    Catalog --> LocationFilter["Location / Remote Preference"]

    RoleFilter & SkillFilter & AvailFilter & LocationFilter --> Query["UserRepository / DbHelper<br/>JOIN dbo.Users + dbo.FounderProfiles"]
    Query --> Repeater["Render Match Cards (with ResolveAvatarUrl)"]
```

### Match Card Structure:
- **Header:** Full Name, Title, Verification Badge, and Avatar (with local `/Images/default-avatar.svg` fallback).
- **Location & Availability:** Geographic base and commitment badge.
- **Core Skill Tags & Offerings Matrix:** `Skills`, `ICanOffer`, and `LookingFor` highlights.
- **Action Buttons:** View Profile (`Profile.aspx?id=...`), Message (`Messages.aspx?partnerId=...`), and Connect (`dbo.ConnectionRequests`).

---

## 2. Member Profile & Polymorphic `BaseUser` Dispatch (`Profile.aspx`)

`Profile.aspx` renders both the member's portfolio and runtime-polymorphic role capabilities backed by `UserRepository.GetUserById(userId)`:

1. **Polymorphic Role Badge (`Profile.aspx.cs` & `User.Master.cs`):**
   - `UserRepository.GetUserById` returns a concrete subtype (`Founder`, `Investor`, `CoFounderUser`, or `AdminUser`) typed as `BaseUser`.
   - `Profile.aspx.cs` invokes `profileUser.GetRoleBadgeCssClass()`, dynamically dispatching `badge-founder`, `badge-investor`, `badge-cofounder`, or `badge-admin` without string switch statements.
2. **Hero Header & Completion Gauge:** Avatar, full name, title, company, verification badge, and profile completion percentage.
3. **Platform Impact Metrics Bar:** Connections made, introductions facilitated, teams formed, and hours saved (`dbo.FounderProfiles`).
4. **Offerings & Needs Matrix:** "What I Can Offer" vs. "What I Am Looking For" and skill chips.
5. **Associated Startups & Moderation Reporting:** Lists ventures from `dbo.Startups` / `dbo.TeamMembers` and allows filing a moderation report (`dbo.ModerationReports`).
6. **Account & Profile Settings (`Settings.aspx`):** Lets authenticated users edit profile details, upload avatars (magic-byte validated), update skill matrices, and change passwords using `ValidationGroup`-scoped ASP.NET server validators.

---

## 3. Connection Request Workflow

Connecting with a member records a formal invitation in `dbo.ConnectionRequests` (protected by filtered unique index `UQ_ConnectionRequests_Pending`) and notifies the recipient:

```mermaid
sequenceDiagram
    autonumber
    actor Sender
    participant UI as FindCoFounders.aspx / Profile.aspx
    participant DB as SQL Server (ConnectionRequests & Notifications)
    actor Recipient

    Sender->>UI: Click "Connect" & submit note
    UI->>DB: INSERT INTO dbo.ConnectionRequests (Status='Pending')
    UI->>DB: INSERT INTO dbo.Notifications (NotificationType='Requests', ActionRequired=1)
    DB-->>Sender: Confirmation alert

    Note over Recipient,DB: Recipient reviews in Notifications.aspx or CollaborationRequests.aspx
    Recipient->>DB: Click "Accept"
    DB->>DB: UPDATE ConnectionRequests SET Status='Accepted'
    DB->>DB: Ensure dbo.Conversations thread exists + Notify Sender
```

---

> [!TIP]
> Once connected, users collaborate via AJAX-polled messaging. See **[Messaging & Notifications](Messaging-and-Notifications)**.
