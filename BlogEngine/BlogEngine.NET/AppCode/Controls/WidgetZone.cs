using BlogEngine.Core;
using BlogEngine.Core.DataStore;
using System;
using System.Text;
using System.Xml;

namespace App_Code.Controls
{
    /// <summary>
    /// The widget zone.
    /// </summary>
    public class WidgetZone
    {
        #region Constants and Fields

        private string zoneName = "be_WIDGET_ZONE";
        static WidgetZone() { }

        #endregion

        #region Properties

        /// <summary>
        ///     Gets or sets the name of the data-container used by this instance
        /// </summary>
        public string ZoneName
        {
            get
            {
                return zoneName;
            }

            set
            {
                zoneName = Utils.RemoveIllegalCharacters(value);
            }
        }

        private XmlDocument XmlDocument
        {
            get
            {
                // look up the document by zone name
                return Blog.CurrentInstance.Cache[ZoneName] == null ? null : (XmlDocument)Blog.CurrentInstance.Cache[ZoneName];
            }
        }

        #endregion

        #region Methods

        /// <summary>
        /// Renders the widget zone as an HTML string.
        /// </summary>
        /// <returns>The rendered HTML.</returns>
        public string Render()
        {
            // Ensure XML is loaded into cache
            if (XmlDocument == null)
            {
                var doc = RetrieveXml(ZoneName);
                if (doc != null)
                {
                    Blog.CurrentInstance.Cache[ZoneName] = doc;
                }
            }

            var sb = new StringBuilder();
            sb.AppendFormat("<div id=\"widgetzone_{0}\" class=\"widgetzone\">", zoneName);

            XmlNodeList zone = null;
            if (XmlDocument != null)
            {
                zone = XmlDocument.SelectNodes("//widget");
            }

            if (zone != null)
            {
                foreach (XmlNode widget in zone)
                {
                    var fileName = string.Format("{0}Custom/Widgets/{1}/widget.cshtml",
                        Utils.ApplicationRelativeWebRoot,
                        widget.InnerText);
                    try
                    {
                        var model = new { Id = widget.Attributes["id"].Value, Name = widget.InnerText, Title = widget.Attributes["title"].Value };
                        var rendered = RazorHelpers.ParseRazor(fileName, model);
                        if (!string.IsNullOrEmpty(rendered))
                        {
                            sb.Append(rendered);
                        }
                    }
                    catch (Exception ex)
                    {
                        sb.AppendFormat("<p style=\"color:red\">Widget {0} not found, check log for details.</p>", widget.InnerText);
                        Utils.Log("WidgetZone.Render", ex);
                    }
                }
            }

            sb.Append("</div>");
            return sb.ToString();
        }

        private static XmlDocument RetrieveXml(string zoneName)
        {
            var ws = new WidgetSettings(zoneName) { SettingsBehavior = new XmlDocumentBehavior() };
            var doc = (XmlDocument)ws.GetSettings();
            return doc;
        }

        #endregion
    }
}
