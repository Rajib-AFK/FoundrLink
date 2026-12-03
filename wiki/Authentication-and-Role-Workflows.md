# Authentication & Role Workflows

FoundrLink implements a role-based authentication, session rotation, and password recovery architecture built around ASP.NET Session State, 60,000-iteration PBKDF2-HMAC-SHA256 cryptography, cache-backed login throttling, and request-scoped database revalidation.

---

## 1. Authentication & Session Revalidation Flowchart

```mermaid
flowchart TD
    Start["User visits Protected Page<br/>(e.g., Dashboard.aspx or /Admin/*)"] --> CheckSession{"SecurityHelper.IsUserLoggedIn()<br/>(EnsureActiveSessionValidated)"}

    CheckSession -- "No / Suspended / DB Error" --> RedirectLogin["InvalidateSessionState +<br/>Redirect to Login.aspx?returnUrl=..."]

    CheckSession -- "Yes (Active DB Status)" --> CheckRole{"Check Revalidated Role"}

    CheckRole -- "Role == 'Admin'" --> AllowAdmin["Allow Access to /Admin/ Portal"]
    CheckRole -- "Role != 'Admin' on /Admin/" --> AccessDenied["Redirect to ~/Dashboard.aspx"]
    CheckRole -- "Member Role" --> AllowMember["Allow Access to Member Workspace"]

    RedirectLogin --> EnterCredentials["User submits Email & Password"]
    EnterCredentials --> CheckThrottle{"SecurityHelper.IsLoginLockedOut(email)?"}
    CheckThrottle -- "Locked (5+ fails)" --> ShowLockout["Show temporary 5-min lockout alert"]
    CheckThrottle -- "Allowed" --> LookupDB["Query dbo.Users by Email via UserService / DbHelper"]

    LookupDB --> VerifyHash{"Status == 'Active' AND<br/>VerifyPassword(input, hash, userId, email)?"}
    VerifyHash -- "Fail" --> RecordFail["RecordFailedLoginAttempt(email)"] --> ShowLoginError["Show generic error message"]

    VerifyHash -- "Pass (auto-rehashes legacy SHA-256)" --> ClearThrottle["ClearFailedLoginAttempts(email)"]
    ClearThrottle --> RotateSession["SecurityHelper.SetUserSession(...)<br/>Rotate ASP.NET_SessionId + 2m Cache Handoff"]
    RotateSession --> RouteRole{"IsLocalUrl(returnUrl) or Role?"}
    RouteRole -- "Admin" --> GoAdmin["Redirect to ~/Admin/Dashboard.aspx"]
    RouteRole -- "Member" --> GoDash["Redirect to ~/Dashboard.aspx"]
```

---

## 2. User Registration (`Register.aspx`)

- **Server-Side Validation:** Native ASP.NET validators (`EnableClientScript="false"`, `ValidationGroup`) validate full name, email syntax, role selection (`Founder`, `Co-Founder`, `Investor`), and password policy/confirmation.
- **Password Hashing:** `SecurityHelper.HashPassword` derives a 60,000-iteration PBKDF2-HMAC-SHA256 digest (`{Iterations}.{Base64Salt}.{Base64Hash}`).
- **Profile Seeding:** Automatically initializes `dbo.FounderProfiles` for founders/co-founders upon registration.

---

## 3. Member Sign-In & Brute-Force Protection (`Login.aspx`)

- **Cache-Backed Login Throttling:** `SecurityHelper` tracks failed sign-in attempts per normalized email in thread-safe `HttpRuntime.Cache` (`5` failed attempts within `15` minutes triggers a `5`-minute lockout).
- **Automatic Legacy Migration:** If a user logs in with a seeded legacy SHA-256 or PBKDF2-HMAC-SHA1 hash, `SecurityHelper.VerifyPassword` transparently upgrades `dbo.Users.PasswordHash` to PBKDF2-HMAC-SHA256.
- **Session Fixation Defense:** `SecurityHelper.SetUserSession` generates a new `SessionIDManager` ID, abandons the anonymous session, and hands off `UserId`, `FullName`, `Email`, `Role`/`UserRole`, and `AvatarUrl` via a 2-minute single-use cache entry hydrated in `Global.asax.cs` (`Session_Start`).
- **Safe Redirects:** `returnUrl` query parameters are checked with `SecurityHelper.IsLocalUrl(...)` before redirecting.

---

## 4. SMTP Password Recovery (`ForgotPassword.aspx` & `ResetPassword.aspx`)

FoundrLink implements end-to-end self-service password recovery backed by `Services/EmailService.cs` (`System.Net.Mail.SmtpClient`) and `dbo.PasswordResetTokens`:

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Forgot as ForgotPassword.aspx
    participant Sec as SecurityHelper
    participant DB as dbo.PasswordResetTokens
    participant Mail as EmailService (SMTP)
    participant Reset as ResetPassword.aspx

    User->>Forgot: Enter email (vgForgot)
    Forgot->>Sec: GenerateSecureToken(32) + HashToken(rawToken)
    Forgot->>DB: Store TokenHash, ExpiresAt, IsUsed = 0
    Forgot->>Mail: SendPasswordResetEmail(email, AppBaseUrl + ?token=rawToken)
    Mail-->>User: Deliver reset email
    User->>Reset: Open link with raw token
    Reset->>Sec: HashToken(rawToken)
    Reset->>Reset: Validate password policy (CompareValidator + CustomValidator)
    Reset->>DB: Atomically mark IsUsed = 1 & update Users.PasswordHash (PBKDF2-SHA256)
    Reset-->>User: PRG redirect to Login.aspx?reset=success
```

---

## 5. Role-Based Access Control (RBAC) Matrix (24 Pages)

| Feature / Page Path | Anonymous | Founder | Co-Founder | Investor | Admin |
|---|:---:|:---:|:---:|:---:|:---:|
| `Default.aspx`, `Support.aspx`, `PrivacyPolicy.aspx`, `Terms.aspx` | Read | Read | Read | Read | Read |
| `Login.aspx`, `Register.aspx`, `ForgotPassword.aspx`, `ResetPassword.aspx` | Full | Full | Full | Full | Full |
| `ExploreStartups.aspx`, `StartupDetails.aspx`, `TeamDetails.aspx` | Read | Read | Read | Read | Read |
| `Dashboard.aspx` | Blocked | Full | Full | Full | Full |
| `MyStartups.aspx`, `ManageStartup.aspx` | Blocked | Full (own ventures) | Blocked / View | Blocked | Full |
| `FindCoFounders.aspx`, `Profile.aspx`, `Settings.aspx` | Blocked | Full | Full | Full | Full |
| `CollaborationRequests.aspx` | Blocked | Full | Full | Full | Full |
| `Messages.aspx`, `Notifications.aspx` | Blocked | Full | Full | Full | Full |
| `Admin/Dashboard.aspx`, `Admin/ManageUsers.aspx`, `Admin/ManageStartups.aspx`, `Admin/Reports.aspx` | Blocked | Blocked | Blocked | Blocked | Full |

---

## 6. Session Termination & Logout (`User.Master.cs` / `Admin.Master.cs`)

Clicking **Log Out** invokes `SecurityHelper.Logout()`, which removes any pending session handoff cache entry, clears and abandons `Session`, expires the `ASP.NET_SessionId` cookie, calls `FormsAuthentication.SignOut()`, and redirects to `~/Login.aspx`.

---

> [!TIP]
> Explore startup portfolios, discovery filters, and collaboration requests in **[Startup Management & Discovery](Startup-Management-and-Discovery)**.
