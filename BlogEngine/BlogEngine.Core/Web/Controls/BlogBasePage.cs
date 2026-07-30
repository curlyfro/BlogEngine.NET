namespace BlogEngine.Core.Web.Controls
{
    // [PORT-TODO: System.Web.UI.Page, HtmlControls, HtmlTextWriter, LiteralControl, HtmlMeta do not exist in ASP.NET Core. This Web Forms base page class has no equivalent in ASP.NET Core. It should be replaced with Razor Pages, Blazor components, or MVC controller/view patterns. Stubbed per customer instructions.]

    /// <summary>
    /// All pages in the custom themes as well as pre-defined pages in the root
    ///     must inherit from this class — STUBBED for ASP.NET Core migration.
    /// </summary>
    /// <remarks>
    /// This class previously inherited from System.Web.UI.Page and was responsible for 
    /// assigning the theme to all derived pages as well as adding RSS, RSD, tracking script
    /// and a whole lot more. In ASP.NET Core, this functionality should be implemented
    /// via layout pages, tag helpers, and middleware.
    /// </remarks>
    public abstract class BlogBasePage
    {
        // [PORT-TODO: All Web Forms page lifecycle methods (OnPreInit, OnLoad, OnPreRenderComplete, Render, OnError) and UI manipulation (Header.Controls, MasterPageFile, AddMetaTag, etc.) do not exist in ASP.NET Core. Replace with Razor Pages/Blazor layout and middleware.]
    }
}
