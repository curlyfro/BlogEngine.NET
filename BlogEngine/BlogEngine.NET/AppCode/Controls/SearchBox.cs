// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Includes a reference to a JavaScript.
//   <remarks>
//   This control is needed in order to let the src
//   attribute of the script tage be relative to the root.
//   </remarks>
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace App_Code.Controls
{
    using System.Net;
    using System.Text;

    using BlogEngine.Core;
    using Microsoft.AspNetCore.Http;

    /// <summary>
    /// Includes a reference to a JavaScript.
    ///     <remarks>
    /// This control is needed in order to let the src
    ///         attribute of the script tage be relative to the root.
    ///     </remarks>
    /// </summary>
    public class SearchBox
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SearchBox(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        #region Public Methods

        /// <summary>
        /// Renders the control as HTML string.
        /// </summary>
        /// <returns>The rendered HTML.</returns>
        public string RenderControl()
        {
            return this.BuildHtml();
        }

        #endregion

        #region Methods

        /// <summary>
        /// The build html.
        /// </summary>
        private string BuildHtml()
        {
            var request = _httpContextAccessor.HttpContext?.Request;
            string qValue = request?.Query["q"];
            string commentValue = request?.Query["comment"];

            var text = qValue != null
                           ? WebUtility.HtmlEncode(qValue)
                           : BlogSettings.Instance.SearchDefaultText;
            var sb = new StringBuilder();
            sb.AppendLine("<div id=\"searchbox\">");
            sb.Append("<label for=\"searchfield\" style=\"display:none\">Search</label>");
            sb.AppendFormat(
                "<input type=\"text\" value=\"{0}\" id=\"searchfield\" onkeypress=\"if(event.keyCode==13) return BlogEngine.search('{1}','searchfield')\" onfocus=\"BlogEngine.searchClear('{2}','searchfield')\" onblur=\"BlogEngine.searchClear('{2}','searchfield')\" />",
                text,
                Utils.RelativeWebRoot,
                text.Replace("'", "\\'"));
            sb.AppendFormat(
                "<input type=\"button\" value=\"{0}\" id=\"searchbutton\" onclick=\"BlogEngine.search('{1}','searchfield');\" onkeypress=\"BlogEngine.search('{1}','searchfield');\" />",
                BlogSettings.Instance.SearchButtonText,
                Utils.RelativeWebRoot);

            if (BlogSettings.Instance.EnableCommentSearch && BlogSettings.Instance.ShowIncludeCommentsOption)
            {
                var check = commentValue != null ? "checked=\"checked\"" : string.Empty;
                sb.AppendFormat("<div id=\"search-include-comments\"><input type=\"checkbox\" id=\"searchcomments\" {0} />", check);
                if (!string.IsNullOrEmpty(BlogSettings.Instance.SearchCommentLabelText))
                {
                    sb.AppendFormat(
                        "<label for=\"searchcomments\">{0}</label></div>", BlogSettings.Instance.SearchCommentLabelText);
                }
            }

            sb.AppendLine("</div>");
            return sb.ToString();
        }

        #endregion
    }
}
