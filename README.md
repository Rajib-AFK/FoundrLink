# FoundrLink

[![Platform](https://img.shields.io/badge/Platform-.NET%20Framework%204.7.2-512BD4?logo=dotnet)](https://github.com/Rajib-AFK/FoundrLink/wiki/System-Architecture-and-Tech-Stack)
[![Application Type](https://img.shields.io/badge/Architecture-ASP.NET%20Web%20Forms%20%2B%20Services-blue)](https://github.com/Rajib-AFK/FoundrLink/wiki/System-Architecture-and-Tech-Stack)
[![Database](https://img.shields.io/badge/Database-SQL%20Server%20LocalDB-CC292B?logo=microsoftsqlserver)](https://github.com/Rajib-AFK/FoundrLink/wiki/Database-Design-and-Data-Dictionary)
[![Academic Course](https://img.shields.io/badge/Course-CE545%20Enterprise%20Computing-green)](TSEE_COMPLIANCE.md)
[![Wiki](https://img.shields.io/badge/Documentation-GitHub%20Wiki-brightgreen?logo=gitbook)](https://github.com/Rajib-AFK/FoundrLink/wiki)

> **Co-Founder Discovery, Startup Directory, and Collaboration Platform Built on ASP.NET Web Forms (.NET Framework 4.7.2)**

---

## Architecture Overview

FoundrLink implements a layered ASP.NET Web Forms architecture targeting **.NET Framework 4.7.2**:

```
┌──────────────────────────────────────────────────────────────────────────┐
│                 1. Presentation Tier (ASP.NET Web Forms)                 │
│  • 3 Master Pages: Site.Master, User.Master, Admin.Master                │
│  • 24 ASPX Pages across Public, Authenticated User, and /Admin Portals   │
│  • Server-side ASP.NET Validation Controls + Local Bootstrap/Icons CSS   │
└────────────────────────────────────┬─────────────────────────────────────┘
                                     │
┌────────────────────────────────────▼─────────────────────────────────────┐
│           2. Application Services, Security & Helpers Layer              │
│  • Services: UserService, StartupService, ModerationService,             │
│    EmailService, ValidationService                                       │
│  • SecurityHelper: PBKDF2 hashing, SHA-256 tokens, request-scoped        │
│    session revalidation, session rotation, cache-backed login throttling │
└────────────────────────────────────┬─────────────────────────────────────┘
                                     │
┌────────────────────────────────────▼─────────────────────────────────────┐
│        3. Domain Models, OOP Abstractions & Repositories (DAL)           │
│  • Core Models: BaseEntity, BaseUser (Founder, Investor, CoFounderUser,  │
│    AdminUser), FounderProfile, Startups/Messaging/Moderation models      │
│  • Repositories: UserRepository, StartupRepository, AdminRepository,     │
│    MessagingRepository, NotificationRepository,                          │
│    DisconnectedReportsRepository                                         │
│  • DbHelper.cs: Parameterized connected (SqlDataReader) & disconnected   │
│    (SqlDataAdapter / DataTable) ADO.NET with scoped disposal             │
└────────────────────────────────────┬─────────────────────────────────────┘
                                     │
┌────────────────────────────────────▼─────────────────────────────────────┐
│                  4. Persistence Tier (SQL Server LocalDB)                │
│  • FoundrLinkDB: 21 table definitions across main schema & migrations    │
└──────────────────────────────────────────────────────────────────────────┘
```

### Key Implemented Capabilities

- **Presentation & Layouts:** Three Master Pages ([Site.Master](Site.Master), [User.Master](User.Master), [Admin.Master](Admin.Master)) and 24 ASPX Web Forms styled with local Bootstrap and Bootstrap Icons assets ([Content/](Content/)) and local default placeholder images ([Images/](Images/)).
- **Server-Side Validation:** Native ASP.NET validators (`RequiredFieldValidator`, `RegularExpressionValidator`, `CompareValidator`, `RangeValidator`, `CustomValidator`, and `ValidationSummary` with `EnableClientScript="false"` and explicit `ValidationGroup` attributes) enforced across authentication, profile settings, startup management, and admin workflows.
- **Database Access (ADO.NET):** Uses SQL Server LocalDB (`FoundrLinkDB`) via parameterized connected ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlTransaction`) in [Helpers/DbHelper.cs](Helpers/DbHelper.cs) and disconnected ADO.NET (`SqlDataAdapter`, `DataSet`, `DataTable`, `DataRelation`, `DataView`) in `DbHelper.ExecuteDataTable` and [DataAccess/DisconnectedReportsRepository.cs](DataAccess/DisconnectedReportsRepository.cs).
- **Object-Oriented Design & Collections:** Abstract inheritance (`BaseEntity` -> `BaseUser`), encapsulation with property validation (`BaseUser.FullName`, `BaseUser.Email`), interface abstraction (`IRepositories.cs`), runtime polymorphism (`Founder`, `Investor`, `CoFounderUser`, `AdminUser` overriding `GetRoleBadgeCssClass()`, `CanCreateStartup()`, `CanRequestDeck()`, `CanModerateContent()` in [Profile.aspx.cs](Profile.aspx.cs)), and generic collections (`List<T>`, `Dictionary<TKey, TValue>`, `HashSet<string>`).
- **State Management & Security:** Session-based authentication with pre-login session rotation (`SessionIDManager`), request-scoped DB role/status revalidation in [Helpers/SecurityHelper.cs](Helpers/SecurityHelper.cs), `ViewStateUserKey` CSRF binding in the Master Pages, application state counters in [Global.asax.cs](Global.asax.cs), URL query-parameter redaction in error logs, and application-wide `HttpRuntime.Cache` login throttling in [Login.aspx.cs](Login.aspx.cs).
- **SMTP Password Recovery:** Tokenized reset workflow in [ForgotPassword.aspx](ForgotPassword.aspx) and [ResetPassword.aspx](ResetPassword.aspx) backed by [Services/EmailService.cs](Services/EmailService.cs) and single-use SHA-256 hashed tokens in `dbo.PasswordResetTokens`.

---

## Automated Test Harness

FoundrLink includes a compiled console test runner ([run-tests.ps1](run-tests.ps1) and [Tests/TestRunner.cs](Tests/TestRunner.cs)) that compiles the project and exercises unit suites covering PBKDF2/SHA-256 cryptography, URL redirect and image validation helpers, input validation and XSS sanitization, moderation ticket formatting, SMTP password recovery error paths, DAL parameter helpers, polymorphic `BaseUser` dispatch, and session/security helpers.

> **Note:** [Helpers/LocalFallbackStore.cs](Helpers/LocalFallbackStore.cs) is used only as an offline fixture within [Tests/TestRunner.cs](Tests/TestRunner.cs) (`RunFallbackStoreTests`), not as an active production data-access store.

### Running the Test Suite

```powershell
.\run-tests.ps1
```

---

## Quick Start (Local Development)

### 1. Prerequisites

- **Visual Studio 2022 / 2026** with the *ASP.NET and web development* workload.
- **.NET Framework 4.7.2** Developer Pack.
- **SQL Server LocalDB** `(localdb)\MSSQLLocalDB` (bundled with Visual Studio).

### 2. Setup Database

Open PowerShell in the project root directory and execute the schema script followed by migrations 01, 02, and 03 in order:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\FoundrLink_Schema_And_Seed.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\01_PasswordResetTokens.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\02_CollaborationConcurrencyIndexes.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\03_ModerationResolutionNotes.sql"
```

All four scripts target the `FoundrLinkDB` database and guard existing objects so existing records are preserved.

### 3. Configure SMTP for Password Recovery (Optional for Local Testing)

Password reset delivery in [Services/EmailService.cs](Services/EmailService.cs) and [ForgotPassword.aspx.cs](ForgotPassword.aspx.cs) reads settings from `<appSettings>` in [Web.config](Web.config). Populate these keys in your local environment without committing real credentials:

| Key | Purpose | Default / Example |
|---|---|---|
| `AppBaseUrl` | Trusted origin for reset links (avoids Host-header spoofing) | `https://localhost:44311` |
| `SmtpHost` | SMTP server hostname | *(empty; configure locally)* |
| `SmtpPort` | SMTP server port | `587` |
| `SmtpUsername` | SMTP authentication username | *(empty; configure locally)* |
| `SmtpPassword` | SMTP authentication password / app password | *(empty; configure locally)* |
| `SmtpFromEmail` | Sender address used on outbound emails | *(empty; configure locally)* |
| `SmtpFromName` | Display name shown to recipients | `FoundrLink` |
| `SmtpEnableSsl` | Enables TLS/SSL for `SmtpClient` | `true` |

Release deployments also apply [Web.Release.config](Web.Release.config) to strip `debug` mode and enforce `httpOnlyCookies="true"`, `requireSSL="true"`, and `sameSite="Lax"` on `<httpCookies>`.

### 4. Open and Run in Visual Studio

1. Open [FoundrLink.sln](FoundrLink.sln).
2. Ensure `FoundrLink` is set as the Startup Project.
3. Press **F5** to launch with IIS Express (e.g., `http://localhost:50321/Default.aspx`).

### 5. Seeded Test Accounts

| Role | Email | Password | Portal |
|---|---|---|---|
| **Platform Administrator** | `admin@ripaldesign.studio` | `Password123` | `Admin/Dashboard.aspx` |
| **Startup Founder** | `founder@ripaldesign.studio` | `Password123` | `Dashboard.aspx` |
| **Technical Co-Founder** | `cofounder@ripaldesign.studio` | `Password123` | `Profile.aspx` |
| **Angel Investor** | `investor@ripaldesign.studio` | `Password123` | `ExploreStartups.aspx` |

---

## Academic & Documentation Index

- **[TSEE Compliance Matrix](TSEE_COMPLIANCE.md):** Direct mapping of implemented layouts, database connectivity, OOP/collections, state management, Git history, and viva talking points to the CE545 assessment criteria.
- **[User Credentials Reference](USER_CREDENTIALS.md):** Reference list of seeded demo accounts (`@ripaldesign.studio`).
- **[FoundrLink GitHub Wiki](https://github.com/Rajib-AFK/FoundrLink/wiki):** Extended design notes and setup guides.

---

## Engineering Team

Developed for **CE545: Enterprise Computing Through .NET Frameworks (AY 2026–27)**:

- **Yash Vinchhi** (`24SOECE11091`) — Lead Software Architect & Backend/Database Specialist
- **Rajibul Sheikh** (`24SOECE11114`) — Frontend Lead / ASP.NET Web Forms Designer
- **Chirag Fofandi** (`24SOECE11138`) — QA & Security Lead / Admin & Moderation Specialist
