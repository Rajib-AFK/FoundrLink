using System;
using System.Web.UI;
using System.Web.UI.WebControls;
using FoundrLink.Services;
using FoundrLink.Services.Interfaces;

namespace FoundrLink
{
    public partial class Support : Page
    {
        private static readonly string[] PermittedCategories = { "Verification", "Matching", "Technical", "Moderation", "Billing" };
        private static readonly string[] PermittedPriorities = { "Normal", "High", "Urgent" };

        private readonly IModerationService _moderationService;
        private readonly IValidationService _validationService;

        public Support()
        {
            _moderationService = new ModerationService();
            _validationService = new ValidationService();
        }

        public Support(IModerationService moderationService)
        {
            _moderationService = moderationService ?? new ModerationService();
            _validationService = new ValidationService();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            pnlAlertSuccess.Visible = false;
        }

        protected void cvCategory_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedCategories, c => string.Equals(c, args.Value, StringComparison.Ordinal));
        }

        protected void cvPriority_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = Array.Exists(PermittedPriorities, p => string.Equals(p, args.Value, StringComparison.Ordinal));
        }

        protected void cvSubject_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string val = _validationService.SanitizeText(args.Value);
            args.IsValid = !string.IsNullOrWhiteSpace(val) && val.Length >= 3 && val.Length <= 400;
        }

        protected void cvDetails_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string val = _validationService.SanitizeText(args.Value);
            args.IsValid = !string.IsNullOrWhiteSpace(val) && val.Length >= 10 && val.Length <= 2000;
        }

        protected void btnSubmitTicket_Click(object sender, EventArgs e)
        {
            Page.Validate("vgSupport");
            if (!Page.IsValid) return;

            string email = Session["Email"]?.ToString() ?? "user@ripaldesign.studio";
            string category = ddlCategory.SelectedValue;
            string priority = ddlPriority.SelectedValue;
            string subject = _validationService.SanitizeText(txtSubject.Text);
            string details = _validationService.SanitizeText(txtDetails.Text);

            var result = _moderationService.SubmitTicket(email, category, priority, subject, details, out string reportCode);

            if (result.Success)
            {
                litAlertSuccess.Text = $"Your ticket <strong>{Server.HtmlEncode(reportCode)}</strong> has been logged. An operations representative has been assigned.";
                pnlAlertSuccess.CssClass = "alert alert-success alert-dismissible fade show";
                pnlAlertSuccess.Visible = true;
                txtSubject.Text = string.Empty;
                txtDetails.Text = string.Empty;
            }
            else
            {
                litAlertSuccess.Text = Server.HtmlEncode(result.Message ?? "Unable to submit support ticket. Please try again.");
                pnlAlertSuccess.CssClass = "alert alert-danger alert-dismissible fade show";
                pnlAlertSuccess.Visible = true;
            }
        }
    }
}
