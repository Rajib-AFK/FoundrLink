# Troubleshooting & FAQ

This guide resolves common runtime issues, database connection errors, IIS configurations, and wiki deployment questions encountered when developing or deploying FoundrLink.

---

## 1. Database Connection & LocalDB Troubleshooting

### Issue 1: `SqlException: Cannot open database "FoundrLinkDB" requested by the login.`
- **Cause:** The database `FoundrLinkDB` has not yet been created on your local SQL Server instance.
- **Solution:** Execute the base schema script and all three migrations in order:
  ```powershell
  sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\FoundrLink_Schema_And_Seed.sql"
  sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\01_PasswordResetTokens.sql"
  sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\02_CollaborationConcurrencyIndexes.sql"
  sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\03_ModerationResolutionNotes.sql"
  ```

---

### Issue 2: `Invalid column name 'ResolutionNotes'` or `Invalid object name 'dbo.PasswordResetTokens'`
- **Cause:** Base schema was created, but migrations `01`–`03` were not yet applied.
- **Solution:** Run the missing migration scripts (`01_PasswordResetTokens.sql`, `02_CollaborationConcurrencyIndexes.sql`, `03_ModerationResolutionNotes.sql`) against `FoundrLinkDB`. All three are idempotent.

---

### Issue 3: `The server was not found or was not accessible (error: 40 - Could not open a connection to SQL Server)`
- **Cause:** The SQL Server LocalDB instance `MSSQLLocalDB` is stopped or needs recreation.
- **Solution:**
  ```powershell
  sqllocaldb info MSSQLLocalDB
  sqllocaldb start MSSQLLocalDB
  ```
  If still failing, recreate the LocalDB instance (`stop`, `delete`, `create`, `start`) and re-run the four SQL scripts above.

---

## 2. Web Server, Uploads & Test Runner Troubleshooting

### Issue 4: `Port conflict / Address already in use` when pressing F5 in Visual Studio
- **Solution:** Terminate lingering IIS Express processes in PowerShell:
  ```powershell
  Get-Process iisexpress -ErrorAction SilentlyContinue | Stop-Process -Force
  ```

---

### Issue 5: `HTTP 404.13 - The request filtering module is configured to deny a request that exceeds the request content length.`
- **Cause:** An upload exceeded IIS/ASP.NET limits.
- **Solution:** FoundrLink configures a 20 MB ceiling in `Web.config`:
  ```xml
  <system.web>
    <httpRuntime targetFramework="4.7.2" maxRequestLength="20480" enableVersionHeader="false" />
  </system.web>
  <system.webServer>
    <security>
      <requestFiltering>
        <requestLimits maxAllowedContentLength="20971520" />
      </requestFiltering>
    </security>
  </system.webServer>
  ```

---

### Issue 6: Password reset says email service is not configured
- **Cause:** `SmtpHost`, `SmtpPort`, or `SmtpFromEmail` in `Web.config` `<appSettings>` is empty or still uses a placeholder.
- **Solution:** Populate valid local SMTP credentials in `<appSettings>` (and set `AppBaseUrl` to your running origin) without committing real passwords to Git.

---

### Issue 7: Image Upload Permissions Error on Windows Server / IIS (`Access to path ... is denied`)
- **Solution:** Grant IIS AppPool permissions on the server as Administrator:
  ```powershell
  icacls "C:\inetpub\foundrlink\Images" /grant "IIS_IUSRS:(OI)(CI)M" /T
  icacls "C:\inetpub\foundrlink\Images" /grant "IUSR:(OI)(CI)M" /T
  ```

---

## 3. Wiki, Testing & Credentials FAQ

### Q1: How do I run the automated tests without locking `bin\FoundrLink.dll`?
> **Answer:**  
> Run `.\run-tests.ps1`. It compiles `FoundrLink.csproj` via MSBuild and then invokes `FoundrLink.Tests.TestRunner.RunAllTests()` inside an isolated child PowerShell process so subsequent builds in Visual Studio never hit DLL file locks.

---

### Q2: How do I push updates to the GitHub / Gitea Wiki?
> **Answer:**  
> Run the deployment script from the repository root:
> ```powershell
> .\deploy-wiki.ps1
> ```
> On GitHub (and Gitea), a `.wiki.git` repository is provisioned on the server once the Wiki tab is initialized via the web UI. Once active, `deploy-wiki.ps1` synchronizes all markdown pages in `wiki/` to the remote wiki repository.

---

### Q3: What are the default test login credentials?
> **Answer:**  
> All seeded demo accounts use `@ripaldesign.studio` and password `Password123`:
> - **Platform Admin:** `admin@ripaldesign.studio` | `Password123`
> - **Founder:** `founder@ripaldesign.studio` | `Password123`
> - **Co-Founder:** `cofounder@ripaldesign.studio` | `Password123`
> - **Investor:** `investor@ripaldesign.studio` | `Password123`

---

### Q4: Can FoundrLink run on Linux using Mono or .NET Core?
> **Answer:**  
> Classic ASP.NET Web Forms (`System.Web`) targets **.NET Framework 4.7.2** on Windows Server / IIS. While SQL Server can run on Linux or Azure SQL PaaS, the ASP.NET Web Forms presentation tier requires Windows / IIS (or IIS Express locally).

---

> [!TIP]
> Return to the **[Wiki Home](Home)** or check the **[Project Overview & Vision](Project-Overview-and-Vision)**.
