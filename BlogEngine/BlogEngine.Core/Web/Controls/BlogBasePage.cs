using System.IO;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Hosting;


namespace BlogEngine.Core.Web.Controls
{
using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;

    // Replacement for HtmlMeta for ASP.NET Core
    public class HtmlMeta
    {
        public string HttpEquiv { get; set; }
        public string Content { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// All pages in the custom themes as well as pre-defined pages in the root
    ///     must inherit from this class.
    /// </summary>
    /// <remarks>
    /// The class is responsible for assigning the theme to all
    ///     derived pages as well as adding RSS, RSD, tracking script
    ///     and a whole lot more.
    /// </remarks>
    public abstract class BlogBasePage
    {
        private RequestDelegate _next = null;
        private readonly IWebHostEnvironment _webHostEnvironment;
        protected HttpContext HttpContext { get; private set; }
        protected HttpRequest Request => HttpContext?.Request;
        protected HttpResponse Response => HttpContext?.Response;

        // This property doesn't do anything in ASP.NET Core but is kept for compatibility
        public string MasterPageFile { get; set; }

        #region Public Methods

        /// <summary>
        /// Adds the generic link to the header.
        /// </summary>
        /// <param name="relation">
        /// The relation string.
        /// </param>
        /// <param name="title">
        /// The title string.
        /// </param>
        /// <param name="href">
        /// The href string.
        /// </param>
        public virtual void AddGenericLink(string relation, string title, string href)
        {
            AddGenericLink(null, relation, title, href);
        }

        /// <summary>
        /// Adds the generic link to the header.
        /// </summary>
        /// <param name="type">
        /// The type string.
        /// </param>
        /// <param name="relation">
        /// The relation string.
        /// </param>
        /// <param name="title">
        /// The title string.
        /// </param>
        /// <param name="href">
        /// The href string.
        /// </param>
        public virtual void AddGenericLink(string type, string relation, string title, string href)
        {
            Scripting.Helpers.AddGenericLink(this, type, relation, title, href);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Adds the default stylesheet language
        /// </summary>
        protected virtual void AddDefaultLanguages()
        {
            /* Added by CTA: In this context, this is a Controller object */
this.Response.Headers.Add("Content-Style-Type", "text/css");
            /* Added by CTA: In this context, this is a Controller object */
this.Response.Headers.Add("Content-Script-Type", "text/javascript");
        }

        /// <summary>
        /// Adds the content-type meta tag to the header.
        /// </summary>
        protected virtual void AddMetaContentType()
        {
            var meta = new HtmlMeta
                {
                    HttpEquiv = "content-type",
                    Content = $"{Response.ContentType}; charset=UTF-8"
                };
            // In ASP.NET Core, we would typically add this meta tag to the layout, not programmatically
            // This is a placeholder for compatibility
        }

        /// <summary>
        /// Add a meta tag to the page's header.
        /// </summary>
        /// <param name="name">
        /// The tag name.
        /// </param>
        /// <param name="value">
        /// The tag value.
        /// </param>
        protected virtual void AddMetaTag(string name, string value)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(value))
                return;

            // In ASP.NET Core, meta tags are typically added in the layout view or through ViewData
            // This is a placeholder for compatibility
            // The actual implementation would depend on how views are structured in the application
            const string tag = "\n\t<meta name=\"{0}\" content=\"{1}\" />";
            // Store meta tags in a collection that can be accessed by the view
            // or directly write to the response in middleware scenarios
        }

        /// <summary>
        /// Handles errors that occur during request processing.
        /// </summary>
        /// <param name="e">
        /// An <see cref="T:System.EventArgs"></see> that contains the event data.
        /// </param>
        protected virtual void OnError(EventArgs e)
        {
            var ctx = HttpContext.Current;
            var exception = ctx.Server.GetLastError();

            if (exception != null && exception.Message.Contains("callback"))
            {
                // This is a robot spam attack so we send it a 404 status to make it go away.
                ctx.Response.StatusCode = 404;
                ctx.Server.ClearError();
                Comment.OnSpamAttack();
            }

            if (exception != null && exception.Message.Contains("site.master"))
            {
                ctx.Server.ClearError();
                this.MasterPageFile = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/RazorHost/site.master";
                // Removed OnInit call which doesn't exist in ASP.NET Core
            }

            // Removed base.OnError call which doesn't exist in ASP.NET Core
        }

        /// <summary>
        /// Handles the Load event.
        /// Adds links and javascript to the HTML header tag.
        /// </summary>
        /// <param name="e">The <see cref="T:System.EventArgs"/> object that contains the event data.</param>
        protected virtual void OnLoad(EventArgs e)
        {
            // Removed base.OnLoad which doesn't exist in ASP.NET Core

            string relativeWebRoot = Utils.RelativeWebRoot;
            Uri absoluteWebRoot = Utils.AbsoluteWebRoot;
            string instanceName = BlogSettings.Instance.Name;

            // In ASP.NET Core, there's no direct equivalent to Page.IsCallback
            // We'll always execute this code
            {
                var header = new Scripting.PageHeader();

                AddDefaultLanguages();

                header.AddLink("", "contents", "Archive", $"{relativeWebRoot}archive{BlogConfig.FileExtension}");
                header.AddLink("", "start", instanceName, relativeWebRoot);
                header.AddLink("application/rsd+xml", "edituri", "RSD", $"{absoluteWebRoot}rsd.axd");
                header.AddLink("application/rdf+xml", "meta", "SIOC", $"{absoluteWebRoot}sioc.axd");
                header.AddLink("application/apml+xml", "meta", "APML", $"{absoluteWebRoot}apml.axd");
                header.AddLink("application/rdf+xml", "meta", "FOAF", $"{absoluteWebRoot}foaf.axd");

                if (string.IsNullOrEmpty(BlogSettings.Instance.AlternateFeedUrl))
                {
                    header.AddLink("application/rss+xml", "alternate", $"{instanceName} (RSS)", $"{Utils.FeedUrl}");
                    header.AddLink("application/atom+xml", "alternate", $"{instanceName} (ATOM)", $"{Utils.FeedUrl}?format=atom");
                }
                else
                {
                    header.AddLink("application/rss+xml", "alternate", instanceName, Utils.FeedUrl);
                }
                if (BlogSettings.Instance.EnableOpenSearch)
                {
                    header.AddLink("application/opensearchdescription+xml", "search", instanceName, $"{absoluteWebRoot}opensearch.axd");
                }
                header.Render(this);

                AddMetaContentType();

                Scripting.Helpers.AddCustomCodeToHead(this);
                Scripting.Helpers.AddTrackingScript(this);
            }
        }

        /// <summary>
        /// Handles the PreInit event at the beginning of page initialization.
        /// Assignes the selected theme to the pages.
        /// </summary>
        /// <param name="e">An <see cref="T:System.EventArgs"/> that contains the event data.</param>
        protected virtual void OnPreInit(EventArgs e)
        {
            bool allowViewing = false;

            // - To prevent authenticated users from accessing the site, you would assign
            //   that user to a role that does not have the right to ViewPublicPosts.
            // - To prevent unauthenticated users from accessing the site, remove
            //   the ViewPublicPosts from the Anonymous role.
            // - If the user is authenticated, but hasn't been assigned to any roles, allow
            //   them to access the site.
            // - Even though we allow authenticated users without any roles to access the
            //   site, the user will still usually not be able to view any published posts.
            //   It is ideal that all users are assigned to a role, even if that role has
            //   minimal rights such as ViewPublicPosts.

            if (Security.IsAuthorizedTo(Rights.ViewPublicPosts))
                allowViewing = true;
            else if (Security.IsAuthenticated && Security.GetCurrentUserRoles().Length == 0)
                allowViewing = true;

            if (!allowViewing)
                Response.Redirect($"{Utils.RelativeWebRoot}Account/login.aspx");

            MasterPageFile = GetSiteMaster();

            // Removed base.OnPreInit call which doesn't exist in ASP.NET Core

            // Since Page.IsPostBack and QueryString are not available in the same form in ASP.NET Core,
            // we'll skip this check for now
            return;

            // This block is now unreachable due to the early return above
// It would need to be reimplemented using ASP.NET Core patterns
        }

        /// <summary>
        /// Handles the PreRenderComplete event after initialization and before the page is rendered.
        /// </summary>
        /// <param name="e">
        /// An <see cref="T:System.EventArgs"></see> that contains the event data.
        /// </param>
        protected virtual void OnPreRenderComplete(EventArgs e)
        {
            // Removed base.OnPreRenderComplete call which doesn't exist in ASP.NET Core
            // In ASP.NET Core, page titles would typically be set via ViewData
// This needs to be reimplemented using ASP.NET Core patterns
        }

        /// <summary>
        /// Initializes the writer object and calls on the child
        ///     controls to render.
        /// </summary>
        /// <param name="writer">
        /// The writer that receives the page content.
        /// </param>
        protected virtual void Render(TextWriter writer)
        {
            // Implementation for ASP.NET Core
        }

        #endregion

        /// <summary>
        /// Allows custom master page for a single post or page
        /// </summary>
        /// <returns>Path to the master page</returns>
        string GetSiteMaster()
        {
            if (FilePathContains("post.aspx"))
            {
                string path = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.Theme}/post.master";
                // In ASP.NET Core, Server.MapPath is not available
// This would need to be reimplemented using IWebHostEnvironment
                return path;
            }

            // if page.master exists, use it for all common pages
            // and site.master only for post list
            if (PageMasterExists)
            {
                string path = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.Theme}/page.master";
                if (File.Exists(Path.Combine(_webHostEnvironment.WebRootPath, path.TrimStart('~', '/'))))
                    return path;
            }

            var siteMaster = $"{Utils.ApplicationRelativeWebRoot}Custom/Themes/{BlogSettings.Instance.GetThemeWithAdjustments(null)}/site.master";

            // In ASP.NET Core, Server.MapPath is not available
            // Simply return the path for now
            return siteMaster;
        }

        private bool PageMasterExists => FilePathContains("page.aspx") ||
                                FilePathContains("archive.aspx") ||
                                FilePathContains("contact.aspx") ||
                                FilePathContains("error.aspx") ||
                                FilePathContains("error404.aspx") ||
                                FilePathContains("search.aspx");

        private bool FilePathContains(string path)
        {
            return Request.FilePath.Contains(path, StringComparison.InvariantCultureIgnoreCase);
        }
        public BlogBasePage(RequestDelegate next, IWebHostEnvironment webHostEnvironment)
        {
            _next = next;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task Invoke(HttpContext httpContext)
        {
            HttpContext = httpContext;
            if (_next != null)
                await _next(httpContext);
        }
    }
}
