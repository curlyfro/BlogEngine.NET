// Copyright (c) 2007 Adrian Godong, Ben Maurer
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

// Adapted for blogengine by Filip Stanek ( http://www.bloodforge.com )

namespace App_Code.Controls
{
    using System;
    using System.Text;

    using BlogEngine.Core;
    using BlogEngine.Core.Web.Extensions;
    using Microsoft.AspNetCore.Http;

    using Recaptcha;

    /// <summary>
    /// The recaptcha control.
    /// </summary>
    public class RecaptchaControl
    {
        #region Constants and Fields

        /// <summary>
        ///     The recaptcha challenge field.
        /// </summary>
        private const string RecaptchaChallengeField = "recaptcha_challenge_field";

        /// <summary>
        ///     The recaptcha response field.
        /// </summary>
        private const string RecaptchaResponseField = "recaptcha_response_field";

        private readonly IHttpContextAccessor _httpContextAccessor;

        /// <summary>
        ///     The error message.
        /// </summary>
        private string errorMessage;

        /// <summary>
        ///     The private key.
        /// </summary>
        private string privateKey;

        /// <summary>
        ///     The public key.
        /// </summary>
        private string publicKey;

        /// <summary>
        ///     The recaptcha response.
        /// </summary>
        private RecaptchaResponse recaptchaResponse;

        /// <summary>
        ///     The skip recaptcha.
        /// </summary>
        private bool skipRecaptcha = true;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="RecaptchaControl"/> class.
        /// </summary>
        /// <param name="httpContextAccessor">The HTTP context accessor.</param>
        public RecaptchaControl(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
            Initialize();
        }

        #endregion

        #region Properties

        /// <summary>
        ///     Gets or sets the TabIndex.
        /// </summary>
        public int TabIndex { get; set; }

        /// <summary>
        ///     Gets or sets ErrorMessage.
        /// </summary>
        public string ErrorMessage
        {
            get
            {
                return this.errorMessage ?? "The verification words are incorrect.";
            }

            set
            {
                this.errorMessage = value;
            }
        }

        /// <summary>
        ///     Gets or sets a value indicating whether IsValid.
        /// </summary>
        public bool IsValid
        {
            get
            {
                return this.recaptchaResponse != null && this.recaptchaResponse.IsValid;
            }

            set
            {
            }
        }

        /// <summary>
        ///     Gets MaxLogEntries.
        /// </summary>
        public int MaxLogEntries
        {
            get
            {
                var settings = ExtensionManager.GetSettings("Recaptcha");
                return settings != null ? Convert.ToInt32(settings.GetSingleValue("MaxLogEntries")) : 0;
            }
        }

        /// <summary>
        ///     Gets a value indicating whether the control has been enabled via the Extension Manager
        /// </summary>
        public bool RecaptchaEnabled
        {
            get
            {
                var captchaExtension = ExtensionManager.GetExtension("Recaptcha");
                return captchaExtension.Enabled;
            }
        }

        /// <summary>
        ///     Gets a value indicating whether RecaptchaLoggingEnabled.
        /// </summary>
        public bool RecaptchaLoggingEnabled
        {
            get
            {
                ExtensionManager.GetSettings("Recaptcha");
                return this.MaxLogEntries > 0;
            }
        }

        /// <summary>
        ///     Gets a value indicating whether the recaptcha needs to be displayed for the current user
        /// </summary>
        public bool RecaptchaNecessary
        {
            get
            {
                var settings = ExtensionManager.GetSettings("Recaptcha");
                return !Security.IsAuthenticated ||
                       Convert.ToBoolean(settings.GetSingleValue("ShowForAuthenticatedUsers"));
            }
        }

        /// <summary>
        ///     Gets or sets Theme.
        /// </summary>
        public string Theme { get; set; }

        /// <summary>
        ///     Gets or sets Language.
        /// </summary>
        public string Language { get; set; }

        /// <summary>
        ///     Gets or sets UserUniqueIdentifier.
        /// </summary>
        public string UserUniqueIdentifier { get; set; }

        /// <summary>
        ///     Gets or sets PageLoadTime.
        /// </summary>
        internal DateTime PageLoadTime
        {
            get
            {
                return Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}PageLoadTime"] != null
                           ? Convert.ToDateTime(
                               Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}PageLoadTime"])
                           : DateTime.Now;
            }

            set
            {
                Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}PageLoadTime"] = value;
            }
        }

        /// <summary>
        ///     Gets or sets RecaptchaAttempts.
        /// </summary>
        internal ushort RecaptchaAttempts
        {
            get
            {
                return Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaAttempts"] !=
                       null
                           ? Convert.ToUInt16(
                               Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaAttempts"])
                           : (ushort)0;
            }

            set
            {
                Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaAttempts"] = value;
            }
        }

        /// <summary>
        ///     Gets or sets RecaptchaChallengeValue.
        /// </summary>
        internal string RecaptchaChallengeValue
        {
            get
            {
                return
                    Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaChallengeValue"] !=
                    null
                        ? Convert.ToString(
                            Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaChallengeValue"])
                        : string.Empty;
            }

            set
            {
                Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaChallengeValue"] = value;
            }
        }

        /// <summary>
        ///     Gets or sets RecaptchaRenderTime.
        /// </summary>
        internal DateTime RecaptchaRenderTime
        {
            get
            {
                return Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaRenderTime"] !=
                       null
                           ? Convert.ToDateTime(
                               Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaRenderTime"])
                           : DateTime.Now;
            }

            set
            {
                Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaRenderTime"] = value;
            }
        }

        /// <summary>
        ///     Gets or sets RecaptchaResponseValue.
        /// </summary>
        internal string RecaptchaResponseValue
        {
            get
            {
                return
                    Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaResponseValue"] !=
                    null
                        ? Convert.ToString(
                            Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaResponseValue"])
                        : string.Empty;
            }

            set
            {
                Blog.CurrentInstance.Cache[$"{UserUniqueIdentifier}RecaptchaResponseValue"] = value;
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// The update log.
        /// </summary>
        /// <param name="comment">
        /// The comment.
        /// </param>
        public void UpdateLog(Comment comment)
        {
            if (!this.RecaptchaLoggingEnabled || this.skipRecaptcha)
            {
                return;
            }

            var log = RecaptchaLogger.ReadLogItems();

            var logItem = new RecaptchaLogItem
                {
                    Response = this.RecaptchaResponseValue, 
                    Challenge = this.RecaptchaChallengeValue, 
                    CommentId = comment.Id, 
                    Enabled = this.RecaptchaEnabled, 
                    Necessary = this.RecaptchaNecessary, 
                    NumberOfAttempts = this.RecaptchaAttempts, 
                    TimeToComment = DateTime.Now.Subtract(this.PageLoadTime).TotalSeconds, 
                    TimeToSolveCapcha = DateTime.Now.Subtract(this.RecaptchaRenderTime).TotalSeconds
                };
            log.Add(logItem);

            if (log.Count > this.MaxLogEntries)
            {
                log.RemoveRange(0, log.Count - this.MaxLogEntries);
            }

            RecaptchaLogger.SaveLogItems(log);

            this.RecaptchaAttempts = 0;
            this.PageLoadTime = DateTime.Now;
            Blog.CurrentInstance.Cache.Remove($"{UserUniqueIdentifier}RecaptchaChallengeValue");
            Blog.CurrentInstance.Cache.Remove($"{UserUniqueIdentifier}RecaptchaResponseValue");
        }

        /// <summary>
        /// Validates the async.
        /// </summary>
        /// <param name="response">
        /// The response.
        /// </param>
        /// <param name="challenge">
        /// The challenge.
        /// </param>
        /// <returns>
        /// Whether valid.
        /// </returns>
        public bool ValidateAsync(string response, string challenge)
        {
            if (this.RecaptchaLoggingEnabled)
            {
                this.RecaptchaAttempts++;
            }

            this.RecaptchaResponseValue = response;
            this.RecaptchaChallengeValue = challenge;
            this.Validate();
            return this.IsValid;
        }

        /// <summary>
        /// The validate.
        /// </summary>
        public void Validate()
        {
            if (this.skipRecaptcha)
            {
                this.recaptchaResponse = RecaptchaResponse.Valid;
            }
            else
            {
                var validator = new RecaptchaValidator
                    {
                       PrivateKey = this.privateKey, RemoteIP = Utils.GetClientIP() 
                    };
                if (String.IsNullOrEmpty(this.RecaptchaChallengeValue) &&
                    String.IsNullOrEmpty(this.RecaptchaResponseValue))
                {
                    var httpContext = _httpContextAccessor.HttpContext;
                    if (httpContext?.Request?.HasFormContentType == true)
                    {
                        validator.Challenge = httpContext.Request.Form[RecaptchaChallengeField];
                        validator.Response = httpContext.Request.Form[RecaptchaResponseField];
                    }
                }
                else
                {
                    validator.Challenge = this.RecaptchaChallengeValue;
                    validator.Response = this.RecaptchaResponseValue;
                }

                this.recaptchaResponse = validator.Validate();
            }
        }

        /// <summary>
        /// Renders the captcha control as an HTML string.
        /// </summary>
        /// <returns>The rendered HTML, or empty string if captcha is not needed.</returns>
        public string RenderControl()
        {
            if (this.skipRecaptcha)
            {
                return string.Empty;
            }

            if (this.RecaptchaLoggingEnabled)
            {
                this.PageLoadTime = DateTime.Now;
                this.RecaptchaAttempts = 0;
                this.RecaptchaRenderTime = DateTime.Now;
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
            var settings = ExtensionManager.GetSettings("Recaptcha");
            this.publicKey = settings.GetSingleValue("PublicKey");
            this.privateKey = settings.GetSingleValue("PrivateKey");

            if (String.IsNullOrEmpty(this.Theme))
            {
                this.Theme = settings.GetSingleValue("Theme");
            }

            if (String.IsNullOrEmpty(this.Language))
            {
                this.Language = settings.GetSingleValue("Language");
            }

            if (this.RecaptchaEnabled && this.RecaptchaNecessary)
            {
                this.skipRecaptcha = false;
            }

            if (String.IsNullOrEmpty(this.publicKey) || String.IsNullOrEmpty(this.privateKey))
            {
                throw new ApplicationException("reCAPTCHA needs to be configured with a public & private key.");
            }
        }

        /// <summary>
        /// Renders the contents as HTML.
        /// </summary>
        /// <returns>The rendered HTML.</returns>
        private string RenderContents()
        {
            var sb = new StringBuilder();

            sb.Append("<script type=\"text/javascript\" src=\"http://www.google.com/recaptcha/api/js/recaptcha_ajax.js\"></script>");

            sb.Append("<span id=\"spnCaptchaIncorrect\" style=\"color:Red;display:none;\">");
            sb.AppendLine("The captcha text was not valid. Please try again.");
            sb.Append("</span>");

            sb.Append("<div id=\"recaptcha_placeholder\"></div>");

            sb.Append("<script type=\"text/javascript\">");
            sb.AppendLine("function showRecaptcha() {");
            sb.AppendFormat("Recaptcha.create('{0}', 'recaptcha_placeholder', {{", this.publicKey);
            sb.AppendLine();
            sb.AppendFormat("theme: '{0}',", this.Theme);
            sb.AppendLine();
            sb.AppendFormat("lang: '{0}',", this.Language);
            sb.AppendLine();
            sb.AppendFormat("tabindex: {0}", this.TabIndex);
            sb.AppendLine();
            sb.AppendLine("})");
            sb.AppendLine("}");

            sb.AppendLine("var rc_oldonload = window.onload;");
            sb.AppendLine("if (typeof window.onload != 'function') {");
            sb.AppendLine("window.onload = showRecaptcha;");
            sb.AppendLine("}");
            sb.AppendLine("else {");
            sb.AppendLine("window.onload = function() {");
            sb.AppendLine("rc_oldonload();");
            sb.AppendLine("showRecaptcha();");
            sb.AppendLine("}");
            sb.AppendLine("}");

            sb.Append("</script>");

            return sb.ToString();
        }

        #endregion
    }
}
