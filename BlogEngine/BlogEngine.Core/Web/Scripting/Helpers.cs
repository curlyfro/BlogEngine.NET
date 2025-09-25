using System;
using System.Text;
using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace BlogEngine.Core.Web.Scripting
{
    /// <summary>
    /// Helper methods for script manipulations
    /// </summary>
    public class Helpers
    {
        /// <summary>
        /// Add stylesheet to page header
        /// </summary>
        /// <param name="page">Page</param>
        /// <param name="lnk">Href link</param>
        public static void AddStyle(Microsoft.AspNetCore.Http.HttpContext httpContext, string lnk)
        {
            // This is a placeholder implementation
            // The actual implementation will depend on how you want to handle adding styles in ASP.NET Core
            // For now, we'll just log or store the style information
            Console.WriteLine($"Adding style: {lnk}");
        }
        /// <summary>
        /// Add generic lit to the page
        /// </summary>
        /// <param name="page">Page</param>
        /// <param name="type">Type</param>
        /// <param name="relation">Relation</param>
        /// <param name="title">Title</param>
        /// <param name="href">Url</param>
        public static void AddGenericLink(Microsoft.AspNetCore.Http.HttpContext httpContext, string type, string relation, string title, string href)
        {
            // This is a placeholder implementation
            // The actual implementation will depend on how you want to handle adding links in ASP.NET Core
            var tp = string.IsNullOrEmpty(type) ? "" : $"type=\"{type}\" ";
            const string tag = "\n<link {0}rel=\"{1}\" title=\"{2}\" href=\"{3}\" />";
            Console.WriteLine(string.Format(tag, tp, relation, title, href));
        }
        /// <summary>
        /// Add javascript to page
        /// </summary>
        /// <param name="page">Page</param>
        /// <param name="src">Source</param>
        /// <param name="top">If add to page header</param>
        /// <param name="defer">Defer</param>
        /// <param name="asnc">Async</param>
        /// <param name="indx">Index to insert script at</param>
        public static void AddScript(Microsoft.AspNetCore.Http.HttpContext httpContext, string src, bool top = true, bool defer = false, bool asnc = false, int indx = 0)
        {
            // This is a placeholder implementation
            // The actual implementation will depend on how you want to handle adding scripts in ASP.NET Core
            var d = defer ? " defer=\"defer\"" : "";
            var a = asnc ? " async=\"async\"" : "";
            var t = "\n<script type=\"text/javascript\" src=\"{0}\"{1}{2}></script>";
            t = string.Format(t, src, d, a);

            Console.WriteLine($"Adding script: {t}, Position: {(top ? "top" : "bottom")}");
        }
        /// <summary>
        /// Format inline script
        /// </summary>
        /// <param name="script">JavaScript code</param>
        /// <returns>Formatted script</returns>
        public static string FormatInlineScript(string script)
        {
            var sb = new StringBuilder();

            sb.Append("\n<script type=\"text/javascript\"> \n");
            sb.Append("//<![CDATA[ \n");
            sb.Append(script).Append(" \n");
            sb.Append("//]]> \n");
            sb.Append("</script> \n");

            return sb.ToString();
        }

        #region BlogBasePage helpers

        /// <summary>
        /// Adds code to the HTML head section.
        /// </summary>
        public static void AddCustomCodeToHead(Microsoft.AspNetCore.Http.HttpContext httpContext)
        {
            if (string.IsNullOrEmpty(BlogSettings.Instance.HtmlHeader))
                return;

            var code = string.Format(
                CultureInfo.InvariantCulture,
                "{0}<!-- Start custom code -->{0}{1}{0}<!-- End custom code -->{0}",
                Environment.NewLine,
                BlogSettings.Instance.HtmlHeader);

            // This is a placeholder implementation
            // The actual implementation will depend on how you want to handle adding custom code in ASP.NET Core
            Console.WriteLine($"Adding custom code to head: {code}");
        }

        /// <summary>
        /// Adds a JavaScript to the bottom of the page at runtime.
        /// </summary>
        /// <remarks>
        /// You must add the script tags to the BlogSettings.Instance.TrackingScript.
        /// </remarks>
        public static void AddTrackingScript(Microsoft.AspNetCore.Http.HttpContext httpContext)
        {
            var sb = new StringBuilder();

            if (BlogSettings.Instance.CommentProvider == BlogSettings.CommentsBy.Disqus && BlogSettings.Instance.IsCommentsEnabled)
            {
                sb.Append("<script type=\"text/javascript\"> \n");
                sb.Append("//<![CDATA[ \n");
                sb.Append("(function() { ");
                sb.Append("var links = document.getElementsByTagName('a'); ");
                sb.Append("var query = '?'; ");
                sb.Append("for(var i = 0; i < links.length; i++) { ");
                sb.Append("if(links[i].href.indexOf('#comment') >= 0) { ");
                sb.Append("query += 'url' + i + '=' + encodeURIComponent(links[i].href) + '&'; ");
                sb.Append("}}");
                sb.Append("document.write('<script charset=\"utf-8\" type=\"text/javascript\" src=\"" + httpContext.Request.Scheme + "://disqus.com/forums/");
                sb.Append(BlogSettings.Instance.DisqusWebsiteName);
                sb.Append("/get_num_replies.js' + query + '\"></' + 'script>'); ");
                sb.Append("})(); \n");
                sb.Append("//]]> \n");
                sb.Append("</script> \n");
            }

            if (!string.IsNullOrEmpty(BlogSettings.Instance.TrackingScript))
            {
                sb.Append(BlogSettings.Instance.TrackingScript);
            }

            var s = sb.ToString();
            if (!string.IsNullOrEmpty(s))
            {
                // This is a placeholder implementation
                // The actual implementation will depend on how you want to handle adding tracking scripts in ASP.NET Core
                Console.WriteLine($"Adding tracking script: {s}");
            }
        }

        #endregion
    }
}
