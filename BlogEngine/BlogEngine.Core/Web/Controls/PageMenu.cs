using System;
using System.Linq;
using System.Web;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SystemWebAdapters;

namespace BlogEngine.Core.Web.Controls
{
    /// <summary>
    /// The PageMenu class.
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
            // recursively get all children of the root page
            StringBuilder html = new StringBuilder();
            html.Append(GetChildren(Guid.Empty));

            return html.ToString();
        }

        bool HasChildren(Guid pageId)
        {
            bool returnValue = false;

            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages.OrderBy(page => page.SortOrder))
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == pageId)
                    {
                        returnValue = true;
                        break;
                    }
                }
            }

            return returnValue;
        }

        string GetChildren(Guid parentId)
        {
            StringBuilder html = new StringBuilder();

            if (!_ulIdSet)
            {
                html.AppendLine("<ul id=\"menu-topmenu\" class=\"menu\">");
                _ulIdSet = true;

                // Add Home and Archive links
                html.AppendLine($"<li><a href=\"{Utils.RelativeWebRoot}default.aspx\" title=\"{Home}\">{Home}</a></li>");
                html.AppendLine($"<li><a href=\"{Utils.RelativeWebRoot}archive.aspx\" title=\"{Archive}\">{Archive}</a></li>");
            }
            else
            {
                html.AppendLine("<ul>");
            }

            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages)
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == parentId)
                    {
                        string pageName = HttpUtility.UrlEncode(GetPageName(page.RelativeLink.ToString().ToLower()));
                        string currentClass = pageName == _curPage ? " class=\"current\"" : "";

                        html.AppendLine("<li>");
                        html.AppendLine($"<a href=\"{page.RelativeLink}\" title=\"{page.Description}\"{currentClass}>{page.Title}</a>");

                        if (HasChildren(page.Id))
                        {
                            html.Append(GetChildren(page.Id));
                        }

                        html.AppendLine("</li>");
                    }
                }
            }

            // Add Contact and Login/Logout links to the first level menu
            if (parentId == Guid.Empty)
            {
                html.AppendLine($"<li><a href=\"{Utils.RelativeWebRoot}contact.aspx\" title=\"{Contact}\">{Contact}</a></li>");

                if (Security.IsAuthenticated)
                {
                    html.AppendLine($"<li><a href=\"{Utils.RelativeWebRoot}Account/login.aspx?logoff\" title=\"{Logoff}\">{Logoff}</a></li>");
                }
                else
                {
                    html.AppendLine($"<li><a href=\"{Utils.RelativeWebRoot}Account/login.aspx\" title=\"{Logon}\">{Logon}</a></li>");
                }
            }

            html.AppendLine("</ul>");
            return html.ToString();
        }

        private string AddMenuItem(string pageName, string pageUrl)
        {
            string currentClass = GetPageName(pageUrl).ToLower() == _curPage.ToLower() ? " class=\"current\"" : "";
            return $"<li><a href=\"{pageUrl}\" title=\"{pageName}\"{currentClass}>{pageName}</a></li>";
        }

        static string GetPageName(string requestPath)
        {
            if (requestPath.IndexOf('?') != -1)
                requestPath = requestPath.Substring(0, requestPath.IndexOf('?'));
            return requestPath.Remove(0, requestPath.LastIndexOf("/") + 1).ToLower();
        }
    }
}
