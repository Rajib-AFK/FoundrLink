# Getting Started & Local Setup

This guide walks you through setting up the complete **FoundrLink** development environment, running all database migrations, executing the 27-test automated suite, and testing on mobile devices over local Wi-Fi.

---

## 1. System Requirements & Prerequisites

| Component | Minimum Requirement | Recommended |
|---|---|---|
| **Operating System** | Windows 10 (64-bit) | Windows 11 Pro / Enterprise |
| **IDE** | Visual Studio 2022 Community | Visual Studio 2022 / 2026 |
| **Workloads** | ASP.NET and web development | ASP.NET and web development + .NET desktop |
| **Target Framework** | .NET Framework 4.7.2 Developer Pack | .NET Framework 4.7.2 Developer Pack |
| **Database** | SQL Server 2016 Express / LocalDB | SQL Server LocalDB `(localdb)\MSSQLLocalDB` |
| **Web Server** | IIS Express 10.0 (bundled with Visual Studio) | IIS Express 10.0 |
| **Optional Tooling** | Node.js (for `mobile-proxy.js`) | PowerShell 5.1+, Git for Windows |

---

## 2. Step-by-Step Installation & Setup

### Step 1: Clone the Repository
```powershell
git clone https://github.com/Rajib-AFK/FoundrLink.git
cd FoundrLink
```

---

### Step 2: Initialize `FoundrLinkDB` & Run All Migrations in Order

FoundrLink targets the **`FoundrLinkDB`** database.

1. **Verify LocalDB is running:**
   ```powershell
   sqllocaldb info MSSQLLocalDB
   sqllocaldb start MSSQLLocalDB
   ```

2. **Execute the base schema/seed script and migrations 01–03 in order:**
   ```powershell
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\FoundrLink_Schema_And_Seed.sql"
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\01_PasswordResetTokens.sql"
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\02_CollaborationConcurrencyIndexes.sql"
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\03_ModerationResolutionNotes.sql"
   ```
   All four scripts are idempotent and preserve existing records when re-run.

---

### Step 3: Verify `Web.config` & Optional Local SMTP Settings

Open `Web.config` in the root folder and verify the `FoundrLinkDb` connection string:

```xml
<connectionStrings>
  <add name="FoundrLinkDb"
       connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FoundrLinkDB;Integrated Security=True;MultipleActiveResultSets=True;Connect Timeout=3;"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

If you want to test **Forgot Password / Reset Password** email delivery locally (`Services/EmailService.cs`), set the SMTP keys in `<appSettings>` locally (never commit personal credentials to Git):
- `AppBaseUrl` (e.g., `https://localhost:44311` or your IIS Express port)
- `SmtpHost`, `SmtpPort` (`587`), `SmtpUsername`, `SmtpPassword`, `SmtpFromEmail`, `SmtpFromName` (`FoundrLink`), `SmtpEnableSsl` (`true`)

---

### Step 4: Build & Run the Automated Test Harness (`run-tests.ps1`)

FoundrLink includes a compiled console test runner (`Tests/TestRunner.cs`) covering 27 automated tests across 8 suites:
- Cryptography (60,000-iteration PBKDF2-SHA256 & legacy SHA-256 fallback)
- Open-redirect URL validation & sensitive query-parameter log redaction
- Input validation & XSS sanitization
- Moderation report formatting
- Offline fallback store fixture (`LocalFallbackStore`)
- SMTP password recovery error paths
- DAL parameter helpers & polymorphic `BaseUser` dispatch
- Session/role extraction & cache-backed login throttling

Run it from PowerShell in the project root:
```powershell
.\run-tests.ps1
```

---

### Step 5: Open & Run in Visual Studio (or Mobile LAN Proxy)

1. Open `FoundrLink.sln` in Visual Studio.
2. Ensure `FoundrLink` is set as the **Startup Project** and `Default.aspx` is the Start Page.
3. Press **F5** to launch IIS Express.

#### Optional: Mobile Device Testing on Local Wi-Fi
To preview responsive layouts from a phone on the same Wi-Fi network, run:
```powershell
.\run-mobile.cmd
```
`mobile-proxy.js` starts IIS Express on port `50379` and exposes a LAN reverse proxy on port `3000` (`http://<local-ip>:3000/`), rewriting redirects and stripping `; Secure` cookie flags for local HTTP testing.

---

## 3. Pre-Configured Test Accounts (`@ripaldesign.studio`)

| Role | Email | Password | Access Target |
|---|---|---|---|
| **Platform Admin** | `admin@ripaldesign.studio` | `Password123` | `/Admin/Dashboard.aspx` |
| **Startup Founder** | `founder@ripaldesign.studio` | `Password123` | `/Dashboard.aspx` |
| **Technical Co-Founder** | `cofounder@ripaldesign.studio` | `Password123` | `/Profile.aspx` |
| **Angel Investor** | `investor@ripaldesign.studio` | `Password123` | `/ExploreStartups.aspx` |

---

## 4. Verification & Smoke Test Checklist

- [ ] **Automated Suite Passes:** `.\run-tests.ps1` reports `27 Passed | 0 Failed`.
- [ ] **Home Page Loads:** `/Default.aspx` renders platform metrics, active raises, and local SVG assets.
- [ ] **Auth & Recovery:** `/Register.aspx`, `/Login.aspx` (with throttling/session rotation), and `/ForgotPassword.aspx` -> `/ResetPassword.aspx` work cleanly.
- [ ] **Admin Login Works:** Sign in with `admin@ripaldesign.studio` / `Password123` and verify `/Admin/Dashboard.aspx` charts and KPI cards render.
- [ ] **Startup & Co-Founder Workflows:** `/MyStartups.aspx`, `/ManageStartup.aspx`, `/ExploreStartups.aspx`, `/FindCoFounders.aspx`, and `/CollaborationRequests.aspx` operate without errors.
- [ ] **AJAX Polling Messaging:** Open `/Messages.aspx`, send a message, and verify partial `UpdatePanel` polling refreshes new messages automatically.

---

> [!TIP]
> Facing issues connecting to `FoundrLinkDB` or running IIS Express? Refer to **[Troubleshooting & FAQ](Troubleshooting-and-FAQ)**.
