using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Caching;
using System.Web.SessionState;

namespace FoundrLink.Helpers
{
    public static class SecurityHelper
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 60000;

        private const string RequestSessionValidatedKey = "__FoundrLink_SessionValidated";
        private const string PendingSessionAuthKey = "__FoundrLink_PendingSessionAuth";
        private const string SessionHandoffCachePrefix = "FoundrLink_SessionHandoff_";
        private const string LoginThrottleCachePrefix = "FoundrLink_LoginThrottle_";

        private const int MaxFailedLoginAttempts = 5;
        private static readonly TimeSpan LoginLockoutDuration = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan LoginThrottleWindow = TimeSpan.FromMinutes(15);
        private static readonly object _loginThrottleLock = new object();

        private static readonly HashSet<string> SensitiveLogQueryKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "token", "resettoken", "password", "pwd", "pass", "newpassword", "confirmpassword",
            "secret", "key", "apikey", "code", "auth", "authorization", "session", "sessionid",
            "sig", "signature", "credential", "credentials"
        };

        private sealed class PendingSessionAuth
        {
            public int UserId;
            public string FullName;
            public string Email;
            public string Role;
            public string AvatarUrl;
            public string TargetSessionId;
        }

        private sealed class LoginAttemptRecord
        {
            public int FailedAttempts;
            public DateTime? LockoutUntilUtc;
        }

        /// <summary>
        /// Validates that a return URL is local to prevent open redirection attacks.
        /// </summary>
        public static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            // Reject full URLs or protocol-relative URLs
            if (url.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                url.StartsWith("//", StringComparison.Ordinal) ||
                url.StartsWith("/\\", StringComparison.Ordinal) ||
                url.StartsWith("\\\\", StringComparison.Ordinal))
            {
                return false;
            }

            // Must begin with '/' and not a backslash or double slash, or begin with '~/'
            if (url.StartsWith("/") && (url.Length == 1 || (url[1] != '/' && url[1] != '\\')))
                return true;

            if (url.StartsWith("~/") && url.Length > 2 && url[2] != '/' && url[2] != '\\')
                return true;

            return false;
        }

        public const string DefaultAvatarPath = "/Images/default-avatar.svg";
        public const string DefaultStartupLogoPath = "/Images/default-startup.svg";

        private static readonly string[] KnownDefaultAvatarPrefixes =
        {
            "https://images.unsplash.com/photo-1534528741775-53994a69daeb",
            "https://images.unsplash.com/photo-1472099645785-5658abf4ff4e",
            "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d",
            "https://images.unsplash.com/photo-1500648767791-00dcc994a43e",
            "https://images.unsplash.com/photo-1580489944761-15a19d654956",
            "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde",
            "https://images.unsplash.com/photo-1522075469751-3a6694fb2f61",
            "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2"
        };

        private static readonly string[] KnownDefaultStartupLogoPrefixes =
        {
            "https://images.unsplash.com/photo-1618005182384-a83a8bd57fbe",
            "https://images.unsplash.com/photo-1542601906990-b4d3fb778b09",
            "https://images.unsplash.com/photo-1550751827-4bd374c3f58b",
            "https://images.unsplash.com/photo-1551288049-bebda4e38f71",
            "https://images.unsplash.com/photo-1559526324-4b87b5e36e44"
        };

        /// <summary>
        /// Resolves a user avatar URL to a valid local path or user-supplied URL,
        /// falling back to the local placeholder for empty values or legacy default Unsplash URLs.
        /// </summary>
        public static string ResolveAvatarUrl(object rawUrl)
        {
            return ResolveSafeImageUrl(rawUrl, DefaultAvatarPath, KnownDefaultAvatarPrefixes);
        }

        /// <summary>
        /// Resolves a startup logo URL to a valid local path or user-supplied URL,
        /// falling back to the local placeholder for empty values or legacy default Unsplash URLs.
        /// </summary>
        public static string ResolveStartupLogoUrl(object rawUrl)
        {
            return ResolveSafeImageUrl(rawUrl, DefaultStartupLogoPath, KnownDefaultStartupLogoPrefixes);
        }

        private static string ResolveSafeImageUrl(object rawUrl, string defaultPath, string[] legacyPrefixes)
        {
            string value = rawUrl?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                return ToAppAbsoluteImagePath(defaultPath);
            }

            foreach (string prefix in legacyPrefixes)
            {
                if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return ToAppAbsoluteImagePath(defaultPath);
                }
            }

            if (value.StartsWith("~/", StringComparison.Ordinal) ||
                (value.StartsWith("/", StringComparison.Ordinal) && !value.StartsWith("//", StringComparison.Ordinal)) ||
                value.StartsWith("Images/", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("Content/", StringComparison.OrdinalIgnoreCase))
            {
                return ToAppAbsoluteImagePath(value);
            }

            if (Uri.TryCreate(value, UriKind.Absolute, out Uri parsed) &&
                (string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            {
                return value;
            }

            return ToAppAbsoluteImagePath(defaultPath);
        }

        private static string ToAppAbsoluteImagePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return DefaultAvatarPath;
            }

            string normalized = path.Trim();
            if (normalized.StartsWith("~/", StringComparison.Ordinal))
            {
                return HttpContext.Current != null
                    ? VirtualPathUtility.ToAbsolute(normalized)
                    : "/" + normalized.Substring(2);
            }

            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = "/" + normalized;
            }

            return HttpContext.Current != null && normalized.StartsWith("/", StringComparison.Ordinal)
                ? VirtualPathUtility.ToAbsolute("~" + normalized)
                : normalized;
        }

        /// <summary>
        /// Validates that an uploaded file is a genuine image within size limits.
        /// Checks extension, MIME type, magic bytes, and parses through GDI+ when applicable.
        /// </summary>
        public static bool ValidateUploadedImage(HttpPostedFile file, int maxSizeBytes, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (file == null || file.ContentLength <= 0)
            {
                errorMessage = "No file was selected or the uploaded file is empty.";
                return false;
            }

            if (file.ContentLength > maxSizeBytes)
            {
                errorMessage = $"The uploaded image exceeds the maximum allowed size of {maxSizeBytes / (1024 * 1024)} MB.";
                return false;
            }

            string ext = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
            string[] allowedExts = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
            bool hasValidExt = false;
            foreach (var e in allowedExts)
            {
                if (ext == e) { hasValidExt = true; break; }
            }
            if (!hasValidExt)
            {
                errorMessage = "Invalid file extension. Only JPG, PNG, WebP, and GIF images are allowed.";
                return false;
            }

            string mime = file.ContentType?.ToLowerInvariant() ?? "";
            string[] allowedMimes = { "image/jpeg", "image/pjpeg", "image/png", "image/x-png", "image/webp", "image/gif" };
            bool hasValidMime = false;
            foreach (var m in allowedMimes)
            {
                if (mime == m) { hasValidMime = true; break; }
            }
            if (!hasValidMime)
            {
                errorMessage = "Invalid image content type header.";
                return false;
            }

            // Inspect file magic bytes
            byte[] header = new byte[12];
            try
            {
                file.InputStream.Seek(0, System.IO.SeekOrigin.Begin);
                int bytesRead = file.InputStream.Read(header, 0, Math.Min(header.Length, file.ContentLength));
                file.InputStream.Seek(0, System.IO.SeekOrigin.Begin);

                if (bytesRead < 4)
                {
                    errorMessage = "File header is corrupted or incomplete.";
                    return false;
                }

                bool magicValid = false;

                // JPEG: FF D8 FF
                if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                {
                    magicValid = true;
                }
                // PNG: 89 50 4E 47 0D 0A 1A 0A
                else if (bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                         header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
                {
                    magicValid = true;
                }
                // GIF: 47 49 46 38 ('GIF8')
                else if (header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38)
                {
                    magicValid = true;
                }
                // WebP: RIFF (bytes 0..3) ... WEBP (bytes 8..11)
                else if (bytesRead >= 12 &&
                         header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                         header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
                {
                    magicValid = true;
                }

                if (!magicValid)
                {
                    errorMessage = "The file content does not match a valid image format.";
                    return false;
                }

                // If non-WebP, verify image structure with System.Drawing
                if (ext != ".webp")
                {
                    try
                    {
                        using (var img = System.Drawing.Image.FromStream(file.InputStream, false, false))
                        {
                            if (img.Width <= 0 || img.Height <= 0)
                            {
                                errorMessage = "Image dimensions are invalid.";
                                return false;
                            }
                        }
                    }
                    catch
                    {
                        errorMessage = "The image file appears damaged or corrupted.";
                        return false;
                    }
                    finally
                    {
                        file.InputStream.Seek(0, System.IO.SeekOrigin.Begin);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Image validation exception: " + ex);
                errorMessage = "An error occurred while validating the image file.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Generates a PBKDF2 hash with a random cryptographic salt using SHA-256 explicitly.
        /// Stored format: {iterations}.{base64Salt}.{base64Hash}
        /// </summary>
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

        /// <summary>
        /// Verifies whether the supplied plaintext password matches the stored hash.
        /// Upgrades to SHA-256 explicit PBKDF2.
        /// For legacy plain SHA-256 fallback logins, triggers an automatic rehash to PBKDF2 upon successful verification.
        /// </summary>
        public static bool VerifyPassword(string password, string storedHash, int? userId = null, string email = null)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
                return false;

            var parts = storedHash.Split('.');
            if (parts.Length == 3)
            {
                int iterations = int.Parse(parts[0]);
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] hash = Convert.FromBase64String(parts[2]);

                // First attempt verification using HMACSHA256 explicitly
                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                {
                    byte[] testHash = pbkdf2.GetBytes(hash.Length);
                    if (SlowEquals(hash, testHash))
                    {
                        return true;
                    }
                }

                // Backward compatibility fallback for previous default PBKDF2 (HMACSHA1)
                using (var pbkdf2Fallback = new Rfc2898DeriveBytes(password, salt, iterations))
                {
                    byte[] testHash = pbkdf2Fallback.GetBytes(hash.Length);
                    if (SlowEquals(hash, testHash))
                    {
                        // Auto-upgrade to PBKDF2 SHA-256
                        string upgradedHash = HashPassword(password);
                        MigrateLegacyHash(userId, email, upgradedHash);
                        return true;
                    }
                }

                return false;
            }

            // Fallback plain SHA256 if not PBKDF2 formatted
            using (var sha = SHA256.Create())
            {
                byte[] testBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                string hex = BitConverter.ToString(testBytes).Replace("-", "").ToLowerInvariant();
                bool isLegacyMatch = string.Equals(hex, storedHash, StringComparison.OrdinalIgnoreCase);

                if (isLegacyMatch)
                {
                    // Automatic rehash to PBKDF2 upon successful verification
                    string pbkdf2Hash = HashPassword(password);
                    MigrateLegacyHash(userId, email, pbkdf2Hash);
                    return true;
                }

                return false;
            }
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            return VerifyPassword(password, storedHash, null, null);
        }

        private static void MigrateLegacyHash(int? userId, string email, string newHash)
        {
            try
            {
                if (userId.HasValue && userId.Value > 0)
                {
                    const string sql = "UPDATE dbo.Users SET PasswordHash = @Hash, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId;";
                    DbHelper.ExecuteNonQuery(sql, new System.Data.SqlClient.SqlParameter("@Hash", newHash), new System.Data.SqlClient.SqlParameter("@UserId", userId.Value));
                }
                else if (!string.IsNullOrWhiteSpace(email))
                {
                    const string sql = "UPDATE dbo.Users SET PasswordHash = @Hash, UpdatedAt = SYSUTCDATETIME() WHERE LOWER(Email) = LOWER(@Email);";
                    DbHelper.ExecuteNonQuery(sql, new System.Data.SqlClient.SqlParameter("@Hash", newHash), new System.Data.SqlClient.SqlParameter("@Email", email.Trim()));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Failed to automatically rehash legacy password: " + ex.Message);
            }
        }

        private static bool SlowEquals(byte[] a, byte[] b)
        {
            uint diff = (uint)a.Length ^ (uint)b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }
            return diff == 0;
        }

        /// <summary>
        /// Generates a cryptographically secure random token for password resets and verification.
        /// </summary>
        public static string GenerateSecureToken(int byteLength = 32)
        {
            using (var rng = new RNGCryptoServiceProvider())
            {
                byte[] bytes = new byte[byteLength];
                rng.GetBytes(bytes);
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <summary>
        /// Hashes a token using SHA-256 for secure database storage.
        /// </summary>
        public static string HashToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return string.Empty;
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(token));
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <summary>
        /// Returns true only when the persisted account status represents an active account.
        /// </summary>
        public static bool IsAccountStatusActive(string status)
        {
            return string.Equals(status?.Trim(), "Active", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Validates account status and normalizes the effective role for session authorization.
        /// </summary>
        public static bool TryExtractActiveRole(string status, string role, out string normalizedRole)
        {
            normalizedRole = null;
            if (!IsAccountStatusActive(status) || string.IsNullOrWhiteSpace(role))
            {
                return false;
            }

            normalizedRole = role.Trim();
            return true;
        }

        /// <summary>
        /// Sanitizes URLs before error logging by redacting sensitive query parameters such as reset tokens.
        /// </summary>
        public static string SanitizeUrlForLogging(string rawUrl)
        {
            if (string.IsNullOrWhiteSpace(rawUrl))
            {
                return "Unknown";
            }

            string clean = rawUrl.Trim();
            int hashIndex = clean.IndexOf('#');
            if (hashIndex >= 0)
            {
                clean = clean.Substring(0, hashIndex);
            }

            int queryIndex = clean.IndexOf('?');
            if (queryIndex < 0)
            {
                return clean;
            }

            string path = clean.Substring(0, queryIndex);
            string query = clean.Substring(queryIndex + 1);
            if (string.IsNullOrWhiteSpace(query))
            {
                return path;
            }

            var sanitizedPairs = new List<string>();
            string[] segments = query.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string segment in segments)
            {
                int eqIndex = segment.IndexOf('=');
                if (eqIndex < 0)
                {
                    string decodedSoloKey = Uri.UnescapeDataString(segment.Replace('+', ' '));
                    sanitizedPairs.Add(IsSensitiveQueryKey(decodedSoloKey) ? "[REDACTED]" : segment);
                    continue;
                }

                string rawKey = segment.Substring(0, eqIndex);
                string rawVal = segment.Substring(eqIndex + 1);
                string decodedKey = Uri.UnescapeDataString(rawKey.Replace('+', ' '));

                if (IsSensitiveQueryKey(decodedKey))
                {
                    sanitizedPairs.Add(rawKey + "=[REDACTED]");
                }
                else if (string.Equals(decodedKey, "returnUrl", StringComparison.OrdinalIgnoreCase))
                {
                    string decodedReturnUrl = Uri.UnescapeDataString(rawVal.Replace('+', ' '));
                    string sanitizedReturnUrl = SanitizeUrlForLogging(decodedReturnUrl);
                    sanitizedPairs.Add(rawKey + "=" + Uri.EscapeDataString(sanitizedReturnUrl));
                }
                else
                {
                    sanitizedPairs.Add(segment);
                }
            }

            return sanitizedPairs.Count > 0 ? path + "?" + string.Join("&", sanitizedPairs) : path;
        }

        private static bool IsSensitiveQueryKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            string normalized = key.Trim();
            if (SensitiveLogQueryKeys.Contains(normalized))
            {
                return true;
            }

            string lower = normalized.ToLowerInvariant();
            return lower.Contains("token") ||
                   lower.Contains("password") ||
                   lower.Contains("secret") ||
                   lower.Contains("apikey");
        }

        /// <summary>
        /// Checks whether an email address is currently under temporary login lockout using application-wide expiring cache.
        /// </summary>
        public static bool IsLoginLockedOut(string email, out int remainingMinutes)
        {
            remainingMinutes = 0;
            string cacheKey = GetLoginThrottleCacheKey(email);
            if (string.IsNullOrEmpty(cacheKey))
            {
                return false;
            }

            lock (_loginThrottleLock)
            {
                var record = HttpRuntime.Cache.Get(cacheKey) as LoginAttemptRecord;
                if (record == null || !record.LockoutUntilUtc.HasValue)
                {
                    return false;
                }

                DateTime nowUtc = DateTime.UtcNow;
                if (nowUtc < record.LockoutUntilUtc.Value)
                {
                    remainingMinutes = Math.Max(1, (int)Math.Ceiling((record.LockoutUntilUtc.Value - nowUtc).TotalMinutes));
                    return true;
                }

                HttpRuntime.Cache.Remove(cacheKey);
                return false;
            }
        }

        /// <summary>
        /// Records a failed sign-in attempt in thread-safe expiring application cache across browser sessions.
        /// </summary>
        public static void RecordFailedLoginAttempt(string email, out bool lockedOutNow)
        {
            lockedOutNow = false;
            string cacheKey = GetLoginThrottleCacheKey(email);
            if (string.IsNullOrEmpty(cacheKey))
            {
                return;
            }

            lock (_loginThrottleLock)
            {
                DateTime nowUtc = DateTime.UtcNow;
                var record = HttpRuntime.Cache.Get(cacheKey) as LoginAttemptRecord;
                if (record == null || (record.LockoutUntilUtc.HasValue && nowUtc >= record.LockoutUntilUtc.Value))
                {
                    record = new LoginAttemptRecord();
                }

                record.FailedAttempts++;
                if (record.FailedAttempts >= MaxFailedLoginAttempts)
                {
                    record.LockoutUntilUtc = nowUtc.Add(LoginLockoutDuration);
                    lockedOutNow = true;
                }

                HttpRuntime.Cache.Insert(
                    cacheKey,
                    record,
                    null,
                    nowUtc.Add(LoginThrottleWindow),
                    Cache.NoSlidingExpiration,
                    CacheItemPriority.BelowNormal,
                    null);
            }
        }

        /// <summary>
        /// Clears failed sign-in tracking after successful authentication.
        /// </summary>
        public static void ClearFailedLoginAttempts(string email)
        {
            string cacheKey = GetLoginThrottleCacheKey(email);
            if (string.IsNullOrEmpty(cacheKey))
            {
                return;
            }

            lock (_loginThrottleLock)
            {
                HttpRuntime.Cache.Remove(cacheKey);
            }
        }

        private static string GetLoginThrottleCacheKey(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            string normalized = email.Trim().ToLowerInvariant();
            return LoginThrottleCachePrefix + HashToken(normalized);
        }

        /// <summary>
        /// Hydrates a newly rotated authenticated session once from the short-lived handoff cache.
        /// </summary>
        public static void HydrateRenewedSessionIfNeeded(HttpContext ctx)
        {
            if (ctx?.Session == null || ctx.Session["UserId"] != null)
            {
                return;
            }

            string sessionId = ctx.Session.SessionID;
            if (string.IsNullOrEmpty(sessionId))
            {
                return;
            }

            var handoff = HttpRuntime.Cache.Remove(SessionHandoffCachePrefix + HashToken(sessionId)) as PendingSessionAuth;
            if (handoff != null && string.Equals(handoff.TargetSessionId, sessionId, StringComparison.Ordinal))
            {
                ctx.Session["UserId"] = handoff.UserId;
                ctx.Session["FullName"] = handoff.FullName;
                ctx.Session["Email"] = handoff.Email;
                ctx.Session["Role"] = handoff.Role;
                ctx.Session["UserRole"] = handoff.Role;
                ctx.Session["AvatarUrl"] = handoff.AvatarUrl ?? string.Empty;
                ctx.Session["SessionCreatedAt"] = DateTime.UtcNow;
            }
        }

        private static bool EnsureActiveSessionValidated(HttpContext ctx)
        {
            if (ctx == null)
            {
                return false;
            }

            if (ctx.Items[PendingSessionAuthKey] is PendingSessionAuth)
            {
                return true;
            }

            if (ctx.Session == null)
            {
                return false;
            }

            HydrateRenewedSessionIfNeeded(ctx);

            if (ctx.Session["UserId"] == null)
            {
                return false;
            }

            if (ctx.Items.Contains(RequestSessionValidatedKey) && ctx.Items[RequestSessionValidatedKey] is bool cachedValid)
            {
                return cachedValid;
            }

            if (!int.TryParse(ctx.Session["UserId"].ToString(), out int userId) || userId <= 0)
            {
                ctx.Items[RequestSessionValidatedKey] = false;
                InvalidateSessionState(ctx);
                return false;
            }

            try
            {
                const string sql = "SELECT Role, Status FROM dbo.Users WHERE UserId = @UserId;";
                DataTable dt = DbHelper.ExecuteDataTable(sql, DbHelper.CreateParam("@UserId", SqlDbType.Int, userId));

                if (dt == null || dt.Rows.Count == 0)
                {
                    ctx.Items[RequestSessionValidatedKey] = false;
                    InvalidateSessionState(ctx);
                    return false;
                }

                DataRow row = dt.Rows[0];
                string dbStatus = row["Status"]?.ToString();
                string dbRole = row["Role"]?.ToString();

                if (!TryExtractActiveRole(dbStatus, dbRole, out string activeRole))
                {
                    ctx.Items[RequestSessionValidatedKey] = false;
                    InvalidateSessionState(ctx);
                    return false;
                }

                ctx.Session["Role"] = activeRole;
                ctx.Session["UserRole"] = activeRole;
                ctx.Items[RequestSessionValidatedKey] = true;
                return true;
            }
            catch (Exception ex)
            {
                // Fail closed: database failure must never preserve or grant access.
                System.Diagnostics.Trace.TraceError("Session revalidation database error: " + ex);
                ctx.Items[RequestSessionValidatedKey] = false;
                InvalidateSessionState(ctx);
                return false;
            }
        }

        private static void InvalidateSessionState(HttpContext ctx)
        {
            if (ctx == null)
            {
                return;
            }

            if (ctx.Session != null)
            {
                ctx.Session.Clear();
                ctx.Session.Abandon();
            }

            if (ctx.Response?.Cookies != null)
            {
                ctx.Response.Cookies.Remove("ASP.NET_SessionId");
                var expiredCookie = new HttpCookie("ASP.NET_SessionId", string.Empty)
                {
                    Expires = DateTime.UtcNow.AddYears(-1),
                    HttpOnly = true,
                    Path = "/",
                    Secure = ctx.Request != null && ctx.Request.IsSecureConnection
                };
                ctx.Response.Cookies.Set(expiredCookie);
            }

            try
            {
                System.Web.Security.FormsAuthentication.SignOut();
            }
            catch { }
        }

        public static bool IsUserLoggedIn()
        {
            return EnsureActiveSessionValidated(HttpContext.Current);
        }

        public static int? GetCurrentUserId()
        {
            var ctx = HttpContext.Current;
            if (!EnsureActiveSessionValidated(ctx))
            {
                return null;
            }

            if (ctx.Items[PendingSessionAuthKey] is PendingSessionAuth pending)
            {
                return pending.UserId;
            }

            if (ctx.Session?["UserId"] != null && int.TryParse(ctx.Session["UserId"].ToString(), out int id))
            {
                return id;
            }

            return null;
        }

        public static string GetCurrentUserName()
        {
            var ctx = HttpContext.Current;
            if (ctx?.Items[PendingSessionAuthKey] is PendingSessionAuth pending)
            {
                return pending.FullName ?? "User";
            }

            return ctx?.Session?["FullName"]?.ToString() ?? "User";
        }

        public static string GetCurrentUserRole()
        {
            var ctx = HttpContext.Current;
            if (!EnsureActiveSessionValidated(ctx))
            {
                return string.Empty;
            }

            if (ctx.Items[PendingSessionAuthKey] is PendingSessionAuth pending)
            {
                return pending.Role ?? string.Empty;
            }

            return ctx.Session?["Role"]?.ToString() ?? ctx.Session?["UserRole"]?.ToString() ?? string.Empty;
        }

        public static bool IsUserAdmin()
        {
            var ctx = HttpContext.Current;
            if (!EnsureActiveSessionValidated(ctx))
            {
                return false;
            }

            string role = GetCurrentUserRole();
            return string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetCurrentUserAvatar()
        {
            var ctx = HttpContext.Current;
            if (ctx?.Items[PendingSessionAuthKey] is PendingSessionAuth pending)
            {
                return pending.AvatarUrl ?? string.Empty;
            }

            return ctx?.Session?["AvatarUrl"]?.ToString() ?? string.Empty;
        }

        public static void SetUserSession(int userId, string fullName, string email, string role, string avatarUrl)
        {
            var ctx = HttpContext.Current;
            if (ctx?.Session == null)
            {
                return;
            }

            string oldSessionId = ctx.Session.SessionID;
            if (!string.IsNullOrEmpty(oldSessionId))
            {
                HttpRuntime.Cache.Remove(SessionHandoffCachePrefix + HashToken(oldSessionId));
            }

            // ASVS V7.2: Rotate the server-side session ID and abandon the prior session to prevent session fixation.
            var sessionIdManager = new SessionIDManager();
            string newSessionId = sessionIdManager.CreateSessionID(ctx);
            int guard = 0;
            while (string.Equals(newSessionId, oldSessionId, StringComparison.Ordinal) && guard++ < 3)
            {
                newSessionId = sessionIdManager.CreateSessionID(ctx);
            }

            var authSnapshot = new PendingSessionAuth
            {
                UserId = userId,
                FullName = fullName,
                Email = email,
                Role = role,
                AvatarUrl = avatarUrl ?? string.Empty,
                TargetSessionId = newSessionId
            };

            HttpRuntime.Cache.Insert(
                SessionHandoffCachePrefix + HashToken(newSessionId),
                authSnapshot,
                null,
                DateTime.UtcNow.AddMinutes(2),
                Cache.NoSlidingExpiration,
                CacheItemPriority.NotRemovable,
                null);

            ctx.Session.Clear();
            ctx.Session.Abandon();

            if (ctx.Response?.Cookies != null)
            {
                ctx.Response.Cookies.Remove("ASP.NET_SessionId");
            }

            try
            {
                sessionIdManager.SaveSessionID(ctx, newSessionId, out _, out _);
            }
            catch
            {
                var sessionCookie = new HttpCookie("ASP.NET_SessionId", newSessionId)
                {
                    HttpOnly = true,
                    Path = "/",
                    Secure = ctx.Request != null && ctx.Request.IsSecureConnection
                };
                ctx.Response?.Cookies.Set(sessionCookie);
            }

            ctx.Items[PendingSessionAuthKey] = authSnapshot;
            ctx.Items.Remove(RequestSessionValidatedKey);
        }

        public static void Logout()
        {
            var ctx = HttpContext.Current;
            if (ctx != null)
            {
                string currentSessionId = ctx.Session?.SessionID;
                if (!string.IsNullOrEmpty(currentSessionId))
                {
                    HttpRuntime.Cache.Remove(SessionHandoffCachePrefix + HashToken(currentSessionId));
                }

                ctx.Items.Remove(PendingSessionAuthKey);
                ctx.Items[RequestSessionValidatedKey] = false;
            }

            InvalidateSessionState(ctx);
        }
    }
}
