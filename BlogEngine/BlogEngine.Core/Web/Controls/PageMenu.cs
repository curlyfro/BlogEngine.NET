using System;
using System.Linq;
using System.Text;
using System.Web;

namespace BlogEngine.Core.Web.Controls
{
    // [PORT-TODO: System.Web.UI.HtmlControls (HtmlGenericControl, HtmlAnchor) and HtmlTextWriter do not exist in ASP.NET Core. Rewritten to generate HTML as strings instead of using Web Forms control tree.]

    /// <summary>
    /// The PageMenu class — rewritten without System.Web.UI controls.
    /// </summary>
    public class PageMenu
    {
        #region Properties

        private bool _ulIdSet = false;
        string _curPage = HttpUtility.UrlEncode(GetPageName(HttpContext.Current.Request.RawUrl.ToLower()));

        /// <summary>
        /// Home label.
        /// </summary>
        public string Home { get; set; }

        /// <summary>
        /// Contact label.
        /// </summary>
        public string Contact { get; set; }

        /// <summary>
        /// Archive label.
        /// </summary>
        public string Archive { get; set; }

        /// <summary>
        /// Logon label.
        /// </summary>
        public string Logon { get; set; }

        /// <summary>
        /// Logoff label.
        /// </summary>
        public string Logoff { get; set; }

        /// <summary>
        /// The HTML for the control to display on the page.
        /// </summary>
        public string Html
        {
            get
            {
                return BindPages();
            }
        }

        #endregion

        private string BindPages()
        {
            var sb = new StringBuilder();
            GetChildren(sb, Guid.Empty);

            // items that will be appended to the end of menu list
            AddMenuItem(sb, Contact, Utils.RelativeWebRoot + "contact.aspx");

            if (Security.IsAuthenticated)
            {
                AddMenuItem(sb, Logoff, Utils.RelativeWebRoot + "Account/login.aspx?logoff");
            }
            else
            {
                AddMenuItem(sb, Logon, Utils.RelativeWebRoot + "Account/login.aspx");
            }

            sb.Append("</ul>");
            return sb.ToString();
        }

        bool HasChildren(Guid pageId)
        {
            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages.OrderBy(page => page.SortOrder))
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == pageId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void GetChildren(StringBuilder sb, Guid parentId)
        {
            if (!_ulIdSet)
            {
                sb.Append("<ul id=\"menu-topmenu\" class=\"menu\">");
                _ulIdSet = true;

                AddMenuItem(sb, Home, Utils.RelativeWebRoot + "default.aspx");
                AddMenuItem(sb, Archive, Utils.RelativeWebRoot + "archive.aspx");
            }
            else
            {
                sb.Append("<ul>");
            }

            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages)
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == parentId)
                    {
                        string pageName = HttpUtility.UrlEncode(GetPageName(page.RelativeLink.ToString().ToLower()));
                        string cssClass = pageName == _curPage ? " class=\"current\"" : "";

                        sb.AppendFormat("<li><a href=\"{0}\" title=\"{1}\"{2}>{3}</a>",
                            page.RelativeLink, 
                            System.Net.WebUtility.HtmlEncode(page.Description ?? ""),
                            cssClass,
                            System.Net.WebUtility.HtmlEncode(page.Title));

                        if (HasChildren(page.Id))
                        {
                            GetChildren(sb, page.Id);
                            sb.Append("</ul>");
                        }

                        sb.Append("</li>");
                    }
                }
            }
        }

        private void AddMenuItem(StringBuilder sb, string pageName, string pageUrl)
        {
            string cssClass = GetPageName(pageUrl).ToLower() == _curPage.ToLower() ? " class=\"current\"" : "";
            sb.AppendFormat("<li><a href=\"{0}\" title=\"{1}\"{2}>{3}</a></li>",
                pageUrl,
                System.Net.WebUtility.HtmlEncode(pageName ?? ""),
                cssClass,
                System.Net.WebUtility.HtmlEncode(pageName ?? ""));
        }

        static string GetPageName(string requestPath)
        {
            if (requestPath.IndexOf('?') != -1)
                requestPath = requestPath.Substring(0, requestPath.IndexOf('?'));
            return requestPath.Remove(0, requestPath.LastIndexOf("/") + 1).ToLower();
        }
    }
}
