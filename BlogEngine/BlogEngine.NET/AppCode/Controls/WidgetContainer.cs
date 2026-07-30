// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Themeable class for displaying WidgetBase derived controls.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace App_Code.Controls
{
    using System;
    using System.IO;
    using System.Text;
    using System.Threading;
    using BlogEngine.Core;

    using Resources;

    /// <summary>
    /// Themeable class for displaying WidgetBase derived controls.
    /// </summary>
    /// <remarks>
    /// WidgetContainer is meant to be the themeable parent class of any control that derives from WidgetBase. This way a theme can automatically
    /// apply some basic styling to the way widgets are displayed without having to edit each one or edit the WidgetBase class to change the
    /// rendered output.
    /// </remarks>
    public abstract class WidgetContainer
    {
        #region "Properties"

        /// <summary>
        /// Gets or sets the ID of this container.
        /// </summary>
        public string ID { get; set; }

        /// <summary>
        /// Gets or sets the Widget this WidgetContainer holds.
        /// </summary>
        public WidgetBase Widget
        {
            get;
            set;
        }

        /// <summary>
        /// Gets or sets whether this container is visible.
        /// </summary>
        public bool Visible { get; set; } = true;

        /// <summary>
        /// Gets a string representing the rendered html for administrative control of this WidgetContainer's child Widget.
        /// </summary>
        public string AdminLinks
        {
            get
            {
                if (Security.IsAuthorizedTo(Rights.ManageWidgets))
                {
                    if (this.Widget != null)
                    {
                        var sb = new StringBuilder();

                        var widgetId = this.Widget.WidgetId;

                        sb.AppendFormat("<a class=\"delete\" href=\"#\" onclick=\"BlogEngine.widgetAdmin.removeWidget('{0}');return false\" title=\"{1} widget\"><span class=\"widgetImg imgDelete\">&nbsp;</span></a>", widgetId, labels.delete);
                        sb.AppendFormat("<a class=\"edit\" href=\"#\" onclick=\"BlogEngine.widgetAdmin.editWidget('{0}', '{1}');return false\" title=\"{2} widget\"><span class=\"widgetImg imgEdit\">&nbsp;</span></a>", this.Widget.Name, widgetId, labels.edit);
                        sb.AppendFormat("<a class=\"move\" href=\"#\" onclick=\"BlogEngine.widgetAdmin.initiateMoveWidget('{0}');return false\" title=\"{1} widget\"><span class=\"widgetImg imgMove\">&nbsp;</span></a>", widgetId, labels.move);

                        return sb.ToString();
                    }
                }

                return String.Empty;
            }
        }

        #endregion

        /// <summary>
        /// Renders the widget container as an HTML string.
        /// </summary>
        /// <returns>The rendered HTML.</returns>
        public virtual string Render()
        {
            // Hide the container if the Widget is null
            if (this.Widget == null)
            {
                return string.Empty;
            }

            this.Visible = true;
            return string.Empty;
        }

        /// <summary>
        /// The container will be processed when invoked, rather than waiting
        /// for the Load event to occur.
        /// </summary>
        public virtual void RenderContainer() { }

        /// <summary>
        /// Returns the virtual path of where a theme's widget container would expect to be located.
        /// </summary>
        /// <param name="existenceCheck">
        /// When true, the path to the theme folder to check for the WidgetContainer existence
        /// is returned.  When false, the path to the control that will be loaded is returned.
        /// If it's a Razor theme, the path will be RazorHost instead of the actual theme folder
        /// name.
        /// </param>
        /// <returns>The virtual path.</returns>
        public static string GetThemeWidgetContainerVirtualPath(bool existenceCheck)
        {
            if (existenceCheck)
            {
                // if it's a Razor theme, check if WidgetContainer.cshtml exists.
                string filename = BlogSettings.Instance.IsRazorTheme ? "WidgetContainer.cshtml" : "WidgetContainer.ascx";
                return $"~/Custom/Themes/{BlogSettings.Instance.Theme}/{filename}";
            }
            else
            {
                // when existenceCheck == false, the actual file that will be loaded needs to be
                // returned.  if it's a Razor theme, we will load WidgetContainer.ascx in the
                // RazorHost folder.  we assume that the RazorHost folder contains WidgetContainer.ascx.
                return $"~/Custom/Themes/{BlogSettings.Instance.GetThemeWithAdjustments(null)}/WidgetContainer.ascx";
            }
        }

        /// <summary>
        /// Returns the file path of where a theme's widget container would expect to be located.
        /// </summary>
        public static string GetThemeWidgetContainerFilePath(bool existenceCheck)
        {
            var virtualPath = GetThemeWidgetContainerVirtualPath(existenceCheck);
            // Strip leading ~/ and resolve to physical path
            var relativePath = virtualPath.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(Directory.GetCurrentDirectory(), relativePath);
        }

        /// <summary>
        /// Returns whether the theme contains a widget container file.
        /// </summary>
        public static bool DoesThemeWidgetContainerExist(bool existenceCheck)
        {
            // This is for compatibility with older themes that do not have a WidgetContainer control.
            return File.Exists(GetThemeWidgetContainerFilePath(existenceCheck));
        }

        /// <summary>
        /// Loads the widget container and adds the Widget to the widget container.
        /// In ASP.NET Core, always uses the DefaultWidgetContainer since Page.LoadControl is not available.
        /// </summary>
        public static WidgetContainer GetWidgetContainer(
            WidgetBase widgetControl, bool widgetContainerExists,
            string widgetContainerVirtualPath)
        {
            // [PORT-TODO: Page.LoadControl is not available in ASP.NET Core. Always using DefaultWidgetContainer. Custom theme WidgetContainer.ascx files need to be reimplemented as Razor components or partial views.]
            var widgetContainer = new DefaultWidgetContainer();

            widgetContainer.ID = "widgetContainer" + widgetControl.WidgetId;
            widgetContainer.Widget = widgetControl;

            return widgetContainer;
        }

        /// <summary>
        /// Loads the widget container and adds the Widget to the widget container.
        /// </summary>
        public static WidgetContainer GetWidgetContainer(
            WidgetBase widgetControl)
        {
            return GetWidgetContainer(widgetControl, DoesThemeWidgetContainerExist(true), GetThemeWidgetContainerVirtualPath(false));
        }
    }

    /// <summary>
    /// Default implementation of WidgetContainer that provides backwards compatibility with themes that do not have
    /// their own WidgetContainer user control.
    /// </summary>
    internal sealed class DefaultWidgetContainer : WidgetContainer
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultWidgetContainer"/> class.
        /// </summary>
        internal DefaultWidgetContainer()
        {
        }

        /// <summary>
        /// Renders the widget container as an HTML string.
        /// </summary>
        /// <returns>The rendered HTML.</returns>
        public override string Render()
        {
            if (this.Widget == null)
            {
                throw new NullReferenceException("WidgetContainer requires its Widget property be set to a valid WidgetBase derived control");
            }

            var widgetName = this.Widget.Name;
            var widgetId = this.Widget.WidgetId;

            if (string.IsNullOrEmpty(this.Widget.Name))
            {
                throw new NullReferenceException("Name must be set on a widget");
            }

            var sb = new StringBuilder();

            sb.AppendFormat("<div class=\"widget {0}\" id=\"widget{1}\">", widgetName.Replace(" ", string.Empty).ToLowerInvariant(), widgetId);
            sb.Append(this.AdminLinks);
            if (this.Widget.ShowTitle)
            {
                sb.AppendFormat("<h4>{0}</h4>", this.Widget.Title);
            }

            sb.Append("<div class=\"content\">");

            // Render the widget's content
            sb.Append(this.Widget.Render());

            sb.Append("</div>");
            sb.Append("</div>");

            return sb.ToString();
        }
    }
}
