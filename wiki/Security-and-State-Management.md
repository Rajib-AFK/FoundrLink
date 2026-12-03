# Security & State Management

FoundrLink adheres to OWASP ASVS-aligned enterprise security standards, safeguarding user credentials, preventing common web vulnerabilities (XSS, CSRF, IDOR, SQLi, open redirects, session fixation), and managing runtime application state across distinct tiers.

---

## 1. Cryptographic Password Architecture & Auto-Migration

FoundrLink employs **PBKDF2-HMAC-SHA256** with salted cryptographic hashes implemented in [`Helpers/SecurityHelper.cs`](https://github.com/Rajib-AFK/FoundrLink/blob/main/Helpers/SecurityHelper.cs).

### Cryptographic Parameters:
- **Key Derivation Function:** `Rfc2898DeriveBytes` with `HashAlgorithmName.SHA256`
- **Salt Size:** 16 bytes (128 bits) generated via `RNGCryptoServiceProvider`
- **Hash Size:** 32 bytes (256 bits)
- **Iteration Count:** **60,000 iterations** (`Iterations = 60000`)
- **Serialization Format:** `{iterations}.{base64Salt}.{base64Hash}`

```csharp
public static string HashPassword(string password)
{
    if (string.IsNullOrEmpty(password))
        throw new ArgumentNullException(nameof(password));

    using (var rng = new RNGCryptoServiceProvider())
    {
        byte[] salt = new byte[SaltSize];
        rng.GetBytes(salt);

        using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
        {
            byte[] hash = pbkdf2.GetBytes(HashSize);
            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }
    }
}
```

### Automatic Legacy Hash Migration & Constant-Time Verification:
- **Constant-Time Verification (`SlowEquals`):** Compares byte arrays using bitwise XOR (`^`) over the full length to eliminate timing side-channel attacks.
- **Transparent Auto-Rehash (`MigrateLegacyHash`):** When `VerifyPassword(password, storedHash, userId, email)` validates a legacy PBKDF2-HMAC-SHA1 hash or a legacy plain SHA-256 hex digest (such as seeded test data), it automatically derives a fresh 60,000-iteration PBKDF2-SHA256 hash and updates `dbo.Users.PasswordHash`.

### Tokenized Password Recovery Security:
- **Token Generation & Storage:** `SecurityHelper.GenerateSecureToken(32)` creates a 256-bit cryptographically random token (`RNGCryptoServiceProvider`), and `SecurityHelper.HashToken(token)` stores only its **SHA-256 digest** in `dbo.PasswordResetTokens`.
- **Single-Use Atomic Consumption:** `ResetPassword.aspx.cs` atomically marks the token `IsUsed = 1` in SQL Server during password update, preventing token replay.
- **Trusted Origin Links:** Reset links are constructed using the configured `AppBaseUrl` key in `Web.config` rather than trusting incoming HTTP `Host` headers.

---

## 2. Authentication Hardening & Brute-Force Protection

### Pre-Login Session Rotation (`SetUserSession`)
To eliminate **session fixation**, `SecurityHelper.SetUserSession(...)` never reuses an anonymous pre-login `ASP.NET_SessionId`:
1. Generates a fresh session ID via `SessionIDManager.CreateSessionID(ctx)`.
2. Stores a short-lived (`2-minute`), single-use `PendingSessionAuth` handoff object in `HttpRuntime.Cache` keyed by `HashToken(newSessionId)`.
3. Clears and abandons the prior session, replaces the `ASP.NET_SessionId` cookie via `SaveSessionID`, and hydrates the new session on the next request in `Global.asax.cs` (`Session_Start`) / `HydrateRenewedSessionIfNeeded`.

### Request-Scoped Database Session Revalidation (`EnsureActiveSessionValidated`)
- Once per HTTP request (`HttpContext.Current.Items`), `SecurityHelper` queries `SELECT Role, Status FROM dbo.Users WHERE UserId = @UserId`.
- If a user's account was **suspended/deactivated** or their **role was altered** by an administrator while logged in, the current request **fails closed**: `InvalidateSessionState` clears and abandons the session, expires `ASP.NET_SessionId`, and blocks access immediately.

### Application-Wide Cache Login Throttling
`Login.aspx.cs` and `SecurityHelper` enforce brute-force lockout across browser sessions via a thread-safe `HttpRuntime.Cache` record (`_loginThrottleLock`):
- **Max Failed Attempts:** `5` failed attempts within a **15-minute** sliding observation window (`LoginThrottleWindow`).
- **Lockout Duration:** **5 minutes** (`LoginLockoutDuration`).
- **Reset:** `ClearFailedLoginAttempts(email)` removes the throttle entry immediately upon valid sign-in.

---

## 3. SQL Injection, XSS, CSRF, and IDOR Defenses

### SQL Injection Prevention
All database queries across `Helpers/DbHelper.cs`, `DataAccess/*.cs`, `Services/*.cs`, and code-behind files use **parameterized `SqlCommand` queries** (`SqlParameter` via `DbHelper.CreateParam`). Zero raw user input is concatenated into SQL text.

### Cross-Site Scripting (XSS) Defense
- **Encoded ASP.NET Server Controls:** Dynamic `<asp:Literal>` controls across pages and Master Pages use `Mode="Encode"`.
- **Encoded Data-Binding Expressions:** Repeater and GridView bindings use `<%#: Eval(...) %>` or explicit `Server.HtmlEncode(...)`.
- **Input Sanitization:** `ValidationService.SanitizeText(...)` trims and normalizes text inputs before persistence.

### Anti-CSRF (`ViewStateUserKey`) & Cookie Security
- **Per-Session ViewState Binding:** `Site.Master.cs`, `User.Master.cs`, and `Admin.Master.cs` assign `Page.ViewStateUserKey = Session.SessionID` in `Page_Init`, binding `__VIEWSTATE` MAC validation to the active user session.
- **HTTP Cookie Flags:** `Web.config` sets `<httpCookies httpOnlyCookies="true" requireSSL="false" sameSite="Lax"/>`; `Web.Release.config` transforms `requireSSL="true"` and removes `debug="true"` for production HTTPS deployments.

### IDOR & Ownership Enforcement
- **Startup & Position Ownership:** `ManageStartup.aspx.cs`, `MyStartups.aspx.cs`, and `StartupRepository` verify `FounderId == CurrentUserId` (or Admin privilege) before updating or deleting startups/positions.
- **Messaging & Notifications:** `Messages.aspx.cs` and `MessagingAndNotificationRepositories.cs` scope conversation queries, read-receipts, and notification updates strictly to the authenticated participant (`CurrentUserId`).

### Open-Redirect & Log Redaction
- **Local Redirect Check (`SecurityHelper.IsLocalUrl`):** Validates `returnUrl` parameters on login so protocol-relative (`//evil.com`), backslash (`/\evil.com`), or external URLs are rejected.
- **Error Log Redaction (`SecurityHelper.SanitizeUrlForLogging`):** `Global.asax.cs` (`Application_Error`) strips sensitive query parameters (`token`, `resettoken`, `password`, `secret`, `apikey`, etc.—including inside nested `returnUrl` values) before writing `Trace.TraceError` entries.

### Image Upload & HTTP Security Headers
- **Multi-Layer Image Validation (`SecurityHelper.ValidateUploadedImage`):** Verifies extension (`.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`), MIME content type, binary **magic bytes** (JPEG, PNG, GIF, WebP RIFF/WEBP), and GDI+ image decoding (`System.Drawing.Image.FromStream`) within the configured **20 MB** upload ceiling (`Web.config`).
- **Safe Image Fallbacks:** `ResolveAvatarUrl` and `ResolveStartupLogoUrl` map empty or legacy external placeholder URLs to local `/Images/default-avatar.svg` and `/Images/default-startup.svg`.
- **HTTP Response Headers (`Web.config`):** Removes `X-Powered-By` and ASP.NET version header (`enableVersionHeader="false"`), and sets `X-Frame-Options: SAMEORIGIN`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `Strict-Transport-Security: max-age=31536000; includeSubDomains`, and `Permissions-Policy: unload=(self)`.

---

## 4. Layered State Management Architecture

FoundrLink balances performance, scalability, and security through a five-mechanism state management model:

```mermaid
flowchart TD
    subgraph ClientLayer ["1. Page / Control State"]
        ViewState["ViewState (__VIEWSTATE)<br/>• Preserves filter selections, ActiveTab, LastSeenMessageId<br/>• Protected by MAC + ViewStateUserKey = Session.SessionID"]
    end

    subgraph ServerMemoryLayer ["2. User Session State (In-Proc, 30 min)"]
        SessionState["ASP.NET Session State<br/>• UserId, FullName, Email, Role / UserRole, AvatarUrl<br/>• Rotated on login + revalidated against DB per request"]
    end

    subgraph CacheLayer ["3. Application Cache (HttpRuntime.Cache)"]
        AppCache["HttpRuntime.Cache<br/>• Login brute-force throttling (5 attempts / 5m lockout)<br/>• Short-lived (2m) rotated session handoff"]
    end

    subgraph AppLevelLayer ["4. Application State (Global.asax.cs)"]
        AppState["HttpApplicationState (Lock/UnLock)<br/>• PlatformName, SystemStatus, PlatformStartTime<br/>• ActiveSessionCount incremented/decremented per session"]
    end

    subgraph PersistenceLayer ["5. Database State (SQL Server — FoundrLinkDB)"]
        SqlDb["SQL Server (21 Tables)<br/>• Durable accounts, reset tokens, startups, messages, reports<br/>• Survives app pool recycles & server restarts"]
    end

    ClientLayer --> ServerMemoryLayer
    ServerMemoryLayer --> CacheLayer
    ServerMemoryLayer --> PersistenceLayer
    AppLevelLayer --> PersistenceLayer
```

| State Tier | Mechanism | Scope | Data Maintained | Lifetime |
|---|---|---|---|---|
| **Page / Control** | `ViewState` | Single Page | Filter selections, `ActiveTab`, `ActivePartnerId`, `LastSeenMessageId` | Single page postback chain |
| **User Session** | In-Proc `Session` | Authenticated User | `UserId`, `FullName`, `Email`, `Role` / `UserRole`, `AvatarUrl` | **30 minutes** sliding (`timeout="30"`) |
| **Transient Security** | `HttpRuntime.Cache` | Global (Lock-Safe) | Login attempt counters, 2-minute session rotation handoff | 2 to 15 minutes (`Cache.NoSlidingExpiration`) |
| **System Application** | `HttpApplicationState` | Global (All Users) | `PlatformName`, `SystemStatus`, `PlatformStartTime`, `ActiveSessionCount` | Entire application process life |
| **Persistent Storage** | SQL Server (`FoundrLinkDB`) | Permanent | Users, profiles, startups, reset tokens, messages, reports | Permanent (survives restarts) |

---

> [!TIP]
> Preparing for production deployment? Read the **[Deployment to Azure Windows Server](Deployment-to-Azure-Windows-Server)** and **[Azure Security Hardening](Azure-Security-Hardening)** guides next.
