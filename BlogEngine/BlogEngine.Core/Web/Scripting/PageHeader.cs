using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web;

namespace BlogEngine.Core.Web.Scripting
{
    // [PORT-TODO: System.Web.UI.Page, LiteralControl, Literal, DataBoundLiteralControl, HtmlLink, Control, page.Header.Controls do not exist in ASP.NET Core. This class managed page header injection for Web Forms. In ASP.NET Core, use Razor layout sections or tag helpers instead.]

    /// <summary>
    /// Class to process links dynamically injected into page header — partially stubbed for ASP.NET Core.
    /// </summary>
    public class PageHeader
    {
        List<string> HeaderLinks = new List<string>();

        /// <summary>
        /// Add link to collection
        /// </summary>
        public void AddLink(string type, string rel, string title, string href)
        {
            string linkHtml;
            if (!string.IsNullOrEmpty(type))
            {
                linkHtml = string.Format("\n\t<link type=\"{0}\" rel=\"{1}\" title=\"{2}\" href=\"{3}\" />", type, rel, title, href);
            }
            else
            {
                linkHtml = string.Format("\n\t<link rel=\"{0}\" title=\"{1}\" href=\"{2}\" />", rel, title, href);
            }

            if (!HeaderLinks.Contains(linkHtml))
            {
                HeaderLinks.Add(linkHtml);
            }
        }

        /// <summary>
        /// Render links — no-op in ASP.NET Core (Page.Header.Controls not available).
        /// </summary>
        // [PORT-TODO: System.Web.UI.Page.Header.Controls not available. Use Razor layout sections.]
        public void Render(object page)
        {
            // In ASP.NET Core, header links should be rendered via layout/partial views.
        }

        /// <summary>
        /// Gets the collected header link HTML strings.
        /// </summary>
        public List<string> GetHeaderLinkHtml()
        {
            var result = new List<string>();
            result.AddRange(HeaderLinks);
            result.AddRange(GetStyleHtml());
            result.AddRange(GetScriptHtml());
            return result;
        }

        #region Private Methods

        List<string> GetStyleHtml()
        {
            var headerStyles = new List<string>();
            var tmpl = "\n\t<link href=\"{0}\" rel=\"stylesheet\" type=\"text/css\" />";

            foreach (var f in GetFiles($"{Utils.ApplicationRelativeWebRoot}Content/Auto"))
            {
                var href = $"{Utils.ApplicationRelativeWebRoot}Content/Auto/{f}";
                headerStyles.Add(string.Format(tmpl, href));
            }
            return headerStyles;
        }

        List<string> GetScriptHtml()
        {
            var headerScripts = new List<string>();
            var tmpl = "\n\t<script type=\"text/javascript\" src=\"{0}\"></script>";
            var lang = BlogSettings.Instance.Language;

            if (BlogSettings.Instance.Culture.ToLower() != "auto")
                lang = BlogSettings.Instance.Culture;

            var rsrc = HttpHandlers.ResourceHandler.GetScriptPath(new CultureInfo(lang));
            headerScripts.Add(string.Format(tmpl, rsrc));

            foreach (var f in GetFiles($"{Utils.ApplicationRelativeWebRoot}Scripts/Auto"))
            {
                var href = $"{Utils.ApplicationRelativeWebRoot}Scripts/Auto/{f}";
                headerScripts.Add(string.Format(tmpl, href));
            }
            return headerScripts;
        }

        static List<string> GetFiles(string url)
        {
            List<string> files = new List<string>();
            string path = HttpContext.Current.Server.MapPath(url);

            var folder = new DirectoryInfo(path);
            if (folder.Exists)
            {
                foreach (var file in folder.GetFiles())
                {
                    files.Add(file.Name);
                }
            }
            return files;
        }

        #endregion
    }
}
