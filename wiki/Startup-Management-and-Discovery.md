# Startup Management & Discovery

FoundrLink provides a structured ecosystem for showcasing startup ventures, managing founder portfolios, defining open roles, discovering deal flow, and tracking collaboration requests.

---

## 1. Startup Exploration & Multi-Faceted Filtering (`ExploreStartups.aspx`)

The `ExploreStartups.aspx` page allows investors and prospective co-founders to explore published startups (`Status IN ('Active', 'Approved', 'Published')`) using faceted search parameters:

```mermaid
flowchart LR
    Input["User Search Criteria"] --> Filter{"Filters Applied"}
    Filter --> Stage["Stage: Pre-Seed / Seed Stage / Series A / MVP"]
    Filter --> Industry["Industry: FinTech, AI/ML, HealthTech, SaaS, CleanTech"]
    Filter --> Keyword["Keyword Search: Name, Tagline, RequiredSkills"]
    Filter --> Sort["Sort Order: Newest, Funding Goal, Team Size"]

    Stage & Industry & Keyword & Sort --> SQL["StartupService / DbHelper<br/>(Parameterized Query)"]
    SQL --> Grid["Bind to asp:Repeater (Startup Cards)"]
```

### Supported Filter Dimensions:
1. **Industry Sectors:** FinTech, HealthTech, AI / ML, SaaS, EdTech, CleanTech, E-Commerce, DevTools.
2. **Growth Stages:** `Idea / Concept`, `Pre-Seed`, `Seed Stage`, `Series A`, `MVP`.
3. **Sorting Options:** Newest First, Highest Funding Target, Largest Team.

---

## 2. Startup & Team Details (`StartupDetails.aspx` & `TeamDetails.aspx`)

Clicking any startup card loads `StartupDetails.aspx?id={StartupId}` (and `TeamDetails.aspx?id={StartupId}` for detailed team composition):

1. **Header & Metrics Summary:** Name, industry badge, stage pill, headcount (`TeamSize`), founded year, location, MRR, and local fallback logo resolution (`SecurityHelper.ResolveStartupLogoUrl`).
2. **Funding Progress Visualizer:** Dynamically renders raised vs. goal progress.
3. **Problem & Solution Breakdown:** Core market friction and product solution.
4. **Open Positions (`dbo.OpenPositions` / `dbo.StartupOpenRoles`):** Displays open roles with a **Request to Join / Collaborate** workflow.
5. **Team Members (`dbo.TeamMembers`) & Milestone Updates (`dbo.StartupUpdates`):** Displays leadership roster and chronological updates, plus **Report Listing** moderation submission.

---

## 3. Founder Venture Portfolio (`MyStartups.aspx`)

Founders manage all of their ventures from `MyStartups.aspx`:
- **Summary Telemetry:** Displays Total Ventures, Total Team Members across owned startups, and Pending Collaboration Requests (`dbo.CollaborationRequests`).
- **Venture Management Cards:** Shows stage, status, funding metrics, team count, open positions count, and pending request count with direct links to `ManageStartup.aspx?id={StartupId}`, `StartupDetails.aspx?id={StartupId}`, and `CollaborationRequests.aspx`.
- **FK-Safe Transactional Deletion:** Deleting a startup executes inside `DbHelper.ExecuteInTransaction`, verifying `FounderId = @FounderId OR @IsAdmin = 1` and removing dependent rows across `CollaborationRequests`, `ConnectionRequests`, `TeamMembers`, `StartupMembers`, `OpenPositions`, `StartupOpenRoles`, `StartupUpdates`, and `Startups`.

---

## 4. Startup Editor (`ManageStartup.aspx`)

```mermaid
graph TD
    Portfolio["MyStartups.aspx"] --> ManageStartup["ManageStartup.aspx"]

    ManageStartup --> TabOverview["1. Venture Overview<br/>• Name, Tagline, Industry, Stage<br/>• Logo Upload (Magic-Byte + GDI+ Validated)<br/>• Problem & Solution"]
    ManageStartup --> TabFinancials["2. Traction & Capital<br/>• Funding Raised / Goal<br/>• MRR & Team Size"]
    ManageStartup --> TabPositions["3. Open Positions<br/>• Add / Remove Roles (OpenPositions)"]
    ManageStartup --> TabUpdates["4. Milestone Updates<br/>• Publish StartupUpdates"]

    TabOverview & TabFinancials & TabPositions & TabUpdates --> ActionSave["Save Changes<br/>(Ownership-Verified via StartupRepository / DbHelper)"]
```

- **Ownership Verification:** Editing or deleting verifies the authenticated user owns the startup (`FounderId`) or holds the `Admin` role.
- **Logo Upload Validation:** Uses `SecurityHelper.ValidateUploadedImage` (extension, MIME, magic bytes, and `System.Drawing.Image` parsing) and falls back to `/Images/default-startup.svg`.

---

## 5. Unified Collaboration & Connection Requests (`CollaborationRequests.aspx`)

`CollaborationRequests.aspx` consolidates both **Startup Applications** (`dbo.CollaborationRequests`) and **Co-Founder Connections** (`dbo.ConnectionRequests`) into one tabbed hub:
- **Tabs:** `Received` and `Sent` with live pending counters.
- **Status Filters:** `All`, `Pending`, `Accepted`, `Declined`, `Withdrawn`.
- **Actions & Concurrency Safety:** Recipients can **Accept** or **Decline** pending requests; senders can **Withdraw** pending requests. Filtered unique indexes (`UQ_CollaborationRequests_Pending`, `UQ_ConnectionRequests_Pending`) prevent duplicate pending requests under concurrent clicks.

---

> [!TIP]
> Looking for the right technical partner? See how talent matching works in **[Co-Founder Matchmaking & Profiles](Co-Founder-Matchmaking-and-Profiles)**.
