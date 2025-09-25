// Inspired by and interface heavily borrowed from Filip Stanek's ( http://www.bloodforge.com ) Recaptcha extension for blogengine.net
// SimpleCaptcha created by Aaron Stannard (http://www.aaronstannard.com )

namespace App_Code.Controls
{
using System;
using System.Web.UI;
using System.Web.UI.WebControls;
using BlogEngine.Core;
using BlogEngine.Core.Web.Extensions;
using Microsoft.AspNetCore.Http;
using System.Web;

    /// <summary>
    /// Interface to replace the System.Web.UI.IValidator that's not available in .NET Core
    /// </summary>
    public interface IValidator
    {
        string ErrorMessage { get; set; }
        bool IsValid { get; set; }
        void Validate();
    }

    /// <summary>
    /// Accessor for HttpContext in ASP.NET Core
    /// </summary>
    public static class SimpleCaptchaHttpContextAccessor
    {
        private static IHttpContextAccessor _httpContextAccessor;

        public static IHttpContextAccessor Current
        {
            get { return _httpContextAccessor; }
            set { _httpContextAccessor = value; }
        }
    }

    /// <summary>
    /// This is the IValidator control that gets embedded on the comment form if the SimpleCaptcha extension is enabled.
    /// </summary>
    public class SimpleCaptchaControl : WebControl, IValidator
    {
        #region Constants and Fields

        /// <summary>
        /// The simple captcha answer field.
        /// </summary>
        private const string SimpleCaptchaAnswerField = "simpleCaptchaValue";

        /// <summary>
        /// The error message.
        /// </summary>
        private string errorMessage;

        /// <summary>
        /// Whether is valid.
        /// </summary>
        private bool valid;

        /// <summary>
        /// The simple captcha answer.
        /// </summary>
        private string simpleCaptchaAnswer;

        /// <summary>
        /// The simple captcha label.
        /// </summary>
        private string simpleCaptchaLabel;

        /// <summary>
        /// The skip simple captcha.
        /// </summary>
        private bool skipSimpleCaptcha = true;

        #endregion

        #region Properties

        /// <summary>
        ///     Gets or sets ErrorMessage.
        /// </summary>
        public string ErrorMessage
        {
            get
            {
                return this.errorMessage ?? Resources.labels.incorrectSimpleCaptcha;
            }

            set
            {
                this.errorMessage = value;
            }
        }

        /// <summary>
        ///     Gets or sets a value indicating whether valid.
        /// </summary>
        public bool IsValid
        {
            get
            {
                return this.valid;
            }

            set
            {
            }
        }

        /// <summary>
        ///     Gets a value indicating whether the control has been enabled via the Extension Manager
        /// </summary>
        public bool SimpleCaptchaEnabled
        {
            get
            {
                var captchaExtension = ExtensionManager.GetExtension("SimpleCaptcha");
                return captchaExtension.Enabled;
            }
        }

        /// <summary>
        ///     Gets a value indicating whether the recaptcha needs to be displayed for the current user
        /// </summary>
        public bool SimpleCaptchaNecessary
        {
            get
            {
                var settings = ExtensionManager.GetSettings("SimpleCaptcha");
                return !Security.IsAuthenticated ||
                       Convert.ToBoolean(settings.GetSingleValue("ShowForAuthenticatedUsers"));
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// The validate.
        /// </summary>
        /// <param name="simpleCaptchaChallenge">
        /// The simple captcha challenge.
        /// </param>
        public void Validate(string simpleCaptchaChallenge)
        {
            this.valid = this.skipSimpleCaptcha || this.simpleCaptchaAnswer.Equals(simpleCaptchaChallenge);
        }

        #endregion

        #region Implemented Interfaces

        #region IValidator

        /// <summary>
        /// The validate.
        /// </summary>
        public void Validate()
        {
            // In ASP.NET Core, HttpContext is accessed through IHttpContextAccessor
            string simpleCaptchaChallenge = null;

            // Access form data from the current HttpContext
            if (SimpleCaptchaHttpContextAccessor.Current != null &&
                SimpleCaptchaHttpContextAccessor.Current.HttpContext != null &&
                SimpleCaptchaHttpContextAccessor.Current.HttpContext.Request != null)
            {
                simpleCaptchaChallenge = SimpleCaptchaHttpContextAccessor.Current.HttpContext.Request.Form[SimpleCaptchaAnswerField];
            }

            this.Validate(simpleCaptchaChallenge);
        }

        #endregion

        #endregion

        #region Methods

        /// <summary>
        /// Raises the <see cref="E:System.Web.UI.Control.Init"/> event.
        /// </summary>
        /// <param name="e">
        /// An <see cref="T:System.EventArgs"/> object that contains the event data.
        /// </param>
        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);

            var settings = ExtensionManager.GetSettings("SimpleCaptcha");
			if (settings != null)
			{
				this.simpleCaptchaAnswer = settings.GetSingleValue("CaptchaAnswer");
				this.simpleCaptchaLabel = settings.GetSingleValue("CaptchaLabel");

				if (this.SimpleCaptchaEnabled && this.SimpleCaptchaNecessary)
				{
					this.skipSimpleCaptcha = false;
				}

				if (String.IsNullOrEmpty(this.simpleCaptchaAnswer) || String.IsNullOrEmpty(this.simpleCaptchaLabel))
				{
					throw new ApplicationException(
						"SimpleCaptcha needs to be configured with an appropriate captcha label and a captcha value.");
				}
			}
        }

        /// <summary>
        /// Renders the control to the specified HTML writer.
        /// </summary>
        /// <param name="writer">
        /// The <see cref="T:System.Web.UI.HtmlTextWriter"/> object that receives the control content.
        /// </param>
        protected override void Render(HtmlTextWriter writer)
        {
            if (!this.skipSimpleCaptcha)
            {
                this.RenderContents(writer);
            }
        }

    /// <summary>
    /// Renders the contents.
    /// </summary>
    /// <param name="output">
    /// The output.
    /// </param>
    protected override void RenderContents(HtmlTextWriter output)
    {
        // In .NET 8, HtmlTextWriterTag doesn't exist so we'll use strings
        output.RenderBeginTag("p");
        output.AddAttribute("for", SimpleCaptchaAnswerField);
        output.AddAttribute("style", "margin-right: 5px;");
        output.RenderBeginTag("label");
        output.Write(this.simpleCaptchaLabel);
        output.RenderEndTag();

        output.AddAttribute("id", SimpleCaptchaAnswerField);
        output.AddAttribute("name", SimpleCaptchaAnswerField);
        output.AddAttribute("type", "text");
        output.AddAttribute("tabindex", "0");
        output.AddAttribute("maxlength", Convert.ToString(SimpleCaptcha.MaxCaptchaLength));
        output.AddAttribute("value", string.Empty);
        output.RenderBeginTag("input");
        output.RenderEndTag();

        output.AddAttribute("id", "spnSimpleCaptchaIncorrect");
        output.AddStyleAttribute("display", "none");
        output.AddStyleAttribute("color", "Red");
        output.RenderBeginTag("span");
        output.WriteLine(this.ErrorMessage);
        output.RenderEndTag();
        output.RenderEndTag();
    }

        #endregion
    }
}
