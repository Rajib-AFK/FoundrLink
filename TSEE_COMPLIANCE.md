# FoundrLink — CE545 TSEE Compliance Reference

This document maps implemented artifacts in **FoundrLink** (`.NET Framework 4.7.2`, ASP.NET Web Forms, SQL Server LocalDB) to the official CE545 Terminal / Semester End Evaluation (TSEE) criteria. It cites verified source files and constructs present in the repository for review and viva preparation.

---

## Assessment Criteria Summary

| # | Official Criterion | Weight | Primary Repository Evidence |
|---|---|---|---|
| 1 | Implementation of Layouts | 20 marks | [Site.Master](Site.Master), [User.Master](User.Master), [Admin.Master](Admin.Master), 24 `.aspx` pages, [Content/foundrlink.css](Content/foundrlink.css) |
| 2 | Database Connectivity | 10 marks | [Web.config](Web.config), [Helpers/DbHelper.cs](Helpers/DbHelper.cs), `DataAccess/*.cs`, `Database/*.sql` (21 tables) |
| 3 | OOP Concepts and Collection Implementation | 5 marks | [Core/Models/BaseEntity.cs](Core/Models/BaseEntity.cs), [Core/Models/BaseUser.cs](Core/Models/BaseUser.cs), [Core/Models/SpecializedUsers.cs](Core/Models/SpecializedUsers.cs), [Core/Interfaces/IRepositories.cs](Core/Interfaces/IRepositories.cs), [Profile.aspx.cs](Profile.aspx.cs) |
| 4 | State Management | 5 marks | [Helpers/SecurityHelper.cs](Helpers/SecurityHelper.cs), [Global.asax.cs](Global.asax.cs), [User.Master.cs](User.Master.cs), [Admin.Master.cs](Admin.Master.cs), [Login.aspx.cs](Login.aspx.cs) |
| 5 | Version Control Using GitHub | 5 marks | Structured incremental commit roadmap (`73c2f09` through `447cbc2` + final polish) |
| 6 | Voice-Viva | 5 marks | Architectural rationale, ADO.NET lifecycle, security & state design decisions below |

---

## 1. Implementation of Layouts (20 marks)

### Master Pages (3)

- **[Site.Master](Site.Master) / [Site.Master.cs](Site.Master.cs):** Public landing and policy layout (`Default.aspx`, `Terms.aspx`, `PrivacyPolicy.aspx`) with responsive navigation, anonymous/authenticated toggle placeholders (`phAnonymous`, `phLoggedIn`), and footer.
- **[User.Master](User.Master) / [User.Master.cs](User.Master.cs):** Authenticated workspace layout featuring persistent left sidebar navigation, search bar, unread notification/message badges, `ViewStateUserKey` protection, and active-link highlighting.
- **[Admin.Master](Admin.Master) / [Admin.Master.cs](Admin.Master.cs):** Dedicated dark-sidebar administration layout (`Admin/Dashboard.aspx`, `Admin/ManageUsers.aspx`, `Admin/ManageStartups.aspx`, `Admin/Reports.aspx`) enforcing role-based access in `Page_Init` and `Page_Load`.

### ASP.NET Server-Side Validation Controls

Validation is implemented using ASP.NET Web Forms server validators (`EnableClientScript="false"`, explicit `ValidationGroup` isolation, and `ValidationSummary` controls) rather than jQuery/client-only scripts:

- **[Login.aspx](Login.aspx) (`ValidationGroup="vgLogin"`):** `RequiredFieldValidator`, `RegularExpressionValidator` for email format, and `ValidationSummary`.
- **[Register.aspx](Register.aspx):** Field validators for name, email, role selection, and password complexity/confirmation.
- **[ForgotPassword.aspx](ForgotPassword.aspx) (`ValidationGroup="vgForgot"`) & [ResetPassword.aspx](ResetPassword.aspx) (`ValidationGroup="vgReset"`):** `RequiredFieldValidator`, `RegularExpressionValidator`, `CompareValidator` (`cvPasswords`), and `CustomValidator` (`cvPasswordPolicy` backed by `cvPasswordPolicy_ServerValidate`).
- **Operational Pages:** `ValidationGroup`-scoped validators across [ManageStartup.aspx](ManageStartup.aspx), [Settings.aspx](Settings.aspx), [Profile.aspx](Profile.aspx), [StartupDetails.aspx](StartupDetails.aspx), [Admin/ManageUsers.aspx](Admin/ManageUsers.aspx), and [Admin/Reports.aspx](Admin/Reports.aspx).

### Local Stylesheets & Responsive Assets

- Uses local [Content/bootstrap.min.css](Content/bootstrap.min.css), [Content/bootstrap-icons.min.css](Content/bootstrap-icons.min.css) (with bundled `Content/fonts/bootstrap-icons.woff` and `.woff2`), and [Content/foundrlink.css](Content/foundrlink.css).
- Uses local SVG fallback assets ([Images/default-avatar.svg](Images/default-avatar.svg), [Images/default-startup.svg](Images/default-startup.svg)) resolved consistently for both root pages and `/Admin/*.aspx` via `SecurityHelper.ResolveAvatarUrl` and `SecurityHelper.ResolveStartupLogoUrl`.

---

## 2. Database Connectivity (10 marks)

### Schema & Configuration

- Connection string `FoundrLinkDb` in [Web.config](Web.config) targets `(localdb)\MSSQLLocalDB` with `Initial Catalog=FoundrLinkDB`.
- **21 database table definitions** across [Database/FoundrLink_Schema_And_Seed.sql](Database/FoundrLink_Schema_And_Seed.sql) (20 core tables including `Users`, `FounderProfiles`, `Startups`, `OpenPositions`, `TeamMembers`, `StartupUpdates`, `Conversations`, `Messages`, `Notifications`, `ModerationReports`, `CollaborationRequests`, `Connections`, etc.) and [Database/01_PasswordResetTokens.sql](Database/01_PasswordResetTokens.sql) (`PasswordResetTokens`), plus concurrency/moderation migrations in [Database/02_CollaborationConcurrencyIndexes.sql](Database/02_CollaborationConcurrencyIndexes.sql) and [Database/03_ModerationResolutionNotes.sql](Database/03_ModerationResolutionNotes.sql).

### Connected & Disconnected ADO.NET

- **Connected Architecture ([Helpers/DbHelper.cs](Helpers/DbHelper.cs)):**
  - `DbHelper.GetConnection()`, `ExecuteNonQuery`, `ExecuteScalar`, `ExecuteReader` (`CommandBehavior.CloseConnection` with `try/catch` disposal on failure), and `ExecuteInTransaction` (`SqlTransaction` with commit/rollback).
  - Used throughout repositories and services with `SqlParameter` binding (`DbHelper.CreateParam`) to prevent SQL injection.
- **Disconnected Architecture ([Helpers/DbHelper.cs](Helpers/DbHelper.cs) & [DataAccess/DisconnectedReportsRepository.cs](DataAccess/DisconnectedReportsRepository.cs)):**
  - `DbHelper.ExecuteDataTable` fills `DataTable` instances via `SqlDataAdapter` and disposes connections immediately.
  - `DisconnectedReportsRepository.GetStartupMasterDetailDataSet` populates an in-memory `DataSet` (`Startups` and `OpenPositions`) using `SqlDataAdapter`, establishes an in-memory `DataRelation` (`Rel_Startup_Positions`), and supports filtering/sorting via `DataView` and disconnected CRUD operations in `PerformDisconnectedCRUDDemo`.

### CRUD Operations Across Modules

- **Create:** User registration (`UserService.RegisterUser`), startup creation (`ManageStartup.aspx.cs`), moderation report filing (`Profile.aspx.cs`, `StartupDetails.aspx.cs`), password reset token issuance (`ForgotPassword.aspx.cs`).
- **Read:** Directory search/filtering (`StartupService.GetPublishedStartups`, `UserRepository.SearchCoFounders`, `AdminRepository.GetStartupSubmissions`).
- **Update:** Profile and password updates (`UserRepository.UpdateProfile`, `UserRepository.ChangePassword`), startup edits (`StartupRepository.UpdateStartup`), admin status/role moderation (`UserService.UpdateUserStatus`, `UserService.UpdateUserRole`, `AdminRepository.ResolveModerationReport`).
- **Delete:** Startup/open-position removal (`StartupRepository.DeleteStartup`, `StartupRepository.DeleteOpenPosition`).

---

## 3. OOP Concepts and Collection Implementation (5 marks)

### Encapsulation

- **[Core/Models/BaseUser.cs](Core/Models/BaseUser.cs):** Private backing fields `_fullName` and `_email` guarded by property setters that trim, normalize, validate format with regex, and throw `FoundrLinkValidationException` ([Core/Exceptions/CustomExceptions.cs](Core/Exceptions/CustomExceptions.cs)) on invalid input.

### Abstraction & Inheritance

- **Abstract Classes:** `BaseEntity` ([Core/Models/BaseEntity.cs](Core/Models/BaseEntity.cs)) defines common `Id`, `CreatedAt`, and `UpdatedAt` auditing members; `BaseUser : BaseEntity` declares `abstract string GetRoleBadgeCssClass()` and `virtual` capability hooks (`CanCreateStartup`, `CanRequestDeck`, `CanModerateContent`).
- **Derived Concrete Classes ([Core/Models/SpecializedUsers.cs](Core/Models/SpecializedUsers.cs)):** `Founder`, `Investor`, `CoFounderUser`, and `AdminUser` inherit from `BaseUser` and add role-specific members (`PreferredStages`, `PrimarySkills`) and permission rules.
- **Interface Contracts ([Core/Interfaces/IRepositories.cs](Core/Interfaces/IRepositories.cs)):** `IRepository<T>`, `IUserRepository`, `IStartupRepository`, `IMessagingRepository`, `INotificationRepository`, and `IAdminRepository`.

### Runtime Polymorphism

- `UserRepository.GetUserById` returns a concrete subtype (`Founder`, `Investor`, `CoFounderUser`, or `AdminUser`) typed as `BaseUser`.
- [Profile.aspx.cs](Profile.aspx.cs#L86-L102) binds `BaseUser profileUser = _userRepository.GetUserById(userId);` and calls `profileUser.GetRoleBadgeCssClass()`, dispatching the role badge CSS class (`badge-founder`, `badge-investor`, `badge-cofounder`, `badge-admin`) dynamically at runtime.

### Generic Collections

- `List<T>`: Used across repositories and tests (`List<BaseUser>`, `List<Startup>`, `List<string>` in `FounderProfile.GetSkillsList()`, `List<SqlParameter>`, `List<TestResult>`).
- `Dictionary<TKey, TValue>` & `HashSet<string>`: Used in [Helpers/SecurityHelper.cs](Helpers/SecurityHelper.cs) (`HashSet<string>` for sensitive log query keys and extension checks), [DataAccess/UserRepository.cs](DataAccess/UserRepository.cs), and [Tests/TestRunner.cs](Tests/TestRunner.cs).

---

## 4. State Management (5 marks)

- **Session State ([Helpers/SecurityHelper.cs](Helpers/SecurityHelper.cs), [Web.config](Web.config)):** Configured `<sessionState mode="InProc" timeout="30" cookieless="false"/>`. `SetUserSession` rotates the session identifier with `SessionIDManager`, abandons the pre-login session to block session fixation, and revalidates `UserId`, `Role`, and `Status` against `dbo.Users` once per request (`HttpContext.Current.Items`) via `EnsureActiveSessionValidated`.
- **ViewState & CSRF Protection ([User.Master.cs](User.Master.cs), [Admin.Master.cs](Admin.Master.cs), [Site.Master.cs](Site.Master.cs)):** Master Pages assign `ViewStateUserKey = Session.SessionID` in `Page_Init` so postback `__VIEWSTATE` payloads are cryptographically bound to the active session.
- **Application State ([Global.asax.cs](Global.asax.cs)):** `Application_Start`, `Session_Start`, and `Session_End` maintain platform metadata (`PlatformName`, `SystemStatus`, `PlatformStartTime`) and synchronized `ActiveSessionCount` using `Application.Lock()` / `Application.UnLock()`.
- **Application Cache ([Helpers/SecurityHelper.cs](Helpers/SecurityHelper.cs), [Login.aspx.cs](Login.aspx.cs)):** `HttpRuntime.Cache` stores bounded, lock-protected login attempt counters (`LoginLockoutDuration` / `LoginThrottleWindow`) across browser sessions and short-lived single-use session handoffs.

---

## 5. Version Control Using GitHub (5 marks)

Work followed a structured multi-commit roadmap on `main`:

1. `73c2f09` — Standardized ASP.NET Web Forms server-side validations (`ValidationGroup`, native validators, security helpers).
2. `c50c6bd` — Implemented SMTP-based password recovery (`ForgotPassword.aspx`, `ResetPassword.aspx`, `PasswordResetTokens`).
3. `353dfa6` — Fixed ASP.NET template `LinkButton` data-binding, navigation links, placeholder removal, and collaboration/moderation workflows.
4. `5be4cff` — Standardized `FoundrLinkDB` schema/migration naming, hardened ADO.NET disposal in `DbHelper`, and integrated `BaseUser` polymorphism in `Profile.aspx`.
5. `447cbc2` — Added request-scoped DB session revalidation, session ID rotation, cache-backed login throttling, URL log redaction, and `Web.Release.config` cookie hardening.
6. Final polish commit (current working changes) — Removed duplicate CDN stylesheet links, localized default placeholder assets, tightened validation summary CSS, removed stray temporary file, and updated `README.md` and `TSEE_COMPLIANCE.md`.

---

## 6. Voice-Viva Quick Reference

Be prepared to walk through these concrete implementation choices during viva evaluation:

1. **Connected vs. Disconnected ADO.NET:** Explain why `DbHelper.ExecuteReader` passes `CommandBehavior.CloseConnection` (caller streams forward-only rows and disposes the reader to close the connection) versus `DbHelper.ExecuteDataTable` and `DisconnectedReportsRepository` using `SqlDataAdapter.Fill` into `DataTable` / `DataSet` with `DataRelation` and `DataView`.
2. **Server-Side Validation Without jQuery:** Explain `ValidationSettings.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None`, `EnableClientScript="false"`, and `ValidationGroup` isolation on pages with multiple forms or Master Page controls.
3. **Runtime Polymorphism in Live UI:** Trace how `UserRepository.GetUserById` instantiates `Founder` / `Investor` / `CoFounderUser` / `AdminUser` as `BaseUser`, and `Profile.aspx.cs` invokes `GetRoleBadgeCssClass()` without `switch`/`if-else` branching on strings.
4. **State & Security Trade-Offs:** Explain how `SetUserSession` mitigates session fixation by creating a new `SessionIDManager` ID and abandoning the old session, why `EnsureActiveSessionValidated` queries `Role, Status` once per request (`HttpContext.Current.Items`), and why `ViewStateUserKey = Session.SessionID` prevents CSRF replay of `__VIEWSTATE`.
