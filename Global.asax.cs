using System;
using System.Web;
using System.Web.UI;
using FoundrLink.Helpers;

namespace FoundrLink
{
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            // Unobtrusive validation fallback
            ValidationSettings.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;

            // Application State Management (CE545 Unit 8)
            Application["PlatformName"] = "FoundrLink";
            Application["SystemStatus"] = "Optimal";
            Application["ActiveSessionCount"] = 0;
            Application["PlatformStartTime"] = DateTime.UtcNow;
        }

        protected void Session_Start(object sender, EventArgs e)
        {
            Application.Lock();
            int current = Convert.ToInt32(Application["ActiveSessionCount"] ?? 0);
            Application["ActiveSessionCount"] = current + 1;
            Application.UnLock();

            SecurityHelper.HydrateRenewedSessionIfNeeded(HttpContext.Current);
        }

        protected void Session_End(object sender, EventArgs e)
        {
            Application.Lock();
            int current = Convert.ToInt32(Application["ActiveSessionCount"] ?? 1);
            Application["ActiveSessionCount"] = Math.Max(0, current - 1);
            Application.UnLock();
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            // ASVS V15: Structured security and exception logging without leaking sensitive query parameters
            Exception ex = Server.GetLastError();
            if (ex != null)
            {
                string ip = "Unknown";
                string safeUrl = "Unknown";
                int? statusCode = null;

                try
                {
                    if (Context?.Request != null)
                    {
                        ip = Context.Request.UserHostAddress ?? "Unknown";
                        safeUrl = SecurityHelper.SanitizeUrlForLogging(Context.Request.RawUrl);
                    }

                    if (Context?.Response != null)
                    {
                        statusCode = Context.Response.StatusCode;
                    }
                }
                catch { }

                string statusPart = statusCode.HasValue ? $" [Status:{statusCode.Value}]" : string.Empty;
                System.Diagnostics.Trace.TraceError($"[{DateTime.UtcNow:O}] [IP:{ip}]{statusPart} [URL:{safeUrl}] Application Error: {ex}");
            }
        }
    }
}
