using BlogEngine.Core;
using BlogEngine.Core.DataStore;
using System;
using System.Xml;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace App_Code.Controls
{
    /// <summary>
    /// The widget zone.
    /// </summary>
    public class WidgetZone : ComponentBase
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

        protected override void OnInitialized()
        {
            if (XmlDocument == null)
            {
                var doc = RetrieveXml(ZoneName);
                if (doc != null)
                {
                    Blog.CurrentInstance.Cache[ZoneName] = doc;
                }
            }
            // No base call needed
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);

            XmlNodeList zone = null;
            if (XmlDocument != null)
            {
                zone = XmlDocument.SelectNodes("//widget");
            }
            if (zone == null)
            {
                return;
            }
            foreach (XmlNode widget in zone)
            {
                var fileName = string.Format("{0}Custom/Widgets/{1}/widget.cshtml",
                    Utils.ApplicationRelativeWebRoot,
                    widget.InnerText);
                try
                {
                    var model = new { Id = widget.Attributes["id"].Value, Name = widget.InnerText, Title = widget.Attributes["title"].Value };
                    var renderedContent = RazorHelpers.ParseRazor(fileName, model);
                    // In Blazor, we'll handle this content differently in BuildRenderTree
                    // Controls.Add(lit); - Component model is different in Blazor
                }
                catch (Exception ex)
                {
                    var errorMessage = string.Format("<p style=\"color:red\">Widget {0} not found, check log for details.<p>", widget.InnerText);
                    // In Blazor, we'll handle this error content differently in BuildRenderTree
                    // Controls.Add(lit); - Component model is different in Blazor
                    Utils.Log("WidgetZone.OnLoad", ex);
                }
            }
        }

        // ASP.NET Core uses a different rendering model
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "id", $"widgetzone_{zoneName}");
            builder.AddAttribute(2, "class", "widgetzone");

            // Content would be added here

            builder.CloseElement();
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
