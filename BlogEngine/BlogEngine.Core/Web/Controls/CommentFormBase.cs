namespace BlogEngine.Core.Web.Controls
{
    // [PORT-TODO: System.Web.UI.UserControl does not exist in ASP.NET Core. This Web Forms user control base class should be replaced with a Blazor component or Razor partial view.]

    /// <summary>
    /// Base class for comment form control — STUBBED for ASP.NET Core migration.
    /// Previously inherited from System.Web.UI.UserControl.
    /// </summary>
    public class CommentFormBase
    {
        /// <summary>
        /// Current post
        /// </summary>
        public IPublishable PostItem { get; set; }
    }
}
