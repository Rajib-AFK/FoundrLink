using System;
using System.Collections.Generic;
using System.Data;
using FoundrLink.Core.Interfaces;
using FoundrLink.Core.Models;
using FoundrLink.DataAccess;
using FoundrLink.Helpers;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink.Tests
{
    public class TestResult
    {
        public string TestName { get; set; }
        public bool Passed { get; set; }
        public string ErrorMessage { get; set; }
        public long DurationMs { get; set; }
    }

    public static class TestRunner
    {
        public static List<TestResult> RunAllTests()
        {
            var results = new List<TestResult>();
            var tests = new Action<List<TestResult>>[]
            {
                RunCryptoTests,
                RunUrlSecurityTests,
                RunValidationTests,
                RunModerationTests,
                RunFallbackStoreTests,
                RunPasswordRecoveryTests,
                RunDatabaseAndOopTests,
                RunStateAndSecurityTests
            };

            foreach (var testSuite in tests)
            {
                testSuite(results);
            }

            return results;
        }

        private static void ExecuteTest(string name, Action testAction, List<TestResult> results)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var tr = new TestResult { TestName = name };
            try
            {
                testAction();
                tr.Passed = true;
            }
            catch (Exception ex)
            {
                tr.Passed = false;
                tr.ErrorMessage = ex.Message;
            }
            finally
            {
                sw.Stop();
                tr.DurationMs = sw.ElapsedMilliseconds;
                results.Add(tr);
            }
        }

        private static void RunCryptoTests(List<TestResult> results)
        {
            ExecuteTest("PBKDF2: Hash format conforms to {iterations}.{salt}.{hash}", () =>
            {
                string raw = "SecurePass123!";
                string hash = SecurityHelper.HashPassword(raw);
                var parts = hash.Split('.');
                if (parts.Length != 3) throw new Exception($"Expected 3 parts, got {parts.Length}");
                if (parts[0] != "60000") throw new Exception($"Expected 60000 iterations, got {parts[0]}");
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] digest = Convert.FromBase64String(parts[2]);
                if (salt.Length != 16) throw new Exception($"Expected 16 byte salt, got {salt.Length}");
                if (digest.Length != 32) throw new Exception($"Expected 32 byte hash, got {digest.Length}");
            }, results);

            ExecuteTest("PBKDF2: Valid password verification succeeds", () =>
            {
                string raw = "P@ssw0rd2026!";
                string hash = SecurityHelper.HashPassword(raw);
                bool valid = SecurityHelper.VerifyPassword(raw, hash);
                if (!valid) throw new Exception("Expected valid verification to return true");
            }, results);

            ExecuteTest("PBKDF2: Invalid password verification fails", () =>
            {
                string raw = "P@ssw0rd2026!";
                string hash = SecurityHelper.HashPassword(raw);
                bool valid = SecurityHelper.VerifyPassword("WrongPass999!", hash);
                if (valid) throw new Exception("Expected invalid verification to return false");
            }, results);

            ExecuteTest("PBKDF2: Legacy SHA-256 fallback hash verification succeeds", () =>
            {
                // SHA256 of 'Password123' used in default seed data
                string legacyHash = "008c70392e3abfbd0fa47bbc2ed96aa99bd49e159727fcba0f2e6abeb3a9d601";
                bool valid = SecurityHelper.VerifyPassword("Password123", legacyHash);
                if (!valid) throw new Exception("Expected legacy SHA-256 verification to succeed");
            }, results);
        }

        private static void RunUrlSecurityTests(List<TestResult> results)
        {
            ExecuteTest("Security: Open redirection protection allows legitimate local URLs", () =>
            {
                string[] validUrls = { "/Dashboard.aspx", "~/Profile.aspx", "/Admin/ManageUsers.aspx", "/" };
                foreach (var url in validUrls)
                {
                    if (!SecurityHelper.IsLocalUrl(url))
                        throw new Exception($"Expected '{url}' to be recognized as local URL.");
                }
            }, results);

            ExecuteTest("Security: Open redirection protection rejects malicious external URLs", () =>
            {
                string[] maliciousUrls = {
                    "http://evil.com/login",
                    "https://evil.com",
                    "//evil.com/phishing",
                    "/\\evil.com",
                    "\\\\evil.com\\share",
                    "javascript:alert(1)",
                    ""
                };
                foreach (var url in maliciousUrls)
                {
                    if (SecurityHelper.IsLocalUrl(url))
                        throw new Exception($"Expected '{url}' to be rejected as non-local URL.");
                }
            }, results);
        }

        private static void RunValidationTests(List<TestResult> results)
        {
            var validator = new ValidationService();

            ExecuteTest("Validation: Standard user registration parameters pass", () =>
            {
                bool ok = validator.ValidateRegistration(
                    "Jane Doe",
                    "jane@ripaldesign.studio",
                    "Founder",
                    "SecretPass123!",
                    "SecretPass123!",
                    out string err);

                if (!ok) throw new Exception($"Expected registration validation to pass. Error: {err}");
            }, results);

            ExecuteTest("Validation: Registration privilege escalation with 'Admin' role is rejected", () =>
            {
                bool ok = validator.ValidateRegistration(
                    "Attacker User",
                    "alex@ripaldesign.studio",
                    "Admin",
                    "SecretPass123!",
                    "SecretPass123!",
                    out string err);

                if (ok) throw new Exception("Expected registration with Admin role to be rejected.");
            }, results);

            ExecuteTest("Validation: Password under 8 characters is rejected", () =>
            {
                bool ok = validator.ValidatePassword("Short1!", out string err);
                if (ok) throw new Exception("Expected password < 8 characters to fail validation.");
            }, results);

            ExecuteTest("Validation: Password without digit/symbol is rejected", () =>
            {
                bool ok = validator.ValidatePassword("allletterspassword", out string err);
                if (ok) throw new Exception("Expected password without digit/symbol to fail validation.");
            }, results);

            ExecuteTest("Validation: Mismatched password confirmation is rejected", () =>
            {
                bool ok = validator.ValidateRegistration(
                    "Jane Doe",
                    "jane@ripaldesign.studio",
                    "Founder",
                    "SecretPass123!",
                    "Mismatch999!",
                    out string err);

                if (ok) throw new Exception("Expected password mismatch to fail validation.");
            }, results);

            ExecuteTest("Validation: Invalid email syntax is rejected", () =>
            {
                bool ok = validator.ValidateEmail("invalid-email-format", out string err);
                if (ok) throw new Exception("Expected malformed email to fail validation.");
            }, results);

            ExecuteTest("Validation: XSS sanitizer removes script tags", () =>
            {
                string raw = "<script>alert('xss')</script>Building next-gen AI";
                string cleaned = validator.SanitizeText(raw);
                if (cleaned.Contains("<script>")) throw new Exception("Sanitizer did not remove <script> tags.");
                if (!cleaned.Contains("Building next-gen AI")) throw new Exception("Sanitizer corrupted valid text.");
            }, results);
        }

        private static void RunModerationTests(List<TestResult> results)
        {
            ExecuteTest("ModerationService: Ticket submission assigns formatted TKT code", () =>
            {
                var modService = new ModerationService();
                var res = modService.SubmitTicket(
                    "test.reporter@ripaldesign.studio",
                    "Content Violation",
                    "High",
                    "Automated Test Ticket",
                    "Generated during CI test execution",
                    out string reportCode);

                if (!reportCode.StartsWith("TKT-"))
                    throw new Exception($"Expected reportCode to start with 'TKT-', got '{reportCode}'");
            }, results);
        }

        private static void RunFallbackStoreTests(List<TestResult> results)
        {
            ExecuteTest("FallbackStore: Default seed accounts are present in offline store", () =>
            {
                DataTable dt = LocalFallbackStore.Query("SELECT * FROM Users WHERE Email = 'admin@ripaldesign.studio'");
                if (dt == null || dt.Rows.Count == 0)
                    throw new Exception("Offline store does not contain admin@ripaldesign.studio");

                string role = dt.Rows[0]["Role"]?.ToString();
                if (role != "Admin")
                    throw new Exception($"Expected role 'Admin', got '{role}'");
            }, results);

            ExecuteTest("FallbackStore: Query returns valid non-empty scalar count", () =>
            {
                object count = LocalFallbackStore.Scalar("SELECT COUNT(1) FROM Users");
                if (count == null || Convert.ToInt32(count) <= 0)
                    throw new Exception("Offline store scalar user count was null or 0");
            }, results);
        }

        private static void RunPasswordRecoveryTests(List<TestResult> results)
        {
            ExecuteTest("Recovery: Missing SMTP configuration is rejected safely", () =>
            {
                var emailService = new EmailService("", "587", "", "", "", "FoundrLink", "true");
                if (emailService.IsConfigured(out string err))
                    throw new Exception("Expected unconfigured SMTP to return false.");

                var sendRes = emailService.SendPasswordResetEmail("founder@ripaldesign.studio", "Founder", "https://localhost:44311/ResetPassword.aspx?token=abc");
                if (sendRes.Success)
                    throw new Exception("Expected SendPasswordResetEmail to fail when SMTP is unconfigured.");
            }, results);

            ExecuteTest("Recovery: Invalid SMTP port is rejected safely", () =>
            {
                var emailService = new EmailService("smtp.ripaldesign.studio", "invalid-port", "user", "pass", "noreply@ripaldesign.studio", "FoundrLink", "true");
                if (emailService.IsConfigured(out _))
                    throw new Exception("Expected invalid SMTP port to fail configuration check.");
            }, results);

            ExecuteTest("Recovery: SMTP delivery failure to unreachable server returns failure result", () =>
            {
                var emailService = new EmailService("127.0.0.1", "59999", "", "", "noreply@ripaldesign.studio", "FoundrLink", "false");
                if (!emailService.IsConfigured(out string cfgErr))
                    throw new Exception("Expected valid local SMTP config to pass validation: " + cfgErr);

                var res = emailService.SendPasswordResetEmail("founder@ripaldesign.studio", "Founder", "https://localhost:44311/ResetPassword.aspx?token=abc");
                if (res.Success)
                    throw new Exception("Expected SMTP connection failure to return ServiceResult.Fail.");
            }, results);

            ExecuteTest("Recovery: Secure reset token generation and SHA-256 hashing work", () =>
            {
                string raw1 = SecurityHelper.GenerateSecureToken(32);
                string raw2 = SecurityHelper.GenerateSecureToken(32);
                if (string.IsNullOrEmpty(raw1) || raw1.Length != 64)
                    throw new Exception("Expected 64-character hex token.");
                if (string.Equals(raw1, raw2, StringComparison.Ordinal))
                    throw new Exception("Expected distinct random reset tokens.");

                string hash = SecurityHelper.HashToken(raw1);
                if (string.IsNullOrEmpty(hash) || hash.Length != 64 || string.Equals(hash, raw1, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Expected 64-character SHA-256 token hash distinct from raw token.");
            }, results);
        }

        private static void RunDatabaseAndOopTests(List<TestResult> results)
        {
            ExecuteTest("DAL: DbHelper.CreateParam converts null to DBNull.Value safely", () =>
            {
                var pNull = DbHelper.CreateParam("@Title", SqlDbType.NVarChar, null);
                if (pNull.Value != DBNull.Value)
                    throw new Exception("Expected null parameter value to become DBNull.Value.");

                var pVal = DbHelper.CreateParam("@UserId", SqlDbType.Int, 42);
                if (Convert.ToInt32(pVal.Value) != 42)
                    throw new Exception("Expected integer parameter value to be preserved.");
            }, results);

            ExecuteTest("OOP: Derived BaseUser roles dispatch polymorphic CSS badges and permissions", () =>
            {
                BaseUser[] users =
                {
                    new Founder(),
                    new Investor(),
                    new CoFounderUser(),
                    new AdminUser()
                };

                if (users[0].GetRoleBadgeCssClass() != "badge-founder" || !users[0].CanCreateStartup())
                    throw new Exception("Founder polymorphism mismatch.");
                if (users[1].GetRoleBadgeCssClass() != "badge-investor" || users[1].CanCreateStartup() || !users[1].CanRequestDeck())
                    throw new Exception("Investor polymorphism mismatch.");
                if (users[2].GetRoleBadgeCssClass() != "badge-cofounder" || !users[2].CanCreateStartup())
                    throw new Exception("CoFounderUser polymorphism mismatch.");
                if (users[3].GetRoleBadgeCssClass() != "badge-admin" || !users[3].CanModerateContent())
                    throw new Exception("AdminUser polymorphism mismatch.");
            }, results);

            ExecuteTest("OOP: UserRepository implements IUserRepository contract", () =>
            {
                IUserRepository repo = new UserRepository();
                if (repo == null)
                    throw new Exception("UserRepository could not be assigned to IUserRepository.");
            }, results);
        }

        private static void RunStateAndSecurityTests(List<TestResult> results)
        {
            ExecuteTest("Auth: Active account validation rejects inactive, suspended, banned, or missing roles", () =>
            {
                if (!SecurityHelper.TryExtractActiveRole("Active", " Admin ", out string normalizedRole) || normalizedRole != "Admin")
                    throw new Exception("Expected Active Admin role to validate and trim cleanly.");

                string[] blockedStatuses = { "Inactive", "Suspended", "Banned", "Deleted", "Pending", "", null };
                foreach (var status in blockedStatuses)
                {
                    if (SecurityHelper.TryExtractActiveRole(status, "Admin", out _))
                        throw new Exception($"Expected status '{status ?? "<null>"}' to fail closed.");
                }

                if (SecurityHelper.TryExtractActiveRole("Active", "", out _))
                    throw new Exception("Expected blank role to fail closed.");
            }, results);

            ExecuteTest("Logging: SanitizeUrlForLogging redacts tokens and sensitive query values", () =>
            {
                string resetUrl = SecurityHelper.SanitizeUrlForLogging("/ResetPassword.aspx?token=supersecrettoken123&mode=email");
                if (resetUrl.Contains("supersecrettoken123") || !resetUrl.Contains("token=[REDACTED]") || !resetUrl.Contains("mode=email"))
                    throw new Exception("Unexpected reset URL sanitization output: " + resetUrl);

                string safeUrl = SecurityHelper.SanitizeUrlForLogging("/StartupDetails.aspx?id=42&tab=team");
                if (safeUrl != "/StartupDetails.aspx?id=42&tab=team")
                    throw new Exception("Safe query parameters were unexpectedly modified: " + safeUrl);

                string nestedUrl = SecurityHelper.SanitizeUrlForLogging("/Login.aspx?returnUrl=%2FResetPassword.aspx%3Ftoken%3Dleak999");
                if (nestedUrl.Contains("leak999"))
                    throw new Exception("Nested returnUrl leaked sensitive token: " + nestedUrl);
            }, results);

            ExecuteTest("Auth: Cache-backed login throttling locks out after 5 failures and clears on success", () =>
            {
                string email = "throttle-test-" + Guid.NewGuid().ToString("N") + "@ripaldesign.studio";
                SecurityHelper.ClearFailedLoginAttempts(email);

                if (SecurityHelper.IsLoginLockedOut(email, out _))
                    throw new Exception("Expected clean account not to be locked out initially.");

                for (int i = 1; i <= 4; i++)
                {
                    SecurityHelper.RecordFailedLoginAttempt(email, out bool lockedNow);
                    if (lockedNow || SecurityHelper.IsLoginLockedOut(email, out _))
                        throw new Exception($"Expected attempt {i} not to trigger lockout yet.");
                }

                SecurityHelper.RecordFailedLoginAttempt(email, out bool lockedOnFifth);
                if (!lockedOnFifth || !SecurityHelper.IsLoginLockedOut(email, out int remainingMinutes) || remainingMinutes < 1)
                    throw new Exception("Expected 5th failed attempt to trigger temporary lockout.");

                SecurityHelper.ClearFailedLoginAttempts(email);
                if (SecurityHelper.IsLoginLockedOut(email, out _))
                    throw new Exception("Expected ClearFailedLoginAttempts to reset lockout state.");
            }, results);
        }
    }
}
