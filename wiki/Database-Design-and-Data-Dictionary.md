# Database Design & Data Dictionary

## 1. Database Architecture & Design Principles

FoundrLink's persistence layer is engineered on **Microsoft SQL Server (Transact-SQL)** in the **`FoundrLinkDB`** database. The schema comprises **21 normalized table definitions** across `Database/FoundrLink_Schema_And_Seed.sql` (20 tables) and `Database/01_PasswordResetTokens.sql` (`PasswordResetTokens`), plus concurrency and moderation audit migrations (`02_CollaborationConcurrencyIndexes.sql`, `03_ModerationResolutionNotes.sql`).

### Key Architectural Characteristics:
- **Primary Keys:** Surrogate auto-incrementing integer identity keys (`INT IDENTITY(1,1) PRIMARY KEY`).
- **Referential Integrity:** Enforced foreign key constraints (`FOREIGN KEY REFERENCES ...`) across all related entities.
- **Cascade Delete Rules:** Configured on dependent child entities (e.g., deleting a startup cascades to `OpenPositions`, `StartupOpenRoles`, `TeamMembers`, `StartupMembers`, `StartupUpdates`, and `MyStartups.aspx.cs` explicitly removes `CollaborationRequests` / `ConnectionRequests` inside a `SqlTransaction`).
- **Concurrency Indexes:** Filtered unique indexes (`UQ_CollaborationRequests_Pending`, `UQ_ConnectionRequests_Pending`) prevent race-condition duplicate pending requests.
- **Timestamps:** Standardized UTC audit timestamps using `DATETIME2 DEFAULT SYSUTCDATETIME()`.
- **Unicode Support:** Standardized on `NVARCHAR` across text columns.

---

## 2. Entity-Relationship (ER) Diagram

```mermaid
erDiagram
    Users ||--o| FounderProfiles : "has"
    Users ||--o| UserProfiles : "has"
    Users ||--o{ PasswordResetTokens : "requests"
    Users ||--o{ Startups : "founds"
    Users ||--o{ ConnectionRequests : "sends / receives"
    Users ||--o{ CollaborationRequests : "sends / receives"
    Users ||--o{ Connections : "connects"
    Users ||--o{ Conversations : "participates in"
    Users ||--o{ Messages : "sends / receives"
    Users ||--o{ Notifications : "receives"
    Users ||--o{ Deadlines : "tracks"
    Users ||--o{ ActivityLogs : "records"
    Users ||--o{ ConnectionGrowth : "tracks growth"

    Startups ||--o{ OpenPositions : "lists"
    Startups ||--o{ StartupOpenRoles : "lists roles"
    Startups ||--o{ TeamMembers : "employs"
    Startups ||--o{ StartupMembers : "members"
    Startups ||--o{ StartupUpdates : "publishes"
    Startups ||--o{ ConnectionRequests : "associated with"
    Startups ||--o{ CollaborationRequests : "receives applications"

    Conversations ||--o{ Messages : "contains"
```

---

## 3. Data Dictionary: 21 Table Specifications

### 1. `dbo.Users`
Primary identity store for all system actors (`Founder`, `Investor`, `Co-Founder`, `Technical`, `Admin`, `Marketing`).

| Column | Data Type | Nullable | Default | Description |
|---|---|---|---|---|
| `UserId` | `INT IDENTITY(1,1)` | NO | PK | Unique identifier for the user |
| `FullName` | `NVARCHAR(200)` | NO | - | Full legal or display name |
| `Email` | `NVARCHAR(300)` | NO | UNIQUE | Unique login email address |
| `PasswordHash` | `NVARCHAR(512)` | NO | - | PBKDF2-SHA256 hash (`{60000}.{salt}.{hash}`) or legacy SHA-256 (auto-migrated on login) |
| `Role` | `NVARCHAR(100)` | NO | `'Founder'` | `Founder`, `Investor`, `Co-Founder`, `Technical`, `Admin`, `Marketing` |
| `Title` | `NVARCHAR(200)` | YES | NULL | Professional title |
| `Location` | `NVARCHAR(200)` | YES | NULL | Geographic location |
| `Bio` | `NVARCHAR(MAX)` | YES | NULL | Personal narrative and professional background |
| `AvatarUrl` | `NVARCHAR(510)` | YES | NULL | Local avatar path or URL (resolved with `/Images/default-avatar.svg` fallback) |
| `Company` | `NVARCHAR(200)` | YES | NULL | Current employer or startup organization |
| `IsVerified` | `BIT` | NO | `0` | Platform verification badge status |
| `Status` | `NVARCHAR(100)` | NO | `'Active'` | `Active`, `Pending`, `Inactive`, `Suspended` |
| `CreatedAt` | `DATETIME2` | NO | `SYSUTCDATETIME()` | Registration timestamp |
| `UpdatedAt` | `DATETIME2` | NO | `SYSUTCDATETIME()` | Last profile/password update timestamp |

### 2. `dbo.PasswordResetTokens` (`Database/01_PasswordResetTokens.sql`)
Single-use tokenized password recovery records indexed by `IX_PasswordResetTokens_TokenHash`.

| Column | Data Type | Nullable | Default | Description |
|---|---|---|---|---|
| `TokenId` | `INT IDENTITY(1,1)` | NO | PK | Token record ID |
| `UserId` | `INT` | NO | FK | Foreign key to `dbo.Users(UserId)` (`ON DELETE CASCADE`) |
| `TokenHash` | `NVARCHAR(128)` | NO | - | SHA-256 digest of the 32-byte random reset token |
| `ExpiresAt` | `DATETIME2` | NO | - | UTC expiration timestamp |
| `IsUsed` | `BIT` | NO | `0` | Atomically set to `1` upon single-use reset consumption |
| `CreatedAt` | `DATETIME2` | NO | `SYSUTCDATETIME()` | Issuance timestamp |

### 3. `dbo.FounderProfiles` & 4. `dbo.UserProfiles`
Extended profile metadata, matchmaking preferences, and platform impact counters (`ON DELETE CASCADE` from `dbo.Users`):
- **`dbo.FounderProfiles`:** `ProfileId`, `UserId` (UNIQUE FK), `PlatformImpactConnections`, `PlatformImpactIntros`, `PlatformImpactTeams`, `PlatformImpactSaved`, `Interests`, `Skills`, `ICanOffer`, `LookingFor`, `Availability`, `BaseLocation`, `ProfileCompletionPercentage`.
- **`dbo.UserProfiles`:** `ProfileId`, `UserId` (UNIQUE FK), `Headline`, `Bio`, `Location`, `Industry`, `IsVerified`, `ProfileCompletion`, `StartupWebsite`, `FoundedYear`, `TeamSize`, `FundingAmount`, `MRR`, `CanOffer`, `LookingFor`, `Interests`, `BaseLocation`, `Availability`, `TopSkills`.

### 5. `dbo.Startups`
Central catalog storing startup ventures, problem/solution propositions, and financial metrics (`CK_Startups_Status`: `Active`, `Approved`, `Published`, `Under Review`, `Draft`, `Rejected`).

| Column | Data Type | Nullable | Default | Description |
|---|---|---|---|---|
| `StartupId` | `INT IDENTITY(1,1)` | NO | PK | Unique startup identifier |
| `FounderId` | `INT` | NO | FK | Foreign key to `dbo.Users(UserId)` |
| `Name` | `NVARCHAR(200)` | NO | - | Official startup name |
| `Tagline` | `NVARCHAR(400)` | YES | NULL | One-line value proposition |
| `Industry` | `NVARCHAR(100)` | YES | NULL | Sector (`FinTech`, `HealthTech`, `AI / ML`, `SaaS`, etc.) |
| `Stage` | `NVARCHAR(100)` | NO | `'Seed Stage'` | `Pre-Seed`, `Seed Stage`, `Series A`, `MVP`, `Draft` |
| `LogoUrl` | `NVARCHAR(510)` | YES | NULL | Logo path or URL (resolved with `/Images/default-startup.svg` fallback) |
| `ShortDescription` / `FullDescription` | `NVARCHAR` | YES | NULL | Elevator pitch & comprehensive overview |
| `Problem` / `Solution` | `NVARCHAR(MAX)` | YES | NULL | Core problem & product solution |
| `TeamSize` | `INT` | NO | `1` | Current headcount |
| `RequiredSkills`, `Location`, `WebsiteUrl`, `Commitment`, `FoundedYear` | Various | YES | - | Discovery metadata |
| `FundingRaised`, `FundingGoal`, `MRR` | `DECIMAL(18,2)` | NO | `0` | Capital and monthly recurring revenue metrics |
| `Status` | `NVARCHAR(100)` | NO | `'Active'` | Moderation & visibility status |
| `CreatedAt` / `UpdatedAt` | `DATETIME2` | NO | `SYSUTCDATETIME()` | Audit timestamps |

### 6. `dbo.OpenPositions` & 7. `dbo.StartupOpenRoles`
Co-founder and hiring openings associated with a startup (`ON DELETE CASCADE` on `StartupId`):
- **`dbo.OpenPositions`:** `PositionId`, `StartupId`, `Title`, `Location`, `PositionType`, `CreatedAt`.
- **`dbo.StartupOpenRoles`:** `RoleId`, `StartupId`, `RoleTitle`, `Location`, `EmploymentType`, `Description`, `CreatedAt`.

### 8. `dbo.TeamMembers` & 9. `dbo.StartupMembers`
Core team rosters linked to `dbo.Startups(StartupId)` (`ON DELETE CASCADE`) and optionally `dbo.Users(UserId)`:
- **`dbo.TeamMembers`:** `TeamMemberId`, `StartupId`, `UserId`, `Name`, `Role`, `AvatarUrl`, `JoinedDate`.
- **`dbo.StartupMembers`:** `MemberId`, `StartupId`, `UserId`, `MemberName`, `RoleTitle`, `AvatarUrl`, `JoinedDate`.

### 10. `dbo.StartupUpdates`
Milestone broadcasts and investor updates (`UpdateId`, `StartupId` FK, `AuthorName`, `Content`, `CreatedAt`).

### 11. `dbo.Conversations` & 12. `dbo.Messages`
1-on-1 threaded messaging store:
- **`dbo.Conversations`:** `ConversationId`, `User1Id`, `User2Id`, `LastMessageAt`.
- **`dbo.Messages`:** `MessageId`, `ConversationId` (`ON DELETE CASCADE`), `SenderId`, `ReceiverId`, `Content`, `IsRead`, `SentAt`.

### 13. `dbo.Notifications`
User notification feed (`CK_Notifications_Type`: `Requests`, `Matches`, `Activity`, `System`) with `NotificationId`, `UserId` (`ON DELETE CASCADE`), `Title`, `Message`, `NotificationType`, `ActionRequired`, `IsRead`, `CreatedAt`.

### 14. `dbo.ModerationReports` & 15. `dbo.Reports`
Compliance and moderation ticket queues:
- **`dbo.ModerationReports`:** `ReportId`, `ReportCode`, `ReporterEmail`, `ReportedItem`, `ReportType`, `Priority` (`High`, `Medium`, `Low`), `Details`, `Status` (`Pending`, `Resolved`, `Dismissed`), **`ResolutionNotes` (`NVARCHAR(1000)`, added in `03_ModerationResolutionNotes.sql`)**, `CreatedAt`, `ResolvedAt`.
- **`dbo.Reports`:** `ReportId`, `ReporterUserId`, `ReporterEmail`, `ReportedItemType`, `ReportedItemId`, `ReportedItemTitle`, `ReportType`, `Details`, `Status`, `CreatedAt`.

### 16. `dbo.ConnectionRequests`, 17. `dbo.CollaborationRequests`, 18. `dbo.Connections`
Relationship and collaboration workflow tables:
- **`dbo.ConnectionRequests`:** `RequestId`, `SenderId`, `ReceiverId`, `StartupId`, `Note`, `Status` (`Pending`, `Accepted`, `Declined`, `Withdrawn`), `CreatedAt`. Protected by filtered unique index `UQ_ConnectionRequests_Pending` (`(SenderId, ReceiverId) WHERE Status = 'Pending'`).
- **`dbo.CollaborationRequests`:** `RequestId`, `SenderUserId`, `ReceiverUserId`, `StartupId`, `Message`, `Status`, `CreatedAt`. Protected by filtered unique index `UQ_CollaborationRequests_Pending` (`(SenderUserId, StartupId) WHERE Status = 'Pending'`).
- **`dbo.Connections`:** `ConnectionId`, `RequesterUserId`, `ReceiverUserId`, `Status` (`Connected`, `Blocked`), `CreatedAt`.

### 19. `dbo.Deadlines`, 20. `dbo.ActivityLogs`, 21. `dbo.ConnectionGrowth`
Dashboard telemetry tables supporting milestone reminders, chronological activity streams, and monthly connection growth charts:
- **`dbo.Deadlines`:** `DeadlineId`, `UserId`, `Title`, `Description`, `DeadlineDate`, `MonthText`, `DayText`.
- **`dbo.ActivityLogs`:** `ActivityId`, `UserId`, `ActivityText`, `ActivityType`, `TimeAgo`, `CreatedAt`.
- **`dbo.ConnectionGrowth`:** `Id`, `UserId`, `MonthLabel`, `MonthOrder`, `CountValue`.

---

## 4. Migration Order & Idempotent Execution

Execute the scripts against `(localdb)\MSSQLLocalDB` (or Azure SQL) in the following strict order:

1. `Database/FoundrLink_Schema_And_Seed.sql` (provisions `FoundrLinkDB`, 20 core tables, check constraints, and `@ripaldesign.studio` seed data)
2. `Database/01_PasswordResetTokens.sql` (adds `dbo.PasswordResetTokens` + index)
3. `Database/02_CollaborationConcurrencyIndexes.sql` (adds filtered unique indexes `UQ_CollaborationRequests_Pending` & `UQ_ConnectionRequests_Pending`)
4. `Database/03_ModerationResolutionNotes.sql` (adds `ResolutionNotes` to `dbo.ModerationReports`)

---

## 5. Pre-Seeded Default Accounts (`@ripaldesign.studio`)

All sample and seeded accounts follow the `@ripaldesign.studio` convention with default password **`Password123`**:

| Email | Role | Default Password | Portal |
|---|---|---|---|
| `admin@ripaldesign.studio` | `Admin` | `Password123` | `Admin/Dashboard.aspx` |
| `founder@ripaldesign.studio` | `Founder` | `Password123` | `Dashboard.aspx` |
| `cofounder@ripaldesign.studio` | `Co-Founder` | `Password123` | `Profile.aspx` |
| `investor@ripaldesign.studio` | `Investor` | `Password123` | `ExploreStartups.aspx` |

See [`USER_CREDENTIALS.md`](https://github.com/Rajib-AFK/FoundrLink/blob/main/USER_CREDENTIALS.md) for the full list of extended seeded accounts.

---

> [!TIP]
> Ready to run this database locally? See **[Getting Started & Local Setup](Getting-Started-and-Local-Setup)** for step-by-step instructions.
