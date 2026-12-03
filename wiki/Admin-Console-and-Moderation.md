# Admin Console & Moderation

The FoundrLink Administration Console provides platform administrators with operational oversight, database-driven analytics, user lifecycle control, startup approval queues, and ticketed violation resolution.

---

## 1. Administrative Architecture & Security Gating

All administration pages reside in `/Admin/` and inherit from [`Admin.Master`](https://github.com/Rajib-AFK/FoundrLink/blob/main/Admin.Master):

```mermaid
flowchart TD
    Request["Request to /Admin/* Page"] --> CheckAuth{"SecurityHelper.IsUserLoggedIn()<br/>(DB-Revalidated Role & Status)"}
    CheckAuth -- "No" --> RedirectLogin["Redirect to ~/Login.aspx?returnUrl=..."]
    CheckAuth -- "Yes" --> CheckAdminRole{"SecurityHelper.IsUserAdmin()?"}
    CheckAdminRole -- "No" --> Forbidden["Redirect to ~/Dashboard.aspx"]
    CheckAdminRole -- "Yes" --> RenderAdmin["Bind ViewStateUserKey & Render Admin Console"]
```

- **`Admin.Master.cs`:** Enforces `SecurityHelper.IsUserLoggedIn()` and `SecurityHelper.IsUserAdmin()` (backed by request-scoped `dbo.Users` revalidation) in `Page_Init` / `Page_Load`, and binds `Page.ViewStateUserKey = Session.SessionID` to protect administrative postbacks against CSRF.

---

## 2. Admin Operational Dashboard (`Admin/Dashboard.aspx`)

- **KPI Metric Cards:** Total Registered Users, Active Startups, Pending Startup Approvals (`Under Review`), and Open Moderation Reports (`Pending`).
- **Database-Driven Charts (`Admin/Dashboard.aspx.cs`):** Computes real registration, startup status, and moderation telemetry directly from `FoundrLinkDB`.
- **Recent Platform Activity Stream:** Chronological overview of registrations, startup submissions, and flagged reports.

---

## 3. User Management Console (`Admin/ManageUsers.aspx`)

- **Search & Filtering:** Search by name or email; filter by role and status (`Active`, `Pending`, `Inactive`, `Suspended`).
- **Lifecycle Actions:**
  - **Activate / Suspend:** Toggling status to `Suspended` or `Inactive` takes effect immediately on the user's very next HTTP request due to `SecurityHelper.EnsureActiveSessionValidated`.
  - **Role Assignment & Verification:** Updates user role and `IsVerified` flag via `UserService` with `ValidationGroup`-scoped server validation and clean status badge CSS classes (`.fl-user-status-active`, `.fl-user-status-inactive`).

---

## 4. Startup Moderation & Approval Queue (`Admin/ManageStartups.aspx`)

```mermaid
stateDiagram-v2
    [*] --> Draft : Founder creates startup
    Draft --> UnderReview : Submitted for moderation
    UnderReview --> Active : Admin approves listing
    UnderReview --> Rejected : Admin rejects submission
    Active --> Rejected : Admin unpublishes for policy breach
```

- Administrators can filter submissions, inspect venture details, **Approve** (`Active`/`Approved`), or **Reject** listings directly from `Admin/ManageStartups.aspx`.

---

## 5. Violation Ticket Moderation & Disconnected Analytics (`Admin/Reports.aspx`)

- **Ticket Fields Tracked:** `ReportCode` (e.g., `#RPT-001`), `ReporterEmail`, `ReportedItem`, `ReportType` (`Spam`, `Content Violation`, `Suspicious Activity`), `Priority` (`High`, `Medium`, `Low`), `Details`, `Status` (`Pending`, `Resolved`, `Dismissed`), and **`ResolutionNotes`** (`NVARCHAR(1000)` added via `Database/03_ModerationResolutionNotes.sql`).
- **Resolution Workflow:** Administrators record `ResolutionNotes` via `ModerationService` / `AdminRepository.ResolveModerationReport` when marking tickets `Resolved` or `Dismissed`, with timestamps (`ResolvedAt`).
- **Disconnected ADO.NET Reporting (`DataAccess/DisconnectedReportsRepository.cs`):** Uses `SqlDataAdapter` to fill an in-memory `DataSet` (`Startups` and `OpenPositions`), establishes a `DataRelation` (`Rel_Startup_Positions`), and supports in-memory `DataView` filtering/sorting and disconnected CRUD operations.

---

> [!TIP]
> To understand the underlying cryptographic and ASVS security guarantees, see **[Security & State Management](Security-and-State-Management)**.
