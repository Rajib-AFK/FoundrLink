# System Architecture & Tech Stack

## 1. Architectural Baseline & Specifications

FoundrLink is built on Microsoft's enterprise application stack, designed around high cohesion, low coupling, and strict separation of concerns across four distinct tiers:

- **Target Framework:** Microsoft .NET Framework 4.7.2 (`FoundrLink.csproj`)
- **Application Paradigm:** ASP.NET Web Forms with Master Pages, Server-Side Validation Controls, and AJAX `UpdatePanel` partial rendering
- **Database Engine:** Microsoft SQL Server (`(localdb)\MSSQLLocalDB` / Azure SQL Database — `FoundrLinkDB`)
- **Data Access Pattern:** Native connected ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlTransaction`) & disconnected ADO.NET (`SqlDataAdapter`, `DataSet`, `DataTable`, `DataRelation`, `DataView`) via `DbHelper` and `DataAccess/` repositories
- **Web Server Host:** IIS 10.0 (Windows Server 2022 / Azure App Service) & IIS Express 10.0 (Local Dev + `mobile-proxy.js` LAN testing)
- **Security & Cryptography:** PBKDF2-HMAC-SHA256 (60,000 iterations, 16-byte salt, 32-byte hash) with automatic transparent migration from legacy PBKDF2-HMAC-SHA1 and plain SHA-256 hashes; SHA-256 single-use password reset tokens
- **State Management:** 4-tier state architecture (`ViewState` with `ViewStateUserKey`, In-Proc `Session` with session rotation & request-scoped DB revalidation, `HttpRuntime.Cache`, `Application` state, and SQL Server)

---

## 2. Four-Tier Architecture Diagram

```mermaid
flowchart TD
    subgraph ClientTier ["1. Client Tier (Browser)"]
        Browser["Modern Browser (Desktop & Mobile)"]
        Assets["Local Assets: Content/bootstrap.min.css,<br/>bootstrap-icons.min.css, foundrlink.css, Images/*.svg"]
    end

    subgraph PresentationTier ["2. Presentation Tier (ASP.NET Web Forms — 24 Pages)"]
        MasterSite["Site.Master (Public & Legal)"]
        MasterUser["User.Master (Member Workspace)"]
        MasterAdmin["Admin.Master (Admin Console)"]

        PagesPublic["Default, Login, Register, ForgotPassword,<br/>ResetPassword, Support, PrivacyPolicy, Terms"]
        PagesUser["Dashboard, MyStartups, ManageStartup, ExploreStartups,<br/>StartupDetails, TeamDetails, FindCoFounders, Profile,<br/>Settings, CollaborationRequests, Messages, Notifications"]
        PagesAdmin["Admin/Dashboard, Admin/ManageUsers,<br/>Admin/ManageStartups, Admin/Reports"]

        GlobalAsax["Global.asax.cs (App Counters, UnobtrusiveMode=None, Sanitized Error Log)"]
    end

    subgraph ServicesTier ["3. Application Services & Security Helpers"]
        Services["Services/ (UserService, StartupService,<br/>ModerationService, EmailService, ValidationService)"]
        SecurityHelper["Helpers/SecurityHelper.cs<br/>• PBKDF2-SHA256 & Auto-Rehash<br/>• Session Rotation & DB Revalidation<br/>• Cache Login Throttling & Log Redaction<br/>• Magic-Byte Image & Local URL Validation"]
    end

    subgraph DomainAndDalTier ["4. Domain Models & Repositories (DAL)"]
        CoreModels["Core/ (BaseEntity, BaseUser -> Founder/Investor/CoFounderUser/AdminUser,<br/>MatchmakingEngine, SessionManager, BackgroundSyncWorker, IRepositories)"]
        Repositories["DataAccess/ (UserRepository, StartupRepository, AdminRepository,<br/>MessagingRepository, NotificationRepository, DisconnectedReportsRepository)"]
        DbHelper["Helpers/DbHelper.cs & DbConnectionFactory.cs<br/>(Connected SqlDataReader/Transaction & Disconnected SqlDataAdapter)"]
    end

    subgraph DatabaseTier ["5. Relational Persistence Tier"]
        SQLServer[("Microsoft SQL Server — FoundrLinkDB<br/>21 Table Definitions (3NF)<br/>Schema + Migrations 01, 02, 03")]
    end

    Browser -->|HTTP/HTTPS GET & POST| PagesPublic & PagesUser & PagesAdmin
    PagesPublic --> MasterSite
    PagesUser --> MasterUser
    PagesAdmin --> MasterAdmin

    PagesPublic & PagesUser & PagesAdmin --> GlobalAsax
    PagesPublic & PagesUser & PagesAdmin --> Services & SecurityHelper
    Services --> Repositories & CoreModels & DbHelper
    PagesUser & PagesAdmin --> Repositories & DbHelper
    Repositories --> DbHelper
    DbHelper -->|ADO.NET Connection Pool| SQLServer
```

---

## 3. Tier Responsibilities & Component Inventory

| Tier | Component / Folder | Purpose & Responsibilities |
|---|---|---|
| **Presentation Tier** | `Site.Master`, `User.Master`, `Admin.Master` | Three role-tailored master layouts providing responsive navigation, `ViewStateUserKey` CSRF binding, and `PreRender` unread notification/message badge synchronization. |
| **Presentation Tier** | 24 Web Forms (`.aspx` + `.aspx.cs`) | Public landing/auth/recovery/legal pages, member workspace (`MyStartups`, `CollaborationRequests`, AJAX-polled `Messages`, etc.), and `/Admin/` console using `EnableClientScript="false"` server-side validators with `ValidationGroup` isolation. |
| **Presentation Assets** | `Content/`, `Images/`, `favicon.ico` | Local Bootstrap 5 CSS, bundled Bootstrap Icons (`woff`/`woff2`), custom design tokens (`foundrlink.css`), and local SVG fallbacks (`default-avatar.svg`, `default-startup.svg`). |
| **Services Tier** | `Services/` & `Services/Interfaces/` | `UserService`, `StartupService`, `ModerationService`, `EmailService` (`System.Net.Mail` SMTP), and `ValidationService` returning structured `ServiceResult` responses. |
| **Security & Helpers** | `Helpers/SecurityHelper.cs` | PBKDF2-SHA256 hashing + legacy rehash migration, SHA-256 reset token hashing, pre-login `SessionIDManager` rotation, request-scoped DB session revalidation, `HttpRuntime.Cache` login throttling, URL log sanitization, and image magic-byte validation. |
| **Core Domain Tier** | `Core/` | Abstract `BaseEntity` and `BaseUser` hierarchy (`Founder`, `Investor`, `CoFounderUser`, `AdminUser`), `FounderProfile`, `Startup`, `MatchmakingEngine`, `SessionManager`, `BackgroundSyncWorker`, `EntityEvents`, `CustomExceptions`, and `IRepositories`. |
| **Data Access Tier** | `DataAccess/` & `Helpers/DbHelper.cs` | `DbHelper` (`ExecuteNonQuery`, `ExecuteScalar`, `ExecuteReader` with `CommandBehavior.CloseConnection`, `ExecuteDataTable`, `ExecuteInTransaction`), `DbConnectionFactory`, and domain repositories including `DisconnectedReportsRepository` (`DataSet`, `DataRelation`, `DataView`). |
| **Persistence Tier** | `Database/` (`FoundrLinkDB`) | 21 normalized table definitions across `FoundrLink_Schema_And_Seed.sql` and migrations `01_PasswordResetTokens.sql`, `02_CollaborationConcurrencyIndexes.sql`, and `03_ModerationResolutionNotes.sql`. |
| **Automated Tests** | `Tests/TestRunner.cs`, `run-tests.ps1` | Compiled console test harness running 27 automated tests across 8 suites (crypto, URL security, validation, moderation, fallback fixture, password recovery, DAL/OOP, and state/security). |

---

## 4. ASP.NET Web Forms Page Lifecycle in FoundrLink

```mermaid
sequenceDiagram
    autonumber
    actor User as Client Browser
    participant Server as IIS / ASP.NET Engine
    participant Master as MasterPage (Page_Init / PreRender)
    participant Page as WebForm (.aspx.cs)
    participant Security as SecurityHelper
    participant DB as SQL Server (ADO.NET)

    User->>Server: HTTP POST (Form submit / UpdatePanel tick)
    Server->>Page: Instantiate Page & Master controls
    Master->>Master: Page_Init: bind ViewStateUserKey = Session.SessionID
    Page->>Page: LoadViewState (Restore control & ViewState properties)
    Page->>Security: IsUserLoggedIn() / GetCurrentUserId()
    Security->>DB: Revalidate Role & Status once per request (fail closed)
    Page->>Page: Page_Load(sender, e) (!IsPostBack guard)
    Page->>Page: Server Validation (Page.Validate("vg...") / Page.IsValid)
    Page->>DB: Service / Repository / DbHelper parameterized query
    DB-->>Page: Return DataTable / Domain Entity / Scalar
    Master->>Master: PreRender: refresh unread badge counts
    Page->>Page: SaveViewState & Render HTML (Mode="Encode" / HtmlEncode)
    Server-->>User: HTTP 200 (or 302 PRG Redirect)
```

### Key Lifecycle Principles Followed:
1. **`!IsPostBack` Guarding:** Initial database binding queries are enclosed in `if (!IsPostBack)` blocks to prevent redundant fetches and avoid overwriting user postback edits.
2. **Server-Side Validation Without jQuery:** `Global.asax.cs` sets `ValidationSettings.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None`; validators use `EnableClientScript="false"` and explicit `ValidationGroup` scoping so unrelated buttons/search bars never block each other.
3. **Request-Scoped Session Validation:** Protected pages and `Admin.Master` invoke `SecurityHelper`, which queries `dbo.Users` once per `HttpContext` (`HttpContext.Current.Items`) so suspended or role-changed accounts are blocked immediately.
4. **Post/Redirect/Get (PRG):** Form submissions such as sending a message (`Messages.aspx.cs`) or resetting a password (`ResetPassword.aspx.cs`) redirect via PRG to prevent duplicate submissions on browser refresh.

---

## 5. Architecture Decision Records (ADRs)

### ADR-001: ASP.NET Web Forms (.NET Framework 4.7.2) with Master Pages & Server Validation
- **Status:** Approved
- **Context:** The CE545 curriculum emphasizes mastery of Microsoft .NET Framework Web Forms architectures, Master Pages, Page Life Cycle, ViewState, and native validation controls.
- **Decision:** Build the 24-page UI using three Master Pages (`Site.Master`, `User.Master`, `Admin.Master`), local Bootstrap 5 assets, and native server-side ASP.NET validation controls (`ValidationGroup` + `EnableClientScript="false"`).
- **Consequences:** Eliminates external jQuery/CDN runtime dependencies and guarantees strict server-side validation integrity.

### ADR-002: Native Connected & Disconnected ADO.NET Over Entity Framework
- **Status:** Approved
- **Context:** Explicit SQL control, connection pooling transparency, zero ORM overhead, and academic verification of both connected and disconnected ADO.NET models.
- **Decision:** Implement database interaction via `System.Data.SqlClient`, centralized in `Helpers/DbHelper.cs` and `DataAccess/*.cs` repositories (`UserRepository`, `StartupRepository`, `AdminRepository`, `MessagingRepository`, `NotificationRepository`, `DisconnectedReportsRepository`).
- **Consequences:** Guarantees 100% parameterized queries, explicit `try/catch` `SqlDataReader` cleanup on errors, ACID `SqlTransaction` handling, and in-memory `DataSet`/`DataRelation`/`DataView` demonstrations.

### ADR-003: 60,000-Iteration PBKDF2-HMAC-SHA256 with Automatic Legacy Migration
- **Status:** Approved
- **Context:** Legacy seed accounts used SHA-256 hex digests and early iterations used default PBKDF2-HMAC-SHA1 at 10,000 iterations.
- **Decision:** Upgrade `SecurityHelper.HashPassword` to `Rfc2898DeriveBytes` with `HashAlgorithmName.SHA256`, 60,000 iterations, and a 16-byte `RNGCryptoServiceProvider` salt (`{Iterations}.{Base64Salt}.{Base64Hash}`), while transparently rehashing legacy logins inside `VerifyPassword`.
- **Consequences:** Existing seeded accounts continue signing in seamlessly and automatically upgrade to modern PBKDF2-SHA256 hashes on first login.

### ADR-004: Layered Services & Polymorphic OOP Domain Models
- **Status:** Approved
- **Context:** Coupling SQL and business rules directly into `.aspx.cs` code-behind files reduces testability and obscures OOP design.
- **Decision:** Separate reusable business logic into `Services/` (`UserService`, `StartupService`, `ModerationService`, `EmailService`, `ValidationService`) and `Core/` domain models (`BaseEntity` -> `BaseUser` -> `Founder`/`Investor`/`CoFounderUser`/`AdminUser`), exercised in both live pages (`Profile.aspx.cs`, `User.Master.cs`) and `Tests/TestRunner.cs`.
- **Consequences:** Enables 27 fast unit/integration checks in `run-tests.ps1` and clean runtime polymorphism without string-based switch statements.

---

> [!TIP]
> Next, inspect the **[Database Design & Data Dictionary](Database-Design-and-Data-Dictionary)** to explore the 21-table schema and migration scripts.
