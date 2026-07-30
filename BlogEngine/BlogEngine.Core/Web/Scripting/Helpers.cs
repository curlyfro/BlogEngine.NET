using System;
using System.Text;
using System.Globalization;

namespace BlogEngine.Core.Web.Scripting
{
    // [PORT-TODO: System.Web.UI.Page, LiteralControl, page.Header.Controls, and page.ClientScript do not exist in ASP.NET Core. These helpers were used to inject scripts/styles into Web Forms pages. In ASP.NET Core, use tag helpers, _Layout.cshtml sections, or middleware instead.]

    /// <summary>
    /// Helper methods for script manipulations — STUBBED for ASP.NET Core.
    /// Previously used System.Web.UI.Page to inject scripts and styles into Web Forms pages.
    /// </summary>
    public class Helpers
    {
        /// <summary>
        /// Add stylesheet to page header — no-op in ASP.NET Core.
        /// </summary>
        public static void AddStyle(object page, string lnk)
        {
            // [PORT-TODO: System.Web.UI.Page not available. Use Razor layout sections or tag helpers.]
        }

        /// <summary>
        /// Add generic link to the page — no-op in ASP.NET Core.
        /// </summary>
        public static void AddGenericLink(object page, string type, string relation, string title, string href)
        {
            // [PORT-TODO: System.Web.UI.Page not available. Use Razor layout sections or tag helpers.]
        }

        /// <summary>
        /// Add javascript to page — no-op in ASP.NET Core.
        /// </summary>
        public static void AddScript(object page, string src, bool top = true, bool defer = false, bool asnc = false, int indx = 0)
        {
            // [PORT-TODO: System.Web.UI.Page not available. Use Razor layout sections or tag helpers.]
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
        /// Adds code to the HTML head section — no-op in ASP.NET Core.
        /// </summary>
        public static void AddCustomCodeToHead(object page)
        {
            // [PORT-TODO: System.Web.UI.Page not available. Use Razor layout sections.]
        }

        /// <summary>
        /// Adds a JavaScript to the bottom of the page at runtime — no-op in ASP.NET Core.
        /// </summary>
        public static void AddTrackingScript(object page)
        {
            // [PORT-TODO: System.Web.UI.Page not available. Use Razor layout sections.]
        }

        #endregion
    }
}
