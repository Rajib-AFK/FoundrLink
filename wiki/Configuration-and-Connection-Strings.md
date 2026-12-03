# Configuration & Connection Strings

This page provides an architectural breakdown of FoundrLink's configuration settings in `Web.config`, `Web.Release.config` transformations, database connection resolution in `DbHelper.cs` and `DbConnectionFactory.cs`, SMTP settings, and secret hygiene.

---

## 1. Structure of `Web.config`

The root `Web.config` manages database connections, `appSettings` (ASP.NET validation mode and SMTP configuration), runtime session/cookie policies, upload limits, and HTTP security headers:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <connectionStrings>
    <add name="FoundrLinkDb"
         connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FoundrLinkDB;Integrated Security=True;MultipleActiveResultSets=True;Connect Timeout=3;"
         providerName="System.Data.SqlClient" />
  </connectionStrings>

  <appSettings>
    <add key="ValidationSettings:UnobtrusiveValidationMode" value="None" />
    <!-- Trusted origin for password reset links (avoids Host-header spoofing) -->
    <add key="AppBaseUrl" value="https://localhost:44311" />
    <!-- SMTP settings for Services/EmailService.cs (populate locally; never commit real secrets) -->
    <add key="SmtpHost" value="" />
    <add key="SmtpPort" value="587" />
    <add key="SmtpUsername" value="" />
    <add key="SmtpPassword" value="" />
    <add key="SmtpFromEmail" value="" />
    <add key="SmtpFromName" value="FoundrLink" />
    <add key="SmtpEnableSsl" value="true" />
  </appSettings>

  <system.web>
    <compilation debug="true" targetFramework="4.7.2" />
    <httpRuntime targetFramework="4.7.2" maxRequestLength="20480" enableVersionHeader="false" />
    <httpCookies httpOnlyCookies="true" requireSSL="false" sameSite="Lax" />
    <sessionState mode="InProc" timeout="30" cookieless="false" />
    <customErrors mode="RemoteOnly" defaultRedirect="~/Default.aspx" />
    <globalization fileEncoding="utf-8" requestEncoding="utf-8" responseEncoding="utf-8" culture="en-US" uiCulture="en-US" />
  </system.web>

  <system.webServer>
    <validation validateIntegratedModeConfiguration="false" />
    <defaultDocument enabled="true">
      <files>
        <clear />
        <add value="Default.aspx" />
      </files>
    </defaultDocument>
    <modules runAllManagedModulesForAllRequests="true" />
    <httpProtocol>
      <customHeaders>
        <remove name="X-Powered-By" />
        <add name="X-Frame-Options" value="SAMEORIGIN" />
        <add name="X-Content-Type-Options" value="nosniff" />
        <add name="Referrer-Policy" value="strict-origin-when-cross-origin" />
        <add name="Strict-Transport-Security" value="max-age=31536000; includeSubDomains" />
        <add name="Permissions-Policy" value="unload=(self)" />
      </customHeaders>
    </httpProtocol>
    <staticContent>
      <remove fileExtension=".woff" />
      <mimeMap fileExtension=".woff" mimeType="font/woff" />
      <remove fileExtension=".woff2" />
      <mimeMap fileExtension=".woff2" mimeType="font/woff2" />
    </staticContent>
    <security>
      <requestFiltering>
        <!-- 20 MB maximum upload size -->
        <requestLimits maxAllowedContentLength="20971520" />
      </requestFiltering>
    </security>
  </system.webServer>
</configuration>
```

---

## 2. Production Transformations (`Web.Release.config`)

When publishing in **Release** mode, `Web.Release.config` automatically applies XDT transforms to harden cookies and disable debug compilation:
- **Removes `debug="true"`:** `<compilation xdt:Transform="RemoveAttributes(debug)" />`
- **Enforces HTTPS cookies:** `<httpCookies httpOnlyCookies="true" requireSSL="true" sameSite="Lax" xdt:Transform="SetAttributes(httpOnlyCookies,requireSSL,sameSite)" />`

---

## 3. Connection String Resolution (`DbHelper.cs` & `DbConnectionFactory.cs`)

FoundrLink centralizes connection string lookup in `Helpers/DbHelper.cs` and `DataAccess/DbConnectionFactory.cs`:
1. Reads `ConfigurationManager.ConnectionStrings["FoundrLinkDb"]`.
2. Falls back defensively to `Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FoundrLinkDB;Integrated Security=True;MultipleActiveResultSets=True;Connect Timeout=3;` if missing.
3. Ensures consistent ADO.NET connection pooling and scoped `using` / `try-catch` disposal across all pages and repositories.

### Environment Connection String Examples

- **SQL Server LocalDB (Default Dev):**
  `Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FoundrLinkDB;Integrated Security=True;MultipleActiveResultSets=True;Connect Timeout=3;`
- **SQL Server Express:**
  `Data Source=.\SQLEXPRESS;Initial Catalog=FoundrLinkDB;Integrated Security=True;MultipleActiveResultSets=True;`
- **Azure SQL Database (Production / Shared):**
  `Server=tcp:<server>.database.windows.net,1433;Initial Catalog=FoundrLinkDB;Persist Security Info=False;User ID=<admin>;Password=<strong-password>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;`

---

## 4. Session, Upload, Font MIME, and Security Settings

- **Session State (`timeout="30"`):** In-Proc session expires after 30 minutes of inactivity (`cookieless="false"`).
- **20 MB Upload Ceiling:** Both `<httpRuntime maxRequestLength="20480" />` (KB) and `<requestLimits maxAllowedContentLength="20971520" />` (bytes) are aligned at 20 MB, while `SecurityHelper.ValidateUploadedImage` enforces per-feature limits and magic-byte image validation.
- **Static Web Font MIME Types:** Explicitly registers `.woff` (`font/woff`) and `.woff2` (`font/woff2`) so local Bootstrap Icons render cleanly on IIS and Azure App Service without 404 MIME errors.
- **Security Headers:** Suppresses `X-Powered-By` and `X-AspNet-Version` (`enableVersionHeader="false"`), and sets `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`, `Strict-Transport-Security`, and `Permissions-Policy`.

---

## 5. Security & Git Hygiene (No Committed Secrets)

> [!CAUTION]
> **Never commit production SQL passwords or live SMTP credentials into Git repositories!**

1. Keep `Web.config` pointing to `(localdb)\MSSQLLocalDB` with empty/placeholder SMTP secrets in version control.
2. Inject production connection strings and SMTP credentials via Azure App Service Application Settings / Connection Strings or untracked local overrides (`*.user.config` ignored by `.gitignore`).

---

> [!TIP]
> Ready to explore authentication, login throttling, and SMTP password recovery? Continue to **[Authentication & Role Workflows](Authentication-and-Role-Workflows)**.
