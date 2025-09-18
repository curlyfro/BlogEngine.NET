using System;
using System.Linq;
using System.Web;
using Microsoft.AspNetCore.Http;
using HttpContext = System.Web.HttpContext;
using System.Text;
using System.Xml.Linq;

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
                XElement ul = BindPages();
                return ul.ToString();
            }
        }

        #endregion

        private XElement BindPages()
        {
            // recursively get all children of the root page
            XElement ul = GetChildren(Guid.Empty);

            // items that will be appended to the end of menu list
            AddMenuItem(ul, Contact, Utils.RelativeWebRoot + "contact.aspx");

            if (Security.IsAuthenticated)
            {
                AddMenuItem(ul, Logoff, Utils.RelativeWebRoot + "Account/login.aspx?logoff");
            }
            else
            {
                AddMenuItem(ul, Logon, Utils.RelativeWebRoot + "Account/login.aspx");
            }

            return ul;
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

        XElement GetChildren(Guid parentId)
        {
            XElement ul = new XElement("ul");

            if (!_ulIdSet)
            {
                ul.SetAttributeValue("id", "menu-topmenu");
                ul.SetAttributeValue("class", "menu");
                _ulIdSet = true;

                AddMenuItem(ul, Home, Utils.RelativeWebRoot + "default.aspx");
                AddMenuItem(ul, Archive, Utils.RelativeWebRoot + "archive.aspx");
            }

            foreach (BlogEngine.Core.Page page in BlogEngine.Core.Page.Pages)
            {
                if (page.ShowInList && page.IsPublished)
                {
                    if (page.Parent == parentId)
                    {
                        XElement li = new XElement("li");
                        string pageName = HttpUtility.UrlEncode(GetPageName(page.RelativeLink.ToString().ToLower()));

                        XElement anc = new XElement("a");
                        anc.SetAttributeValue("href", page.RelativeLink.ToString());
                        anc.Value = page.Title;
                        anc.SetAttributeValue("title", page.Description);

                        if (pageName == _curPage)
                        {
                            anc.SetAttributeValue("class", "current");
                        }

                        li.Add(anc);

                        if (HasChildren(page.Id))
                        {
                            XElement subUl = GetChildren(page.Id);
                            li.Add(subUl);
                        }
                        ul.Add(li);
                    }
                }
            }

            return ul;
        }

        private void AddMenuItem(XElement ul, string pageName, string pageUrl)
        {
            XElement li = new XElement("li");
            XElement anc = new XElement("a");

            anc.SetAttributeValue("href", pageUrl);
            anc.Value = pageName;
            anc.SetAttributeValue("title", pageName);

            if (GetPageName(pageUrl).ToLower() == _curPage.ToLower())
            {
                anc.SetAttributeValue("class", "current");
            }

            li.Add(anc);
            ul.Add(li);
        }

        static string GetPageName(string requestPath)
        {
            if (requestPath.IndexOf('?') != -1)
                requestPath = requestPath.Substring(0, requestPath.IndexOf('?'));
            return requestPath.Remove(0, requestPath.LastIndexOf("/") + 1).ToLower();
        }
    }
}
