// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Builds nested page list.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace App_Code.Controls
{
    using System;
    using BlogEngine.Core;

    /// <summary>
    /// Summary description for PageMenu
    /// </summary>
    public class PageMenu
    {
        public string RenderControl()
        {
            var menu = new BlogEngine.Core.Web.Controls.PageMenu();

            menu.Home = Resources.labels.home;
            menu.Contact = Resources.labels.contact;
            menu.Archive = Resources.labels.archive;
            menu.Logon = Resources.labels.login;
            menu.Logoff = Resources.labels.logoff;

            return menu.Html + Environment.NewLine;
        }
    }
}
