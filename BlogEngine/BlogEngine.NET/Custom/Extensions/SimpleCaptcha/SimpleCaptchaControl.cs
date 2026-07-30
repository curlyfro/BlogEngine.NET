// Inspired by and interface heavily borrowed from Filip Stanek's ( http://www.bloodforge.com ) Recaptcha extension for blogengine.net
// SimpleCaptcha created by Aaron Stannard (http://www.aaronstannard.com )

namespace App_Code.Controls
{
    using System;
    using System.Text;
    using BlogEngine.Core;
    using BlogEngine.Core.Web.Extensions;
    using Microsoft.AspNetCore.Http;

    /// <summary>
    /// This is the validator control that gets embedded on the comment form if the SimpleCaptcha extension is enabled.
    /// </summary>
    public class SimpleCaptchaControl
    {
        #region Constants and Fields

        /// <summary>
        /// The simple captcha answer field.
        /// </summary>
        private const string SimpleCaptchaAnswerField = "simpleCaptchaValue";

        private readonly IHttpContextAccessor _httpContextAccessor;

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

        /// <summary>
        /// The tab index for the input field.
        /// </summary>
        public int TabIndex { get; set; }

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="SimpleCaptchaControl"/> class.
        /// </summary>
        /// <param name="httpContextAccessor">The HTTP context accessor.</param>
        public SimpleCaptchaControl(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
            Initialize();
        }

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

        /// <summary>
        /// The validate (reads the answer from the current request form).
        /// </summary>
        public void Validate()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            string simpleCaptchaChallenge = null;
            if (httpContext?.Request?.HasFormContentType == true)
            {
                simpleCaptchaChallenge = httpContext.Request.Form[SimpleCaptchaAnswerField];
            }
            this.Validate(simpleCaptchaChallenge);
        }

        /// <summary>
        /// Renders the captcha control as an HTML string.
        /// </summary>
        /// <returns>The rendered HTML, or empty string if captcha is not needed.</returns>
        public string RenderControl()
        {
            if (this.skipSimpleCaptcha)
            {
                return string.Empty;
            }

            return RenderContents();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Initializes the control settings.
        /// </summary>
        private void Initialize()
        {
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
        /// Renders the contents as HTML.
        /// </summary>
        /// <returns>The rendered HTML.</returns>
        private string RenderContents()
        {
            var sb = new StringBuilder();

            sb.Append("<p>");
            sb.AppendFormat("<label for=\"{0}\" style=\"margin-right: 5px;\">", SimpleCaptchaAnswerField);
            sb.Append(this.simpleCaptchaLabel);
            sb.Append("</label>");

            sb.AppendFormat(
                "<input id=\"{0}\" name=\"{0}\" type=\"text\" tabindex=\"{1}\" maxlength=\"{2}\" value=\"\" />",
                SimpleCaptchaAnswerField,
                this.TabIndex,
                SimpleCaptcha.MaxCaptchaLength);

            sb.AppendFormat(
                "<span id=\"spnSimpleCaptchaIncorrect\" style=\"display:none;color:Red;\">{0}</span>",
                this.ErrorMessage);

            sb.Append("</p>");

            return sb.ToString();
        }

        #endregion
    }
}
