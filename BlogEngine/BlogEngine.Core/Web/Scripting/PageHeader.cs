using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Html;

namespace BlogEngine.Core.Web.Scripting
{
    /// <summary>
    /// Class to process links dynamically injected into page header
    /// </summary>
    public class PageHeader
    {
        List<string> HeaderLinks = new List<string>();

        /// <summary>
        /// Add link to collection
        /// </summary>
        /// <param name="type">Type</param>
        /// <param name="rel">Relation</param>
        /// <param name="title">Title</param>
        /// <param name="href">Href</param>
        public void AddLink(string type, string rel, string title, string href)
        {
            string linkText;
            var ptrn = "\n\t<link rel=\"{0}\" title=\"{1}\" href=\"{2}\" />";
            if (!string.IsNullOrEmpty(type))
            {
                ptrn = "\n\t<link type=\"{0}\" rel=\"{1}\" title=\"{2}\" href=\"{3}\" />";
                linkText = string.Format(ptrn, type, rel, title, href);
            }
            else
            {
                linkText = string.Format(ptrn, rel, title, href);
            }
            if (!HeaderLinks.Contains(linkText))
            {
                HeaderLinks.Add(linkText);
            }
        }

        /// <summary>
        /// Render links by adding them to the page header
        /// </summary>
        /// <param name="page">Base page</param>
        public void Render(object page)
        {
            // This method needs to be reimplemented for ASP.NET Core
            // In .NET 8.0, page headers are handled differently
            // This is a placeholder implementation
        }

        #region Private Methods

        List<string> GetStyles()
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

        List<string> GetScripts()
        {
            var headerScripts = new List<string>();
            var tmpl = "\n\t<script type=\"text/javascript\" src=\"{0}\"></script>";
            var lang = BlogSettings.Instance.Language;

            // if specific culture set in blog settings, use it instead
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
            string path = System.Web.HttpContext.Current.Server.MapPath(url);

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

        static int GetIndex(object page)
        {
            // This method needs to be reimplemented for ASP.NET Core
            // Placeholder implementation that returns a default value
            return 0;
        }

        #endregion
    }
}
