namespace BlogEngine.Core
{
    // [PORT-TODO: System.Web.XmlSiteMapProvider and SiteMapNode do not exist in ASP.NET Core. The ASP.NET SiteMap infrastructure is removed. This class must be replaced with a custom navigation service or menu builder for ASP.NET Core.]

    /// <summary>
    /// Implementation of the XmlSiteMapProvider that is Rights aware — STUBBED for ASP.NET Core migration.
    /// This class previously inherited from System.Web.XmlSiteMapProvider.
    /// ASP.NET Core does not have a SiteMap equivalent.
    /// </summary>
    public class SecuritySiteMapProvider
    {
        // [PORT-TODO: IsAccessibleToUser relied on XmlSiteMapProvider base class and SiteMapNode which do not exist in ASP.NET Core. Replace with a custom navigation authorization service.]
    }
}
