using BlogEngine.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

/// <summary>
/// Razor helpers for rendering widgets and controls.
/// Ported from Web Forms rendering pipeline to ASP.NET Core compatible approach.
/// </summary>
public static class RazorHelpers
{
    /// <summary>
    /// Returns the HTML markup for a widget zone.
    /// </summary>
    public static string RenderWidgetZone(string zoneName)
    {
        return RenderControl("App_Code.Controls.WidgetZone", new List<KeyValuePair<string, object>>() { { new KeyValuePair<string, object>("ZoneName", zoneName) } });
    }

    /// <summary>
    /// Returns the HTML markup for a control which will be created by its typename.
    /// </summary>
    public static string RenderControl(string typeName, IEnumerable<KeyValuePair<string, object>> properties)
    {
        try
        {
            Type t = Type.GetType(typeName);
            if (t != null)
            {
                object obj = Activator.CreateInstance(t);
                if (obj != null)
                {
                    return RenderControlInstance(obj, properties);
                }
                else
                {
                    Utils.Log($"Unable to activate control: {typeName}");
                }
            }
            else
            {
                Utils.Log($"Unable to load control type: {typeName}");
            }
        }
        catch (Exception ex)
        {
            Utils.Log($"Unable to load control: {typeName}", ex);
        }

        return WebUtility.HtmlEncode($"ERROR - UNABLE TO LOAD CONTROL : {typeName}");
    }

    /// <summary>
    /// Returns the HTML markup for a user control which will be created by its virtual path and name.
    /// </summary>
    public static string RenderUserControl(string controlVirtualPath, IEnumerable<KeyValuePair<string, object>> properties)
    {
        // [PORT-TODO: Web Forms Page.LoadControl is not available in ASP.NET Core. This method needs to be reimplemented using view components or partial views.]
        Utils.Log($"RenderUserControl is not supported in ASP.NET Core: {controlVirtualPath}");
        return WebUtility.HtmlEncode($"ERROR - UNABLE TO LOAD CONTROL : {controlVirtualPath}");
    }

    /// <summary>
    /// Returns the HTML markup for a control instance, invoking any properties on the control.
    /// </summary>
    public static string RenderControlInstance(object control, IEnumerable<KeyValuePair<string, object>> properties)
    {
        try
        {
            if (properties != null && properties.Count() > 0)
            {
                var type = control.GetType();
                foreach (KeyValuePair<string, object> prop in properties)
                {
                    var property = type.GetProperty(prop.Key);
                    if (property != null)
                    {
                        property.SetValue(control, Convert.ChangeType(prop.Value, property.PropertyType, CultureInfo.InvariantCulture), null);
                    }
                }
            }

            // Try to invoke a Render() method if available (ported WidgetBase and other controls expose this)
            var renderMethod = control.GetType().GetMethod("Render", Type.EmptyTypes);
            if (renderMethod != null && renderMethod.ReturnType == typeof(string))
            {
                return (string)renderMethod.Invoke(control, null) ?? string.Empty;
            }

            // Try to invoke a RenderControl() method if available
            var renderControlMethod = control.GetType().GetMethod("RenderControl", Type.EmptyTypes);
            if (renderControlMethod != null && renderControlMethod.ReturnType == typeof(string))
            {
                return (string)renderControlMethod.Invoke(control, null) ?? string.Empty;
            }

            // Try to invoke LoadWidget then Render for widget-based controls
            var loadWidgetMethod = control.GetType().GetMethod("LoadWidget", Type.EmptyTypes);
            if (loadWidgetMethod != null)
            {
                loadWidgetMethod.Invoke(control, null);
                // Try Render again after LoadWidget
                if (renderMethod != null && renderMethod.ReturnType == typeof(string))
                {
                    return (string)renderMethod.Invoke(control, null) ?? string.Empty;
                }
            }

            Utils.Log($"Control does not expose a Render() or RenderControl() method: {control.GetType().FullName}");
            return string.Empty;
        }
        catch (Exception ex)
        {
            Utils.Log($"Unable to render control: {control.GetType()}", ex);
        }

        return WebUtility.HtmlEncode($"ERROR - UNABLE TO LOAD CONTROL : {control.GetType()}");
    }

    public const string PAGE_BODY_MARKER = "-|-|-|-|-|-|- PAGE-BODY -|-|-|-|-|-|-";
    public static string PageBody()
    {
        return PAGE_BODY_MARKER;
    }

    public const string NESTED_COMMENTS_MARKER = "-|-|-|-|-|-|- NESTED-COMMENTS -|-|-|-|-|-|-";
    public static string NestedComments()
    {
        return NESTED_COMMENTS_MARKER;
    }

    public const string WIDGET_CONTAINER_BODY_MARKER = "-|-|-|-|-|-|- WIDGET-CONTAINER-BODY -|-|-|-|-|-|-";
    public static string WidgetContainerBody()
    {
        return WIDGET_CONTAINER_BODY_MARKER;
    }

    public const string RAZOR_HOST_PAGE_VPATH = "~/Custom/Themes/RazorHost/page.cshtml";

    /// <summary>
    /// Parses and executes a Razor view at the given path with the specified model.
    /// </summary>
    // [PORT-TODO: BuildManager.GetCompiledType and System.Web.WebPages are not available in ASP.NET Core. This method needs reimplementation using Razor view engine services (IRazorViewEngine, ITempDataProvider, IServiceProvider).]
    public static string ParseRazor(string virtualPath, object model)
    {
        Utils.Log($"ParseRazor is not yet implemented for ASP.NET Core: {virtualPath}");
        return null;
    }
}
