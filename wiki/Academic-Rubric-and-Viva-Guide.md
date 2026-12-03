# Academic Rubric & Viva Guide

This document maps the **FoundrLink** implementation directly to the academic rubric for **CE545: Enterprise Computing Through .NET Frameworks**, aligned with [`TSEE_COMPLIANCE.md`](https://github.com/Rajib-AFK/FoundrLink/blob/main/TSEE_COMPLIANCE.md).

---

## 1. Academic Rubric Alignment Matrix

| Criterion | Weight | Verified Repository Evidence |
|---|:---:|---|
| **1. Implementation of Layouts** | 20 marks | 3 Master Pages (`Site.Master`, `User.Master`, `Admin.Master`), **24 `.aspx` Web Forms**, local Bootstrap/Bootstrap Icons CSS (`Content/`), local SVG placeholders (`Images/`), and server-side validation (`EnableClientScript="false"`, `ValidationGroup`, `ValidationSummary`). |
| **2. Database Connectivity** | 10 marks | `Web.config` (`FoundrLinkDB`), `Helpers/DbHelper.cs`, `DataAccess/*.cs`, `Database/FoundrLink_Schema_And_Seed.sql` + migrations `01`–`03` (**21 tables**). Covers both connected (`SqlDataReader` + `SqlTransaction`) and disconnected (`SqlDataAdapter`, `DataSet`, `DataRelation`, `DataView`) ADO.NET. |
| **3. OOP Concepts & Collections** | 5 marks | `Core/Models/BaseEntity.cs`, `Core/Models/BaseUser.cs`, `Core/Models/SpecializedUsers.cs` (`Founder`, `Investor`, `CoFounderUser`, `AdminUser`), `Core/Interfaces/IRepositories.cs`, runtime polymorphism in `Profile.aspx.cs` & `User.Master.cs`, and `List<T>` / `Dictionary<K,V>` / `HashSet<T>`. |
| **4. State Management** | 5 marks | `Helpers/SecurityHelper.cs` (30-min In-Proc `Session`, `SessionIDManager` rotation, DB revalidation), Master Pages (`ViewStateUserKey = Session.SessionID`), `Global.asax.cs` (`Application` lock/unlock counters), `HttpRuntime.Cache` (login throttling & session handoff). |
| **5. Version Control Using GitHub** | 5 marks | Structured incremental commit roadmap on `main` + synchronized GitHub/Gitea Wiki documentation. |
| **6. Voice-Viva & Testing** | 5 marks | **27 automated unit/integration tests** across 8 suites in `Tests/TestRunner.cs` executed via `.\run-tests.ps1`. |

---

## 2. Demonstration of Object-Oriented Programming (OOP) Principles

### 1. Encapsulation
- **`Core/Models/BaseUser.cs`:** Private backing fields `_fullName` and `_email` guarded by property setters that trim, normalize, validate email syntax via regex, and throw `FoundrLinkValidationException` (`Core/Exceptions/CustomExceptions.cs`) on invalid values.
- **`Helpers/DbHelper.cs` & `Helpers/SecurityHelper.cs`:** Encapsulate connection pooling, `try/catch` reader disposal, 60,000-iteration PBKDF2-SHA256 derivation, and constant-time comparison behind clean static APIs.

### 2. Abstraction & Inheritance
- **Abstract Base Classes:** `BaseEntity` defines `Id`, `CreatedAt`, `UpdatedAt`; `BaseUser : BaseEntity` declares `abstract string GetRoleBadgeCssClass()` and `virtual` permission hooks (`CanCreateStartup()`, `CanRequestDeck()`, `CanModerateContent()`).
- **Concrete Subclasses (`Core/Models/SpecializedUsers.cs`):** `Founder`, `Investor`, `CoFounderUser`, and `AdminUser` inherit from `BaseUser` and add domain-specific properties and permission overrides.
- **Interface Contracts:** `Core/Interfaces/IRepositories.cs` (`IRepository<T>`, `IUserRepository`, `IStartupRepository`, `IMessagingRepository`, `INotificationRepository`, `IAdminRepository`) and `Services/Interfaces/` (`IUserService`, `IStartupService`, `IModerationService`, `IEmailService`, `IValidationService`).

### 3. Runtime Polymorphism
- `UserRepository.GetUserById` instantiates the matching subtype (`Founder`, `Investor`, `CoFounderUser`, or `AdminUser`) typed as `BaseUser`.
- `Profile.aspx.cs` calls `profileUser.GetRoleBadgeCssClass()`, dynamically dispatching `badge-founder`, `badge-investor`, `badge-cofounder`, or `badge-admin` at runtime without `switch` or `if/else` string branching.

### 4. Generic Collections
| Collection | Usage in FoundrLink |
|---|---|
| `List<T>` | `List<BaseUser>`, `List<Startup>`, `List<string>` (`FounderProfile.GetSkillsList()`), `List<SqlParameter>`, `List<TestResult>` |
| `Dictionary<TKey, TValue>` | Repository parameter/lookup mappings & `Tests/TestRunner.cs` |
| `HashSet<string>` | `SecurityHelper.SensitiveLogQueryKeys` redaction set & file extension allowlists |

---

## 3. Automated Test Suite (`Tests/TestRunner.cs`)

Execute `.\run-tests.ps1` to build `FoundrLink.csproj` and run **27 automated tests** across **8 suites** in an isolated reflection process:
1. `RunCryptoTests` (PBKDF2 60,000-iteration format, valid/invalid verification, legacy SHA-256 fallback)
2. `RunUrlSecurityTests` (`IsLocalUrl` open-redirect defenses & `SanitizeUrlForLogging` redaction)
3. `RunValidationTests` (email, password policy, XSS sanitization)
4. `RunModerationTests` (ticket code formatting & resolution notes)
5. `RunFallbackStoreTests` (`LocalFallbackStore` offline test fixture)
6. `RunPasswordRecoveryTests` (`EmailService` configuration & error-path checks)
7. `RunDatabaseAndOopTests` (DAL parameters, `BaseUser` encapsulation & runtime polymorphism)
8. `RunStateAndSecurityTests` (account status/role extraction & `HttpRuntime.Cache` login throttling)

---

## 4. Key Viva Questions & Model Answers

### Q1: How do you demonstrate both Connected and Disconnected ADO.NET?
> **Model Answer:**  
> "Connected ADO.NET is implemented in `Helpers/DbHelper.cs` via `ExecuteNonQuery`, `ExecuteScalar`, `ExecuteReader` (using `CommandBehavior.CloseConnection` with explicit `try/catch` cleanup on failure), and `ExecuteInTransaction` (`SqlTransaction`). Disconnected ADO.NET is implemented via `DbHelper.ExecuteDataTable` and `DataAccess/DisconnectedReportsRepository.cs`, which uses `SqlDataAdapter.Fill` to populate an in-memory `DataSet` (`Startups` and `OpenPositions`), links them with a `DataRelation` (`Rel_Startup_Positions`), and filters/sorts via `DataView`."

### Q2: Why are ASP.NET validators configured with `EnableClientScript="false"` and `ValidationGroup`?
> **Model Answer:**  
> "`Global.asax.cs` sets `ValidationSettings.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None` so validation requires zero jQuery CDN dependencies. Setting `EnableClientScript="false"` guarantees authoritative server-side validation, while `ValidationGroup` ensures multiple forms or Master Page controls (like search vs. save buttons) validate independently."

### Q3: How does FoundrLink prevent Session Fixation, CSRF, and Suspended-User Access?
> **Model Answer:**  
> "`SecurityHelper.SetUserSession` generates a brand-new session ID via `SessionIDManager`, abandons the pre-login session, and hands off credentials through a 2-minute single-use `HttpRuntime.Cache` entry. Master Pages assign `ViewStateUserKey = Session.SessionID` in `Page_Init` to prevent `__VIEWSTATE` CSRF replay. Finally, `EnsureActiveSessionValidated` revalidates `Role, Status` against `dbo.Users` once per request and fails closed if an admin suspends the user."

### Q4: How does real-time messaging work without SignalR?
> **Model Answer:**  
> "`Messages.aspx` uses `<asp:ScriptManager>`, conditional `<asp:UpdatePanel>` regions (`upThreads`, `upMessages`), and an `<asp:Timer Interval="3000">`. Every 3 seconds, `tmrChatPoll_Tick` checks `MAX(MessageId)` for the user against `ViewState["LastSeenMessageId"]`; if a new message arrived, it updates only the panels and scrolls `#msgScrollArea` to the bottom."

---

> [!TIP]
> See **[Team Work Distribution](Team-Work-Distribution)** for the team roster and deliverable ownership records.
